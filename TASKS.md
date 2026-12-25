# Aufgaben – SINJAI Workspace

Stand: 25.12.2026

Es gibt nur eine aktive Aufgabe. Alles andere ist pausiert, bis diese Aufgabe abgehakt ist. Maßgeblich für den Projektstand ist zusätzlich `STATUS.md`.

## Die eine Aufgabe – Dungeon City in Unity testen

- [x] `projects/dungeon-city/Playable/` auf dem Windows-PC in Unity 2022.3.20f1 öffnen, kompilieren und im Play Mode testen. Play-Test am 25.12.2026 bestanden ("Es funktioniert", kein Fehler in der Console).

Schritte:
1. Playable-Ordner in Unity 2022.3.20f1 öffnen, Unity-Version und Packages prüfen.
2. Active Input Handling auf `Both` oder `Input Manager (Old)` stellen, da der Code die klassische Input-API nutzt.
3. Kompilieren und alle Fehler aus der Console beheben.
4. Über `ARPG → Create Sample Scene` die Testszene erzeugen, Szene öffnen und Play drücken.
5. Im Play Mode prüfen: Bewegung, Kollisionen, Gegner, Nah-/Fernkampf, Skills, Boss, Drops, HUD und Floor-Wechsel.
6. Ergebnis, Testprotokoll und offene Fehler in `STATUS.md` dokumentieren.

Fertig, wenn: Der Play Mode läuft und das Ergebnis mit Fehlerliste in `STATUS.md` steht. Erst dann abhaken. Statische Prüfung allein zählt nicht.

## Nächster Schritt – Visuellen Fix-Batch im Play Mode prüfen

- [ ] In Unity "Dungeon City → Level in Szene bauen" + Strg+S, dann Play: (1) keine grünen Pflöcke mehr (Gras flach/kurz, Schilf weg), (2) keine lilafarbenen Objekte mehr, (3) Wiesen kleiner, aber insgesamt viel mehr Grün, (4) mehr Bäume, nur an den Wänden, (5) Häuser mit Fassade (Fenster erkennbar, keine kahlen Klötze), (6) Steine auf dem Boden, (7) echtes animiertes Wasser in drei Teichen. Siehe STATUS.md "Dungeon City – Visueller Fix-Batch". Gridness-Materialien sind Standard/Built-in und in URP pink bis zum Material-Upgrade (Edit → Render Pipeline → URP → Upgrade Project Materials).
- [ ] Danach weiterhin offen: Gegner- und Baum-Fix prüfen – (1) Gegner sichtbar und greifen an, (2) Bäume dunkelgrün statt gelb, (3) keine "referenced script is missing"-Warnungen mehr in der Console (25.12.2026, siehe STATUS.md "Dungeon City – Gegner- und Baum-Fix").

## Nicht anfangen, bis die Aufgabe fertig ist

- Keine neuen Audits, keine neuen ZIP-Pakete, kein 2D-Prototyp.
- Keine Touch-Steuerung, kein Android-Build.
- Kein YouTube-Skript, kein Ollama-Agent.

## Pausiert

Alle früheren Aufgaben sind pausiert. Die vollständige Liste steht in der Version vom 19.12.2026 in der History.
