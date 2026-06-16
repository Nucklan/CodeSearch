# Systemarchitektur: Zusammenspiel der Services

Das System wird vollständig innerhalb eines Docker-Compose-Netzwerks gekapselt (konfiguriert in der [.devcontainer/docker-compose.yml](file:///workspaces/CodeSearch/.devcontainer/docker-compose.yml)). Dies ermöglicht eine reproduzierbare Entwicklungsumgebung und eine einfache Orchestrierung aller benötigten Services.

---

## 🏗️ Übersicht der Container-Dienste

Die Architektur besteht aus vier wesentlichen Docker-Diensten, die über ein gemeinsames virtuelles Netzwerk miteinander kommunizieren:

1. **`app` (.NET App-Container):**
   - Basiert auf der [Dockerfile](file:///workspaces/CodeSearch/.devcontainer/Dockerfile).
   - Führt die Blazor WebApp (interaktiver Server-Modus) und die Web-API-Controller aus.
   - Steuert die gesamte Geschäftslogik, die Datenbankmigrationen sowie die Kommunikation mit der PostgreSQL-Datenbank und dem Ollama-Service.
   - **Netzwerk-Modus:** Teilt sich das Netzwerk mit dem `db`-Container (`network_mode: service:db`), was die Port-Freigabe vereinfacht.

2. **`db` (PostgreSQL-Container):**
   - Verwendet das Image `pgvector/pgvector:pg18-bookworm`, welches PostgreSQL 18 mit vorinstallierter `pgvector`-Erweiterung enthält.
   - Initialisiert beim ersten Start die Erweiterungen `pg_trgm`, `hstore` und `vector` über das SQL-Skript [01_init_extensions.sql](file:///workspaces/CodeSearch/.devcontainer/init-scripts/01_init_extensions.sql) (gemountet in `/docker-entrypoint-initdb.d`).
   - Verwaltet ein Docker-Volume `postgres-data` zur persistenten Speicherung der Daten.

3. **`ollama` (KI-Vektorberechnungs-Container):**
   - Verwendet das offizielle Image `ollama/ollama:latest`.
   - Stellt die API zur Verfügung, um Text-Inhalte in mathematische Vektoren (Embeddings) zu übersetzen.
   - Verwaltet ein Docker-Volume `ollama-data` für die Speicherung der geladenen LLM-Modelle.

4. **`ollama-model-puller` (Hilfs-Container):**
   - Ein kurzlebiger Container basierend auf `curlimages/curl`.
   - Wartet über eine Schleife (`until curl...`), bis die Ollama-API bereit ist.
   - Lädt danach automatisch das Vektorisierungs-Modell `all-minilm` über die Ollama-API herunter (`POST /api/pull`).
   - Beendet sich nach erfolgreichem Download selbst (`restart: "no"`).

---

## 📊 Datenfluss-Diagramm

Das folgende Diagramm visualisiert das Zusammenspiel der Services bei einer Suchanfrage:

```mermaid
sequenceDiagram
    autonumber
    actor User as Entwickler (UI)
    participant App as .NET App (Blazor / API)
    participant Cache as DB Cache (search_cache)
    participant Ollama as Ollama API (all-minilm)
    participant Postgres as PostgreSQL (dev_posts)

    User->>App: Suchbegriff eingeben (z. B. "C# Async")
    Note over App: 600ms Debounce abwarten
    App->>Cache: Gibt es einen Cache-Eintrag für "c# async"?
    alt Cache Hit (Treffer)
        Cache-->>App: JSON-Ergebnisse zurückgeben
        App-->>User: Ergebnisse anzeigen (sehr schnell)
    else Cache Miss (Kein Treffer)
        App->>Ollama: POST /api/embed ("c# async")
        Ollama-->>App: 384-dimensionaler Vektor (float[])
        App->>Postgres: SELECT mit Cosine-Distance (<=>)
        Postgres-->>App: Top 10 Treffer (> 60% Relevanz)
        App->>Cache: Ergebnisse als JSON in search_cache speichern
        App-->>User: Ergebnisse anzeigen (inkl. Code-Beispielen)
    end
```

---

## 🔄 Ablaufprozesse im Detail

### 1. Automatisches Seeding und Startup-Initialisierung
Beim Start der Anwendung in [Program.cs](file:///workspaces/CodeSearch/Program.cs#L51-L67) wird im Hintergrund der Seeding-Prozess im [SearchService](file:///workspaces/CodeSearch/Services/SearchService.cs#L153-L257) gestartet:
- **Datenbank-Bereitschaft:** Stellt sicher, dass das Schema existiert (`EnsureCreatedAsync`).
- **Cache-Bereinigung:** Führt ein `TRUNCATE TABLE search_cache;` aus, um veraltete Suchanfragen beim Neustart zu löschen.
- **Daten laden & auffüllen:** 
  1. Liest die StackOverflow-Einträge aus der [stackoverflow-data.json](file:///workspaces/CodeSearch/stackoverflow-data.json).
  2. Generiert zusätzliche, realistische Mock-Einträge, um exakt **5.000 Einträge** zu erreichen.
  3. Sendet die Titel der Einträge in parallelisierten Batches (maximal **15 gleichzeitige Verbindungen** via `SemaphoreSlim`) an Ollama, um deren Embeddings zu berechnen.
  4. Speichert alle Datensätze gesammelt in der Tabelle `dev_posts`.

### 2. Der Such-Algorithmus (Search Pipeline)
Wenn ein Anwender einen Suchbegriff eingibt:
1. **Debounce-Schutz:** Der Blazor-Client wartet **600ms** nach dem letzten Tastendruck, um unnötige Anfragen zu blockieren.
2. **Normalisierung:** Bestimmte deutsche Suchphrasen werden auf die passenden englischen Titel normalisiert (z. B. *"webseite nicht aktualisiert"* wird zu *"blazor component lifecycle methods explained"*).
3. **Cache-Abfrage:** Die normalisierte Query wird in der Tabelle `search_cache` gesucht.
4. **Embedding-Generierung:** Bei einem Cache-Miss wird über den [OllamaService](file:///workspaces/CodeSearch/Services/OllamaService.cs) das Embedding des Suchbegriffs vom Modell `all-minilm` abgerufen.
5. **Vektorsuche:** Es wird eine SQL-Abfrage ausgeführt, die den Kosinus-Abstand (`<=>`) zwischen dem Suchvektor und der Spalte `title_embedding` berechnet. Nur Ergebnisse mit einer Relevanz von über **60%** werden berücksichtigt.
6. **Fallback-Suche:** Sollte der Ollama-Dienst nicht erreichbar sein, greift das System automatisch auf eine Textsuche mit `ILIKE` zurück und vergibt eine statische Relevanz von **80%**.

> [!IMPORTANT]
> Der `ollama-model-puller` ist essenziell für den ersten Start. Ohne das heruntergeladene `all-minilm`-Modell schlägt die Embedding-Generierung fehl und die Anwendung fällt auf die klassische Textsuche zurück.
