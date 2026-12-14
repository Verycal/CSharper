using Microsoft.Extensions.Configuration;
using Csharperapp.Domain;
using Csharperapp.Presentation.Models;
using MySqlConnector;
using Microsoft.AspNetCore.Identity;

namespace Csharperapp.Infrastructure;

public class DatabaseService
{
    private readonly string connectionString;

    public DatabaseService()
    {
        var options = new MySqlConnectionStringBuilder(
            "Server=127.0.0.1;Port=3307;Database=csharper;User ID=root;");

        options.Password =
            Environment.GetEnvironmentVariable("CSHARPER_DB_PASSWORD") ?? throw new InvalidOperationException("CSHARPER_DB_PASSWORD is not configured.");

        connectionString = options.ConnectionString;
    }

    private MySqlConnection Open()
    {
        var db = new MySqlConnection(connectionString);
        db.Open();
        return db;
    }

    // Parameters keep user input separate from SQL.
    private MySqlCommand Command(
        MySqlConnection db,
        string sql,
        params (string, object?)[] values)
    {
        var cmd = new MySqlCommand(sql, db);

        foreach (var (key, value) in values)
        {
            cmd.Parameters.AddWithValue(key, value ?? DBNull.Value);
        }

        return cmd;
    }

    public bool CategoryExists(int categoryId)
    {
        using var db = Open();

        using var cmd = Command(db, @"
            SELECT EXISTS(
                SELECT 1
                FROM categories
                WHERE id = @id
            )",
            ("@id", categoryId));

        return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
    }
    public List<Category> Categories()
    {
        var list = new List<Category>();

        using var db = Open();
        using var cmd = Command(db, @"
            SELECT c.id, c.name, c.time_seconds, c.color,
                   COUNT(q.id) AS total
            FROM categories c
            LEFT JOIN questions q
                ON q.category_id = c.id AND q.is_active = TRUE
            GROUP BY c.id, c.name, c.time_seconds, c.color
            ORDER BY c.id");

        using var reader = cmd.ExecuteReader();

        while (reader.Read())
        {
            list.Add(new Category
            {
                Id = reader.GetInt32("id"),
                Name = reader.GetString("name"),
                Seconds = reader.GetInt32("time_seconds"),
                Count = Convert.ToInt32(reader["total"]),
                Color = reader.IsDBNull(reader.GetOrdinal("color"))
                    ? "#FFFFFF"
                    : reader.GetString("color")
            });
        }

        return list;
    }

    public List<Question> Questions(int categoryId)
    {
        var list = new List<Question>();
        using var db = Open();

        // First load the questions.
        using (var cmd = Command(db, @"
            SELECT id, category_id, question_text, explanation
            FROM questions
            WHERE category_id = @id AND is_active = TRUE
            ORDER BY id",
            ("@id", categoryId)))
        using (var reader = cmd.ExecuteReader())
        {
            while (reader.Read())
            {
                list.Add(new Question
                {
                    Id = reader.GetInt32("id"),
                    CategoryId = reader.GetInt32("category_id"),
                    Text = reader.GetString("question_text"),
                    Explanation = reader.GetString("explanation")
                });
            }
        }

        // Then load the choices belonging to each question.
        foreach (var question in list)
        {
            using var cmd = Command(db, @"
                SELECT id, choice_text, is_correct
                FROM choices
                WHERE question_id = @id
                ORDER BY choice_index, id",
                ("@id", question.Id));

            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                question.Choices.Add(new Choice
                {
                    Id = reader.GetInt32("id"),
                    Text = reader.GetString("choice_text"),
                    Correct = reader.GetBoolean("is_correct")
                });
            }
        }

        return list;
    }

    public int Register(RegisterForm form)
    {
        using var db = Open();

        string username = form.Name.Trim();

        // Usernames must be unique.
        using (var check = Command(db, @"
            SELECT COUNT(*)
            FROM users
            WHERE username = @name",
            ("@name", username)))
        {
            if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                return 0;
        }

        // Never store the original password.
        var hasher = new PasswordHasher<string>();
        string hash = hasher.HashPassword(username, form.Password);

        using var cmd = Command(db, @"
            INSERT INTO users(username, password_hash, role)
            VALUES(@name, @hash, 'student')",
            ("@name", username),
            ("@hash", hash));

        try
        {
            cmd.ExecuteNonQuery();
            return (int)cmd.LastInsertedId;
        }
        catch (MySqlException ex) when (ex.Number == 1062)
        {
            // Another user may have registered the same name.
            return 0;
        }
    }

