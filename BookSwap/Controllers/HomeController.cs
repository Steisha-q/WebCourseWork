using BookSwap.Data;
using BookSwap.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace BookSwap.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.LatestBooks = await _context.Books
                .AsNoTracking()
                .Where(b => b.IsAvailable)
                .OrderByDescending(b => b.CreatedAt)
                .Take(4)
                .ToListAsync();

            ViewBag.BooksCount = await _context.Books.CountAsync();
            ViewBag.UsersCount = await _context.Users.CountAsync();
            ViewBag.SwapsCount = await _context.SwapRequests
                .CountAsync(s => s.Status == "Completed");

            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}