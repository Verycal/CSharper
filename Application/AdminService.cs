using Csharperapp.Domain;
using Csharperapp.Infrastructure;
using Csharperapp.Application.Models;
using Csharperapp.Presentation.Models;

namespace Csharperapp.Application;

public class AdminService
{
    private readonly DatabaseService db;

    public AdminService(DatabaseService database)
    {
        db = database;
    }

    public List<(int Id, string Category, string Text)> GetQuestions()
    {
        return db.AdminQuestions();
    }

    public List<Category> GetCategories()
    {
        return db.Categories();
    }

    public bool CategoryExists(int categoryId)
    {
        return db.Categories().Any(c => c.Id == categoryId);
    }

    public QuestionForm? GetQuestion(int id)
    {
        return db.GetQuestionForm(id);
    }

    public void SaveQuestion(QuestionForm form)
    {
        db.SaveQuestion(form);
    }

    public void DeleteQuestion(int id)
    {
        db.DeleteQuestion(id);
    }
}


