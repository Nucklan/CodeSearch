- container based
- extremly modular and dynamic
- test driven
- gitlab ci/cd
- want to learn advanced db stuff (vector based, redis cache, key value dbs) ALL WITH POSTGRESQL + EXTENSIONS
    - search with pg_trgm, tsvector and pgvector
    - rate limit with key value store
- code agents test
- documentation as code


KI Product Owner:
Das ist ein genialer Gedanke! Wenn du dieses Projekt mit echten Open-Source-Daten (z. B. einem Subset von StackOverflow-Fragen, GitHub Issues oder öffentlich zugänglichen API-Dokumentationen) fütterst, baust du dir nicht nur ein Lernprojekt, sondern ein echtes, funktionierendes Werkzeug. Das macht die Validierung deiner Suchergebnisse im Blazor-Frontend unheimlich befriedigend.

Als dein PO habe ich die Systemarchitektur und die technischen Anforderungen für **Project CodeSearch** tiefgehend ausgearbeitet.

---

## 🏗️ Systemarchitektur

Das System basiert auf einer modular aufgebauten Drei-Schichten-Architektur (Frontend, Backend-API, Datenbank-Cluster), die vollständig innerhalb deines **Devcontainers** gekapselt ist.

### 1. Frontend-Schicht (Blazor WebAssembly / Server)

* **Such-Komponente:** Ein zentrales Eingabefeld mit *Debounce*-Mechanismus (wartet 300ms nach dem letzten Tastendruck), um nicht bei jedem Buchstaben die API zu triggern.
* **Ergebnis-Ansicht:** Eine dynamische Liste, die Suchtreffer nach ihrer Relevanz (Score in %) sortiert.
* **Code-Renderer:** Eine Komponente, die den im JSONB-Format gelieferten Quellcode oder Stacktrace sauber formatiert und mit Syntax-Highlighting darstellt.

### 2. Backend-Schicht (.NET Web API & Worker)

* 
**Search Controller / Endpoint:** Nimmt den Suchstring entgegen und steuert die Orchestrierung (Cache prüfen -> wenn Miss, dann Vektorsuche).


* 
**Embedding Service:** Da du `pgvector` nutzt, benötigt das Backend eine Möglichkeit, Text in mathematische Vektoren umzuwandeln. Für den lokalen Devcontainer bietet sich **Ollama** (mit einem kleinen Modell wie `all-minilm`) an, das als eigener Service im Container läuft. Die .NET-App spricht Ollama via HTTP an, um den Suchbegriff in einen Vektor zu transformieren.


* 
**Database Repository:** Nutzt Entity Framework Core (mit dem `Pgvector.EntityFrameworkCore`-Plugin) oder rohes Dapper/SQL, um die hochoptimierten Postgres-Abfragen auszuführen.



### 3. Datenbank-Schicht (PostgreSQL + Extensions)

Alles läuft in einer einzigen PostgreSQL-Instanz, die durch Extensions die Aufgaben von drei verschiedenen Datenbanksystemen übernimmt:

* **Relationale Tabellen:** Für Kernmetadaten (IDs, Timestamps, Quell-URLs zu StackOverflow).
* 
**`pgvector` Spalte:** Speichert die berechneten Embeddings (z. B. Vektoren mit 384 Dimensionen) der StackOverflow-Fragen/Titel für die semantische Ähnlichkeitssuche.


* **JSONB Spalte:** Speichert die flexiblen Nutzdaten (Antworten, Code-Schnipsel, Tags, Upvote-Zahlen), da StackOverflow-Daten stark verschachtelt sein können.
* 
**Key-Value / Cache (`hstore` oder dedizierte Cache-Tabelle):** Speichert die exakten Vektorergebnisse für die Top-100 häufigsten Suchanfragen, um die CPU beim erneuten Tippen zu entlasten.



---

## 📋 Detaillierte technische Anforderungen (Spezifikation)

### 1. Devcontainer & Infrastruktur (Container-Based & Dynamic)

* **Multi-Container Setup:** Deine `devcontainer.json` startet ein Docker-Compose-Netzwerk bestehend aus:
1. `.NET SDK App-Container` (Hier schreibst du deinen Code).
2. 
`PostgreSQL-Container` (Image mit vorinstalliertem `pgvector`).


3. `Ollama-Container` (Für die lokale Vektorgenerierung im Hintergrund).


* **Automatisches Seeding:** Beim ersten Start der DB wird ein SQL-Skript (oder eine .NET-Routine) ausgeführt, das ein bereitgestelltes Daten-Set (z. B. 1000 echte StackOverflow-Einträge aus einer JSON-Datei) einliest, die Vektoren via Ollama generiert und die DB befüllt.

### 2. Die PostgreSQL-Anforderungen (Advanced DB Stuff)

