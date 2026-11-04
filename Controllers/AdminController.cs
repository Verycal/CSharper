using Csharperapp.Models;
using Csharperapp.Services;
using Microsoft.AspNetCore.Mvc;

namespace Csharperapp.Controllers;

public class AdminController : Controller
{
    private readonly DatabaseService db;

    public AdminController(DatabaseService database)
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

        return View(db.AdminQuestions());
    }

    [HttpGet]
    public IActionResult Edit(int id = 0)
    {
        if (!IsAdmin())
            return Forbid();

        ViewBag.Categories = db.Categories();

        // An ID of 0 means creating a new question.
        if (id == 0)
            return View(new QuestionForm());

        var question = db.GetQuestionForm(id);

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
        if (!db.Categories().Any(c => c.Id == form.CategoryId))
        {
            ModelState.AddModelError(
                "CategoryId",
                "Choose a valid category."
            );
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Categories = db.Categories();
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
