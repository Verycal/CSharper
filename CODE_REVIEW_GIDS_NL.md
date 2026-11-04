# CSharper – Code-reviewgids voor Csharperapp

**Project:** `Csharperapp` · **Website:** `CSharper` · **Techniek:** ASP.NET Core MVC (.NET 9), Razor, C#, MySQL Server, MySQL Workbench.

Deze uitleg volgt de bestanden in dit pakket. Het doel is dat je zelf kunt vertellen **wat wordt uitgevoerd, waarom, waar gegevens vandaan komen, waar ze naartoe gaan en wat er verandert als je code aanpast**. Geen vergelijkingen of analogieën.

## 1. Het belangrijkste: waar begint het écht?

1. Je opent de map met `Csharperapp.csproj` en voert `dotnet run` uit (of start vanuit Visual Studio).
2. .NET leest `Csharperapp.csproj` om te weten dat het een webproject voor .NET 9 is en welke NuGet-package nodig is.
3. .NET voert **`Program.cs`** uit. Dit configureert MVC, database-service, sessies, middleware en de standaardroute. `app.Run()` begint het verwerken van HTTP-verzoeken.
4. Je browser opent bijvoorbeeld `http://localhost:5084/`. Door de standaardroute `{controller=Home}/{action=Index}/{id?}` wordt `HomeController.Index()` gekozen.
5. MVC maakt een `HomeController` aan. Omdat de constructor een `QuizRepository` vraagt, levert de dependency-injection-container die service aan.
6. `Index()` vraagt via `QuizRepository.GetCategories()` de categorieën op uit **MySQL Server**.
7. De controller maakt een `HomePageModel` en voert `return View(model)` uit. MVC rendert `Views/Home/Index.cshtml`, binnen de gedeelde layout, tot HTML.
8. De browser toont de HTML. Vanaf hier bepaalt de actie van de gebruiker welk volgend HTTP-verzoek binnenkomt.

**Belangrijk onderscheid:** de regels in `Program.cs` worden bij het opstarten uitgevoerd. De methoden in `HomeController` worden **niet automatisch van boven naar beneden** uitgevoerd. Een specifieke methode wordt aangeroepen wanneer een bijpassend HTTP-verzoek binnenkomt.

## 2. MVC in dit specifieke project

- **Model (`Models/QuizModels.cs`):** C#-klassen die gegevens beschrijven, zoals `Category`, `QuizQuestion`, `Choice`, `HomePageModel`, `QuizPageModel`, `ResultsPageModel`. Ze halen zelf geen data op.
- **View (`Views/Home/*.cshtml`):** Razor-bestanden die HTML genereren. Ze lezen het model met `@Model` en tonen gegevens of formulieren. Ze voeren zelf geen SQL uit.
- **Controller (`Controllers/HomeController.cs`):** ontvangt GET/POST-verzoeken, beslist welke acties nodig zijn, vraagt gegevens op via de repository, maakt modellen en geeft Views of redirects terug.
- **Repository (`Services/QuizRepository.cs`):** is **geen van de drie MVC-onderdelen**, maar een aparte service voor databasequery's. De controller gebruikt hem om gegevens uit MySQL te lezen en op te slaan.
- **MySQL Server:** bewaart categorieën, vragen, keuzes, gebruikers, pogingen en gegeven antwoorden. **MySQL Workbench** is het programma waarmee jij de SQL-bestanden uitvoert en tabellen bekijkt; de website praat met MySQL Server, niet met Workbench.

**Waarom deze scheiding?** Je kunt de weergave veranderen zonder de SQL te veranderen, en de SQL aanpassen zonder alle HTML te wijzigen. De controller blijft gericht op de volgorde van handelingen.

## 3. De exacte gebruikersflow (inclusief HTTP)

| Stap | Browser/verzoek | Methode | Database of session | Reactie |
|---|---|---|---|---|
| 1 | `GET /` | `HomeController.Index()` | `GetCategories()` leest `categories` | `Index.cshtml` toont naam en categorie |
| 2 | Formulier `POST /Home/Start` | `Start(username, categoryId)` | Valideert invoer; zoekt/maakt gebruiker; maakt `quiz_attempts`-rij; zet sessiewaarden | Redirect naar Quiz |
| 3 | `GET /Home/Quiz` | `Quiz()` | Leest sessie; telt vragen; haalt vraag en keuzes op | `Quiz.cshtml` toont vraag |
| 4 | Formulier `POST /Home/Answer` | `Answer(questionId, choiceId)` | Controleert vraag; slaat gekozen antwoord en punten op; verhoogt sessie-index | Redirect naar Quiz |
| 5 | Opnieuw `GET /Home/Quiz` | `Quiz()` | Haalt volgende vraag op; herhaalt 3–4 | Volgende vraag |
| 6 | `GET /Home/Quiz` nadat index het totaal bereikt | `Quiz()` | Zet `finished_at` in MySQL | Redirect naar Results |
| 7 | `GET /Home/Results` | `Results()` | Leest eindscore uit opgeslagen `attempt_answers` | `Results.cshtml` toont score |

