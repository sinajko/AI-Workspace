# Dungeon City – Integrationsaudit der ZIP-Pakete
Stand: 2026-12-19
Geprüft gegen `main` (Ausgangscommit `dbdb8d4daa6442cbd79c9f87445334c403b5acad`).

## Entscheidung in einem Satz
Alle Pakete gehören zum Dungeon-City-Projekt und bleiben als Quellen erhalten; der aktive Entwicklungszweig bleibt aber die vorhandene 3D-XZ-ARPG-Architektur. Übernommen wird nur Code, der fachlich passt und nachweislich in diese Architektur integriert werden kann. Keine parallelen Prototypen und keine pauschalen Asset-Imports.

## Paketentscheidungen

### DC_ReturnalHades_MinPlayable.zip – NICHT in den aktiven Runtime-Code übernehmen
- Eigenständiger Mini-Prototyp mit `DC.Min.G`, eigenem Scene-State, eigenem Rigidbody-Player, eigenem Enemy und eigenem Projectile.
- Das kollidiert konzeptionell mit `BootstrapFull`, `PlayerController`, `Health`, `EnemyAI`, `FloorController` und dem bestehenden Wave-/Dungeon-Ablauf.
- Die Szenensteuerung erwartet benannte Szenen (`Hub`, `Run_Procedural`) und ein korrektes Build-Setup, das im ZIP nicht als vollständiges Unity-Projekt enthalten ist.
- Als Referenz für einen späteren Hub-/Run-Übergang aufheben, aber nicht zusätzlich parallel aktivieren.

### DC_ReturnalHades_CompleteProject.zip – NICHT als vollständiges Projekt behandeln
- Enthält nur vier Kernklassen plus Manifest und README, aber keine ProjectSettings, Szenen, Prefabs oder vollständige Spielschleife.
- `Game` ist nur ein Singleton-Gerüst, `RunManager` nur Datenträger, `SceneLoader` nur ein einfacher Async-Loader.
- Die Klassen sind kein Ersatz für die bestehende Floor-/Wave-Steuerung. Als Architektur-Notiz archivieren, nicht importieren.

### DC_ReturnalHades_Extras.zip – selektiv, mit Überarbeitung
- **NeonPalette / EnvironmentManager:** gute, weitgehend renderpipeline-neutrale Idee. Später in die bestehende Theme-/Lighting-Konfiguration integrieren, nicht als zweites unabhängiges Theme-System. Die aktuelle Floor-Logik verwendet bereits `ThemeProfile.Make(theme).Apply()`; diese muss die zentrale Quelle bleiben.
- **SceneStyler:** nicht übernehmen. Es schreibt RenderSettings parallel zum Theme-System und kann während eines Floor-Wechsels dessen Werte überschreiben.
- **SimplePostFX + DC_SimpleGlow.shader:** nicht übernehmen. `OnRenderImage` ist ein Built-in Render Pipeline Ansatz und kein verlässlicher URP-Postprocessing-Weg. Das Projekt hat bereits `URPNeonSetupPlus`.
- **AtmosFXBuilder:** Idee behalten, Code nicht unverändert übernehmen. 400 Regenpartikel/Sekunde plus Staub und Haze mit hohen MaxParticles sind für das mobile Ziel unnötig teuer. Später als budgetierte, kamera-/bereichsgebundene optionale FX neu aufbauen.
- **SaveSystem / MetaProgress:** nicht übernehmen. Es speichert alle 0,5 Sekunden, aber die Synchronisierung ist ausdrücklich nur ein Platzhalter und schreibt keine echte Run- oder Meta-Progression. Direkte `File.WriteAllText`-Writes sind nicht atomar; es fehlen Schema-Version, Validierung, Backup/Recovery und eine Integration in Player/Inventory/Floor. Ein echter Dungeon-City-Save muss gezielt für die bestehenden Datenmodelle gebaut werden.
- **AudioManager:** brauchbarer kleiner Singleton-Ansatz, aber erst integrieren, wenn AudioClips, Szenenlebenszyklus, Lautstärkeregelung und SFX-Aufrufpunkte festgelegt sind. Nicht als ungenutzten Singleton hinzufügen.
- **AdaptiveMusic:** aktuell nicht lauffähig als geliefert: referenziert `DC.ReturnalHades.Enemies.EnemyChaser`, diese Klasse ist im Paket nicht enthalten und gehört nicht zur aktiven EnemyAI-Architektur. Später an WaveManager/Enemy-Status anbinden.

### ARPG_Fantasy_Plus.zip und ARPG_Fantasy_Ultra.zip – Referenzmaterial, kein Direktimport
- Beide enthalten alternative globale Definitionen wie `PlayerController`, `PlayerAim`, `Health`, `Inventory`, `EnemyAI`, `WaveSpawner`, `SimpleFollow` und `Bootstrap*`.
- Diese Namen existieren bereits im aktiven Projekt. Ein gemeinsamer Import würde Compiler-Konflikte durch doppelte globale Typen erzeugen.
- Plus bringt als Referenz u. a. Kisten, Nah-/Fernkampf, Kraken-Gegner und einfache Partikeleffekte.
- Ultra ergänzt u. a. Drop-Tabellen/weitere Waffen- und Gegnerideen. Die Mechaniken müssen einzeln gegen das bestehende Combat-, Loot- und Wave-System geprüft und bei Bedarf neu portiert werden.
- Die beiden Varianten nicht untereinander oder mit dem aktiven Quellpaket verschmelzen.

## Aktiver Stand – wichtige Integrationspunkte
- Das aktive Projekt hat bereits `Health`, `Inventory`, `XPProgress`, `InventoryData`, `ItemSO`, `FloorController`, `WaveManager`, `EnemyDropEmitter` und `DungeonHUD`.
- Loot/XP/HUD sind also bereits in der aktiven Architektur angelegt. Die Loot- und Drop-Logik aus den ARPG-ZIPs ist nicht zusätzlich erforderlich, solange sie keinen klaren Mehrwert gegenüber `DropsHUD.cs` liefert.
- Die aktive Architektur ist aktuell ein Source-Pack, kein vollständiges Unity-Projekt: ProjectSettings, vollständige Packages-Konfiguration, echte Szenen, Prefabs und .meta-Dateien fehlen weiterhin.
- Es wurde keine Unity-Kompilierung, kein Play-Mode-Test und kein Android-Build durchgeführt. Statische Quelltextprüfung ist kein Ersatz dafür.

## Reihenfolge der nächsten sinnvollen Arbeiten
1. Vollständiges Unity-Projektgerüst (Unity-Version, URP-Paket, Input-System-Entscheidung, ProjectSettings, Szenen/Build Settings) herstellen, damit echte Compile-/Play-Tests möglich werden.
2. Aktive Kernschleife testen und Fehler beheben: Bootstrap → Dungeon/Floor-Aufbau → Pfadfinder → Wave → Drops → Portal → nächster Floor.
3. Danach ein versioniertes, atomar geschriebenes Save-System für echte Dungeon-City-Daten entwerfen (Run-/Meta-Progress getrennt; Item-Definitionen über stabile IDs statt Laufzeit-ScriptableObjects serialisieren).
4. Anschließend AudioManager und ein mobiles FX-Budget integrieren; Theme-/Neon-Konfiguration in das vorhandene ThemeProfile-System einordnen.

## Qualitätsregel
Quellarchive bleiben unverändert als Referenz erhalten. Änderungen erfolgen nur im aktiven Quellpaket und werden in Index, QA- und Testplan dokumentiert. Keine Aussage „Unity getestet“, solange kein Unity-Editor-Build bzw. Play-Test gelaufen ist.
