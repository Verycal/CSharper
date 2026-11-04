# Csharperapp – project en installatie

Dit is een zelfstandig ASP.NET Core MVC-project (.NET 9), met **Csharperapp.csproj**. Open de map **Csharperapp** in Visual Studio Code of open **Csharperapp.csproj** in Visual Studio. **Open niet Program.cs als project.**

## Installeren

1. Zorg dat .NET 9 SDK, MySQL Server en MySQL Workbench geïnstalleerd zijn.
2. Open Workbench, verbind met MySQL Server en voer `Database/csharper.sql` uit.
3. Voer daarna `Database/create_app_user.sql` uit als MySQL-beheerder. Vervang eerst `CHANGE_ME` door een eigen sterk wachtwoord.
4. Maak in de projectmap een bestand `appsettings.Development.json` op basis van `appsettings.Development.example.json`. Vul hetzelfde wachtwoord in bij de MySQL connection string. Bewaar je echte wachtwoord niet in Git.
5. Open een terminal in de map waar **Csharperapp.csproj** staat en voer uit:

```powershell
dotnet restore
dotnet build
dotnet run
```

6. Open de lokale URL die in de terminal verschijnt (standaard http://localhost:5084).
7. Controleer na een quiz in Workbench:

```sql
USE csharper;
SELECT * FROM users;
SELECT * FROM quiz_attempts;
SELECT * FROM attempt_answers;
```

## Waarom deze bestanden?

- `Program.cs`: start de webapplicatie en registreert MVC, sessies en `QuizRepository`.
- `Controllers/HomeController.cs`: verwerkt GET-verzoeken voor pagina's en POST-verzoeken voor formulieren.
- `Services/QuizRepository.cs`: haalt gegevens uit MySQL en slaat antwoorden op via SQL-parameters.
- `Models/QuizModels.cs`: definieert gegevens die de Views nodig hebben.
- `Views/Home/*.cshtml`: tonen de homepage, vraag en eindscore.
- `Database/csharper.sql`: maakt de tabellen en voorbeeldvragen aan in MySQL.
- `Database/create_app_user.sql`: maakt een beperkte databasegebruiker aan.

De score wordt berekend uit opgeslagen antwoorden in MySQL. Session bewaart tijdelijk welke quiz de browser aan het maken is.

**Beperkingen:** gebruikers voeren alleen een naam in, er is geen wachtwoordlogin; de applicatie is bedoeld als leerproject. De code is hier niet tegen een echte MySQL-server getest.

## Code-review voorbereiden

Lees **CODE_REVIEW_GIDS_NL.md**. Hierin staan de startvolgorde, MVC, HTTP GET/POST, Session, MySQL, uitleg per bestand, symbolen, docentvragen en codewijzigingen.
