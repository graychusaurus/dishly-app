using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace DishlyApp.Models
{
    public class ShoppingList
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string ItemName { get; set; } = string.Empty;

        [StringLength(50)]
        public string? Quantity { get; set; }

        public bool IsPurchased { get; set; } = false; // Naka-check na ba sa grocery list

        // Foreign Key para sa User na may-ari ng listahan
        [Required]
        public string UserId { get; set; } = string.Empty;
        public IdentityUser? User { get; set; }
    }
}
