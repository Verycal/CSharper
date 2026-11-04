using System.ComponentModel.DataAnnotations;

namespace Csharperapp.Application.Models;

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




