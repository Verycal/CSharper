using Csharperapp.Application;
using Microsoft.AspNetCore.Mvc;

namespace Csharperapp.Controllers;

public class HomeController : Controller
{
    private readonly HomeService db;

    public HomeController(HomeService database)
    {
        db = database;
    }

    public IActionResult Index()
    {
        if (HttpContext.Session.GetInt32("UserId") == null)
        {
            return RedirectToAction("Login", "Account");
        }

        return View(db.GetCategories());
    }
}