    public (int Id, string Name, string Role) Login(LoginForm form)
    {
        using var db = Open();

        using var cmd = Command(db, @"
            SELECT id, username, role, password_hash
            FROM users
            WHERE username = @name",
            ("@name", form.Name.Trim()));

        using var reader = cmd.ExecuteReader();

        if (!reader.Read())
            return (0, "", "");

        if (reader.IsDBNull(reader.GetOrdinal("password_hash")))
            return (0, "", "");

        string username = reader.GetString("username");
        string hash = reader.GetString("password_hash");

        var hasher = new PasswordHasher<string>();

        var result = hasher.VerifyHashedPassword(
            username,
            hash,
            form.Password
        );

        if (result == PasswordVerificationResult.Failed)
            return (0, "", "");

        return (
            reader.GetInt32("id"),
            username,
            reader.GetString("role")
        );
    }

    public void UpdateProfile(int id, string name)
    {
        using var db = Open();

        using var cmd = Command(db, @"
            UPDATE users
            SET username = @name
            WHERE id = @id",
            ("@name", name.Trim()),
            ("@id", id));

        cmd.ExecuteNonQuery();
    }

    public int StartAttempt(int userId, int categoryId)
    {
        using var db = Open();

        using var cmd = Command(db, @"
            INSERT INTO quiz_attempts(user_id, category_id)
            VALUES(@user, @category)",
            ("@user", userId),
            ("@category", categoryId));

        cmd.ExecuteNonQuery();
        return (int)cmd.LastInsertedId;
    }

    public void SaveAnswer(
        int attemptId,
        int questionId,
        int? choiceId,
        int elapsed,
        int points,
        int bonus)
    {
        using var db = Open();

        // Save the base points and speed bonus separately.
        using var cmd = Command(db, @"
            INSERT INTO attempt_answers(
                attempt_id,
                question_id,
                choice_id,
                time_taken_ms,
                points_earned,
                speed_bonus
            )
            VALUES(@a, @q, @c, @ms, @p, @b)",
            ("@a", attemptId),
            ("@q", questionId),
            ("@c", choiceId),
            ("@ms", elapsed),
            ("@p", points),
            ("@b", bonus));

        cmd.ExecuteNonQuery();
    }

    public void Finish(int attemptId)
    {
        using var db = Open();

        using var cmd = Command(db, @"
            UPDATE quiz_attempts
            SET finished_at = NOW()
            WHERE id = @id AND finished_at IS NULL",
            ("@id", attemptId));

        cmd.ExecuteNonQuery();
    }

    public Attempt? Result(int attemptId, int userId)
    {
        using var db = Open();

        using var cmd = Command(db, @"
            SELECT
                a.id,
                c.name AS category,
                a.started_at AS date,
                COUNT(x.id) AS total,
                COALESCE(SUM(
                    CASE WHEN x.points_earned > 0
                    THEN 1 ELSE 0 END
                ), 0) AS correct,
                COALESCE(SUM(x.points_earned), 0) AS points,
                COALESCE(SUM(x.speed_bonus), 0) AS bonus
            FROM quiz_attempts a
            JOIN categories c ON c.id = a.category_id
            LEFT JOIN attempt_answers x ON x.attempt_id = a.id
            WHERE a.id = @id AND a.user_id = @user
            GROUP BY a.id, c.name, a.started_at",
            ("@id", attemptId),
            ("@user", userId));

        using var reader = cmd.ExecuteReader();

        if (!reader.Read())
            return null;

        return new Attempt
        {
            Id = reader.GetInt32("id"),
            Category = reader.GetString("category"),
            Date = reader.GetDateTime("date"),
            Total = Convert.ToInt32(reader["total"]),
            Correct = Convert.ToInt32(reader["correct"]),
            Points = Convert.ToInt32(reader["points"]),
            Bonus = Convert.ToInt32(reader["bonus"])
        };
    }

    public List<Attempt> History(int userId)
    {
        var ids = new List<int>();

        using (var db = Open())
        {
            using var cmd = Command(db, @"
                SELECT id
                FROM quiz_attempts
                WHERE user_id = @user
                  AND finished_at IS NOT NULL
                ORDER BY id DESC",
                ("@user", userId));

            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                ids.Add(reader.GetInt32(0));
            }
        }

        var history = new List<Attempt>();

        foreach (int id in ids)
        {
            var result = Result(id, userId);

            if (result != null)
                history.Add(result);
        }

