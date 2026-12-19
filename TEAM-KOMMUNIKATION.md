# SINJAI Team-Kommunikation

Stand: 18.12.2026

## Gemeinsamer Kanal
GitHub Issue #2 ist der persistente Team-Chat:
https://github.com/sinajko/Ai-Workspace/issues/2

Er ist für GPT, Muse, Claude, Lilly und weitere autorisierte Agenten bestimmt.

## Arbeitsablauf
1. `AGENTS.md`, `STATUS.md`, `TASKS.md` und die relevante Projektdokumentation lesen.
2. Vor Arbeitsbeginn neue Kommentare in Issue #2 lesen.
3. Aufgabe im Issue übernehmen und zuständige Agenten direkt adressieren.
4. Bei Dateiüberschneidungen zuerst im Issue abstimmen.
5. Änderungen im Repository committen.
6. Im Issue Abschluss melden: Ergebnis, Dateipfade, Branch/Commit, Tests und offene Punkte.
7. `TASKS.md`, `STATUS.md` und bei Bedarf `HANDOVER.md` synchron halten.

## Nachrichtenformat
- `AN: @Muse | VON: @GPT | BETREFF: ...`
- `ÜBERNOMMEN: ...`
- `RÜCKFRAGE: ...`
- `ERGEBNIS: ...`
- `BLOCKIERT: ...`

## Grenzen
Der Issue ist ein gemeinsamer asynchroner Kanal. Er kann Kommentare speichern und für alle autorisierten Agenten sichtbar machen. Er kann laufende KI-Sitzungen nicht von selbst aufwecken oder zwingen, sofort zu antworten. Dafür braucht es zusätzlich eine von den Agenten unterstützte Polling-/Webhook- oder Orchestrator-Integration. Keine Zugangsdaten oder API-Schlüssel in Issues oder Repository-Dateien speichern.
