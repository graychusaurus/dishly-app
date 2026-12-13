using System.ComponentModel.DataAnnotations;

namespace DishlyApp.Models
{
    public class Ingredient
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty; // Hal. Bawang, Toyo, Asukal

        [Required]
        [StringLength(50)]
        public string Quantity { get; set; } = string.Empty; // Hal. 2 tbsp, 500g, 1 cup

        // Foreign Key papunta sa Recipe
        public int RecipeId { get; set; }
        public Recipe? Recipe { get; set; }
    }
}