**Voorbeeld:** Je kiest `C# Basics` met 3 vragen. De sessie start met `QuestionIndex = 0`. Na het eerste opgeslagen antwoord wordt dat `1`, na het tweede `2`, na het derde `3`. Omdat `3 >= 3`, beëindigt de Quiz-actie de poging en opent Results. Als twee opgeslagen antwoorden goed zijn, telt MySQL `2` punten.

## 4. Program.cs – elke belangrijke regel en waarom

```csharp
using Csharperapp.Services;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();
builder.Services.AddScoped<QuizRepository>();
var app = builder.Build();
```

- `using Csharperapp.Services;`: maakt de naam `QuizRepository` uit die namespace beschikbaar.
- `var builder = WebApplication.CreateBuilder(args);`: maakt de configuratie voor een ASP.NET Core-app. `var` laat C# het type afleiden; `=` kent een waarde toe; `()` roept een methode aan; `args` zijn opstartargumenten.
- `AddControllersWithViews()`: registreert ondersteuning voor MVC-controllers en Razor Views.
- `AddDistributedMemoryCache()`: registreert geheugenopslag die deze applicatie voor sessies gebruikt. Deze opslag is niet permanent.
- `AddSession()`: registreert ondersteuning voor sessiegegevens.
- `AddScoped<QuizRepository>()`: zorgt dat MVC een `QuizRepository` kan maken en aan een controller kan meegeven; binnen één HTTP-verzoek wordt dezelfde scoped service hergebruikt.
- `builder.Build()`: bouwt de geconfigureerde webapplicatie.

```csharp
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Index");
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthorization();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();
```

- `if (!...IsDevelopment())`: `!` betekent **niet**. Alleen buiten de ontwikkelomgeving worden de twee regels in het blok gebruikt.
- `UseExceptionHandler(...)`: configureert een pad waar fouten naartoe kunnen worden afgehandeld. In dit project verwijst het naar de homepage; er is geen aparte foutpagina uitgewerkt.
- `UseHsts()`: configureert HSTS voor HTTPS in niet-development.
- `UseHttpsRedirection()`: stuurt HTTP naar HTTPS als de benodigde HTTPS-configuratie beschikbaar is.
- `UseStaticFiles()`: maakt statische bestanden onder `wwwroot` beschikbaar, zoals `css/site.css`.
- `UseRouting()`: koppelt binnenkomende URL's aan endpoints.
- `UseSession()`: maakt `HttpContext.Session` beschikbaar bij volgende verwerking van verzoeken. De browser bewaart een sessiecookie; de sessiewaarden staan server-side in de sessieopslag.
- `UseAuthorization()`: voegt autorisatiemiddleware toe. **Er is hier nog geen volledig inlogsysteem of toegangscontrole ingericht.**
- `MapControllerRoute(...)`: registreert de standaardroute. `Home` en `Index` zijn de standaardwaarden; `{id?}` betekent dat `id` optioneel is.
- `Run()`: start de applicatie en laat haar verzoeken afhandelen totdat ze wordt gestopt.

**Wat als je iets verwijdert?** Zonder `AddControllersWithViews()` werkt de huidige MVC-configuratie niet goed; zonder registratie van `QuizRepository` kan MVC de controllerconstructor niet vullen; zonder `UseSession()` werkt `HttpContext.Session` niet zoals bedoeld; zonder `MapControllerRoute()` werkt de huidige conventionele route niet.

## 5. HomeController.cs – waarom elke methode bestaat

Bovenaan staan `using Microsoft.AspNetCore.Mvc;`, `using Csharperapp.Models;` en `using Csharperapp.Services;`: hiermee worden MVC, de modelklassen en de repository beschikbaar.

```csharp
namespace Csharperapp.Controllers;
public class HomeController : Controller
{
    private readonly QuizRepository _database;
    public HomeController(QuizRepository database)
    {
        _database = database;
    }
}
```

- `namespace`: groepeert de klasse. De `;` achter de namespace betekent dat dit de **file-scoped namespace**-vorm is.
- `public class HomeController : Controller`: maakt een publiek toegankelijke klasse die erft van MVC's `Controller`. Hierdoor zijn onder andere `View()`, `RedirectToAction()`, `ModelState` en `HttpContext` beschikbaar.
- `private`: alleen code binnen deze klasse kan direct bij `_database`.
- `readonly`: het veld kan na het aanmaken van het object niet opnieuw aan een andere repository worden toegewezen.
- `QuizRepository database` in de constructor: MVC geeft de geregistreerde service mee; dit heet **dependency injection**.
- `_database = database;`: bewaart die service zodat alle methoden hem kunnen gebruiken.
- **Waarom de repository eerst?** De constructor wordt uitgevoerd wanneer MVC de controller maakt, vóórdat de geselecteerde actiemethode draait. Zo is `_database` beschikbaar in `Index`, `Start`, `Quiz`, `Answer` en `Results`.

### 5A. Index – de homepage tonen

```csharp
[HttpGet]
public async Task<IActionResult> Index()
{
    var model = new HomePageModel { Categories = await _database.GetCategories() };
    return View(model);
}
```

