using DishlyApp.Models;

namespace DishlyApp.Data;

// Negative IDs keep these built-in recipes separate from the online catalog.
internal static class FilipinoRecipes
{
    public static readonly Recipe[] All =
    [
        Dish(-1, "Chicken Adobo", "Chicken", "adobo", 10, 40,
            [("Chicken thighs", "800 g"), ("Soy sauce", "1/4 cup"), ("Cane vinegar", "1/4 cup"),
             ("Garlic", "6 cloves"), ("Bay leaves", "2"), ("Peppercorns", "1 tsp"), ("Water", "1 cup")],
            ["Brown the chicken skin-side down in a deep pan for 5 minutes. Turn and add crushed garlic.",
             "Pour in the soy sauce, vinegar and water. Add the bay leaves and peppercorns and bring to a boil.",
             "Cover and simmer for about 30 minutes, turning halfway through, until the chicken is fully cooked.",
             "Uncover and simmer until the sauce coats the chicken."]),
        Dish(-2, "Sinigang na Hipon", "Seafood", "sinigang", 15, 20,
            [("Shrimp", "500 g"), ("Water", "5 cups"), ("Tomatoes", "2"), ("Onion", "1"),
             ("Radish", "1 small"), ("Tamarind soup mix", "20 g"), ("Kangkong", "1 bunch")],
            ["Trim the shrimp and rinse. Slice the tomatoes, onion and radish.",
             "Boil the water with the onion and tomatoes for 8 minutes.",
             "Add the radish and simmer until tender. Stir in the tamarind mix to taste.",
             "Add the shrimp and cook until opaque throughout. Stir in the kangkong until wilted."]),
        Dish(-3, "Pancit Bihon", "Noodles", "pancit", 15, 15,
            [("Bihon noodles", "200 g"), ("Cooked shredded chicken", "1 cup"), ("Carrot", "1"),
             ("Shredded cabbage", "2 cups"), ("Chicken broth", "2 cups"), ("Soy sauce", "2 tbsp"),
             ("Cooking oil", "1 tbsp"), ("Calamansi", "4")],
            ["Soak the noodles according to the package directions and drain.",
             "Heat the oil and stir-fry thin carrot strips and cabbage for 3 minutes. Set aside.",
             "Bring the broth and soy sauce to a simmer. Toss in the noodles until tender and the broth is absorbed.",
             "Fold in the chicken and vegetables. Heat through and serve with halved calamansi."]),
        Dish(-4, "Champorado", "Breakfast", "champorado", 5, 30,
            [("Glutinous rice", "1 cup"), ("Water", "5 cups"), ("Unsweetened cocoa powder", "1/3 cup"),
             ("Brown sugar", "1/3 cup"), ("Evaporated milk", "1/2 cup")],
            ["Rinse the rice. Reserve half a cup of water and bring the rest to a boil.",
             "Add the rice and simmer for 20 minutes, stirring often.",
             "Mix the cocoa with the reserved water until smooth. Stir into the rice with the sugar.",
             "Cook until thick and the grains are soft. Spoon into bowls and drizzle with milk."])
    ];

    private static Recipe Dish(int id, string title, string category, string image, int prep, int cook,
        (string Name, string Quantity)[] ingredients, string[] instructions) => new()
    {
        Id = id, Title = title, Category = category, ImageUrl = $"/recipes/{image}.png",
        PrepTimeMinutes = prep, CookTimeMinutes = cook, Servings = 4,
        Ingredients = ingredients.Select(i => new Ingredient { Name = i.Name, Quantity = i.Quantity }).ToList(),
        Steps = instructions.Select((text, i) => new Step { Instruction = text, StepNumber = i + 1 }).ToList()
    };
}
