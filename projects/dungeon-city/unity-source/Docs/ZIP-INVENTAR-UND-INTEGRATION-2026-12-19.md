# Dungeon City – ZIP-Inventar und Integrationsprüfung (2026-12-19)

## Ergebnis in Kürze

Acht nachgereichte Archive wurden lokal geöffnet und strukturell geprüft. **Es wurde noch kein ZIP ungeprüft in den aktiven Unity-Source-Pack kopiert.** Mehrere Pakete enthalten eigenständige Starterstände mit gleichnamigen Klassen. Ein blindes Zusammenführen würde voraussichtlich Compilerkonflikte und doppelte Gameplay-Systeme erzeugen.

Der aktive Projektstand bleibt das 3D-Top-Down-ARPG unter `projects/dungeon-city/unity-source/Assets/`.

## Archivübersicht

| Archiv | Inhalt / Befund | Empfehlung |
|---|---|---|
| `DungeonCity_ArtPack_2K_Structured_Empty.zip` | Nur README und leere Platzhalterordner für Texturen, Materialien und Prefabs. | Kein importierbarer Inhalt. Als Strukturvorlage behalten. |
| `DungeonCity_AudioVFX_Pack.zip` | Vier WAV-SFX (`laser_shot_01`, `laser_shot_02`, `hit_impact`, `ui_click`) plus Spark-Atlas-PNG. | Gute Kandidaten für späteren Audio-/VFX-Import; vor Einbau Lizenz/Qualität und Importsettings prüfen. |
| `DungeonCity_FullBeta0.1_Unity2022URP.zip` | 20 C#-Dateien: Gameplay, Loot, Loot-Tabellen, HUD/HUDBuilder, Pet, Editor-Setup und Sample-Level. Kein vollständiges Unity-Projekt. | Funktionen als Referenz nutzen und gezielt portieren; nicht als Ganzes importieren. |
| `DungeonCityMobile Scripts.zip` | 13 Mobile-/2D-Skripte plus Setup-Anleitung für 2D-URP, Rigidbody2D, FixedJoystick und Szenen Town/Dungeon. | Nicht in das aktive 3D-Projekt übernehmen. Als historischen 2D-Ansatz getrennt halten. |
| `Dungeon-City-Art.zip` | Drei WebP-Artworks: `neon-stalker.webp`, `scrap-brute.webp`, `neon-overlord.webp`; dazu Anleitung und Upload-Skript. | Visuelle Referenzen/Portraits; Verwendung und Lizenz prüfen, bevor sie als Ingame-Assets eingebunden werden. |
| `DungeonCity_Bootstrap_2K.zip` | 10 C#-Dateien: Setup-, Material-, UI-, VFX- und Scene-Builder sowie Items, DropTable, Quest, Skilltree und Pet. | Teilweise nützliche Referenz; Klassen-/Systemüberschneidungen vor Portierung prüfen. |
| `ARPG_Fantasy.zip` | 12 C#-Dateien mit eigenem Bootstrap, Player, Health, Inventory, Waffen, Gegner, Pickup, Chest und IMGUI-UI. | Eigenständiger älterer Starter; nicht mit aktivem Source-Pack mischen. |
| `ARPG_Fantasy_UltraPlusX_Themes.zip` | 8 C#-Dateien mit Seed-RNG, Themes, Dungeon-Generator, Spezialräumen, Chest, Waves/Floors und Bootstrap. | Starke Überschneidung mit dem aktiven Source-Pack; als Herkunfts-/Referenzpaket behandeln, nicht erneut importieren. |

## Konkrete Konflikte

### UltraPlusX Themes vs. aktiver Source-Pack

Die folgenden Typen existieren bereits im aktiven Source-Pack und kommen auch im UltraPlusX-Archiv vor:

- `Health`, `WeaponType`, `Inventory`, `PlayerController`, `PlayerAim`, `SimpleFollow`
- `FloorTheme`, `LayoutMode`, `SeedRNG`, `ThemeProfile`, `DungeonGenerator`
- `SpecialRooms`, `SpikeDamage`, `SafetyVendor`, `ChestModel`
- `WaveManager`, `FloorController`, `PortalNext`

Das aktive Projekt enthält bereits erweiterte Fassungen dieser Systeme. Die Archivdateien dürfen nicht zusätzlich in `Assets/Scripts` kopiert werden.

### FullBeta 0.1 vs. aktiver Source-Pack

Die FullBeta enthält weitere gleichnamige Kernklassen, insbesondere:

- `Health`
- `PlayerController`
- `EnemyAI`
- `WaveManager`

Die Beta-Loot-/HUD-Skripte referenzieren außerdem ihre eigene Architektur, z. B. `PlayerState`, `Health`, `PlayerController` und `WaveManager`. Der aktuelle Source-Pack nutzt andere Systeme, u. a. `InventoryData`, `ItemSO`, `XPProgress`, `XPPickup`, `FloorController` und `PortalNext`. Ein direktes Kopieren wäre daher nicht kompatibel, auch wenn einzelne Funktionen (Loot-Tabelle, Pickup, HUD-Aufbau) als Vorlage dienen können.

### Mobile Scripts vs. aktives 3D-Projekt

Die Anleitung verlangt ein 2D-URP-Projekt, `Rigidbody2D`, `Collider2D`, FixedJoystick und getrennte Town-/Dungeon-Szenen. Das widerspricht der beschlossenen aktiven 3D-Version mit 3D-Physik und XZ-Pathfinding. Diese Skripte bleiben ausgeschlossen.

### ARPG Fantasy

Dieses Paket definiert erneut zentrale Typen wie `Health`, `PlayerController`, `EnemyAI`, `Inventory`, `Projectile` und `Chest`. Es ist ein eigenständiger Starter und kein kompatibles Add-on.

## Unity-Projektvollständigkeit

Keines der acht Archive enthält die vollständige Unity-Projektwurzel mit `ProjectSettings/ProjectVersion.txt` und `Packages/manifest.json`. Die Archive sind Asset-/Script-Pakete, keine direkt vollständig öffnungsfähigen Unity-Projekte.

## Empfohlene Integrationsreihenfolge

1. **Zuerst den bestehenden 3D-Source-Pack kompilierbar machen** – keine parallelen Starterstände hineinmischen.
2. Aus FullBeta nur gewünschte Funktionen isoliert portieren: Loot-Drop-Tabelle, Pickup-Verhalten und HUD-Layout. Vorher API-Anpassung an die aktiven Klassen durchführen.
3. Audio-SFX und Spark-Atlas separat importieren und im Spiel gezielt zuordnen.
4. Drei WebP-Artworks als Art-Referenzen prüfen; daraus nicht automatisch Prefabs oder Spielfiguren ableiten.
5. Mobile-2D- und ältere Fantasy-Starterarchive getrennt archivieren.

## Grenzen dieser Prüfung

- ZIP-Dateien konnten geöffnet und Dateilisten sowie C#-Typnamen/ausgewählte Abhängigkeiten geprüft werden.
- Es wurde keine Unity-Kompilierung, Play-Mode-Prüfung, Asset-Lizenzprüfung oder Geräteprüfung durchgeführt.
- Es wurden keine ZIP-Inhalte in den aktiven Source-Pack kopiert.
