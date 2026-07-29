using Microsoft.AspNetCore.Mvc;

namespace KantinOtomasyon.Web.Controllers;

public class DashboardController : Controller
{
    public IActionResult Index() => View();
}
