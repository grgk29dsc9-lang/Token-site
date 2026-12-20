using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

public class ClutchovaContext(DbContextOptions<ClutchovaContext> options) : IdentityDbContext<Clutchova.Data.ApplicationUser>(options)
{
}
