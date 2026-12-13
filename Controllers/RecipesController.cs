using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DishlyApp.Data;
using DishlyApp.Models;
using System.Security.Claims;

namespace DishlyApp.Controllers
{
    public class RecipesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RecipesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Recipes
        public async Task<IActionResult> Index(string? query)
        {
            var recipeQuery = _context.Recipes.AsQueryable();
            var searchTerm = query?.Trim();
            if (!string.IsNullOrEmpty(searchTerm))
            {
                var escapedTerm = searchTerm.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
                var pattern = $"%{escapedTerm}%";
                recipeQuery = recipeQuery.Where(recipe =>
                    EF.Functions.ILike(recipe.Title, pattern, "\\") ||
                    (recipe.Category != null && EF.Functions.ILike(recipe.Category, pattern, "\\")));
            }

            ViewData["CurrentFilter"] = searchTerm;
            var recipes = await recipeQuery
                .Include(r => r.Ingredients)
                .Include(r => r.Steps)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
            return View(recipes);
        }

        // GET: /Recipe/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var recipe = await _context.Recipes
                .Include(r => r.Ingredients)
                .Include(r => r.Steps.OrderBy(s => s.StepNumber))
                .FirstOrDefaultAsync(m => m.Id == id);

            if (recipe == null) return NotFound();

            return View(recipe);
        }

        // GET: /Recipe/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: /Recipe/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            Recipe recipe,
            List<string> ingredientNames,
            List<string> ingredientQuantities,
            List<string> stepInstructions)
        {
            recipe.UserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            recipe.CreatedAt = DateTime.UtcNow;

            if (ingredientNames != null && ingredientQuantities != null)
            {
                for (int i = 0; i < ingredientNames.Count; i++)
                {
                    if (!string.IsNullOrWhiteSpace(ingredientNames[i]))
                    {
                        recipe.Ingredients.Add(new Ingredient
                        {
                            Name = ingredientNames[i].Trim(),
                            Quantity = i < ingredientQuantities.Count ? ingredientQuantities[i]?.Trim() ?? "" : ""
                        });
                    }
                }
            }

            if (stepInstructions != null)
            {
                int stepNum = 1;
                foreach (var instruction in stepInstructions)
                {
                    if (!string.IsNullOrWhiteSpace(instruction))
                    {
                        recipe.Steps.Add(new Step
                        {
                            StepNumber = stepNum++,
                            Instruction = instruction.Trim()
                        });
                    }
                }
            }

            if (ModelState.IsValid)
            {
                _context.Add(recipe);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            return View(recipe);
        }

        // POST: /Recipe/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var recipe = await _context.Recipes.FindAsync(id);
            if (recipe != null)
            {
                _context.Recipes.Remove(recipe);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