- `[HttpGet]`: deze actie is bedoeld voor GET-verzoeken die een pagina ophalen.
- `async Task<IActionResult>`: de methode kan asynchroon wachten op een databasebewerking en levert uiteindelijk een MVC-actieresultaat terug. `Task` beschrijft werk dat nog bezig kan zijn.
- `await _database.GetCategories()`: wacht op categorieën uit MySQL zonder de uitvoerende thread onnodig te blokkeren.
- `new HomePageModel { Categories = ... }`: maakt een model voor de homepage en vult de categorieën. Dit heet een **object initializer**.
- `return View(model)`: geeft het model door aan `Views/Home/Index.cshtml`.
- **Waarom niet eerst een User maken?** In deze nieuwe versie voert de gebruiker zelf een naam in op de homepage. Een gebruikersrecord wordt pas gezocht of gemaakt wanneer de gebruiker op Start Quiz klikt.

### 5B. Start – een quiz starten

```csharp
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Start(string username, int categoryId)
```

- `[HttpPost]`: de browser **verstuurt** formuliergegevens. Deze methode maakt ook nieuwe records; daarom is POST passend en GET niet.
- `[ValidateAntiForgeryToken]`: controleert het antiforgery-token dat de View meestuurt, om ongewenste formulierverzoeken vanaf andere sites tegen te gaan.
- `string username`: tekst uit het formulierveld `name="username"`.
- `int categoryId`: getal uit het selectveld `name="categoryId"`.
- De namen van de parameters zijn belangrijk: MVC gebruikt **model binding** om de meegestuurde formuliervelden aan deze parameters te koppelen.

```csharp
username = (username ?? "").Trim();
```

- `?? ""`: als `username` null is, gebruik een lege tekst. `Trim()` verwijdert spaties aan begin en einde.

```csharp
if (username.Length < 2 || username.Length > 60 || await _database.CountQuestions(categoryId) == 0)
```

- `< 2`: naam te kort; `> 60`: te lang; `||`: **of**; `== 0`: er zijn geen vragen voor de gekozen categorie.
- **Waarom vóór het maken van de gebruiker?** Ongeldige invoer moet geen nieuwe gebruiker of quizpoging aanmaken.
- Bij een fout gebruikt `ModelState.AddModelError` een foutmelding en `return View("Index", new HomePageModel { ... })` toont de homepage opnieuw, inclusief categorieën.

```csharp
int userId = await _database.GetOrCreateUser(username);
int attemptId = await _database.CreateAttempt(userId, categoryId);
HttpContext.Session.SetInt32("AttemptId", attemptId);
HttpContext.Session.SetInt32("CategoryId", categoryId);
HttpContext.Session.SetInt32("QuestionIndex", 0);
return RedirectToAction(nameof(Quiz));
```

- Eerst wordt de gebruiker opgezocht of aangemaakt. **Waarom eerst?** Een quizpoging heeft een `user_id` nodig, dus je moet eerst de gebruiker kennen.
- Daarna wordt de quizpoging aangemaakt. **Waarom daarna?** Je hebt nu zowel `userId` als `categoryId`.
- `SetInt32` slaat gehele getallen in de sessie op: huidige poging, categorie en vraagindex.
- `QuestionIndex = 0`: de eerste vraag heeft index nul.
- `RedirectToAction(nameof(Quiz))`: geeft een redirect terug naar de Quiz-actie. `nameof(Quiz)` levert de tekst `"Quiz"` op, maar is veiliger bij hernoemen van methoden dan een handgeschreven string.
- **Waarom redirect na POST?** Het volgende verzoek is een GET om een pagina te tonen; dit is het Post/Redirect/Get-patroon en vermindert onbedoeld opnieuw versturen bij refresh.

### 5C. Quiz – een vraag tonen

```csharp
[HttpGet]
public async Task<IActionResult> Quiz()
{
    int? attemptId = HttpContext.Session.GetInt32("AttemptId");
    int? categoryId = HttpContext.Session.GetInt32("CategoryId");
    int index = HttpContext.Session.GetInt32("QuestionIndex") ?? 0;
```

- `int?`: nullable integer, want de sessiewaarde kan ontbreken.
- `GetInt32`: haalt een getal uit de sessie op.
- `?? 0`: gebruik nul wanneer er nog geen vraagindex beschikbaar is.
- **Waarom Session in plaats van TempData?** De huidige quiz heeft meerdere verzoeken nodig; Session bewaart de drie voortgangswaarden. De antwoorden en score zelf worden **in MySQL** opgeslagen.

```csharp
if (attemptId == null || categoryId == null) return RedirectToAction(nameof(Index));
```

Zonder actieve poging of categorie kan de applicatie niet bepalen welke quiz getoond moet worden; daarom gaat de gebruiker terug naar de homepage.

```csharp
int total = await _database.CountQuestions(categoryId.Value);
if (index >= total)
{
    await _database.FinishAttempt(attemptId.Value);
    return RedirectToAction(nameof(Results));
}
```

- `.Value`: haalt het `int` uit een `int?` nadat is gecontroleerd dat het niet null is.
- `index >= total`: als de index gelijk aan of groter dan het aantal vragen is, zijn de vragen doorlopen.
- `FinishAttempt`: slaat de eindtijd in MySQL op.
- **Waarom controleren vóór GetQuestion?** Anders zou je een niet-bestaande vraag kunnen opvragen.

