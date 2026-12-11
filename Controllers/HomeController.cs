using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using DishlyApp.Models;

namespace DishlyApp.Controllers;

public class HomeController : Controller
{
    public IActionResult Welcome()
    {
        return View();
    }

    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToAction("Welcome");
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}