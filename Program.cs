
using Clutchova.Data;
using Clutchova.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string not found.");

builder.Services.AddDbContext<ApplicationDbContext>(
    options => options.UseSqlServer(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = true;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddControllersWithViews();

builder.Services.AddSignalR();

// PAYMENT SERVICES
builder.Services.AddMemoryCache();

builder.Services.AddHttpClient<PayPalService>();

builder.Services.AddHttpClient<PaystackService>();

// EXCHANGE RATE SERVICE
builder.Services.AddHttpClient<ExchangeRateService>(client =>
{
    client.BaseAddress = new Uri(
        "https://api.frankfurter.dev/");

    client.Timeout = TimeSpan.FromSeconds(10);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Authentication must come before Authorization.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();

app.MapHub<Clutchova.Hubs.ChatHub>("/chatHub");

// CREATE ROLES AND ASSIGN ADMIN
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var roleManager =
        services.GetRequiredService<RoleManager<IdentityRole>>();

    var userManager =
        services.GetRequiredService<UserManager<IdentityUser>>();

    string[] roles = { "Player", "Coach", "Admin" };

    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            await roleManager.CreateAsync(
                new IdentityRole(role));
        }
    }

    // Assign existing users the default Player role.
    var existingUsers = userManager.Users.ToList();

    foreach (var user in existingUsers)
    {
        var userRoles = await userManager.GetRolesAsync(user);

        if (userRoles.Count == 0)
        {
            await userManager.AddToRoleAsync(user, "Player");
        }
    }

    // Assign the configured account the Admin role.
    var adminEmail = builder.Configuration["Admin:Email"];

    if (!string.IsNullOrWhiteSpace(adminEmail))
    {
        var adminUser =
            await userManager.FindByEmailAsync(adminEmail);

        if (adminUser != null &&
            !await userManager.IsInRoleAsync(adminUser, "Admin"))
        {
            await userManager.AddToRoleAsync(adminUser, "Admin");
        }
    }
}

app.Run();
 