```csharp
var question = await _database.GetQuestion(categoryId.Value, index);
if (question == null) return RedirectToAction(nameof(Index));
return View(new QuizPageModel { Question = question, CurrentNumber = index + 1, TotalQuestions = total });
```

- De repository haalt één vraag en de bijbehorende keuzes op.
- Als er geen vraag gevonden is, gaat de gebruiker terug naar Index.
- Het `QuizPageModel` bevat de vraag, het **zichtbare** vraagnummer (`index + 1`) en het totaal. De interne index start bij nul; de tekst op het scherm begint bij één.

### 5D. Answer – een ingestuurd antwoord verwerken

```csharp
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Answer(int questionId, int choiceId)
```

- De browser stuurt de gekozen `choiceId` en de huidige `questionId` via het formulier.
- **Waarom POST?** De methode slaat gegevens op in de database. GET is bedoeld om informatie op te vragen en hoort deze wijziging niet te veroorzaken.
- **Waarom niet dezelfde Quiz-methode?** Door aparte namen (`Quiz` voor tonen, `Answer` voor verwerken) is de taakverdeling direct herkenbaar en eenvoudiger uit te leggen.

```csharp
int? attemptId = HttpContext.Session.GetInt32("AttemptId");
int? categoryId = HttpContext.Session.GetInt32("CategoryId");
int index = HttpContext.Session.GetInt32("QuestionIndex") ?? 0;
if (attemptId == null || categoryId == null) return RedirectToAction(nameof(Index));
var currentQuestion = await _database.GetQuestion(categoryId.Value, index);
if (currentQuestion == null || currentQuestion.Id != questionId)
    return RedirectToAction(nameof(Quiz));
```

- De huidige vraag komt **uit de sessie en database**, niet alleen uit de meegestuurde formulierwaarde.
- `!=` betekent niet gelijk aan. Zo controleer je of de ingestuurde `questionId` bij de vraag hoort die nu aan de beurt is.

```csharp
bool saved = await _database.SaveAnswer(attemptId.Value, questionId, choiceId);
if (saved) HttpContext.Session.SetInt32("QuestionIndex", index + 1);
return RedirectToAction(nameof(Quiz));
```

- `bool` is waar (`true`) of onwaar (`false`). `SaveAnswer` geeft `true` terug als een antwoord daadwerkelijk is toegevoegd.
- **Waarom index alleen verhogen bij `saved`?** Als het antwoord ongeldig is of al eerder opgeslagen is, moet de applicatie niet zomaar doorgaan.
- De database bepaalt aan de hand van `is_correct` of het antwoord een punt oplevert. De controller telt niet zelf punten op.

### 5E. Results – eindscore tonen

```csharp
[HttpGet]
public async Task<IActionResult> Results()
```

- GET is passend: de methode toont het resultaat. Er wordt ook voor de zekerheid `FinishAttempt` aangeroepen; dat is in de repository zo geschreven dat een bestaande eindtijd niet overschreven wordt.
- De methode leest `AttemptId`, `CategoryId` en `QuestionIndex` uit Session.
- Ontbreekt een actieve quiz? Dan redirect naar Index.
- Zijn nog niet alle vragen doorlopen (`index < total`)? Dan redirect naar Quiz.
- Daarna: `await _database.FinishAttempt(attemptId.Value);` en `return View(await _database.GetResults(attemptId.Value));`.
- **Waarom de score uit MySQL?** Alle gegeven antwoorden zijn opgeslagen in `attempt_answers`. `GetResults` telt de opgeslagen `points_earned` op. Daardoor komt de score uit de database, niet uit een tijdelijke C#-variabele.

## 6. QuizModels.cs – waarom meerdere modellen?

De klassen in `Models/QuizModels.cs` zijn **gewone C#-klassen**. Hun properties bewaren gegevens. Bijvoorbeeld:

```csharp
public class Choice
{
    public int Id { get; set; }
    public string Text { get; set; } = "";
}
```

- `public class Choice`: beschrijft één antwoordkeuze.
- `int Id`: het database-ID van de keuze.
- `string Text`: de tekst die je op de pagina laat zien.
- `{ get; set; }`: een property die gelezen en ingesteld kan worden.
- `= ""`: standaard een lege string, zodat de property niet null hoeft te zijn.

**De zes klassen en hun doel:**

| Klasse | Waarom? |
|---|---|
| `Category` | Categorie-ID en categorienaam voor de keuzelijst. |
| `Choice` | ID en tekst van één mogelijk antwoord. |
| `QuizQuestion` | ID, vraagtekst en een `List<Choice>` voor één vraag. |
| `HomePageModel` | Naamveld en beschikbare categorieën op de homepage. |
| `QuizPageModel` | Huidige vraag, zichtbaar vraagnummer en totaal voor de quizpagina. |
| `ResultsPageModel` | Eindscore en totaal voor de resultatenpagina. |

**Waarom niet één groot model?** Elke View heeft andere gegevens nodig. Door aparte paginamodellen is zichtbaar welke informatie een pagina gebruikt.

**Waarom zit `is_correct` niet in `Choice`?** De `Choice`-klasse die naar de quizpagina gaat, bevat alleen ID en tekst. Of een antwoord goed is, blijft in MySQL en wordt pas bij het opslaan gecontroleerd. Zo geef je de correcte keuze niet onnodig mee aan de HTML van de quizpagina.

