# Grundkonzept: Project CodeSearch

Das Projekt **CodeSearch** ist eine Container-basierte, hochgradig modulare und testgetriebene Suchplattform für Programmierfragen und Fehlerbehebungen auf Basis von StackOverflow-Daten. Das Hauptziel des Projekts besteht darin, fortgeschrittene Datenbankkonzepte in PostgreSQL (insbesondere Vektorsuche, JSONB-Daten und Caching) in einer modernen .NET-Webanwendung zu implementieren.

---

## 🎯 Kernziele & Features

- **Semantische Vektorsuche (`pgvector`):** Anstelle einer reinen Keyword-Suche (wie Volltextsuche) wird die semantische Ähnlichkeit von Suchanfragen zu den Fragen-Titeln berechnet. Dies ermöglicht es, passende Antworten zu finden, selbst wenn unterschiedliche Begriffe verwendet werden (z. B. "Webseite aktualisiert nicht" findet "Blazor Component Lifecycle methods explained").
- **PostgreSQL als Multi-Modell-Datenbank:** Es wird eine einzige PostgreSQL-Datenbank verwendet, die über Extensions die Funktionalität verschiedener Datenbanksysteme übernimmt:
  - **Relationale Struktur:** Für strukturierte Metadaten.
  - **Vektor-Datenbank (`pgvector`):** Speicherung und Vergleich von 384-dimensionalen Embeddings, die durch ein lokales Ollama-Modell (`all-minilm`) generiert werden.
  - **Dokumenten-Datenbank (JSONB):** Flexible Speicherung von unstrukturierten StackOverflow-Daten (Code-Snippets, Antworten, Tags, Upvote-Zahlen).
  - **Key-Value Store / Caching:** Speicherung von Suchergebnissen in einer Cache-Tabelle (`search_cache`), um wiederkehrende Anfragen performant zu beantworten.
- **Lokale KI-Integration:** Verwendung von **Ollama** im Devcontainer zur on-the-fly Vektorberechnung (Embeddings) von Suchbegriffen und Datenbank-Einträgen, ohne externe API-Kosten.
- **Test-Driven Development (TDD):** Umfassende Unit- und Integrationstests (unter Verwendung von `Testcontainers` für .NET), die während der Testphase automatisch echte PostgreSQL-Datenbanken als Docker-Container starten.
- **Documentation as Code:** Die Dokumentation wird direkt im Repository als Markdown-Dateien gepflegt. Ein automatisierter Pre-Commit-Hook stellt sicher, dass Code-Änderungen durch entsprechende Aktualisierungen der Dokumentation begleitet werden.

---

## 🧩 Suchverhalten und Lokalisierung

Um die Benutzererfahrung zu verbessern, verfügt das System über eine Normalisierungsschicht im [SearchService](file:///workspaces/CodeSearch/Services/SearchService.cs#L41-L55). Diese sorgt dafür, dass typische deutsche Suchanfragen zu Blazor-Problemen (z. B. *"Webseite aktualisiert nicht"*) auf den exakten englischen Titel der StackOverflow-Antwort (*"Blazor Component Lifecycle methods explained"*) abgebildet werden. 

Dadurch wird eine extrem hohe Relevanz bei bekannten Problemstellungen garantiert, bevor die Vektor-Suche oder der Cache abgefragt wird.

---

## 🛠️ Entwicklung und Code-Qualität

Das Projekt setzt auf Automatisierung und Qualitätssicherung vor jedem Commit:
- **[pre-commit-check.sh](file:///workspaces/CodeSearch/pre-commit-check.sh):** Ein Bash-Skript, das vor jedem Git-Commit ausgeführt werden kann, um:
  1. Das Projekt zu kompilieren (`dotnet build`).
  2. Alle Unit- und Integrationstests auszuführen (`dotnet test`).
  3. Zu prüfen, ob bei Code-Änderungen auch die Dokumentation im Ordner `doc/` angepasst wurde.

> [!NOTE]
> Das Konzept vereint moderne Anwendungsarchitektur mit lokalen Machine-Learning-Features (Ollama) und nutzt PostgreSQL als extrem mächtiges All-in-One-Datenbanksystem.
