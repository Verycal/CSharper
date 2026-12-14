using Csharperapp.Application;
using Microsoft.AspNetCore.Mvc;

namespace Csharperapp.Controllers;

public class QuizController : Controller
{
    private readonly QuizService quiz;

    public QuizController() { quiz = new QuizService(); }
    // depedency weghalen , zelf dingen maken met nieuw , conenction string in de code zetten 
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Start(int categoryId)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (userId == null)
            return RedirectToAction("Login", "Account");

        int? attemptId = quiz.StartQuiz(userId.Value, categoryId);

        if (attemptId == null)
            return RedirectToAction("Index", "Home");

        HttpContext.Session.SetInt32("Attempt", attemptId.Value);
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

        var (category, questions) = quiz.GetQuiz(categoryId.Value);
        int index = HttpContext.Session.GetInt32("Position") ?? 0;

        if (category == null)
            return RedirectToAction("Index", "Home");

        // Finish the quiz when all questions are answered.
        if (index >= questions.Count)
        {
            quiz.FinishQuiz(attemptId.Value);

            HttpContext.Session.Remove("Attempt");
            HttpContext.Session.Remove("Category");
            HttpContext.Session.Remove("Position");
            HttpContext.Session.Remove("QuestionStarted");

            return RedirectToAction("Result", new { id = attemptId.Value });
        }

        // Keep the original start time after a refresh.
        string? startText = HttpContext.Session.GetString("QuestionStarted");

        if (!long.TryParse(startText, out long started))
        {
            started = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            HttpContext.Session.SetString(
                "QuestionStarted",
                started.ToString()
            );
        }

        ViewBag.Seconds = quiz.GetRemainingSeconds(category, started);
        ViewBag.CategoryName = category.Name;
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

        var (category, questions) = quiz.GetQuiz(categoryId.Value);
        int index = HttpContext.Session.GetInt32("Position") ?? 0;

        // Only accept answers for the current question.
        if (index >= questions.Count || questions[index].Id != questionId)
            return RedirectToAction("Play");

        string? startText = HttpContext.Session.GetString("QuestionStarted");

        if (!long.TryParse(startText, out long started))
            return RedirectToAction("Play");

        if (category == null)
            return RedirectToAction("Index", "Home");

        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        int elapsed = (int)Math.Clamp(now - started, 0L, 120000L);

        var result = quiz.SubmitAnswer(
            attemptId.Value,
            questions[index],
            choiceId,
            elapsed,
            category
        );

        HttpContext.Session.SetInt32("Position", index + 1);
        HttpContext.Session.Remove("QuestionStarted");

        ViewBag.Correct = result.Correct;
        ViewBag.Answer = result.Answer;
        ViewBag.Explanation = result.Explanation;
        ViewBag.Points = result.Points;

        ViewBag.SelectedChoiceId = choiceId;
        ViewBag.CategoryName = category.Name;
        ViewBag.Number = index + 1;
        ViewBag.Total = questions.Count;

        return View("Feedback", questions[index]);
    }

    public IActionResult Result(int id)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (userId == null)
            return RedirectToAction("Login", "Account");

        var result = quiz.GetResult(id, userId.Value);

        if (result == null)
            return NotFound();

        return View(result);
    }
}