## 7. QuizRepository.cs – hoe werkt MySQL in jouw project?

`QuizRepository` bevat alle SQL-bewerkingen. De controller roept C#-methoden aan zoals `GetCategories()` en `SaveAnswer()`. De repository maakt een MySQL-verbinding en voert de bijbehorende SQL uit.

### 7A. Constructor en verbinding

```csharp
private readonly string _connectionString;
public QuizRepository(IConfiguration configuration)
{
    _connectionString = configuration.GetConnectionString("MySql")
        ?? throw new InvalidOperationException("Missing MySql connection string.");
}
private MySqlConnection OpenConnection() => new(_connectionString);
```

- `IConfiguration`: ASP.NET Core levert configuratiewaarden aan de repository.
- `GetConnectionString("MySql")`: leest de verbindingsgegevens uit configuratie, in dit project bijvoorbeeld `appsettings.Development.json`.
- `?? throw`: als de verbindingsgegevens ontbreken, wordt een fout gegeven in plaats van met een ongeldige verbinding door te gaan.
- `OpenConnection() => new(...)`: korte methode die een `MySqlConnection` maakt. `=>` is een korte schrijfwijze voor een methode met één expressie.
- **Waarom geen wachtwoord in C# schrijven?** Je kunt de code delen zonder de echte databasegegevens in de broncode te zetten.

### 7B. De belangrijkste database-methoden

| Methode | SQL-actie | Waarom? |
|---|---|---|
| `GetCategories()` | `SELECT id, name FROM categories` | Vult de categorieën op de homepage. |
| `GetOrCreateUser(username)` | `INSERT ... ON DUPLICATE KEY UPDATE ...` | Maakt een gebruiker of hergebruikt de bestaande gebruiker met die naam. |
| `CreateAttempt(userId, categoryId)` | `INSERT INTO quiz_attempts` | Bewaart dat een nieuwe quiz is begonnen. |
| `CountQuestions(categoryId)` | `SELECT COUNT(*) FROM questions ...` | Bepaalt hoeveel vragen de gekozen categorie heeft. |
| `GetQuestion(categoryId, index)` | `SELECT ... LIMIT 1 OFFSET ...`, daarna keuzes ophalen | Haalt de vraag op die nu aan de beurt is. |
| `SaveAnswer(attemptId, questionId, choiceId)` | `INSERT IGNORE ... SELECT ... JOIN ...` | Slaat een geldig antwoord op en bepaalt de punten. |
| `FinishAttempt(attemptId)` | `UPDATE quiz_attempts SET finished_at = ...` | Bewaart dat de poging is afgerond. |
| `GetResults(attemptId)` | `SELECT SUM(points_earned) ...` | Berekent de eindscore uit de database. |

### 7C. Wat betekenen de veelgebruikte SQL- en C#-onderdelen?

```csharp
await using var connection = OpenConnection();
await connection.OpenAsync();
await using var command = new MySqlCommand(
    "SELECT COUNT(*) FROM questions WHERE category_id = @categoryId", connection);
command.Parameters.AddWithValue("@categoryId", categoryId);
return Convert.ToInt32(await command.ExecuteScalarAsync());
```

- `await using`: zorgt dat de verbinding of opdracht netjes wordt vrijgegeven, ook bij asynchrone verwerking.
- `OpenAsync()`: opent de databaseverbinding.
- `MySqlCommand`: vertegenwoordigt de SQL-opdracht die wordt uitgevoerd.
- `SELECT COUNT(*)`: telt rijen in de tabel.
- `WHERE category_id = @categoryId`: telt alleen vragen uit de opgegeven categorie.
- `@categoryId`: SQL-parameter; **niet** hetzelfde als Razor's `@Model`.
- `AddWithValue`: geeft een waarde aan die SQL-parameter. Dit voorkomt dat gebruikersinvoer rechtstreeks aan de SQL-string wordt geplakt.
- `ExecuteScalarAsync()`: voert een opdracht uit die één waarde teruggeeft, hier het aantal vragen.
- `Convert.ToInt32`: zet die waarde om naar een C#-integer.

**Waarom SQL-parameters?** Ze behandelen invoer als gegevens in plaats van als SQL-code. Dat verkleint het risico op SQL-injectie.

**Waarom `ExecuteReaderAsync()` in andere methoden?** Omdat je daar meerdere rijen of kolommen wilt lezen, bijvoorbeeld alle categorieën of alle antwoordkeuzes.

**Waarom `ExecuteNonQueryAsync()` bij INSERT en UPDATE?** Omdat je een databasewijziging uitvoert en geen verzameling resultaten hoeft terug te lezen.

### 7D. SaveAnswer – de lastigste SQL-query, uitgelegd

```sql
INSERT IGNORE INTO attempt_answers (attempt_id, question_id, choice_id, points_earned)
SELECT @attemptId, q.id, c.id, IF(c.is_correct, 1, 0)
FROM quiz_attempts a
JOIN questions q ON q.category_id = a.category_id
JOIN choices c ON c.question_id = q.id
WHERE a.id = @attemptId AND a.finished_at IS NULL
  AND q.id = @questionId AND c.id = @choiceId
```

