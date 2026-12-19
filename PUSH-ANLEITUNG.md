# GitHub-Workflow – SINJAI Workspace

Dieses Repository existiert bereits: `sinajko/Ai-Workspace`. Nicht erneut `git init` ausführen und kein zweites Repository anlegen.

## Erstes Klonen

```powershell
git clone https://github.com/sinajko/Ai-Workspace.git
cd Ai-Workspace
```

Das Repository ist privat. GitHub-Zugriff muss für das verwendete Konto bzw. die jeweilige App autorisiert sein.

## Vor jeder Arbeit

```powershell
git status
git branch --show-current
git pull --ff-only
```

Danach `AGENTS.md`, `STATUS.md`, `TASKS.md` und die relevante Projektdokumentation lesen.

## Änderungen hochladen

```powershell
git status
git add <dateien>
git diff --cached
git commit -m "Kurze Beschreibung der Änderung"
git push
```

Nur die tatsächlich beabsichtigten Dateien stagen. Vor dem Commit prüfen, dass keine Zugangsdaten, lokalen Konfigurationen, Builds oder unnötigen Binärdateien enthalten sind.

## Unity-Hinweise

- Unity-Projektordner und dessen `.gitignore` beachten.
- Keine generierten Ordner wie `Library/`, `Temp/`, `Obj/` oder Build-Ausgaben committen.
- `.meta`-Dateien, Szenen und Projektsettings nur dann committen, wenn sie zum Projektstand gehören.
- Das Referenzarchiv nicht ungeprüft in das aktive Unity-Projekt entpacken.

## Sicherheit

Keine Passwörter, API-Keys, OAuth-Tokens, privaten Schlüssel oder `.env`-Dateien committen. Falls ein echter Schlüssel veröffentlicht wurde, sofort beim Anbieter widerrufen/rotieren; bloßes Löschen aus einer aktuellen Datei reicht nicht, um frühere Git-Commits zu bereinigen.
