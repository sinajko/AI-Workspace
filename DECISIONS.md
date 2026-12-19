# Entscheidungen – SINJAI Workspace

## 2026-12-17 – Gemeinsames Repository als zentrale Quelle
**Entscheidung:** sinajko/Ai-Workspace ist die gemeinsame, versionierte Quelle für Regeln, Nutzerkontext, Projektstände, Aufgaben und Übergaben aller SINJAI-Agenten.

**Begründung:** Chat-Kontext ist zwischen ChatGPT, Claude und lokalen Agenten nicht automatisch identisch. Dokumentierte Dateien und Commits ermöglichen einen nachvollziehbaren gemeinsamen Stand.

**Folgen:** Alle Agenten lesen AGENTS.md und USER.md vor der Arbeit. Projektinformationen liegen unter projects/. Neue dauerhafte Ergebnisse werden als Dateien committed. Private Repository-Zugriffe müssen pro Agent/App ausdrücklich autorisiert werden.

## 2026-12-17 – Zugangsdaten bleiben außerhalb des Repositories
**Entscheidung:** Keine API-Keys, Passwörter, OAuth-Tokens, privaten Schlüssel oder .env-Dateien committen.
**Folgen:** Agenten nutzen lokale Umgebungsvariablen oder einen geeigneten Secret Store. Dokumentation enthält ausschließlich Platzhalter.
