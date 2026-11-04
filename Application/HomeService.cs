using Csharperapp.Domain;
using Csharperapp.Infrastructure;

namespace Csharperapp.Application;

public class HomeService
{
    private readonly DatabaseService db;

    public HomeService(DatabaseService database)
    {
        db = database;
    }

    public List<Category> GetCategories()
    {
        return db.Categories();
    }
}

