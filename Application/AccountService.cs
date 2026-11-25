using Csharperapp.Domain;
using Csharperapp.Infrastructure;
using Csharperapp.Presentation.Models;

namespace Csharperapp.Application;

public class AccountService
{
    private readonly DatabaseService db;

    public AccountService() { db = new DatabaseService(); }

    public int Register(RegisterForm form)
    {
        return db.Register(form);
    }

    public (int Id, string Name, string Role) Login(LoginForm form)
    {
        return db.Login(form);
    }

    public List<Attempt> GetHistory(int userId)
    {
        return db.History(userId);
    }

    public void UpdateName(int userId, string name)
    {
        db.UpdateProfile(userId, name);
    }
}

