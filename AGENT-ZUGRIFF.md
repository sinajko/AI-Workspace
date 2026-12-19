# Zugriff für weitere SINJAI-Agenten

Dieses Repository ist privat. Ein Link allein erteilt keinen Zugriff.

## Claude
1. In GitHub die Einstellungen der installierten Claude-GitHub-App öffnen.
2. Prüfen, ob sinajko/Ai-Workspace für diese App freigegeben ist.
3. In Claude die GitHub-Verbindung autorisieren bzw. aktualisieren.
4. Lesetest durchführen: AGENTS.md und STATUS.md öffnen.
5. Schreibzugriff separat testen, bevor Änderungen als übernommen gelten.

## ChatGPT
1. Die GitHub-App in ChatGPT verbinden.
2. Mit dem GitHub-Konto sinajko autorisieren.
3. Das private Repository Ai-Workspace für die Verbindung freigeben.
4. Lese- und Schreibzugriff testen.

## Lokaler Ollama-Agent
- Repository lokal mit Git klonen und als Dokumentationsquelle verwenden.
- Änderungen nur nach expliziter Konfiguration und Freigabe zurückpushen.
- Für GitHub-Zugriff lokalen Credential Manager oder kurzlebige, minimal berechtigte Zugangsdaten verwenden.
- Tokens niemals in Quellcode, Markdown, .env im Repository oder Git-Historie ablegen.

## Gemeinsame Regeln
- Alle Agenten lesen zuerst AGENTS.md, USER.md und STATUS.md.
- Vor Änderungen aktuellen Branch und Dateistand prüfen.
- Bestehende Dateien nicht blind überschreiben.
- Jede Änderung mit aussagekräftiger Commit-Nachricht speichern.
- Ein privates Repository ist nur für Agenten zugänglich, deren GitHub-Verbindung ausdrücklich autorisiert wurde.
- Diese Anleitung erteilt selbst keine Berechtigung und kann keine Anmeldung im Namen des Nutzers durchführen.
