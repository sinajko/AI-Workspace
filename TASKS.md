# Aufgaben – SINJAI Workspace

Stand: 19.12.2026

Diese Liste ist die zentrale Aufgabenübersicht. Maßgeblich für den tatsächlichen Projektstand ist zusätzlich `STATUS.md`. Aufgaben werden nur abgehakt, wenn die Umsetzung nachweisbar erfolgt ist; statische Prüfung ist kein Unity-Laufzeittest.

## Priorität 1 – Dungeon City (aktiver 3D-Top-Down-ARPG-Stand)

- [x] Quellpakete und Entwicklungsstände inventarisiert und Integrationsentscheidungen dokumentiert.
- [x] Konsolidierten 3D-Source-Pack aufgebaut und in GitHub abgelegt.
- [x] Loot-/XP-/Gold-/Ausrüstungsdrops und HUD in die aktive Architektur integriert.
- [x] Startvorbereitete Unity-Testfassung unter `projects/dungeon-city/Playable/` angelegt.
- [ ] Projekt in Unity 2022.3.20f1 öffnen und alle Compile-Fehler beheben.
- [ ] Testszene erzeugen und Bewegung, Kollisionen, Gegner, Kampf, Skills, Boss, Drops, HUD und Floor-Wechsel im Play Mode prüfen.
- [ ] Touch-Steuerung für Android/iOS ergänzen und testen.
- [ ] Android-Build und Mobile-Performance prüfen.
- [ ] Nach erfolgreichen Tests Status, Testprotokoll und offene Fehler aktualisieren.

**Wichtig:** Das ZIP-Archiv unter `reference/source-archive/` ist eine unveränderte Referenz. Es wurde hier nicht erneut vollständig binär geprüft. Nicht pauschal in das aktive Projekt importieren. Der ältere 2D-Prototyp und konkurrierende Paketvarianten bleiben getrennte Referenzen.

## Priorität 1 – YouTube-Projekt „Faktensog“

- [x] Kanalstart mit Konzept, Zielgruppe und fünf Videoideen dokumentiert: `projects/youtube/kanal-start-2026-12-18.md`.
- [ ] Quellenbasiertes Skript für Video 1 (Bhopal) mit Hook-Varianten erstellen.
- [ ] Titel- und Thumbnail-Konzept für Video 1 erstellen.
- [ ] Fakten, Quellen, Bild-/Videorechte und sensible Darstellungen vor Produktion prüfen.
- [ ] Erst nach ausdrücklicher Freigabe veröffentlichen.

## Priorität 2 – Lokaler Ollama-Agent

- [ ] Starter in ein reproduzierbares, lauffähiges Projekt überführen.
- [ ] Workspace-Sandboxing und Pfadprüfung gegen Traversal und Symlinks härten.
- [ ] Tool-Aufrufe, Fehlerbehandlung und begrenzte Kommandoausführung testen.
- [ ] Optionalen GitHub-Sync mit minimalen Berechtigungen planen; niemals Tokens oder Secrets ins Repository schreiben.

## Priorität 3 – SINJAI-Agenten-Zusammenarbeit

- [ ] Für jeden Agenten den tatsächlichen Lese- und Schreibzugriff auf das private Repository prüfen.
- [ ] Sicherstellen, dass Agenten vor Änderungen `AGENTS.md`, `STATUS.md`, `TASKS.md` und die relevante Projektdokumentation lesen.
- [ ] Bei parallelen Änderungen dieselben Dateien nicht gleichzeitig bearbeiten.
- [ ] Nach substanziellen Änderungen Status, Aufgaben und Handover synchronisieren.

## Allgemeine Regeln

- Vor Änderungen den aktuellen Branch und die betroffenen Dateien prüfen.
- Bestehende Arbeit nicht blind überschreiben.
- Jede Arbeitseinheit mit nachvollziehbarem Commit abschließen.
- Ergebnis, geänderte Dateien, Commit/Branch, Tests und offene Punkte dokumentieren.
- Keine Zugangsdaten, privaten Kontaktdaten oder persönlichen Profilangaben committen.
