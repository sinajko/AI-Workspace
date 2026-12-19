# Dungeon City – Unity Source Pack (3D ARPG)

Dies ist der konsolidierte 3D-ARPG-Quellstand aus dem Upload vom 17.12.2026.

**GitHub-Quellcode:** Die 15 C#-Dateien sind eingecheckt unter `projects/dungeon-city/unity-source/Assets/`. Der ZIP-Download selbst liegt nicht im Repository; die entpackten Quelldateien sind direkt für Agenten abrufbar.

**Wichtig:** Die älteren Dateien unter `projects/dungeon-city/pathfinding/` sind ein separater 2D-Prototyp. Sie dürfen nicht mit diesem 3D-ARPG gemischt werden.

## Inhalt
- 14 Runtime-C#-Dateien: Gameplay-Grundsysteme, 3D-A*-Grid und EnemyPathFollower.
- 1 Editor-C#-Datei: Menü `ARPG → Create Sample Scene`.
- Quellenprüfung und Unity-Import-/Testplan.

## Verwendete Upload-Quellen
- `ARPG_Full_Build.zip` als Basis.
- `ARPG_Full_Build_AwakeOnlyFix.zip` als Health-Initialisierungs-Fixvorlage.
- `ARPG_Full_Build_SceneAddOn.zip` als Vorlage für den bereinigten Szenengenerator.

## Status
Die Quelltextdateien wurden nach GitHub übertragen und der Repository-Tree enthält alle 15 C#-Dateien. Die statische Prüfung ist dokumentiert. Unity-Kompilierung, Editor-Laufzeit und Android-Tests sind noch offen, weil keine vollständige Unity-Projektwurzel vorliegt.

- Index: `SOURCE-PACK-INDEX.md`
- Quellenprüfung: `Docs/PROJECT-AUDIT.md`
- Import und Test: `Docs/IMPORT-UND-TESTPLAN.md`
