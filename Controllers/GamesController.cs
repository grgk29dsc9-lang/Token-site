using Clutchova.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Clutchova.Controllers
{
    public class GamesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public GamesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var games = await _context.Games
                .Where(g => g.IsActive)
                .OrderBy(g => g.Id)
                .AsNoTracking()
                .ToListAsync();

            return View(games);
        }
    }
} 