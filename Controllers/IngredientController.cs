using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using DishlyApp.Data;
using DishlyApp.Models;

namespace DishlyApp.Controllers
{
    public class IngredientController : Controller
    {
        private readonly ApplicationDbContext _context;

        public IngredientController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Ingredient
        public async Task<IActionResult> Index()
        {
            var ingredients = _context.Ingredients.Include(i => i.Recipe);
            return View(await ingredients.ToListAsync());
        }

        // GET: /Ingredient/Create
        public IActionResult Create(int? recipeId)
        {
            ViewData["RecipeId"] = new SelectList(_context.Recipes, "Id", "Title", recipeId);
            return View();
        }

        // POST: /Ingredient/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Name,Quantity,RecipeId")] Ingredient ingredient)
        {
            if (ModelState.IsValid)
            {
                _context.Add(ingredient);
                await _context.SaveChangesAsync();
                return RedirectToAction("Details", "Recipe", new { id = ingredient.RecipeId });
            }
            ViewData["RecipeId"] = new SelectList(_context.Recipes, "Id", "Title", ingredient.RecipeId);
            return View(ingredient);
        }

        // POST: /Ingredient/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var ingredient = await _context.Ingredients.FindAsync(id);
            if (ingredient != null)
            {
                int recipeId = ingredient.RecipeId;
                _context.Ingredients.Remove(ingredient);
                await _context.SaveChangesAsync();
                return RedirectToAction("Details", "Recipe", new { id = recipeId });
            }
            return RedirectToAction("Index", "Recipe");
        }
    }
}
