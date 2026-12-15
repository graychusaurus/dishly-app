using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DishlyApp.Data;
using DishlyApp.Models;
using System.Security.Claims;
using System.Text.Json;
using SkiaSharp;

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
            [Bind("Title,Description,Category")] Recipe recipe,
            List<string?> ingredientNames,
            List<string?> ingredientQuantities,
            List<string?> stepInstructions,
            IFormFile? photo)
        {
            recipe.UserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            recipe.CreatedAt = DateTime.UtcNow;

            if (string.IsNullOrWhiteSpace(recipe.Description))
                ModelState.AddModelError(nameof(recipe.Description), "Description is required.");

            if (recipe.Category != null && !Recipe.Categories.Contains(recipe.Category))
                ModelState.AddModelError(nameof(recipe.Category), "Choose a category from the list.");

            for (int i = 0; i < Math.Max(ingredientNames.Count, ingredientQuantities.Count); i++)
            {
                var name = ingredientNames.ElementAtOrDefault(i)?.Trim() ?? "";
                var quantity = ingredientQuantities.ElementAtOrDefault(i)?.Trim() ?? "";
                if (name.Length == 0 && quantity.Length == 0) continue;
                if (name.Length == 0 || quantity.Length == 0)
                {
                    ModelState.AddModelError($"Ingredients[{i}]", $"Ingredient {i + 1} needs both a name and a quantity.");
                    continue;
                }
                if (name.Length > 100 || quantity.Length > 50)
                {
                    ModelState.AddModelError($"Ingredients[{i}]", $"Ingredient {i + 1} allows 100 characters for the name and 50 for the quantity.");
                    continue;
                }
                recipe.Ingredients.Add(new Ingredient { Name = name, Quantity = quantity });
            }
            if (recipe.Ingredients.Count < 2)
                ModelState.AddModelError("Ingredients", "Add at least 2 ingredients with quantities.");

            foreach (var instruction in stepInstructions)
            {
                if (string.IsNullOrWhiteSpace(instruction)) continue;
                recipe.Steps.Add(new Step { StepNumber = recipe.Steps.Count + 1, Instruction = instruction.Trim() });
            }
            if (recipe.Steps.Count < 2)
                ModelState.AddModelError("Steps", "Add at least 2 cooking steps.");

            if (photo != null)
            {
                if (photo.Length > 5 * 1024 * 1024)
                    ModelState.AddModelError("photo", "Choose a photo up to 5 MB.");
                else if (!ModelState.IsValid)
                    ModelState.AddModelError("photo", "Please select your photo again after correcting the form.");
                else
                {
                    recipe.ImageUrl = await PreparePhoto(photo);
                    if (recipe.ImageUrl == null)
                        ModelState.AddModelError("photo", "Choose a valid JPG, PNG or WebP photo up to 24 megapixels.");
                }
            }

            if (ModelState.IsValid)
            {
                _context.Add(recipe);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewData["Names"] = ingredientNames;
            ViewData["Quantities"] = ingredientQuantities;
            ViewData["Instructions"] = stepInstructions;
            return View(recipe);
        }

        private static async Task<string?> PreparePhoto(IFormFile photo)
        {
            if (photo.Length == 0) return null;
            using var buffer = new MemoryStream();
            await photo.CopyToAsync(buffer);
            buffer.Position = 0;
            using var codec = SKCodec.Create(buffer);
            if (codec == null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp))
                return null;

            var info = codec.Info;
            if (info.Width <= 0 || info.Height <= 0 || (long)info.Width * info.Height > 24_000_000)
                return null;
            using var original = SKBitmap.Decode(codec);
            if (original == null) return null;

            // Store a compact preview in the existing ImageUrl column, without camera metadata.
            var scale = Math.Min(1f, 960f / Math.Max(info.Width, info.Height));
            var width = Math.Max(1, (int)(info.Width * scale));
            var height = Math.Max(1, (int)(info.Height * scale));
            var origin = codec.EncodedOrigin;
            var sideways = origin is SKEncodedOrigin.RightTop or SKEncodedOrigin.LeftBottom
                or SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightBottom;
            using var output = new SKBitmap(sideways ? height : width, sideways ? width : height);
            using var canvas = new SKCanvas(output);
            canvas.Clear(SKColors.White);
            canvas.Translate(output.Width / 2f, output.Height / 2f);
            canvas.RotateDegrees(origin switch {
                SKEncodedOrigin.RightTop or SKEncodedOrigin.LeftTop => 90,
                SKEncodedOrigin.BottomRight or SKEncodedOrigin.BottomLeft => 180,
                SKEncodedOrigin.LeftBottom or SKEncodedOrigin.RightBottom => 270,
                _ => 0
            });
            if (origin is SKEncodedOrigin.TopRight or SKEncodedOrigin.BottomLeft or SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightBottom)
                canvas.Scale(-1, 1);
            using var image = SKImage.FromBitmap(original);
            canvas.DrawImage(image, SKRect.Create(-width / 2f, -height / 2f, width, height),
                new SKSamplingOptions(SKFilterMode.Linear));
            using var jpeg = output.Encode(SKEncodedImageFormat.Jpeg, 80);
            return jpeg == null ? null : "data:image/jpeg;base64," + Convert.ToBase64String(jpeg.ToArray());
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
