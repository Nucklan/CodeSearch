# Code-Dokumentation: Das .NET-Projekt

Dieses Dokument beschreibt detailliert den Aufbau und die Funktionsweise des .NET 8 Blazor WebApp Projekts **CodeSearch**. Die Anwendung vereint Frontend (Blazor Interactive Server Components) und Backend (Web-API-Controller & Hintergrund-Dienste) in einer einzigen ausführbaren Datei.

---

## 📂 Ordnerstruktur

- **`Components/`:** Enthält alle Blazor-Komponenten (Views, Layouts und Page-Routen).
- **`Controller/`:** Beinhaltet die Web-API-Controller für externe API-Anfragen.
- **`Models/`:** Definiert die Datenbankentitäten, den EF-Core-Kontext und Datenübertragungsmodelle (DTOs).
- **`Services/`:** Implementiert die Geschäftslogik (Suche, Vektorisierung via Ollama, Logging).
- **`Tests/`:** Enthält Unit- und Integrationstests (unter Verwendung von xUnit und Testcontainers).

---

## ⚙️ Zentrale Konfiguration: [Program.cs](file:///workspaces/CodeSearch/Program.cs)

Die Datei [Program.cs](file:///workspaces/CodeSearch/Program.cs) konfiguriert die Anwendung und registriert alle benötigten Abhängigkeiten im Dependency Injection (DI) Container:

- **Logging:** Ein benutzerdefinierter Dateilogger ([SimpleFileLoggerProvider](file:///workspaces/CodeSearch/Services/SimpleFileLoggerProvider.cs)) schreibt Anwendungsprotokolle in `logs/app.log`.
- **Datenbank (`AppDbContext`):** Registrierung von Entity Framework Core mit PostgreSQL (Npgsql) und der Aktivierung von `UseVector()`, um Vektor-Datentypen in SQL-Abfragen zu unterstützen.
- **Ollama-Service:** Konfiguration eines `HttpClient` für den [OllamaService](file:///workspaces/CodeSearch/Services/OllamaService.cs). Die URL wird aus den Umgebungsvariablen (`Ollama:BaseUrl`) oder standardmäßig mit `http://ollama:11434` bezogen.
- **Startup Seeding & Cache Clear:** Beim Starten wird die Datenbank automatisch über den [SearchService](file:///workspaces/CodeSearch/Services/SearchService.cs) initialisiert und befüllt. Die Tabelle `search_cache` wird geleert, um veraltete oder fehlerhafte Cache-Einträge zu entfernen.

---

## 🗄️ Datenmodelle (Models)

### 1. [AppDbContext.cs](file:///workspaces/CodeSearch/Models/AppDbContext.cs)
Der Entity Framework Core Kontext verwaltet zwei Tabellen:
- `Posts` (mappt auf Tabelle `dev_posts`)
- `SearchCaches` (mappt auf Tabelle `search_cache`)

Im `OnModelCreating`-Event werden die PostgreSQL-Extensions (`vector`, `pg_trgm`, `hstore`) registriert und die Tabellenspalten-Typen wie `jsonb` für Metadaten und `vector(384)` für das Embedding deklariert.

### 2. [Post.cs](file:///workspaces/CodeSearch/Models/Post.cs)
Repräsentiert einen StackOverflow-Post in der Datenbank:
- `Id` (int): Primärschlüssel.
- `Title` (string): Der Titel der Frage.
- `SourceUrl` (string?): Die URL zum Original-Post.
- `Metadata` (JsonDocument?): JSON-Dokument mit flexiblen Daten (Autor, Upvotes, Tags, Code-Snippets, Antworten).
- `TitleEmbedding` (Pgvector.Vector?): Das 384-dimensionale Embedding des Titels.

### 3. [SearchCache.cs](file:///workspaces/CodeSearch/Models/SearchCache.cs)
Speichert die Suchergebnisse zur Wiederverwendung:
- `QueryKey` (string): Der normalisierte, in Kleinbuchstaben konvertierte Suchbegriff.
- `CachedResultsJson` (JsonDocument): Das serialisierte Suchergebnis (Top 10 Treffer).
- `CreatedAt` (DateTime): Zeitstempel für das Alter des Eintrags.

### 4. [SearchResult.cs](file:///workspaces/CodeSearch/Models/SearchResult.cs)
Ein DTO, das die Ergebnisse für das Frontend aufbereitet. Es enthält alle Eigenschaften eines Posts (außer dem Vektor) und fügt die berechnete **`Relevance`** (in Prozent) hinzu.

---

## 🛠️ Dienste (Services)

### 1. [OllamaService.cs](file:///workspaces/CodeSearch/Services/OllamaService.cs)
Kapselt die HTTP-Kommunikation mit Ollama.
- **`GetEmbeddingAsync(string text)`**: Sendet den Text an das API-Endpunkt `/api/embed` mit dem Modell `all-minilm`. Gibt das erste Element der Antwort als `float[]` (Länge 384) zurück.

### 2. [SearchService.cs](file:///workspaces/CodeSearch/Services/SearchService.cs)
Enthält die eigentliche Logik für die Vektorsuche und das Seeding:
- **`SearchAsync(string queryText)`**:
  1. Bereinigt die Eingabe und führt die Normalisierung deutscher Begriffe durch.
  2. Sucht in `search_cache` nach bestehenden Ergebnissen.
  3. Bei Miss: Generiert ein Vektor-Embedding über `OllamaService`.
  4. Führt eine Kosinus-Ähnlichkeitssuche (`p.TitleEmbedding.CosineDistance(queryVector)`) über EF Core durch.
  5. Filtert Treffer mit einer Relevanz unter **60%** heraus, sortiert absteigend und nimmt die Top 10.
  6. Speichert die Ergebnisse im Cache ab.
- **`SeedDatabaseAsync()`**:
  - Erstellt das Schema via `EnsureCreatedAsync()`.
  - Liest das Standard-Datenset aus `stackoverflow-data.json`.
  - Füllt die Liste mit zufälligen, realistischen Mock-Einträgen auf genau 5.000 Einträge auf (reproduzierbar über Seed `1337`).
  - Ruft die Vektoren über eine Semaphore parallel ab (maximal 15 gleichzeitige Requests) und speichert sie in der DB.
- **`TextSearchFallbackAsync(string queryText)`**:
  - Eine Fallback-Methode, die bei Ausfall von Ollama eine `ILIKE`-Suche auf den Titel anwendet und die Relevanz statisch auf 80% setzt.

---

## 📡 Web-API-Schnittstelle

### [SearchController.cs](file:///workspaces/CodeSearch/Controller/SearchController.cs)
Exponiert den Endpunkt **`GET /api/search?q={Suchbegriff}`**.
- Nimmt den Suchstring entgegen, prüft auf leere Eingaben und gibt die Ergebnisse als JSON-Liste von `SearchResult` zurück.
- Fängt Fehler ab und liefert im Fehlerfall einen HTTP 500-Statuscode zurück.

---

## 💻 Frontend (Blazor-Komponenten)

### [Home.razor](file:///workspaces/CodeSearch/Components/Pages/Home.razor)
Die Benutzeroberfläche des Suchportals:
- **Debouncing:** Verwendet einen `CancellationTokenSource`, um nach jedem Tastendruck im Suchfeld **600ms** zu warten, bevor eine Suche getriggert wird. Dies entlastet die API und den Ollama-Container beim Tippen.
- **Suchverlauf:** Speichert die letzten 5 Suchanfragen im `localStorage` des Browsers ab und zeigt sie als Vorschläge an, wenn keine Suche aktiv ist.
- **Ergebnis-Darstellung:** Zeigt die Ergebnisse in einer interaktiven Akkordeon-Struktur an. Beim Klick öffnet sich das Panel mit Details (Autor, Upvotes, Link, Antworttext und Tags).
- **Code-Rendering:** Ein integrierter Parser (`HighlightCSharp`) parst gefundene C#-Code-Snippets und formatiert sie dynamisch mit HTML-Klassen (`cs-kw` für Keywords, `cs-str` für Strings, `cs-cmt` für Kommentare).

---

## 🧪 Test-Suite (Tests)

Das Projekt nutzt ein umfassendes Testkonzept in [IntegrationTests.cs](file:///workspaces/CodeSearch/Tests/IntegrationTests.cs):
- **Testcontainers for .NET:** Startet während des Testlaufs im Hintergrund einen echten Docker-Container mit dem Image `pgvector/pgvector:pg18-bookworm`.
- **Integrationstest (`Search_ShouldReturnBlazorState_WhenQueryingForWebseiteAktualisiertNicht`):**
  - Richtet das Datenbankschema auf dem Test-Container ein.
  - Befüllt die DB mit drei Datensätzen ("EF Core Error", "Docker Setup" und "Blazor State") inklusive vordefinierten Vektoren.
  - Registriert ein Mock-Embedding für die Suchanfrage "Webseite aktualisiert nicht".
  - Führt die Suche aus und validiert, dass "Blazor State" mit einer Relevanz von fast 100% als erstes Ergebnis zurückgegeben wird.
- **Weitere Test-Dateien:**
  - `SearchControllerTests.cs`: Validierung der API-Antworten und Fehlerbehandlungen.
  - `OllamaServiceTests.cs`: Überprüfung der korrekten JSON-Serialisierung bei Anfragen an Ollama.
  - `HomeComponentTests.cs` & `MainLayoutTests.cs`: bUnit-Tests zur Verifizierung des korrekten Renderings der Benutzeroberfläche und Layout-Elemente.

> [!TIP]
> Um Zeit bei lokalen Testläufen ohne Docker-Zugriff zu sparen, überspringen die Integrationstests ihren Lauf dynamisch (`TestHelper.IsDockerAvailable()`), anstatt mit einem Fehler abzubrechen.
