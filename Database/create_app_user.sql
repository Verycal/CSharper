-- Optional: run as a MySQL administrator. Replace CHANGE_ME with a strong password.
CREATE USER IF NOT EXISTS 'csharper_app'@'localhost' IDENTIFIED BY 'CHANGE_ME';
GRANT SELECT, INSERT, UPDATE ON csharper.* TO 'csharper_app'@'localhost';
