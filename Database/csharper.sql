CREATE DATABASE IF NOT EXISTS csharper CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE csharper;

CREATE TABLE IF NOT EXISTS users (
    id INT AUTO_INCREMENT PRIMARY KEY,
    username VARCHAR(60) NOT NULL UNIQUE,
    role VARCHAR(20) NOT NULL DEFAULT 'student'
);
CREATE TABLE IF NOT EXISTS categories (
    id INT AUTO_INCREMENT PRIMARY KEY,
    name VARCHAR(100) NOT NULL UNIQUE
);
CREATE TABLE IF NOT EXISTS questions (
    id INT AUTO_INCREMENT PRIMARY KEY,
    category_id INT NOT NULL,
    question_text VARCHAR(500) NOT NULL,
    FOREIGN KEY (category_id) REFERENCES categories(id)
);
CREATE TABLE IF NOT EXISTS choices (
    id INT AUTO_INCREMENT PRIMARY KEY,
    question_id INT NOT NULL,
    choice_index INT NOT NULL,
    choice_text VARCHAR(300) NOT NULL,
    is_correct BOOLEAN NOT NULL DEFAULT FALSE,
    UNIQUE (question_id, choice_index),
    FOREIGN KEY (question_id) REFERENCES questions(id)
);
CREATE TABLE IF NOT EXISTS quiz_attempts (
    id INT AUTO_INCREMENT PRIMARY KEY,
    user_id INT NOT NULL,
    category_id INT NOT NULL,
    started_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    finished_at DATETIME NULL,
    FOREIGN KEY (user_id) REFERENCES users(id),
    FOREIGN KEY (category_id) REFERENCES categories(id)
);
CREATE TABLE IF NOT EXISTS attempt_answers (
    id INT AUTO_INCREMENT PRIMARY KEY,
    attempt_id INT NOT NULL,
    question_id INT NOT NULL,
    choice_id INT NOT NULL,
    time_taken_ms INT NULL,
    points_earned INT NOT NULL DEFAULT 0,
    UNIQUE (attempt_id, question_id),
    FOREIGN KEY (attempt_id) REFERENCES quiz_attempts(id),
    FOREIGN KEY (question_id) REFERENCES questions(id),
    FOREIGN KEY (choice_id) REFERENCES choices(id)
);

INSERT IGNORE INTO categories (id, name) VALUES (1, 'C# Basics'), (2, 'MVC Basics');
INSERT IGNORE INTO questions (id, category_id, question_text) VALUES
(1,1,'Which symbol ends a C# statement?'),
(2,1,'What does int represent?'),
(3,1,'Which if statement is correct?'),
(4,2,'What does a Controller do?'),
(5,2,'What is a View used for?'),
(6,2,'What does HTTP POST usually do?');
INSERT IGNORE INTO choices (question_id, choice_index, choice_text, is_correct) VALUES
(1,0,'dot .',FALSE),(1,1,'semicolon ;',TRUE),(1,2,'comma ,',FALSE),
(2,0,'integer',TRUE),(2,1,'internet',FALSE),(2,2,'interval',FALSE),
(3,0,'if x > 5 then',FALSE),(3,1,'if (x > 5)',TRUE),(3,2,'if x > 5:',FALSE),
(4,0,'Handles requests and chooses responses',TRUE),(4,1,'Stores only CSS',FALSE),(4,2,'Runs MySQL Server',FALSE),
(5,0,'Displays page content',TRUE),(5,1,'Creates the database',FALSE),(5,2,'Starts Windows',FALSE),
(6,0,'Sends data for processing',TRUE),(6,1,'Only loads images',FALSE),(6,2,'Only closes the browser',FALSE);