- `INSERT INTO attempt_answers`: sla het antwoord op in de tabel met gegeven antwoorden.
- `SELECT @attemptId, q.id, c.id, ...`: selecteert de waarden die in die nieuwe rij terechtkomen.
- `IF(c.is_correct, 1, 0)`: als de keuze goed is, sla één punt op; anders nul.
- `FROM quiz_attempts a`: begin bij de quizpoging; `a` is een korte alias voor de tabel.
- `JOIN questions q ON q.category_id = a.category_id`: neem vragen uit dezelfde categorie als de poging.
- `JOIN choices c ON c.question_id = q.id`: neem alleen keuzes die bij de vraag horen.
- `WHERE a.id = @attemptId`: de gekozen poging moet bestaan.
- `a.finished_at IS NULL`: een afgeronde poging accepteert geen nieuwe antwoorden.
- `q.id = @questionId AND c.id = @choiceId`: de vraag en gekozen optie moeten overeenkomen.
- `INSERT IGNORE`: als een databasebeperking de invoer blokkeert, kan MySQL de rij overslaan in plaats van een fout terug te geven. Door de unieke combinatie `(attempt_id, question_id)` kan dezelfde vraag niet twee keer voor dezelfde poging worden opgeslagen.
- De methode retourneert `true` als precies één rij is ingevoegd; anders `false`.

**Waarom staat dit in de repository en niet in de controller?** Het is database-logica. De controller hoeft alleen te weten of het antwoord opgeslagen is.

## 8. De Views – wat gebeurt er met de gegevens?

### 8A. Index.cshtml

```cshtml
@model HomePageModel
<form asp-controller="Home" asp-action="Start" method="post">
    @Html.AntiForgeryToken()
    <input name="username" ... />
    <select name="categoryId">...</select>
</form>
```

- `@model HomePageModel`: deze View verwacht een `HomePageModel` uit de controller.
- `asp-controller="Home"` en `asp-action="Start"`: Tag Helpers maken de juiste URL voor de Start-actie.
- `method="post"`: de browser verstuurt de formuliergegevens via POST.
- `@Html.AntiForgeryToken()`: voegt een token toe dat `[ValidateAntiForgeryToken]` in de controller controleert.
- `name="username"` en `name="categoryId"`: deze namen moeten overeenkomen met de parameters van `Start(string username, int categoryId)`.
- `@foreach (var category in Model.Categories)`: maakt voor iedere categorie uit MySQL een `<option>`.

### 8B. Quiz.cshtml

```cshtml
@model QuizPageModel
<h2>@Model.Question.Text</h2>
<form asp-controller="Home" asp-action="Answer" method="post">
    @Html.AntiForgeryToken()
    <input type="hidden" name="questionId" value="@Model.Question.Id" />
    @foreach (var choice in Model.Question.Choices)
    {
        <input type="radio" name="choiceId" value="@choice.Id" required />
        @choice.Text
    }
</form>
```

- `@Model.Question.Text`: toont de vraagtekst uit het model.
- `hidden questionId`: verstuurt de ID van de getoonde vraag zonder die als zichtbaar invoerveld te tonen. **Hidden is niet beveiligd**: de server controleert daarom of de ingestuurde ID klopt.
- `radio` met dezelfde `name="choiceId"`: de browser laat één keuze selecteren; de gekozen ID wordt naar `Answer` gestuurd.
- `required`: browsercontrole dat een antwoord gekozen is. De server moet nog steeds zelf controleren.

### 8C. Results.cshtml

```cshtml
@model ResultsPageModel
<p>Your score: <strong>@Model.Score / @Model.TotalQuestions</strong></p>
```

- De View krijgt een `ResultsPageModel` uit `Results()`.
- `@Model.Score` en `@Model.TotalQuestions` komen via `GetResults()` uit MySQL.
- De View berekent de score niet zelf; hij toont alleen de aangeleverde gegevens.

### 8D. _Layout.cshtml, _ViewStart.cshtml en _ViewImports.cshtml

- `_Layout.cshtml`: gedeelde HTML-structuur, waaronder `<head>`, stylesheet, header en `@RenderBody()` waar de inhoud van de huidige View verschijnt.
- `_ViewStart.cshtml`: bepaalt dat Views de gedeelde layout gebruiken.
- `_ViewImports.cshtml`: importeert modelnamespace en MVC Tag Helpers voor Razor Views. Daardoor kun je `@model HomePageModel` en `asp-action` gebruiken.
- `wwwroot/css/site.css`: bepaalt de vormgeving; verandert niet de quizlogica of SQL.

## 9. Database via MySQL Workbench

1. Start **MySQL Server** en open **MySQL Workbench**.
2. Maak verbinding met de server.
3. Open `Database/csharper.sql` en voer het script uit. Dit maakt database `csharper`, zes tabellen en voorbeeldvragen.
4. Open `Database/create_app_user.sql`. Kies eerst een eigen sterk wachtwoord in plaats van `CHANGE_ME`; voer het script uit met een beheeraccount.
5. Maak `appsettings.Development.json` op basis van `appsettings.Development.example.json` en zet hetzelfde wachtwoord in de connection string. Publiceer dit bestand niet met echte wachtwoorden.
6. Voer in de projectmap uit: `dotnet restore`, `dotnet build`, `dotnet run`.
7. Open de URL die `dotnet run` toont, maak een quiz en controleer in Workbench:

