# Dungeon City – ZIP-Intake und Sortierung

**Quelle:** `DUNGEON CITY(1).zip` (Upload vom 18.12.2026)  
**Archivgröße:** 54,667,796 Byte  
**Inhalt:** 200 Dateien (Ordner nicht mitgezählt)

## Inventar

| Typ | Anzahl |
|---|---:|
| C# | 62 |
| PNG | 57 |
| JPG/JPEG | 23 |
| Windows-Batch | 10 |
| Shell-Skripte | 8 |
| PowerShell | 5 |
| Python | 2 |
| JSON | 2 |
| HTML | 2 |
| TXT/MD | 7 |
| Shader | 1 |
| Weitere Material-/Download-Dateien | 11 |
| Verschachtelte Archive | 3 |

Die drei verschachtelten Archive sind:
- `DungeonCity_PBR_Pack_2K.zip` (ca. 34,6 MB)
- `SkillTreeUIPro_Fixed.zip` (2,3 KB; enthält eine einzelne C#-Datei)
- `Dateien.rar` (ca. 344,6 KB; Inhalt hier noch nicht entpackt)

## Vorgeschlagene Zielstruktur

Die ZIP enthält mehrere unterschiedliche Arbeitsstände. Sie werden deshalb nicht ungeprüft in eine gemeinsame Unity-Assembly kopiert.

- `unity-source/Assets/Scripts/`: kuratierter, aktiver 3D-ARPG-Laufzeitcode.
- `unity-source/Assets/Editor/`: Unity-Editor-Werkzeuge und Generatoren.
- `art/ArtPack_2K/`: Standard-Texturen für Entwicklung und normale Builds.
- `art/ArtPack_4K/`: hochauflösende Texturen als optionale Qualitätsstufe.
- `tools/ArtPackBuilder/`: Python-, PowerShell- und Shell-Hilfsprogramme.
- `reference/alternate-implementations/`: alternative/ältere Implementierungen, die nicht gleichzeitig kompiliert werden dürfen.
- `reference/cleanup-tool/`: Cleanup-/Quest-/Skilltree-Tooling getrennt vom Runtime-Code.
- `reference/store-assets/`: Steam-Grafiken und Store-Beschreibung.

## Sortierentscheidungen

1. Der bestehende kuratierte 3D-ARPG-Quellstand im Repository bleibt die Basis.
2. Zusätzliche ZIP-Dateien sind als Erweiterungs-/Referenzmaterial zu behandeln, bis Abhängigkeiten und Klassenüberschneidungen geklärt sind.
3. `ARPG/scripts/` und `DungeonCity_CleanupTool/scripts/` sind getrennte Quellgruppen. Gleichnamige Klassen aus beiden Gruppen dürfen nicht in dieselbe Assembly gelangen.
4. 2K und 4K sind alternative Auflösungsstufen; nicht beide automatisch in denselben Build kopieren.
5. Die beiden `WavesFloors`-Varianten und die doppelten Skilltree-Dateien bleiben getrennt, bis die gewünschte Variante anhand der Referenzen bestätigt ist.
6. Der separate 2D-Prototyp wurde aus dem aktiven Repository entfernt. Das Originalarchiv bleibt unverändert als Referenz erhalten; keine 2D-Dateien daraus in den aktiven 3D-Source-Pack übernehmen.

## Übertragungshinweis

Das Originalarchiv liegt inzwischen im Repository unter `reference/source-archive/DUNGEON-CITY-original.zip` (ca. 54,7 MB). Es ist dort als unveränderte Referenz abgelegt, nicht als direkt öffnungsfertiges Unity-Projekt. Die kuratierten aktiven Runtime-Dateien liegen separat unter `unity-source/Assets/`.

## Lokaler Upload der Original-ZIP

Der frühere PowerShell-Helfer `projects/dungeon-city/tools/UPLOAD-ZIP-TO-REPO.ps1` dokumentiert den Uploadweg. Das Archiv ist inzwischen vorhanden; der Helfer muss für diesen Schritt nicht erneut ausgeführt werden.
