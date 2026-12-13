using System.ComponentModel.DataAnnotations;

namespace DishlyApp.Models
{
    public class Step
    {
        public int Id { get; set; }

        public int StepNumber { get; set; } // Step 1, Step 2, Step 3...

        [Required]
        public string Instruction { get; set; } = string.Empty;

        // Foreign Key papunta sa Recipe
        public int RecipeId { get; set; }
        public Recipe? Recipe { get; set; }
    }
}
