using Csharperapp.Models;
using MySqlConnector;

namespace Csharperapp.Services;

// All database queries are kept in one class so the controller stays simple.
public class QuizRepository
{
    private readonly string _connectionString;

    public QuizRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("MySql")
            ?? throw new InvalidOperationException("Missing MySql connection string.");
    }

    private MySqlConnection OpenConnection() => new(_connectionString);

    public List<Category> GetCategories()
    {
        var categories = new List<Category>();
        using var connection = OpenConnection();
        connection.Open();
        using var command = new MySqlCommand("SELECT id, name FROM categories ORDER BY id", connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
            categories.Add(new Category { Id = reader.GetInt32(0), Name = reader.GetString(1) });
        return categories;
    }

    public int GetOrCreateUser(string username)
    {
        using var connection = OpenConnection();
        connection.Open();
        const string sql = "INSERT INTO users (username) VALUES (@username) ON DUPLICATE KEY UPDATE id = LAST_INSERT_ID(id); SELECT LAST_INSERT_ID();";
        using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@username", username);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public int CreateAttempt(int userId, int categoryId)
    {
        using var connection = OpenConnection();
        connection.Open();
        using var command = new MySqlCommand(
            "INSERT INTO quiz_attempts (user_id, category_id) VALUES (@userId, @categoryId)", connection);
        command.Parameters.AddWithValue("@userId", userId);
        command.Parameters.AddWithValue("@categoryId", categoryId);
        command.ExecuteNonQuery();
        return Convert.ToInt32(command.LastInsertedId);
    }

    public int CountQuestions(int categoryId)
    {
        using var connection = OpenConnection();
        connection.Open();
        using var command = new MySqlCommand(
            "SELECT COUNT(*) FROM questions WHERE category_id = @categoryId", connection);
        command.Parameters.AddWithValue("@categoryId", categoryId);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public QuizQuestion? GetQuestion(int categoryId, int index)
    {
        using var connection = OpenConnection();
        connection.Open();
        using var command = new MySqlCommand(
            "SELECT id, question_text FROM questions WHERE category_id = @categoryId ORDER BY id LIMIT 1 OFFSET @index", connection);
        command.Parameters.AddWithValue("@categoryId", categoryId);
        command.Parameters.AddWithValue("@index", index);
        QuizQuestion? question = null;
        using (var reader = command.ExecuteReader())
        {
            if (reader.Read())
                question = new QuizQuestion { Id = reader.GetInt32(0), Text = reader.GetString(1) };
        }
        if (question == null) return null;
        using var choicesCommand = new MySqlCommand(
            "SELECT id, choice_text FROM choices WHERE question_id = @questionId ORDER BY choice_index", connection);
        choicesCommand.Parameters.AddWithValue("@questionId", question.Id);
        using var choicesReader = choicesCommand.ExecuteReader();
        while (choicesReader.Read())
            question.Choices.Add(new Choice { Id = choicesReader.GetInt32(0), Text = choicesReader.GetString(1) });
        return question;
    }

    public bool SaveAnswer(int attemptId, int questionId, int choiceId)
    {
        using var connection = OpenConnection();
        connection.Open();
        // This query checks that the choice belongs to the question and finds whether it is correct.
        const string sql = @"
            INSERT IGNORE INTO attempt_answers (attempt_id, question_id, choice_id, points_earned)
            SELECT @attemptId, q.id, c.id, IF(c.is_correct, 1, 0)
            FROM quiz_attempts a
            JOIN questions q ON q.category_id = a.category_id
            JOIN choices c ON c.question_id = q.id
            WHERE a.id = @attemptId AND a.finished_at IS NULL
              AND q.id = @questionId AND c.id = @choiceId";
        using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@attemptId", attemptId);
        command.Parameters.AddWithValue("@questionId", questionId);
        command.Parameters.AddWithValue("@choiceId", choiceId);
        return command.ExecuteNonQuery() == 1;
    }

    public void FinishAttempt(int attemptId)
    {
        using var connection = OpenConnection();
        connection.Open();
        using var command = new MySqlCommand(
            "UPDATE quiz_attempts SET finished_at = COALESCE(finished_at, NOW()) WHERE id = @attemptId", connection);
        command.Parameters.AddWithValue("@attemptId", attemptId);
        command.ExecuteNonQuery();
    }

    public ResultsPageModel GetResults(int attemptId)
    {
        using var connection = OpenConnection();
        connection.Open();
        const string sql = @"
            SELECT COALESCE(SUM(aa.points_earned), 0),
                   (SELECT COUNT(*) FROM questions q WHERE q.category_id = a.category_id)
            FROM quiz_attempts a
            LEFT JOIN attempt_answers aa ON aa.attempt_id = a.id
            WHERE a.id = @attemptId
            GROUP BY a.id, a.category_id";
        using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@attemptId", attemptId);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return new ResultsPageModel();
        return new ResultsPageModel { Score = Convert.ToInt32(reader.GetValue(0)), TotalQuestions = Convert.ToInt32(reader.GetValue(1)) };
    }
}
