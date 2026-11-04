
using System.ComponentModel.DataAnnotations;

namespace Csharperapp.Models;

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Seconds { get; set; } = 30;
    public int Count { get; set; }
    public string Color { get; set; } = "#FFFFFF";

    // A category needs questions before a quiz can start.
    public bool CanStart()
    {
        return Count > 0 && Seconds > 0;
    }

    // Check whether the player answered within the time limit.
    public bool IsWithinTime(int elapsedMs)
    {
        return Seconds > 0 &&
               elapsedMs >= 0 &&
               elapsedMs <= Seconds * 1000L;
    }
}

public class Question
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public string Text { get; set; } = "";
    public string Explanation { get; set; } = "";
    public List<Choice> Choices { get; set; } = new();

    public Choice? GetCorrectChoice()
    {
        return Choices.FirstOrDefault(c => c.Correct);
    }

    // The question checks the answer and calculates the score.
    public AnswerScore CheckAnswer(
        int? choiceId,
        int elapsedMs,
        Category category)
    {
        bool correct = category.IsWithinTime(elapsedMs) &&
                       Choices.Any(c => c.Id == choiceId && c.Correct);

        if (!correct)
        {
            return new AnswerScore(false, 0, 0);
        }

        // A faster answer earns more bonus points (0 to 50).
        double timeLimit = category.Seconds * 1000.0;
        double remaining = 1 - elapsedMs / timeLimit;

        int bonus = Math.Clamp(
            (int)Math.Round(remaining * 50),
            0,
            50
        );

        return new AnswerScore(true, 100, bonus);
    }
}

public class Choice
{
    public int Id { get; set; }
    public string Text { get; set; } = "";
    public bool Correct { get; set; }
}

// Keep the base points and speed bonus separate.
public class AnswerScore
{
    public bool Correct { get; }
    public int Points { get; }
    public int Bonus { get; }

    public int Total => Points + Bonus;

    public AnswerScore(bool correct, int points, int bonus)
    {
        Correct = correct;
        Points = points;
        Bonus = bonus;
    }
}

public class Attempt
{
    public int Id { get; set; }
    public string Category { get; set; } = "";
    public int Correct { get; set; }
    public int Total { get; set; }
    public int Points { get; set; }
    public int Bonus { get; set; }
    public DateTime Date { get; set; }

    // Calculate the final score and percentage.
    public int TotalScore()
    {
        return Points + Bonus;
    }

    public int Percentage()
    {
        if (Total == 0)
            return 0;

        return (int)Math.Round((double)Correct / Total * 100);
    }
}

public class RegisterForm
{
    [Required]
    [StringLength(60, MinimumLength = 3)]
    public string Name { get; set; } = "";

    [Required]
    [MinLength(8)]
    public string Password { get; set; } = "";
}

public class LoginForm
{
    [Required]
    public string Name { get; set; } = "";

    [Required]
    public string Password { get; set; } = "";
}

public class QuestionForm
{
    public int Id { get; set; }

    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }

    [Required]
    public string Text { get; set; } = "";

    public string Explanation { get; set; } = "";

    [Required]
    public string A { get; set; } = "";

    [Required]
    public string B { get; set; } = "";

    [Required]
    public string C { get; set; } = "";

    [Required]
    public string D { get; set; } = "";

    [Range(0, 3)]
    public int Correct { get; set; }
}
