
using Csharperapp.Domain;

namespace Csharperapp.Presentation.Models;

public class QuizQuestion
{
    public int Id { get; set; }
    public string Text { get; set; } = "";
    public List<Choice> Choices { get; set; } = new();
}

public class HomePageModel
{
    public string Username { get; set; } = "";
    public List<Category> Categories { get; set; } = new();
}

public class QuizPageModel
{
    public QuizQuestion Question { get; set; } = new();
    public int CurrentNumber { get; set; }
    public int TotalQuestions { get; set; }
}

public class ResultsPageModel
{
    public int Score { get; set; }
    public int TotalQuestions { get; set; }
}



