using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DishlyApp.Data;
using DishlyApp.Models;
using System.Security.Claims;
using System.Text.Json;

namespace DishlyApp.Controllers
{
    public class RecipesController : Controller
    {
        private readonly ApplicationDbContext _context;

        private readonly IHttpClientFactory _clients;
        private readonly IConfiguration _configuration;

        public RecipesController(ApplicationDbContext context, IHttpClientFactory clients, IConfiguration configuration)
        {
            _context = context;
            _clients = clients;
            _configuration = configuration;
        }

        [HttpGet]
        public async Task<IActionResult> Filipino(int? id, string? query)
        {
            if (id == null) return RedirectToAction("Index", new { query });

            var recipe = FilipinoRecipes.All.FirstOrDefault(r => r.Id == id);
            if (recipe == null && id > 0)
                recipe = (await LoadFilipino(id)).FirstOrDefault();

            if (recipe == null)
            {
                TempData["Warning"] = "This recipe is unavailable. Please try again later.";
                return RedirectToAction("Index", new { query });
            }

            ViewData["CurrentFilter"] = query;
            ViewData["Filipino"] = true;
            return View("Details", recipe);
        }

        private async Task<List<Recipe>> LoadFilipino(int? id = null)
        {
            var key = _configuration["TheMealDB:ApiKey"];
            if (string.IsNullOrWhiteSpace(key)) return [];

            var endpoint = id.HasValue ? $"lookup.php?i={id}" : "filter.php?a=Filipino";
            try
            {
                using var client = _clients.CreateClient("TheMealDB");
                var response = await client.GetFromJsonAsync<JsonElement>(
                    $"{Uri.EscapeDataString(key)}/{endpoint}", HttpContext.RequestAborted);
                if (response.ValueKind != JsonValueKind.Object ||
                    !response.TryGetProperty("meals", out var meals) || meals.ValueKind != JsonValueKind.Array)
                    return [];

                var recipes = new List<Recipe>();
                foreach (var meal in meals.EnumerateArray())
                {
                    if (meal.ValueKind != JsonValueKind.Object) continue;
                    string Field(string name) => meal.TryGetProperty(name, out var value)
                        ? value.ToString().Trim() : "";

                    if (!int.TryParse(Field("idMeal"), out var mealId)) continue;
                    var recipe = new Recipe
                    {
                        Id = mealId,
                        Title = Field("strMeal") is { Length: > 0 } title ? title : "Untitled recipe",
                        ImageUrl = Field("strMealThumb"),
                        Category = Field("strCategory")
                    };
                    if (!id.HasValue)
                    {
                        // The summary feed omits categories for these dishes.
                        if (string.IsNullOrEmpty(recipe.Category))
                            recipe.Category = recipe.Title switch
                            {
                                "Bistek" or "Beef Asado" or "Beef Caldereta" or "Beef Mechado" => "Beef",
                                "Tortang Talong" or "Crispy Eggplant" or "Eggplant Adobo"
                                    or "Grilled eggplant with coconut milk" => "Vegetables",
                                _ => "Filipino"
                            };
                        recipes.Add(recipe);
                        continue;
                    }

                    // Lookup accepts any meal ID, including dishes from other countries.
                    if (mealId != id || !Field("strArea").Equals("Filipino", StringComparison.OrdinalIgnoreCase))
                        continue;

                    for (var i = 1; i <= 20; i++)
                    {
                        var name = Field($"strIngredient{i}");
                        if (name.Length > 0)
                            recipe.Ingredients.Add(new Ingredient { Name = name, Quantity = Field($"strMeasure{i}") });
                    }
                    foreach (var line in Field("strInstructions").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                        recipe.Steps.Add(new Step { Instruction = line });

                    ViewData["PrepTime"] = Field("strPrepTime");
                    ViewData["CookTime"] = Field("strCookTime");
                    recipes.Add(recipe);
                }
                return recipes;
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException)
            {
                return [];
            }
        }

        // GET: /Recipes
        public async Task<IActionResult> Index(string? query)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var recipeQuery = _context.Recipes.Where(r => userId != null && r.UserId == userId);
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
            var live = await LoadFilipino();
            ViewData["FeedUnavailable"] = live.Count == 0;
            var filipino = live.Concat(FilipinoRecipes.All)
                .Where(r => string.IsNullOrEmpty(searchTerm)
                    || r.Title.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
                    || r.Category?.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) == true
                    || "Filipino".Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
                .OrderBy(r => r.Title).ToList();
            return View((recipes, filipino));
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
