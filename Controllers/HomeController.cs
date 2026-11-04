using Csharperapp.Services;
using Microsoft.AspNetCore.Mvc;

namespace Csharperapp.Controllers;

public class HomeController : Controller
{
    private readonly DatabaseService db;

    public HomeController(DatabaseService database)
    {
        db = database;
    }

    public IActionResult Index()
    {
        if (HttpContext.Session.GetInt32("UserId") == null)
        {
            return RedirectToAction("Login", "Account");
        }

        return View(db.Categories());
    }
}