using Microsoft.AspNetCore.Mvc;

namespace KantinOtomasyon.Web.Controllers;

public class RecipeController : Controller
{
    public IActionResult Index() => View();
}
