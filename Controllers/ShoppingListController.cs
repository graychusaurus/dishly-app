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

        private readonly ILogger<ShoppingListController> _logger;

        public ShoppingListController(ApplicationDbContext context, ILogger<ShoppingListController> logger)
        {
            _context = context;
            _logger = logger;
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
        public async Task<IActionResult> Create(string? itemName, string? quantity)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Challenge();

            itemName = itemName?.Trim();
            quantity = string.IsNullOrWhiteSpace(quantity) ? null : quantity.Trim();
            if (string.IsNullOrEmpty(itemName))
                return Notify("Error", "Ingredient name is required.");
            if (itemName.Length > 100)
                return Notify("Error", "Ingredient name is too long. Use up to 100 characters.");
            if (quantity?.Length > 50)
                return Notify("Error", "Quantity is too long. Use up to 50 characters.");

            try
            {
                var duplicate = await _context.ShoppingLists.AnyAsync(s =>
                    s.UserId == userId && !s.IsPurchased &&
                    s.ItemName.ToLower() == itemName.ToLower() &&
                    (s.Quantity ?? "").ToLower() == (quantity ?? "").ToLower());
                if (duplicate) return Notify("Warning", "Already on your list!");

                var item = new ShoppingList
                {
                    ItemName = itemName,
                    Quantity = quantity,
                    IsPurchased = false,
                    UserId = userId
                };
                _context.ShoppingLists.Add(item);
                await _context.SaveChangesAsync();
                return Notify("Success", "Added to list!");
            }
            catch (Exception ex) when (ex is DbUpdateException or System.Data.Common.DbException
                or TimeoutException || ex.InnerException is System.Data.Common.DbException)
            {
                _logger.LogError(ex, "Failed to add shopping list item");
                // Avoid a second database request while the connection may be down.
                TempData["Error"] = "Unable to add item. Please try again.";
                Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                return View("Index");
            }
        }

        private IActionResult Notify(string level, string message)
        {
            TempData[level] = message;
            return RedirectToAction(nameof(Index));
        }

        // POST: /ShoppingList/TogglePurchased/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TogglePurchased(int id, bool? purchased)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (purchased == null)
                return Notify("Warning", "Refresh your shopping list and try again.");

            try
            {
                var item = await _context.ShoppingLists
                    .FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId);
                if (item == null)
                    return Notify("Warning", "This item is no longer on your list.");
                if (item.IsPurchased == purchased.Value)
                    return Notify("Warning", purchased.Value
                        ? "This item is already checked."
                        : "This item is already unchecked.");

                item.IsPurchased = purchased.Value;
                await _context.SaveChangesAsync();
                return Notify("Success", item.IsPurchased
                    ? $"{item.ItemName} marked as purchased!"
                    : $"{item.ItemName} unchecked.");
            }
            catch (Exception ex) when (ex is DbUpdateException or System.Data.Common.DbException
                or TimeoutException || ex.InnerException is System.Data.Common.DbException)
            {
                _logger.LogError(ex, "Failed to update shopping item {ItemId}", id);
                TempData["Error"] = "Could not update the item. Please try again.";
                Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                return View("Index");
            }
        }

        // POST: /ShoppingList/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Challenge();
            try
            {
                var item = await _context.ShoppingLists
                    .FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId);
                if (item == null)
                    return Notify("Warning", "This item is no longer on your list.");

                _context.ShoppingLists.Remove(item);
                await _context.SaveChangesAsync();
                return Notify("Success", $"{item.ItemName} removed from your shopping list.");
            }
            catch (DbUpdateConcurrencyException)
            {
                return Notify("Warning", "This item is no longer on your list.");
            }
            catch (Exception ex) when (ex is DbUpdateException or System.Data.Common.DbException
                or TimeoutException || ex.InnerException is System.Data.Common.DbException)
            {
                _logger.LogError(ex, "Failed to delete shopping item {ItemId}", id);
                TempData["Error"] = "Could not remove the item. Please try again.";
                Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                return View("Index");
            }
        }
    }
}
