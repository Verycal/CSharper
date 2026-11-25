using Csharperapp.Domain;
using Csharperapp.Infrastructure;

namespace Csharperapp.Application;

public class HomeService
{
    private readonly DatabaseService db;

    public HomeService() { db = new DatabaseService(); }

    public List<Category> GetCategories()
    {
        return db.Categories();
    }
}
