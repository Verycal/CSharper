USE csharper;

ALTER TABLE users
ADD COLUMN email VARCHAR(255) NULL UNIQUE;

ALTER TABLE users
ADD COLUMN password_hash VARCHAR(500) NULL;

ALTER TABLE categories
ADD COLUMN time_seconds INT NOT NULL DEFAULT 30;

ALTER TABLE questions
ADD COLUMN explanation VARCHAR(500) NOT NULL DEFAULT '';

ALTER TABLE questions
ADD COLUMN is_active BOOLEAN NOT NULL DEFAULT TRUE;

ALTER TABLE attempt_answers
MODIFY choice_id INT NULL;

ALTER TABLE attempt_answers
ADD COLUMN speed_bonus INT NOT NULL DEFAULT 0;

INSERT IGNORE INTO categories(name)
VALUES
('OOP Concepts'),
('LINQ & Collections'),
('Advanced C#'),
('.NET Ecosystem');

UPDATE categories
SET name = 'ASP.NET MVC'
WHERE name = 'MVC Basics';