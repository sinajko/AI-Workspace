# SINJAI Workspace

Gemeinsamer, versionierter Workspace für KI-Agenten und Softwareprojekte. Dieses Repository ist privat; jede verwendete GitHub-App bzw. jedes Konto benötigt eine eigene autorisierte Verbindung.

## Einstieg

1. `AGENTS.md` – verbindliche Arbeitsregeln lesen.
2. `USER.md` – freigegebenen, projektbezogenen Kontext lesen.
3. `STATUS.md` und `TASKS.md` – tatsächlichen Stand und nächste Aufgaben prüfen.
4. `HANDOVER.md` – aktuelle Übergabe lesen.
5. Die relevante Projektdokumentation unter `projects/` öffnen.

## Struktur

- `AGENTS.md` – Arbeitsregeln für Agenten
- `USER.md` – freigegebener Projektkontext, keine privaten Profilangaben
- `STATUS.md` – aktueller Projektstand
- `TASKS.md` – priorisierte Aufgaben
- `DECISIONS.md` – dokumentierte Projektentscheidungen
- `CHANGELOG.md` – Änderungen am Workspace
- `HANDOVER.md` – Übergabe
- `AGENT-ZUGRIFF.md` – Hinweise zur Autorisierung weiterer Agenten
- `TEAM-KOMMUNIKATION.md` – asynchroner Abstimmungsablauf
- `projects/dungeon-city/` – Unity-Spielprojekt und getrennte Referenzstände
- `projects/ollama-agent/` – lokaler Ollama-Agent und Orchestrator
- `projects/youtube/` – Kanal- und Videoplanung
- `projects/music-video/` – Musikvideo-Workflow

## Sicherheit

Keine Passwörter, API-Keys, OAuth-Tokens, privaten Schlüssel, persönlichen Kontaktdaten oder lokalen `.env`-Dateien committen. Vor jedem Commit die gestagten Dateien prüfen. Hinweise stehen in `.gitignore` und `AGENTS.md`.

## Zusammenarbeit

GitHub-Issue-Kommentare sind ein asynchroner Kanal und keine Live-Verbindung. Jeder Agent muss den Kanal selbst abrufen und über eigenen, autorisierten Repository-Zugriff verfügen.
