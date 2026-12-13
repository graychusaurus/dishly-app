using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DishlyApp.Data;
using DishlyApp.Models;
using System.Security.Claims;

namespace DishlyApp.Controllers
{
    [Authorize]
    public class ShoppingListController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ShoppingListController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /ShoppingList
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var items = await _context.ShoppingLists
                .Where(s => s.UserId == userId)
                .OrderBy(s => s.IsPurchased)
                .ToListAsync();

            return View(items);
        }

        // POST: /ShoppingList/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string itemName, string? quantity)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrWhiteSpace(itemName) && !string.IsNullOrEmpty(userId))
            {
                var item = new ShoppingList
                {
                    ItemName = itemName.Trim(),
                    Quantity = quantity?.Trim(),
                    IsPurchased = false,
                    UserId = userId
                };
                _context.ShoppingLists.Add(item);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // POST: /ShoppingList/TogglePurchased/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TogglePurchased(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var item = await _context.ShoppingLists
                .FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId);

            if (item != null)
            {
                item.IsPurchased = !item.IsPurchased;
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // POST: /ShoppingList/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var item = await _context.ShoppingLists
                .FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId);

            if (item != null)
            {
                _context.ShoppingLists.Remove(item);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
