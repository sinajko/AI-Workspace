# Handover – SINJAI Workspace

Stand: 19.12.2026

## Für jeden Agenten zuerst lesen

1. `AGENTS.md` – verbindliche Arbeitsregeln.
2. `USER.md` – freigegebener Projektkontext.
3. `STATUS.md` – aktueller Projektstand.
4. `TASKS.md` – nächste Aufgaben.
5. Die passende Projektdokumentation unter `projects/`.

## Aktiver Fokus: Dungeon City 3D-Top-Down-ARPG

Der aktive Stand ist das 3D-Top-Down-ARPG. Den älteren 2D-Prototyp und alternative Paketvarianten nicht in dieses Unity-Projekt mischen.

- Startvorbereitete Unity-Testfassung: `projects/dungeon-city/Playable/`
- Unity-Projektversion: 2022.3.20f1
- Runtime-Skripte: `Playable/Assets/Scripts/`
- Editor-Szenengenerator: `Playable/Assets/Editor/CreateSampleScene.cs`
- Testanleitung: `Playable/README-TESTEN.md`
- Quellenindex und Prüfberichte: `unity-source/`

Die Testfassung enthält eine minimale Projektwurzel mit `Assets/`, `Packages/` und `ProjectSettings/`. Sie ist vorbereitet, aber nicht als erfolgreich kompiliert oder im Play Mode getestet bestätigt.

### Nächste Schritte

1. `projects/dungeon-city/Playable/` lokal öffnen.
2. Unity 2022.3.20f1 starten und Package-/Compile-Fehler prüfen.
3. Über `ARPG → Create Sample Scene` die Testszene erzeugen.
4. Bewegung, Kollisionen, Gegner, Kampf, Skills, Boss, Drops, HUD und Floor-Wechsel testen.
5. Ergebnisse und Fehler in `STATUS.md` und `TASKS.md` dokumentieren.

**Wichtig:** Das ZIP unter `reference/source-archive/` ist ein unverändertes Referenzarchiv und wurde in dieser Repository-Prüfung nicht erneut vollständig binär untersucht. Nicht ungeprüft importieren. Die frühere 2D-Pathfinding-Arbeit und weitere Paketvarianten bleiben getrennte Referenzen.

## Weitere Projekte

- **Ollama-Agent:** `projects/ollama-agent/`
- **YouTube / Faktensog:** `projects/youtube/`
- **Musikvideo-Workflow:** `projects/music-video/`

## Übergaberegel

Am Ende einer Arbeitseinheit geänderte Dateien, Commit/Branch, Tests und offene Punkte nennen. `TASKS.md`, `STATUS.md` und bei relevanten Änderungen diese Datei synchron halten.