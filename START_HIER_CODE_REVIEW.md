# CSharper — eenvoudige uitleg voor de code-review

Deze versie gebruikt gewone, synchrone methoden. Daarom zie je geen `async`, `await` of `Task<IActionResult>` in de controller. De website blijft ASP.NET Core MVC met MySQL. De database is nog steeds nodig.

## 1. Wat is MVC?

- **Model**: C#-klassen met gegevens, bijvoorbeeld een vraag, antwoordoptie of score. In `Models/QuizModels.cs`.
- **View**: de HTML-pagina die de gebruiker ziet, zoals `Views/Home/Quiz.cshtml`.
- **Controller**: ontvangt een verzoek van de browser, haalt gegevens op en kiest welke View wordt getoond. In `Controllers/HomeController.cs`.
- **Repository**: `Services/QuizRepository.cs` bevat de SQL-code. Dit is geen vierde onderdeel van MVC, maar een aparte klasse om databasecode uit de controller te houden.

## 2. Hoe start de website?

1. In de terminal voer je `dotnet run` uit.
2. .NET leest `Csharperapp.csproj` om te bepalen welk type project dit is en welke pakketten nodig zijn.
3. `Program.cs` wordt uitgevoerd. `AddControllersWithViews()` zet MVC klaar; `AddSession()` maakt sessies mogelijk; `AddScoped<QuizRepository>()` registreert de databaseklasse.
4. `app.UseRouting()` bepaalt welke URL bij welke actie hoort. `app.UseSession()` maakt sessiegegevens beschikbaar. `MapControllerRoute(...)` geeft de standaardroute op: Home/Index.
5. `app.Run()` start de webserver. Pas als de browser een verzoek stuurt, wordt een controlleractie uitgevoerd.

## 3. Wat gebeurt er als iemand de quiz speelt?

1. De browser vraagt `/` op. MVC voert `HomeController.Index()` uit.
2. `Index()` vraagt via `database.GetCategories()` categorieën uit MySQL en geeft een `HomePageModel` aan `Index.cshtml`.
3. De gebruiker vult een naam in, kiest een categorie en drukt op Start. Het formulier verstuurt een **POST** naar `Start()`.
4. `Start()` controleert de invoer, maakt of vindt de gebruiker in MySQL en maakt een nieuwe quizpoging aan.
5. De sessie bewaart `AttemptId`, `CategoryId` en `QuestionIndex`. `RedirectToAction("Quiz")` stuurt de browser naar de quizpagina.
6. `Quiz()` leest de sessie, vraagt de huidige vraag en antwoordopties op via de repository en geeft die aan `Quiz.cshtml`.
7. De gebruiker kiest een antwoord. Het formulier verstuurt een **POST** naar `Answer()`.
8. `Answer()` controleert of het antwoord bij de huidige vraag hoort. `SaveAnswer()` slaat het antwoord en de punten op in MySQL. Alleen na succesvol opslaan gaat `QuestionIndex` één omhoog.
9. Als alle vragen klaar zijn, gaat de browser naar `Results()`. Die haalt de opgeslagen score op uit MySQL en toont `Results.cshtml`.

## 4. Waarom deze bestanden?

- `Csharperapp.csproj`: projectinstellingen en MySQL-package.
- `Program.cs`: instellingen en start van de webserver.
- `Controllers/HomeController.cs`: welke actie bij welk browserbezoek hoort.
- `Models/QuizModels.cs`: gegevensstructuren voor categorieën, vragen en resultaten.
- `Services/QuizRepository.cs`: verbinding met MySQL en SQL-query's.
- `Views/Home/*.cshtml`: HTML-pagina's met Razor (`@Model` toont gegevens uit C#).
- `Database/csharper.sql`: maakt de databasetabellen en voorbeeldgegevens.
- `appsettings.Development.json`: lokaal instelbestand voor de databaseverbinding; maak dit aan volgens README_NL.md.

## 5. Belangrijke tekens en woorden

