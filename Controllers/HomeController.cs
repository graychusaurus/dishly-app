
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DishlyApp.Models;
using DishlyApp.Data;

namespace DishlyApp.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Welcome()
        {
            return View();
        }

        public async Task<IActionResult> Index(
            string? query,
            string? cuisine,
            string? mealType,
            string? ingredients)
        {
            if (User.Identity?.IsAuthenticated != true)
                return RedirectToAction("Welcome");

            var recipeQuery = _context.Recipes
                .Include(r => r.Ingredients)
                .Include(r => r.Steps)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(query))
            {
                recipeQuery = recipeQuery.Where(r =>
                    EF.Functions.ILike(r.Title, $"%{query.Trim()}%") ||
                    (r.Description != null &&
                     EF.Functions.ILike(r.Description, $"%{query.Trim()}%")));
            }

            if (!string.IsNullOrWhiteSpace(cuisine))
            {
                if (cuisine == "Filipino")
                {
                    recipeQuery = recipeQuery.Where(r =>
                        r.Cuisine != null &&
                        EF.Functions.ILike(r.Cuisine, "%Filipino%"));
                }
                else if (cuisine == "Other Asian")
                {
                    recipeQuery = recipeQuery.Where(r =>
                        r.Cuisine != null &&
                        (EF.Functions.ILike(r.Cuisine, "%Japanese%") ||
                         EF.Functions.ILike(r.Cuisine, "%Thai%") ||
                         EF.Functions.ILike(r.Cuisine, "%Chinese%") ||
                         EF.Functions.ILike(r.Cuisine, "%Korean%")));
                }
                else if (cuisine == "European")
                {
                    recipeQuery = recipeQuery.Where(r =>
                        r.Cuisine != null &&
                        (EF.Functions.ILike(r.Cuisine, "%Italian%") ||
                         EF.Functions.ILike(r.Cuisine, "%Spanish%") ||
                         EF.Functions.ILike(r.Cuisine, "%French%")));
                }
            }

            if (!string.IsNullOrWhiteSpace(mealType))
            {
                recipeQuery = recipeQuery.Where(r =>
                    r.Category != null &&
                    EF.Functions.ILike(r.Category, mealType));
            }

            var recipes = await recipeQuery
                .OrderBy(r => r.Title)
                .ToListAsync();

            // Ingredient-based recipe suggestions
            if (!string.IsNullOrWhiteSpace(ingredients))
            {
                var availableIngredients = ingredients
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(i => i.Trim().ToLower())
                    .Where(i => !string.IsNullOrWhiteSpace(i))
                    .ToList();

                recipes = recipes
                    .Select(r => new
                    {
                        Recipe = r,
                        MatchCount = r.Ingredients.Count(i =>
                            availableIngredients.Any(a =>
                                i.Name.ToLower().Contains(a)))
                    })
                    .Where(x => x.MatchCount > 0)
                    .OrderByDescending(x => x.MatchCount)
                    .Select(x => x.Recipe)
                    .ToList();
            }

            ViewData["CurrentFilter"] = query;
            ViewData["Cuisine"] = cuisine;
            ViewData["MealType"] = mealType;
            ViewData["Ingredients"] = ingredients;

            return View(recipes);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}
