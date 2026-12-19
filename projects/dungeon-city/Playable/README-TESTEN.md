# Dungeon City – Playable Unity Projekt

Unity-Version: **2022.3.20f1**  
Projektordner: `projects/dungeon-city/Playable/`

## Windows-Build erstellen

1. Unity Hub mit Unity 2022.3 LTS installieren.
2. Dieses Verzeichnis als Unity-Projekt öffnen und warten, bis die Pakete importiert sind.
3. `BUILD-WINDOWS.bat` ausführen.

Das Skript versucht Unity Hub unter den üblichen Installationspfaden zu finden. Falls nötig, vor dem Start `UNITY_EXE` auf den vollständigen Pfad zu `Unity.exe` setzen.

Ausgabe:
`Builds/Windows/DungeonCity.exe`

Das Skript erzeugt die Beispielszene bei Bedarf, trägt sie in die Build Settings ein und startet den Windows-x64-Build im Batchmode. Bei Fehlern steht das Unity-Log unter `Builds/unity-build.log`.

## Wichtiger Status

Das Projekt ist eine vorbereitete Unity-Testbasis, **kein bereits gebautes oder verifiziert spielbares Release**. Der Build muss in Unity 2022.3 LTS kompiliert und anschließend im Play Mode und als Windows-EXE getestet werden.

## Steuerung im Prototyp

- WASD: bewegen
- Maus: zielen
- Linke Maustaste: Angriff
- 1 / 2: Schwert / Pistole
- Q: Dash
- F: AOE
- R: DoT-Beam
- Tab: Inventar
- E: Portal

## ArtPack v7

Das hochgeladene ArtPack v7 wurde geprüft und ist defekt: die vermeintlichen Bilddateien sind HTML- oder JSON-Fehlerantworten. Es wurde deshalb nicht in das Unity-Projekt kopiert. Siehe `BUILD-STATUS-2026-12-19.md` im Projektordner.
