using Csharperapp.Domain;
using Csharperapp.Application.Models;
using Csharperapp.Presentation.Models;
using Csharperapp.Application;
using Microsoft.AspNetCore.Mvc;

namespace Csharperapp.Controllers;

public class AdminController : Controller
{
    private readonly AdminService db;

    public AdminController(AdminService database)
    {
        db = database;
    }

    // Only logged-in admins can manage questions.
    private bool IsAdmin()
    {
        return HttpContext.Session.GetInt32("UserId") != null
            && HttpContext.Session.GetString("Role") == "admin";
    }

    public IActionResult Index()
    {
        if (!IsAdmin())
            return Forbid();

        return View(db.GetQuestions());
    }

    [HttpGet]
    public IActionResult Edit(int id = 0)
    {
        if (!IsAdmin())
            return Forbid();

        ViewBag.Categories = db.GetCategories();

        // An ID of 0 means creating a new question.
        if (id == 0)
            return View(new QuestionForm());

        var question = db.GetQuestion(id);

        if (question == null)
            return NotFound();

        return View(question);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(QuestionForm form)
    {
        if (!IsAdmin())
            return Forbid();

        // Make sure the selected category exists.
        if (!db.CategoryExists(form.CategoryId))
        {
            ModelState.AddModelError(
                "CategoryId",
                "Choose a valid category."
            );
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Categories = db.GetCategories();
            return View(form);
        }

        db.SaveQuestion(form);

        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        if (!IsAdmin())
            return Forbid();

        db.DeleteQuestion(id);

        return RedirectToAction("Index");
    }
}






