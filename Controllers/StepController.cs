using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using DishlyApp.Data;
using DishlyApp.Models;

namespace DishlyApp.Controllers
{
    public class StepController : Controller
    {
        private readonly ApplicationDbContext _context;

        public StepController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Step
        public async Task<IActionResult> Index()
        {
            var steps = _context.Steps.Include(s => s.Recipe).OrderBy(s => s.StepNumber);
            return View(await steps.ToListAsync());
        }

        // GET: /Step/Create
        public IActionResult Create(int? recipeId)
        {
            ViewData["RecipeId"] = new SelectList(_context.Recipes, "Id", "Title", recipeId);
            return View();
        }

        // POST: /Step/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,StepNumber,Instruction,RecipeId")] Step step)
        {
            if (ModelState.IsValid)
            {
                _context.Add(step);
                await _context.SaveChangesAsync();
                return RedirectToAction("Details", "Recipe", new { id = step.RecipeId });
            }
            ViewData["RecipeId"] = new SelectList(_context.Recipes, "Id", "Title", step.RecipeId);
            return View(step);
        }

        // POST: /Step/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var step = await _context.Steps.FindAsync(id);
            if (step != null)
            {
                int recipeId = step.RecipeId;
                _context.Steps.Remove(step);
                await _context.SaveChangesAsync();
                return RedirectToAction("Details", "Recipe", new { id = recipeId });
            }
            return RedirectToAction("Index", "Recipe");
        }
    }
}