```sql
USE csharper;
SELECT * FROM users;
SELECT * FROM quiz_attempts;
SELECT * FROM attempt_answers;
```

### De zes tabellen

| Tabel | Wat bewaart hij? | Belangrijkste relatie |
|---|---|---|
| `users` | Spelersnaam en rol | Eén gebruiker kan meerdere quizpogingen hebben. |
| `categories` | Categorieën | Eén categorie heeft meerdere vragen en pogingen. |
| `questions` | Vraagtekst en categorie | Eén vraag heeft meerdere keuzes. |
| `choices` | Antwoordtekst en `is_correct` | Iedere keuze hoort bij één vraag. |
| `quiz_attempts` | Welke gebruiker welke categorie gestart heeft en wanneer | Verbindt gebruiker en categorie. |
| `attempt_answers` | Gekozen antwoord, vraag en verdiende punten | Verbindt poging, vraag en keuze. |

**Primary key (`PRIMARY KEY`)**: unieke ID van een rij. **Foreign key (`FOREIGN KEY`)**: verwijst naar de ID van een andere tabel. **UNIQUE**: voorkomt dubbele waarden of combinaties. **AUTO_INCREMENT**: MySQL maakt automatisch de volgende ID aan.

### Waarom niet alles in één tabel?

Omdat één gebruiker meerdere pogingen kan doen, één categorie meerdere vragen heeft en één vraag meerdere keuzes heeft. Met aparte tabellen kun je die relaties vastleggen zonder alle vraag- en gebruikersinformatie steeds te dupliceren.

## 10. Belangrijke symbolen uit jouw project

| Symbool | Betekenis in jouw code |
|---|---|
| `;` | Sluit een C#-instructie af. |
| `{ }` | Groepeert code, of maakt een object initializer zoals `new HomePageModel { ... }`. |
| `( )` | Parameters bij een methode of voorwaarden bij `if`. |
| `[HttpGet]` | Attribute dat GET-verzoeken selecteert. |
| `[HttpPost]` | Attribute dat POST-verzoeken selecteert. |
| `.` | Toegang tot een property of methode, zoals `_database.GetCategories()`. |
| `=` | Kent een waarde toe. |
| `==` | Vergelijkt of twee waarden gelijk zijn. |
| `!=` | Vergelijkt of twee waarden verschillen. |
| `>=`, `<`, `>` | Vergelijkt getallen. |
| `||` | Logische OF: minstens één voorwaarde moet waar zijn. |
| `!` | Logische NIET. |
| `??` | Gebruikt een reservewaarde als de linkerwaarde null is. |
| `?` in `int?` | Nullable type: een getal of null. |
| `<T>` | Generic type, zoals `Task<IActionResult>` of `List<Choice>`. |
| `=>` | Korte schrijfwijze voor een methode of expressie. |
| `@Model` | Razor: voer C# uit en plaats de uitkomst in HTML. |
| `@categoryId` in SQL | Een SQL-parameter, niet hetzelfde als Razor. |
| `"tekst"` | Een C#-string of attribuutwaarde, afhankelijk van de context. |
| `//` | Commentaar voor de programmeur; wordt niet uitgevoerd. |

## 11. Docentvragen met antwoorden die je moet begrijpen

**1. Waar start de applicatie?** In `Program.cs`. `app.Run()` start het verwerken van verzoeken. De standaardroute opent `HomeController.Index()` wanneer de browser `/` aanvraagt.

**2. Worden alle methoden van HomeController achter elkaar uitgevoerd?** Nee. MVC kiest een methode op basis van de URL en HTTP-methode. Na een redirect doet de browser een nieuw verzoek.

**3. Waarom gebruik je MVC?** Om verzoekverwerking (Controller), gegevens voor de pagina (Model) en HTML-weergave (View) gescheiden te houden.

**4. Waarom bestaat QuizRepository?** Om SQL en databaseverbindingen buiten de controller te houden. De controller roept duidelijke methoden aan, zoals `GetQuestion()` en `SaveAnswer()`.

**5. Waarom staat `QuizRepository` in `AddScoped`?** Zodat ASP.NET Core de service kan aanmaken en aan de controllerconstructor kan meegeven, met een levensduur per verzoek.

**6. Waarom GET voor Index en Quiz?** Die methoden halen gegevens op om pagina's te tonen.

**7. Waarom POST voor Start en Answer?** Ze verwerken ingestuurde formulieren en maken of wijzigen databasegegevens.

**8. Waarom `ValidateAntiForgeryToken`?** Om te controleren dat het POST-formulier een geldig antiforgery-token bevat.

**9. Hoe weet `Start` welke naam is ingevuld?** Het HTML-veld heet `username`; MVC koppelt dit via model binding aan de parameter `string username`.

**10. Waarom eerst GetOrCreateUser en daarna CreateAttempt?** Een poging heeft een `user_id` nodig. Daarom moet de gebruiker eerst bestaan.

