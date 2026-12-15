using DishlyApp.Data;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace DishlyApp.Models
{
    public class Recipe
    {
        public int Id { get; set; }

        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        public string? Cuisine { get; set; }

        public string? Region { get; set; }

        public static IReadOnlyList<string> Categories { get; } =
        [
            "Breakfast", "Lunch", "Dinner", "Snacks", "Desserts",
            "Beverages", "Soups", "Salads", "Pasta"
        ];

        public string? Category { get; set; }

        public int PrepTimeMinutes { get; set; }

        public int CookTimeMinutes { get; set; }

        public int Servings { get; set; }

        public string? ImageUrl { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Foreign Key para sa User na gumawa ng recipe
        public string? UserId { get; set; }
        public IdentityUser? User { get; set; }

        // Relationships (Isang recipe ay maraming ingredients at steps)
        public ICollection<Ingredient> Ingredients { get; set; } = new List<Ingredient>();
        public ICollection<Step> Steps { get; set; } = new List<Step>();
        public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
    }
}