- `public`: toegankelijk vanuit andere klassen.
- `private`: alleen binnen dezelfde klasse toegankelijk.
- `int`: geheel getal; `string`: tekst; `bool`: true of false.
- `?` in `int?`: het getal mag ook `null` zijn.
- `=`: geeft een waarde; `==`: vergelijkt waarden; `!=`: niet gelijk.
- `()` achter een methodenaam: roept een methode aan; tussen de haakjes staan argumenten.
- `{ }`: codeblok of object-initialisatie.
- `;`: einde van een C#-instructie.
- `return View(model)`: geeft gegevens door aan de bijbehorende View.
- `RedirectToAction("Quiz")`: vraagt de browser een nieuwe URL te bezoeken.
- `[HttpPost]`: methode reageert op een POST-verzoek.
- `[ValidateAntiForgeryToken]`: controleert het beveiligingstoken van het formulier.
- `?? 0`: gebruik 0 wanneer de waarde links `null` is.
- `.Value`: haalt het getal uit een nullable `int?`, nadat is gecontroleerd dat het niet `null` is.
- `@Model`: Razor-syntax om gegevens uit het C#-model in HTML te tonen.
- `@username` in SQL: SQL-parameter; de waarde wordt apart doorgegeven met `AddWithValue`.

## 6. Docentvragen die je moet kunnen beantwoorden

**Waarom staat SQL niet in HomeController?** Om de controller op het ontvangen van verzoeken en het kiezen van pagina's te richten. De repository regelt het ophalen en opslaan van gegevens.

**Waarom is Start een POST?** Omdat een formulier gegevens verstuurt en een nieuwe quizpoging in de database aanmaakt.

**Waarom is Quiz een GET?** Omdat die actie een pagina ophaalt en toont.

**Waarom gebruiken we Session?** Om tijdens meerdere browserverzoeken te onthouden welke quizpoging en vraag bij deze browser horen. De antwoorden en score worden in MySQL opgeslagen.

**Waarom RedirectToAction na een POST?** Om een nieuwe GET uit te voeren, zodat verversen van de pagina niet dezelfde formulier-POST herhaalt.

**Waarom controleren we `question.Id != questionId`?** Om te voorkomen dat een ingestuurd antwoord wordt verwerkt voor een andere vraag dan de huidige.

**Wat is het verschil tussen `View()` en `RedirectToAction()`?** `View()` maakt HTML voor het huidige verzoek; `RedirectToAction()` stuurt de browser naar een nieuw verzoek.

**Wat is `database`?** Een veld van het type `QuizRepository`. ASP.NET Core geeft de repository aan de constructor van `HomeController` door.

**Waarom is `new HomePageModel()` nodig?** Om een object te maken dat de View de benodigde gegevens kan geven.

**Is de applicatie al getest?** Zeg alleen dat hij werkt als je zelf `dotnet build`, `dotnet run` en een volledige quiz met MySQL succesvol hebt uitgevoerd.

## 7. Wat is bewust eenvoudiger gemaakt?

- Geen `async`, `await` en `Task` in de eigen controller- en repositorymethoden.
- Duidelijke actienamen: `Index`, `Start`, `Quiz`, `Answer`, `Results`.
- Geen extra interfaces of ingewikkelde generieke databaseklassen.
- MySQL blijft in één repository, zodat je de SQL apart kunt uitleggen.

**Nadeel:** synchrone databaseaanroepen blokkeren een thread terwijl MySQL antwoordt. Voor een kleine schoolapp is dit eenvoudiger te begrijpen; bij veel gelijktijdige gebruikers zijn asynchrone databaseaanroepen doorgaans beter.

## 8. Zelf oefenen

Open eerst `Program.cs`. Vertel wat er gebeurt bij `dotnet run`. Open daarna `HomeController.cs` en volg de vijf acties in de volgorde waarin de browser ze oproept. Open bij elke databaseaanroep de gelijknamige methode in `QuizRepository.cs`. Tot slot open je de bijbehorende `.cshtml`-pagina en wijs je aan waar de gegevens worden getoond of verstuurd.
