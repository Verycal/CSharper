using Csharperapp.Domain;
using Csharperapp.Application.Models;
using Csharperapp.Presentation.Models;
using Csharperapp.Infrastructure;

namespace Csharperapp.Application;

public class QuizService
{
    private readonly DatabaseService db;

    public QuizService(DatabaseService database)
    {
        db = database;
    }

    // Start a quiz only when the category has questions.
    public int? StartQuiz(int userId, int categoryId)
    {
        var category = db.Categories()
            .FirstOrDefault(c => c.Id == categoryId);

        if (category == null || !category.CanStart())
            return null;

        return db.StartAttempt(userId, categoryId);
    }

    // Load the category and its questions.
    public (Category? Category, List<Question> Questions) GetQuiz(int categoryId)
    {
        var category = db.Categories()
            .FirstOrDefault(c => c.Id == categoryId);

        var questions = db.Questions(categoryId);

        return (category, questions);
    }

    // Calculate the remaining time without resetting it.
    public int GetRemainingSeconds(Category category, long started)
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        long elapsed = Math.Max(0, now - started);

        return (int)Math.Max(
            0,
            Math.Ceiling((category.Seconds * 1000L - elapsed) / 1000.0)
        );
    }

    // The domain model checks the answer; the database stores it.
    public (bool Correct, string Answer, string Explanation, int Points)
        SubmitAnswer(
            int attemptId,
            Question question,
            int? choiceId,
            int elapsed,
            Category category)
    {
        AnswerScore score = question.CheckAnswer(
            choiceId,
            elapsed,
            category
        );

        var chosen = question.Choices
            .FirstOrDefault(c => c.Id == choiceId);

        int? savedChoice = category.IsWithinTime(elapsed)
            ? chosen?.Id
            : null;

        db.SaveAnswer(
            attemptId,
            question.Id,
            savedChoice,
            elapsed,
            score.Points,
            score.Bonus
        );

        return (
            score.Correct,
            question.GetCorrectChoice()?.Text ?? "",
            question.Explanation,
            score.Total
        );
    }

    public void FinishQuiz(int attemptId)
    {
        db.Finish(attemptId);
    }

    public Attempt? GetResult(int attemptId, int userId)
    {
        return db.Result(attemptId, userId);
    }
}




