# Dungeon City – statische Prüfung des ZIP-Quellstands

**Prüfdatum:** 18.12.2026  
**Quelle:** `DUNGEON CITY(1).zip`  
**Prüfart:** Dateiinventar, Text-/Quellcodeinspektion und Duplikatprüfung. Kein Unity-Compile und kein Play-Mode-Test.

## Kritische Compile-Risiken

### Doppelte Typdefinitionen innerhalb der ARPG-Quellgruppe

Die folgenden Typen sind in mehreren Dateien definiert. Werden alle Dateien gleichzeitig in eine Assembly aufgenommen, entstehen C#-Compilerfehler wegen mehrfacher Typdefinitionen:

| Typ | Dateien |
|---|---|
| `Health` | `scripts/Core.cs`, `scripts/Health.cs` |
| `PlayerController` | `scripts/Core.cs`, `scripts/PlayerController.cs` |
| `PlayerAim` | `scripts/Core.cs`, `scripts/PlayerAim.cs` |
| `SimpleFollow` | `scripts/BootstrapARPG.cs`, `scripts/Core.cs` |
| `EnemyAI` | `scripts/Enemies.cs`, `scripts/EnemyAI.cs` |
| `WaveManager` | `scripts/WavesFloors.cs`, `scripts/WavesFloors(1).cs` |
| `FloorController` | `scripts/WavesFloors.cs`, `scripts/WavesFloors(1).cs` |
| `PortalNext` | `scripts/WavesFloors.cs`, `scripts/WavesFloors(1).cs` |

Weitere gleichnamige Typen liegen in getrennten Quellgruppen:
- `DC_DropTable`, `DC_Items`, `DC_QuestSystem`, `DC_SkillTreeLite`: sowohl `ARPG/scripts` als auch `DungeonCity_CleanupTool/scripts`.
- `SkillTreeUIPro`: `ARPG/scripts/SkillTreeUIPro.cs` und `ARPG/SkillTreeUIPro.cs`.
- `DC_GenerateMaterials_NoPython_v7`: je eine Kopie im 2K- und 4K-Artpack.

Diese Dateien müssen als Alternativen bzw. getrennte Werkzeuge behandelt werden. Nicht pauschal zusammenführen.

### Konkreter Fehlerverdacht in BootstrapARPG

`ARPG/scripts/BootstrapARPG.cs` ruft `hp.Awake()` auf. In `ARPG/scripts/Health.cs` ist `Awake()` als nicht öffentliche Methode deklariert (`void Awake()`). Der Aufruf aus einer anderen Klasse ist damit nicht zulässig und verursacht einen Compile-Fehler, sofern genau diese Health-Implementierung verwendet wird.

Außerdem enthält `Core.cs` bereits eigene Definitionen von `Health`, `PlayerController` und `PlayerAim`. BootstrapARPG ist daher nicht zusammen mit allen gleichnamigen Einzeldateien in eine Assembly aufzunehmen.

## Versions- und Integrationsrisiken

- `WavesFloors.cs` und `WavesFloors(1).cs` enthalten unterschiedliche Implementierungen derselben drei Haupttypen. Die Variante mit Suffix `(1)` ist kein harmloses Duplikat.
- `SkillTreeUIPro.cs` im ARPG-Hauptordner ist byte-identisch mit der Datei aus `SkillTreeUIPro_Fixed.zip` (6.020 Zeichen). Die Datei im Unterordner `scripts` ist eine abweichende, kürzere Implementierung (4.267 Zeichen). Für den PRO-Stand ist daher die 6.020-Zeichen-Version der stärkere Kandidat; sie darf trotzdem nicht gemeinsam mit der zweiten gleichnamigen Klasse kompiliert werden.
- `DungeonCity_CleanupTool` enthält eigene Editor-Generatoren, Overrides und Runtime-nahe Systeme. Das ist kein automatisch sicherer Bestandteil der Spiel-Assembly.
- ArtPack-Dateien enthalten 2K- und 4K-Varianten sowie heruntergeladene Quelldateien. Für die normale Entwicklung sollte eine Auflösungsstufe gewählt werden.
- Die ZIP enthält Build-/Startskripte für mehrere Betriebssysteme. Vor Ausführung müssen Pfade und erwartete Unity-Projektwurzel geprüft werden.

## Was bereits geprüft wurde

- ZIP lässt sich öffnen; 200 Dateien wurden inventarisiert.
- 62 C#-Dateien wurden nach Klassen- und Typduplikaten durchsucht.
- Die wichtigsten doppelten Typdefinitionen wurden lokalisiert.
- Die beiden verschachtelten ZIP-Dateien wurden gelistet; das RAR-Archiv wurde wegen fehlendem RAR-Entpacker nicht geöffnet.

## Was noch nicht bestätigt ist

- Unity-Version und Render-Pipeline-Kompatibilität.
- Vollständige C#-Kompilierbarkeit nach Auswahl einer einzigen Variante je Typ.
- Vollständige Szene-/Prefab-/Material-/Input-Konfiguration.
- Spielbarkeit in Editor oder Build.
- Multiplayer-/Netcode-Laufzeitverhalten und mobile Performance.

## Nächste technische Reihenfolge

1. Eine kanonische Implementierung für jeden doppelten Typ auswählen.
2. `BootstrapARPG` als Legacy-/Alternativ-Bootstrap isolieren oder reparieren; nicht parallel zu `BootstrapFull` aktivieren.
3. Skilltree-Implementierung und `WavesFloors`-Variante anhand der Referenzen und gewünschten Spielmechanik festlegen.
4. Gewählte Runtime-Dateien in eine einzige Unity-Assembly integrieren.
5. Unity-Projektwurzel, Packages, ProjectSettings, Szenen und Assets vervollständigen.
6. Erst danach Unity-Compile, Play-Mode-Tests und Buildtests durchführen.

**Ergebnis:** Die ZIP enthält deutlich mehr Gameplay- und Tooling-Code als der bisherige Repo-Ausschnitt, aber sie ist kein sauberer, direkt kompilierbarer Unity-Projektstand. Die doppelten Klassen und der nicht öffentliche `Health.Awake()`-Aufruf sind konkrete Integrationsblocker.
