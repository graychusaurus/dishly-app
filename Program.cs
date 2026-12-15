using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using DishlyApp.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = true)
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient("TheMealDB", client =>
{
    client.BaseAddress = new Uri("https://www.themealdb.com/api/json/v1/");
    client.Timeout = TimeSpan.FromSeconds(10);
}).RemoveAllLoggers(); // The API key is part of the request URL.

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.MapGet("/Recipe/Search", (HttpRequest request) =>
    Results.LocalRedirect("/Recipes" + request.QueryString));
app.MapGet("/Recipe/Create", () => Results.LocalRedirect("/Recipes/Create"));
app.MapGet("/Profile", () => Results.LocalRedirect("/Identity/Account/Manage"));

app.Run();
