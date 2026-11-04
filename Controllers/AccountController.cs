using Csharperapp.Domain;
using Csharperapp.Application.Models;
using Csharperapp.Presentation.Models;
using Csharperapp.Application;
using Microsoft.AspNetCore.Mvc;

namespace Csharperapp.Controllers;

public class AccountController : Controller
{
    private readonly AccountService db;

    public AccountController(AccountService database)
    {
        db = database;
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegisterForm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Register(RegisterForm form)
    {
        if (!ModelState.IsValid)
            return View(form);

        int id = db.Register(form);

        if (id == 0)
        {
            ModelState.AddModelError(
                "Name",
                "This username is already taken."
            );

            return View(form);
        }

        // Remember the user after registration.
        HttpContext.Session.SetInt32("UserId", id);
        HttpContext.Session.SetString("Name", form.Name.Trim());
        HttpContext.Session.SetString("Role", "student");

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Login()
    {
        return View(new LoginForm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Login(LoginForm form)
    {
        if (!ModelState.IsValid)
            return View(form);

        var user = db.Login(form);

        if (user.Id == 0)
        {
            ModelState.AddModelError(
                "",
                "Incorrect username or password."
            );

            return View(form);
        }

        // Store the logged-in user's details in the session.
        HttpContext.Session.SetInt32("UserId", user.Id);
        HttpContext.Session.SetString("Name", user.Name);
        HttpContext.Session.SetString("Role", user.Role);

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();

        return RedirectToAction("Login");
    }

    [HttpGet]
    public IActionResult Profile()
    {
        var id = HttpContext.Session.GetInt32("UserId");

        if (id == null)
            return RedirectToAction("Login");

        return View(db.GetHistory(id.Value));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateName(string name)
    {
        var id = HttpContext.Session.GetInt32("UserId");

        if (id == null)
            return RedirectToAction("Login");

        name = name?.Trim() ?? "";

        if (name.Length < 3 || name.Length > 60)
        {
            TempData["Error"] = "Username must be 3 to 60 characters.";
            return RedirectToAction("Profile");
        }

        try
        {
            db.UpdateName(id.Value, name);
            HttpContext.Session.SetString("Name", name);
        }
        catch (MySqlConnector.MySqlException ex) when (ex.Number == 1062)
        {
            // MySQL prevents two users from having the same username.
            TempData["Error"] = "This username is already taken.";
        }

        return RedirectToAction("Profile");
    }
}





