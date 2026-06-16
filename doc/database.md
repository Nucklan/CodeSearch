# Datenbank-Dokumentation: PostgreSQL + Extensions

Das Datenbanksystem ist das Herzstück des CodeSearch-Projekts. Durch die Verwendung einer einzigen PostgreSQL-Instanz in Kombination mit speziellen Extensions werden relationale Daten, Vektoren für semantische Suchen sowie unstrukturierte Dokumente (JSONB) effizient zusammengeführt und gecacht.

---

## 🛠️ PostgreSQL Extensions

Die Datenbank aktiviert beim Start drei wesentliche Erweiterungen (konfiguriert in [01_init_extensions.sql](file:///workspaces/CodeSearch/.devcontainer/init-scripts/01_init_extensions.sql)):

1. **`vector` (pgvector):** 
   - Ermöglicht das Speichern von hochdimensionalen Vektoren (Embeddings) und die Berechnung von Abständen (z. B. Kosinus-Ähnlichkeit) direkt in SQL.
2. **`pg_trgm` (Trigram):** 
   - Unterstützt Fuzzy-Suchen und effiziente Textähnlichkeitsabgleiche auf Basis von Trigrammen.
3. **`hstore`:** 
   - Bietet ein relationales Key-Value-Format innerhalb einer Spalte, nützlich für einfache Metadaten-Mappings.

---

## 📊 Tabellenstrukturen (Schemas)

Das physikalische Datenbankschema besteht aus zwei Haupttabellen.

### 1. Tabelle `dev_posts`
Speichert die importierten und generierten StackOverflow-Beiträge.

| Spalte | Datentyp | Beschreibung |
| :--- | :--- | :--- |
| `id` | `SERIAL` (INT) | Primärschlüssel (Auto-Inkrement). |
| `title` | `TEXT` | Titel des StackOverflow-Posts (Not Null). |
| `source_url` | `TEXT` | Link zum Original-Beitrag auf StackOverflow. |
| `metadata` | `JSONB` | Dokumentenspalte für flexible Nutzdaten (Details siehe unten). |
| `title_embedding` | `vector(384)` | Der 384-dimensionale Vektor des Titels (generiert via `all-minilm`). |

#### Struktur des JSONB-Feldes `metadata`:
```json
{
  "author": "username",
  "upvotes": 142,
  "tags": ["c#", "async-await", "help"],
  "code_snippets": [
    "public async Task ExecuteAsync() { ... }"
  ],
  "answers": [
    "To properly use async/await in C#, ensure..."
  ]
}
```

---

### 2. Tabelle `search_cache`
Dient als Key-Value-Cache für Suchanfragen, um wiederholte Berechnungen und API-Aufrufe an Ollama zu vermeiden.

| Spalte | Datentyp | Beschreibung |
| :--- | :--- | :--- |
| `query_key` | `TEXT` | Primärschlüssel. Enthält den normalisierten, bereinigten Suchbegriff. |
| `cached_results_json` | `JSONB` | Das serialisierte Array von Suchergebnissen (Top 10 Treffer). |
| `created_at` | `TIMESTAMP` | Zeitstempel der Erstellung. Standardwert: `CURRENT_TIMESTAMP`. |

---

## 📐 Mathematische Funktionsweise & SQL-Queries

### Vektorabstands-Berechnung (Kosinus-Ähnlichkeit)
Das System nutzt den **Kosinus-Abstand** (`<=>`), um die semantische Ähnlichkeit zwischen dem Suchbegriff und dem gespeicherten Titel zu bestimmen. 
- Der Kosinus-Abstand bewegt sich zwischen `0.0` (identische Ausrichtung) und `2.0` (entgegengesetzte Ausrichtung).
- Die Kosinus-Ähnlichkeit berechnet sich aus `1.0 - Kosinus-Abstand`.
- Für die Darstellung in Prozent multipliziert das System den Wert mit `100.0`.

#### Die generierte SQL-Abfrage (Äquivalent zu Entity Framework):
```sql
SELECT 
    id, 
    title, 
    source_url, 
    metadata, 
    (1.0 - (title_embedding <=> :query_vector)) * 100.0 AS relevance
FROM dev_posts
WHERE (1.0 - (title_embedding <=> :query_vector)) > 0.60
ORDER BY title_embedding <=> :query_vector
LIMIT 10;
```

> [!IMPORTANT]
> - Der Schwellenwert (**Threshold**) für relevante Treffer liegt bei **60.0%** (`> 0.60`). Ergebnisse mit geringerer Relevanz werden ausgeblendet, um Rauschen zu vermeiden.
> - Der Operator `<=>` berechnet den Kosinus-Abstand. Ein HNSW-Index kann diesen Suchprozess bei größeren Datenmengen zusätzlich beschleunigen (z. B. `CREATE INDEX ON dev_posts USING hnsw (title_embedding vector_cosine_ops);`).

---

## 🔄 Lifecycle der Daten

- **Datenbank-Seeding:** Bei leerer Tabelle `dev_posts` liest der Dienst [SearchService](file:///workspaces/CodeSearch/Services/SearchService.cs) die Daten ein, zieht die Embeddings über Ollama und schreibt sie mit `SaveChangesAsync()` in die Datenbank.
- **Cache-Invalidierung:** Um Speicherplatz freizugeben und veraltete Zustände zu löschen, wird die Tabelle `search_cache` bei jedem Neustart der App über ein rohes SQL-Kommando (`TRUNCATE TABLE search_cache;`) vollständig geleert.
- **Fallback-Textsuche:** Falls der Ollama-Container nicht läuft, führt das System eine herkömmliche SQL-Suche mit dem `ILIKE`-Operator durch:
  ```sql
  SELECT id, title, source_url, metadata 
  FROM dev_posts 
  WHERE title ILIKE '%suchbegriff%' 
  LIMIT 10;
  ```
  Hierbei wird allen zurückgegebenen Ergebnissen eine statische Relevanz von **80%** zugewiesen.