#### A. Die Such-Tabelle (`posts`)

```sql
CREATE TABLE dev_posts (
    id SERIAL PRIMARY KEY,
    title TEXT NOT NULL,
    source_url TEXT,
    metadata JSONB,              -- Speichert Code-Snippets, Tags, Autoren
    title_embedding vector(384)  -- pgvector Spalte (Dimension hängt vom Modell ab)
);

```

#### B. Die Such-Query (.NET zu Postgres)

Dein .NET-Repository muss eine Query absetzen, die den Kosinus-Abstand (`<=>`) nutzt, um die Relevanz zu berechnen. In SQL ausgedrückt:

```sql
SELECT id, title, metadata, (1 - (title_embedding <=> :search_vector)) AS relevance
FROM dev_posts
WHERE (1 - (title_embedding <=> :search_vector)) > 0.6  -- Schwellenwert für Relevanz
ORDER BY title_embedding <=> :search_vector
LIMIT 10;

```

#### C. Die Caching-Strategie

Bevor diese Vektor-Query ausgeführt wird, prüft dein .NET-Dienst eine Key-Value-Struktur in Postgres (z. B. via `JSONB` oder einer `cache`-Tabelle). Wenn der exakte Suchbegriff "C# Async Await" heute schon einmal gesucht wurde, wird das Ergebnis direkt aus dem Cache geladen.

### 3. Test-Driven Development (TDD) Anforderungen

* **Unit Tests:** Teste deine Blazor-Viewmodelle/-Komponenten mit *bUnit* und deine .NET-Service-Logik mit *XUnit*.
* 
**Integration Tests (Der Kern):** Du verwendest **Testcontainers for .NET**. Wenn deine Test-Suite läuft, startet .NET im Hintergrund temporär einen echten Postgres-Docker-Container, führt deine Migrationen aus, fügt drei Test-Datensätze ein ("EF Core Error", "Docker Setup", "Blazor State") und prüft, ob die Suche nach "Webseite aktualisiert nicht" den "Blazor State"-Eintrag zurückgibt.


* **Red-Green-Refactor:** Du schreibst die Tests, bevor du die Repositories implementierst.

### 4. Documentation as Code & Code Agents Test

* 
**Architektur-Doku:** Im Repository existiert ein Ordner `/docs` mit Markdown-Dateien. Hier wird genau dokumentiert, wie die StackOverflow-Daten in den Vektor konvertiert werden.


* 
**Dein KI-Experiment:** Da du hier fortgeschrittene Konzepte nutzt, dokumentierst du im Code oder in einer `AI-LOG.md`, wo dir die KI geholfen hat.


* *Herausforderung für dich:* Lass dir von der KI helfen, das EF Core Mapping für den `vector`-Datentyp korrekt aufzusetzen, wenn der Compiler streikt.
* Lass dir von der KI ein Bash- oder PowerShell-Skript schreiben, das vor jedem Git-Commit prüft, ob deine API-Dokumentation aktuell ist.



### 5. Gitlab CI/CD Pipeline

Deine `.gitlab-ci.yml` muss folgende Stages abbilden:

* **Build:** Kompilieren von Blazor und Web-API.
* 
**Test:** Ausführen der TDD-Tests. Da du Testcontainers nutzt, benötigt deine GitLab-Pipeline aktivierte Docker-in-Docker (DinD) Unterstützung, damit die Tests die temporäre Postgres-Datenbank starten können.


* 
**Linting/Doc-Check:** Ein automatisierter Schritt, der prüft, ob der Code den Formatierungsregeln entspricht und die Dokumentation fehlerfrei gebaut werden kann.



---

## 🚀 Dein Fahrplan für Sprint 1

Wenn du dieses System bauen möchtest, empfehle ich dir folgende Reihenfolge für die Umsetzung:

1. 
**Infrastruktur aufsetzen:** Erstelle die Docker-Compose-Struktur für den Devcontainer (Postgres + .NET).


2. **Das Daten-Setup:** Besorge dir ein kleines JSON-Dataset (z.B. von HuggingFace oder ein StackOverflow-Export) und schreibe den .NET-Seeding-Code, um die Daten sauber in die JSONB-Spalte von Postgres zu schreiben.
3. 
**Der erste TDD-Test:** Schreibe den fehlschlagenden Integrationstest für die Vektorsuche.


4. 
**Die DB-Magie:** Implementiere `pgvector` im Backend, um den Test grün zu machen.


5. **Die UI:** Baue die Blazor-Suchleiste, um das Ganze visuell erlebbar zu machen.

Das Projekt deckt exakt deine gesamte Wunschliste ab und skaliert wunderbar mit deinen Fähigkeiten. Bereit, das Repository für **Project CodeSearch** anzulegen?