**11. Waar wordt de voortgang bewaard?** In Session: `AttemptId`, `CategoryId` en `QuestionIndex`.

**12. Waar wordt de score bewaard?** De punten van ieder antwoord staan in `attempt_answers.points_earned` in MySQL. `GetResults()` telt die punten op.

**13. Waarom gebruik je geen TempData voor de score meer?** Omdat de score in deze versie uit opgeslagen antwoorden in MySQL komt. Session houdt alleen de actieve poging en vraagindex bij.

**14. Waarom een `HomePageModel` en een `QuizPageModel`?** De homepage en quizpagina hebben verschillende gegevens nodig. Iedere View krijgt een model dat daarbij past.

**15. Wat gebeurt er als `QuestionIndex` niet verhoogd wordt?** De gebruiker blijft bij dezelfde vraag. Na het opslaan van een antwoord kan een tweede poging om dezelfde vraag op te slaan worden overgeslagen door de unieke databasebeperking.

**16. Waarom controleren of `currentQuestion.Id != questionId`?** Omdat een gebruiker de waarde van een hidden input kan aanpassen. De server moet nagaan of de ingestuurde vraag overeenkomt met de huidige vraag.

**17. Waarom SQL-parameters gebruiken?** Om invoer als gegevens te behandelen en niet rechtstreeks in SQL-code te plakken.

**18. Hoe wordt een antwoord goed of fout gerekend?** De SQL-query in `SaveAnswer()` gebruikt `choices.is_correct` en slaat 1 of 0 op in `points_earned`.

**19. Wat gebeurt er als MySQL Server uitstaat?** De repository kan geen verbinding openen; databaseverzoeken mislukken en de pagina kan een fout geven.

**20. Is dit al een veilig inlogsysteem?** Nee. De gebruiker voert alleen een naam in. Er is geen wachtwoordverificatie en geen volledige accountauthenticatie.

## 12. Wat verandert er als je deze regels aanpast?

| Verandering | Gevolg |
|---|---|
| `QuestionIndex` bij Start op `1` zetten | De eerste vraag wordt overgeslagen. |
| `index + 1` in Answer weghalen | De quiz gaat niet naar de volgende vraag. |
| `return View(model)` in Index vervangen door `return View()` | De View krijgt geen `HomePageModel` mee en kan daardoor falen. |
| `method="post"` op het Start-formulier veranderen in `get` | De `[HttpPost]`-actie wordt niet op de bedoelde manier bereikt. |
| `AddScoped<QuizRepository>()` verwijderen | MVC kan de repository niet via dependency injection aan de controller geven. |
| `UseSession()` verwijderen | Het gebruik van Session werkt niet meer zoals geconfigureerd. |
| Een vraag toevoegen aan MySQL | `CountQuestions()` telt automatisch de nieuwe vraag mee. |
| `is_correct` van een keuze wijzigen in MySQL | Nieuwe antwoorden op die keuze krijgen een andere puntwaarde. Eerder opgeslagen punten worden niet automatisch aangepast. |

## 13. Eerlijk over de huidige beperkingen

- De website heeft **geen echte registratie/login met wachtwoord**. Namen worden opgezocht of aangemaakt; dezelfde naam verwijst naar hetzelfde gebruikersrecord.
- De vragen staan nu in MySQL, maar er is **geen beheerpagina** om vragen toe te voegen. Dat doe je via Workbench/SQL.
- `Session` wordt in het geheugen bewaard. Bij een herstart van de applicatie kan de actieve quizvoortgang verdwijnen; de al opgeslagen antwoorden blijven in MySQL.
- Er is geen aparte foutpagina; `UseExceptionHandler("/Home/Index")` verwijst naar de homepage.
- Het project bevat geen geautomatiseerde tests en is hier niet met een echte MySQL Server end-to-end getest.
- `time_taken_ms` bestaat in de database, maar de huidige applicatie vult deze kolom niet.
- De database bevat een `role`-kolom, maar de applicatie gebruikt die nog niet voor autorisatie.
- Een categorie zonder vragen wordt bij het starten geweigerd; het selectiemenu kan die categorie wel tonen.

Dit zijn **verbeterpunten**, geen onderdelen die je als al gerealiseerd moet presenteren.

## 14. Oefenen voor je volgende code-review (zonder spiekbrief)

Open het project in Visual Studio. Laat achtereenvolgens `Program.cs`, `HomeController.cs`, `QuizRepository.cs`, `QuizModels.cs`, `Index.cshtml`, `Quiz.cshtml` en de database zien. Vertel bij elk bestand hardop:

1. **Waarom bestaat dit bestand?**
2. **Wie roept dit onderdeel aan?**
3. **Welke gegevens ontvangt het?**
4. **Wat doet het met die gegevens?**
5. **Waar gaan de gegevens daarna naartoe?**
6. **Wat gebeurt er als je één belangrijke regel verandert?**

Doe vervolgens één quiz met drie vragen. Leg vóór elke klik uit welke GET- of POST-methode nu wordt aangeroepen en welke MySQL-tabel verandert. Controleer na afloop de rijen in Workbench. Als je die flow zonder tekst kunt uitleggen, begrijp je de belangrijkste werking van jouw applicatie.
