using Csharperapp.Models;
using Csharperapp.Services;
using Microsoft.AspNetCore.Mvc;

namespace Csharperapp.Controllers;

public class QuizController : Controller
{
    private readonly DatabaseService db;

    public QuizController(DatabaseService database)
    {
        db = database;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Start(int categoryId)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (userId == null)
            return RedirectToAction("Login", "Account");

        var category = db.Categories()
            .FirstOrDefault(c => c.Id == categoryId);

        if (category == null || !category.CanStart())
            return RedirectToAction("Index", "Home");

        int attemptId = db.StartAttempt(userId.Value, categoryId);

        HttpContext.Session.SetInt32("Attempt", attemptId);
        HttpContext.Session.SetInt32("Category", categoryId);
        HttpContext.Session.SetInt32("Position", 0);
        HttpContext.Session.Remove("QuestionStarted");

        return RedirectToAction("Play");
    }

    public IActionResult Play()
    {
        if (HttpContext.Session.GetInt32("UserId") == null)
            return RedirectToAction("Login", "Account");

        var categoryId = HttpContext.Session.GetInt32("Category");
        var attemptId = HttpContext.Session.GetInt32("Attempt");

        if (categoryId == null || attemptId == null)
            return RedirectToAction("Index", "Home");

        var questions = db.Questions(categoryId.Value);
        int index = HttpContext.Session.GetInt32("Position") ?? 0;

        // Finish the quiz when all questions are answered.
        if (index >= questions.Count)
        {
            db.Finish(attemptId.Value);

            HttpContext.Session.Remove("Attempt");
            HttpContext.Session.Remove("Category");
            HttpContext.Session.Remove("Position");
            HttpContext.Session.Remove("QuestionStarted");

            return RedirectToAction("Result", new { id = attemptId.Value });
        }

        var category = db.Categories()
            .FirstOrDefault(c => c.Id == categoryId.Value);

        if (category == null)
            return RedirectToAction("Index", "Home");

        // Start the timer only once for each question.
        string? startText = HttpContext.Session.GetString("QuestionStarted");

        if (!long.TryParse(startText, out long started))
        {
            started = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            HttpContext.Session.SetString(
                "QuestionStarted",
                started.ToString()
            );
        }

        // Refreshing the page keeps the original start time.
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        long elapsed = Math.Max(0, now - started);

        int remaining = (int)Math.Max(
            0,
            Math.Ceiling((category.Seconds * 1000L - elapsed) / 1000.0)
        );

        ViewBag.Seconds = remaining;
        ViewBag.Number = index + 1;
        ViewBag.Total = questions.Count;

        return View(questions[index]);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Answer(int questionId, int? choiceId)
    {
        var userId = HttpContext.Session.GetInt32("UserId");
        var categoryId = HttpContext.Session.GetInt32("Category");
        var attemptId = HttpContext.Session.GetInt32("Attempt");

        if (userId == null || categoryId == null || attemptId == null)
            return RedirectToAction("Login", "Account");

        var questions = db.Questions(categoryId.Value);
        int index = HttpContext.Session.GetInt32("Position") ?? 0;

        // Only accept an answer for the current question.
        if (index >= questions.Count || questions[index].Id != questionId)
            return RedirectToAction("Play");

        string? startText = HttpContext.Session.GetString("QuestionStarted");

        if (!long.TryParse(startText, out long started))
            return RedirectToAction("Play");

        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        int elapsed = (int)Math.Clamp(now - started, 0L, 120000L);

        var category = db.Categories()
            .FirstOrDefault(c => c.Id == categoryId.Value);

        if (category == null)
            return RedirectToAction("Index", "Home");

        var question = questions[index];

        // The question model checks the answer and calculates points.
        AnswerScore score = question.CheckAnswer(
            choiceId,
            elapsed,
            category
        );

        var chosen = question.Choices
            .FirstOrDefault(c => c.Id == choiceId);

        // An expired answer does not count as a selected choice.
        int? savedChoice = category.IsWithinTime(elapsed)
            ? chosen?.Id
            : null;

        db.SaveAnswer(
            attemptId.Value,
            questionId,
            savedChoice,
            elapsed,
            score.Points,
            score.Bonus
        );

        HttpContext.Session.SetInt32("Position", index + 1);
        HttpContext.Session.Remove("QuestionStarted");

        ViewBag.Correct = score.Correct;
        ViewBag.Answer = question.GetCorrectChoice()?.Text ?? "";
        ViewBag.Explanation = question.Explanation;
        ViewBag.Points = score.Total;

        return View("Feedback");
    }

    public IActionResult Result(int id)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (userId == null)
            return RedirectToAction("Login", "Account");

        var result = db.Result(id, userId.Value);

        if (result == null)
            return NotFound();

        return View(result);
    }
}
