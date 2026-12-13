using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace DishlyApp.Models
{
    public class Favorite
    {
        public int Id { get; set; }

        public DateTime SavedAt { get; set; } = DateTime.UtcNow;

        // Foreign Key papunta sa Recipe
        public int RecipeId { get; set; }
        public Recipe? Recipe { get; set; }

        // Foreign Key papunta sa User
        [Required]
        public string UserId { get; set; } = string.Empty;
        public IdentityUser? User { get; set; }
    }
}