        return history;
    }

    public List<(int Id, string Category, string Text)> AdminQuestions()
    {
        var list = new List<(int, string, string)>();

        using var db = Open();

        using var cmd = Command(db, @"
            SELECT q.id, c.name, q.question_text
            FROM questions q
            JOIN categories c ON c.id = q.category_id
            WHERE q.is_active = TRUE
            ORDER BY q.id DESC");

        using var reader = cmd.ExecuteReader();

        while (reader.Read())
        {
            list.Add((
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2)
            ));
        }

        return list;
    }

    public QuestionForm? GetQuestionForm(int id)
    {
        using var db = Open();

        using var cmd = Command(db, @"
            SELECT category_id, question_text, explanation
            FROM questions
            WHERE id = @id AND is_active = TRUE",
            ("@id", id));

        using var reader = cmd.ExecuteReader();

        if (!reader.Read())
            return null;

        var form = new QuestionForm
        {
            Id = id,
            CategoryId = reader.GetInt32(0),
            Text = reader.GetString(1),
            Explanation = reader.GetString(2)
        };

        reader.Close();

        using var choices = Command(db, @"
            SELECT choice_text, is_correct
            FROM choices
            WHERE question_id = @id
            ORDER BY choice_index, id",
            ("@id", id));

        using var choiceReader = choices.ExecuteReader();

        int index = 0;

        // Use answer order instead of assuming indexes start at zero.
        while (choiceReader.Read() && index < 4)
        {
            string answer = choiceReader.GetString(0);

            if (index == 0) form.A = answer;
            if (index == 1) form.B = answer;
            if (index == 2) form.C = answer;
            if (index == 3) form.D = answer;

            if (choiceReader.GetBoolean(1))
                form.Correct = index;

            index++;
        }

        return form;
    }

    public void SaveQuestion(QuestionForm form)
    {
        using var db = Open();
        using var transaction = db.BeginTransaction();

        if (form.Id == 0)
        {
            using var cmd = Command(db, @"
                INSERT INTO questions(
                    category_id, question_text, explanation
                )
                VALUES(@category, @text, @explanation)",
                ("@category", form.CategoryId),
                ("@text", form.Text.Trim()),
                ("@explanation", form.Explanation.Trim()));

            cmd.Transaction = transaction;
            cmd.ExecuteNonQuery();

            form.Id = (int)cmd.LastInsertedId;
        }
        else
        {
            // Only active questions can be edited.
            using var cmd = Command(db, @"
                UPDATE questions
                SET category_id = @category,
                    question_text = @text,
                    explanation = @explanation
                WHERE id = @id AND is_active = TRUE",
                ("@category", form.CategoryId),
                ("@text", form.Text.Trim()),
                ("@explanation", form.Explanation.Trim()),
                ("@id", form.Id));

            cmd.Transaction = transaction;

            if (cmd.ExecuteNonQuery() == 0)
            {
                // An unchanged row can also report zero affected rows.
                using var check = Command(db, @"
                    SELECT COUNT(*)
                    FROM questions
                    WHERE id = @id AND is_active = TRUE",
                    ("@id", form.Id));

                check.Transaction = transaction;

                if (Convert.ToInt32(check.ExecuteScalar()) == 0)
                    throw new InvalidOperationException(
                        "This question no longer exists.");
            }
        }

        string[] answers =
        {
            form.A.Trim(),
            form.B.Trim(),
            form.C.Trim(),
            form.D.Trim()
        };

        var existingChoices = new List<int>();

        // Keep existing choice IDs so saved answers stay linked.
        using (var cmd = Command(db, @"
            SELECT id
            FROM choices
            WHERE question_id = @id
            ORDER BY choice_index, id",
            ("@id", form.Id)))
        {
            cmd.Transaction = transaction;

            using var reader = cmd.ExecuteReader();

            while (reader.Read())
                existingChoices.Add(reader.GetInt32(0));
        }

        if (existingChoices.Count > 4)
            throw new InvalidOperationException(
                "A question cannot have more than four choices.");

        // New choices must not reuse an existing choice index.
        int nextIndex;

        using (var cmd = Command(db, @"
            SELECT COALESCE(MAX(choice_index), 0)
            FROM choices
            WHERE question_id = @id",
            ("@id", form.Id)))
        {
            cmd.Transaction = transaction;
            nextIndex = Convert.ToInt32(cmd.ExecuteScalar()) + 1;
        }

        for (int i = 0; i < 4; i++)
        {
            if (i < existingChoices.Count)
            {
                // Update the answer without changing its ID.
                using var cmd = Command(db, @"
                    UPDATE choices
                    SET choice_text = @text,
                        is_correct = @correct
                    WHERE id = @id",
                    ("@text", answers[i]),
                    ("@correct", i == form.Correct),
                    ("@id", existingChoices[i]));

                cmd.Transaction = transaction;
                cmd.ExecuteNonQuery();
            }
            else
            {
                // Add missing choices with unique indexes.
                using var cmd = Command(db, @"
                    INSERT INTO choices(
                        question_id,
                        choice_index,
                        choice_text,
                        is_correct
                    )
                    VALUES(@question, @index, @text, @correct)",
                    ("@question", form.Id),
                    ("@index", nextIndex++),
                    ("@text", answers[i]),
                    ("@correct", i == form.Correct));

                cmd.Transaction = transaction;
                cmd.ExecuteNonQuery();
            }
        }

        // Save the question and its answers together.
        transaction.Commit();
    }

    public void DeleteQuestion(int id)
    {
        using var db = Open();

        // Hide the question instead of deleting quiz history.
        using var cmd = Command(db, @"
            UPDATE questions
            SET is_active = FALSE
            WHERE id = @id",
            ("@id", id));

        cmd.ExecuteNonQuery();
    }
}







