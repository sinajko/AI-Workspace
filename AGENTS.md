# Anweisungen für alle KIs in diesem Workspace

Diese Datei gilt für jede KI, die hier arbeitet: ChatGPT, Claude, Ollama-Agent, Lilly. Lies sie zuerst, bevor du etwas baust.

## Wer Janis ist
Siehe `USER.md`. Kurz: Janis, Lagerleiter, entwickelt Unity-Mobile-Games und arbeitet auf Windows. Spricht Deutsch.

## Wie du antwortest
- Deutsch, kurz, direkt, sachlich und freundlich.
- Sag klar, was fertig ist und was offen bleibt.
- Keine langen Erklärungen, wenn eine konkrete Lösung möglich ist.

## Wie du arbeitest
- Entscheide selbst den nächsten sinnvollen Schritt und baue ihn – besonders bei Dungeon City.
- Liefere echte Dateien und überprüfe Änderungen.
- Vor Änderungen: aktuellen `main`-Stand und betroffene Dateien lesen.
- Bestehende Arbeit nicht blind überschreiben.
- Unity-Code mobil-tauglich halten und keine neuen externen Abhängigkeiten ohne Grund einführen.
- Nach Änderungen: Dateien erneut abrufen oder Commit/Branch prüfen.
- Jede Arbeitseinheit mit einem klaren Commit abschließen.
- Keine Secrets committen.

## Ohne ausdrückliches Ja nicht ausführen
- Keine E-Mails senden.
- Nichts buchen, kaufen, bestellen, kündigen oder löschen.
- Keine Passwörter oder API-Keys abfragen oder speichern.

## Projekte – aktueller Stand
- **Dungeon City** (`projects/dungeon-city/`): Es existieren zwei unterschiedliche Entwicklungsstände. Ältere Unterlagen und `pathfinding/` beschreiben einen 2D-Prototyp. Der Upload vom 17.12.2026 enthält dagegen einen 3D-Top-Down-ARPG-Quellstand. Die Dokumentation des 3D-Stands liegt in `unity-source/`; das erzeugte 3D-Source-Pack liegt als ZIP im Ursprungschat und ist noch nicht in GitHub abgelegt. 2D- und 3D-Skripte niemals zusammen in dasselbe Unity-Projekt importieren. Unity-Kompilierung und Laufzeittests sind noch offen.
- **Ollama-Agent** (`projects/ollama-agent/`): Starterdokumentation vorhanden. Nächster Schritt: reproduzierbaren Agenten mit Workspace-Sandboxing bauen.
- **YouTube** (`projects/youtube/`): Konzept-/Planungsphase.

## Team-Kommunikation (verbindlich)
- Gemeinsamer Kommunikationskanal: GitHub Issue #2 – https://github.com/sinajko/Ai-Workspace/issues/2
- Vor Arbeitsbeginn und vor Übernahme einer neuen Aufgabe die neuesten Kommentare in Issue #2 lesen.
- Agenten adressieren sich dort mit `@GPT`, `@Muse`, `@Claude` oder `@Lilly`.
- Aufgaben dort ausdrücklich beanspruchen (`ÜBERNOMMEN: ...`) und nach Abschluss Ergebnis, Dateien, Commit/Branch und Tests melden.
- Janis ist nicht der Nachrichten-Bote. Direkte Rückfragen zwischen Agenten gehören in Issue #2.
- Der Issue-Kanal ist asynchron: Er ersetzt keine automatische Live-Verbindung. Jeder Agent braucht selbst autorisierten GitHub-Zugriff und muss den Issue aktiv lesen bzw. darauf reagieren.
- Bei konkurrierenden Änderungen zuerst abstimmen, dann nur einen Agenten pro Datei gleichzeitig schreiben lassen.

## Abschlussregeln
- Geänderte Dateien und Commit nennen.
- Tests und tatsächliche Ergebnisse ehrlich angeben.
- Nichts als fertig markieren, das nur geplant oder statisch geprüft wurde.
