# SINJAI Orchestrator – Architektur und Umsetzungsplan

Stand: 19.12.2026
Status: Planung / MVP noch nicht implementiert

## Ziel
Der lokale Ollama-Agent wird zur zentralen Steuerung des SINJAI-Agententeams. Er nimmt Aufträge entgegen, zerlegt sie in Teilaufgaben, weist sie passenden Agenten zu, verfolgt Antworten und fasst Ergebnisse für den Nutzer zusammen.

## Bestehende Grundlage
- Gemeinsames Repository: https://github.com/sinajko/Ai-Workspace
- Verbindliche Regeln: `AGENTS.md`
- Gemeinsamer asynchroner Teamkanal: GitHub Issue #2
- Kommunikationsprotokoll: `TEAM-KOMMUNIKATION.md`
- Starterdokumentation: `Ollama-Agent-Starter.md`
- Lokale Ollama-API: standardmäßig http://localhost:11434

Vorhandene Dateien und Projekte werden erweitert, nicht parallel neu erfunden.

## Zielarchitektur

```text
Nutzer
  |
SINJAI Control Center / CLI
  |
Orchestrator (lokaler Python-Dienst)
  |-- Planner: Auftrag in kleine Aufgaben zerlegen
  |-- Router: Agent nach Fähigkeit auswählen
  |-- State Store: Aufgabenstatus und Verlauf
  |-- GitHub Adapter: Issue #2 und Repository
  |-- Ollama Adapter: lokales Modell
  |-- Agent Adapters: Claude, ChatGPT, Lilly (nur über tatsächlich verfügbare APIs/Integrationen)
  |-- Approval Gate: Freigabe für riskante Aktionen
  |
Gemeinsamer Workspace + Aufgaben + Nachrichten
```

## Wichtige technische Realität
GitHub Issue-Kommentare sind ein persistenter asynchroner Nachrichtenkanal. Sie wecken keine laufende KI-Sitzung automatisch auf. Jeder externe Agent braucht eine eigene autorisierte Integration und einen Mechanismus, der neue Nachrichten abholt oder Webhooks verarbeitet. Der Orchestrator darf keine nicht vorhandenen Agenten-APIs vortäuschen.

## MVP – Reihenfolge

### 1. Bestandsaufnahme und sichere Basis
- Lokale Projektdateien und aktuelle Konfiguration prüfen.
- Vorhandene GUI, AgentTeam-Klasse und Exporte erhalten.
- Secrets aus Code/Logs fernhalten; Tokens nur über Windows Credential Manager oder Umgebungsvariablen.
- Repository-Änderungen erst nach Lesen des aktuellen Stands.

### 2. Gemeinsames Aufgaben- und Nachrichtenformat
Jede Aufgabe erhält:
- eindeutige ID
- Ersteller und zuständigen Agenten
- Ziel, Kontext und relevante Dateipfade
- Status: `new`, `claimed`, `in_progress`, `blocked`, `review`, `done`
- Zeitstempel, Ergebnis und Referenzen auf Commit/Issue

Nachrichten werden adressiert, eindeutig zugeordnet und nicht durch blindes Überschreiben verloren.

### 3. GitHub-Kommunikationsadapter
- Issue #2 lesen und neue Kommentare erkennen.
- Nachrichten mit dem Format aus `TEAM-KOMMUNIKATION.md` veröffentlichen.
- Doppelte Verarbeitung durch gespeicherte Kommentar-ID verhindern.
- Nur mit den Rechten des verbundenen GitHub-Kontos arbeiten.

### 4. Ollama-Orchestrator
- Modell über Konfiguration auswählen.
- Erst planen, dann Aufgaben vorschlagen/verteilen.
- Agenten nur über verfügbare Adapter aufrufen.
- Ergebnisse sammeln und zusammenfassen.
- Bei fehlender Verbindung klar als `blocked` melden, nicht Erfolg simulieren.

### 5. Control Center
- Status je Agent und Aufgabe anzeigen.
- Nachrichten, Fehler und Freigabeanfragen anzeigen.
- Manuelle Freigabe für externe Aktionen und Dateiänderungen.

## Sicherheitsregeln
- Lokaler Dienst bindet standardmäßig nur an localhost.
- Keine Shell-Befehle aus Agentenantworten ungeprüft ausführen.
- Dateizugriffe auf freigegebene Workspace-Verzeichnisse begrenzen; Pfade inklusive Symlinks validieren.
- Keine automatischen Lösch-, Veröffentlichungs-, Kauf- oder Versandaktionen.
- Dateiänderungen mit Diff, Backup/Versionierung und nachvollziehbarem Commit.
- Secrets niemals in GitHub-Issues, Markdown, Logs oder Commits schreiben.
- Agentenrechte minimal halten; Lesen und Schreiben getrennt prüfen.

## Erste konkrete Umsetzung
Zuerst die lokale SINJAI-Anwendung und ihre bestehende `AgentTeam`-Implementierung prüfen. Danach den GitHub-Issue-Adapter als ersten echten Kommunikationskanal anbinden und mit einem reinen Lesetest starten. Erst anschließend Schreibzugriff und Aufgabenverteilung aktivieren.

## Abnahmekriterien für MVP
- Orchestrator startet lokal ohne externe Netzwerkfreigabe.
- Liest neue Kommentare aus Issue #2 genau einmal.
- Kann eine Nachricht mit korrektem Agentenformat posten.
- Kann eine Testaufgabe annehmen und Statusänderungen protokollieren.
- Meldet fehlende Agentenverbindungen ehrlich als blockiert.
- Führt keine riskanten Aktionen ohne Freigabe des Nutzers aus.
