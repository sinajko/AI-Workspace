# SINJAI Workspace – Status

Stand: 26.12.2026

## Repository
- GitHub: https://github.com/sinajko/Ai-Workspace
- Standardbranch: main
- Zweck: Gemeinsame, versionierte Wissens- und Projektbasis für ChatGPT, Claude, lokale Ollama-Agenten und Lilly.

## Dungeon City

### Aktiver Projektstand
- Aktives Spielprojekt ist ausschließlich das **3D-Top-Down-ARPG** aus `ARPG_Full_Build.zip`.
- Der frühere 2D-Prototyp wurde aus dem aktiven Repository entfernt: `projects/dungeon-city/pathfinding/` sowie die drei 2D-Dokumente `Dungeon-City-Spieler-Prototyp.md`, `Dungeon-City-Enemy-AI-Wave-System.md` und `restart-prompt.md`.
- Das unveränderte Originalarchiv liegt als Referenz unter `projects/dungeon-city/reference/source-archive/DUNGEON-CITY-original.zip`; es ist kein aktiver Unity-Projektordner und darf nicht pauschal in den 3D-Stand importiert werden.
- Keine vollständige Unity-Projektwurzel im aktiven Source Pack: `ProjectSettings/`, `Packages/manifest.json`, echte Szenen, Prefabs und passende `.meta`-Dateien fehlen.

### Konsolidierter Source Pack
- 16 C#-Dateien im Repository: 15 Runtime-Skripte unter `Assets/Scripts/` plus Editor-Szenengenerator unter `Assets/Editor/CreateSampleScene.cs`.
- Pfad: `projects/dungeon-city/unity-source/Assets/`
- Index: `projects/dungeon-city/unity-source/SOURCE-PACK-INDEX.md`.
- Der aktive Stand nutzt 3D-CharacterController-/Rigidbody-Physik und XZ-A*-Pathfinding. Keine 2D-Skripte in diesen Ordner kopieren.

### Prüfung und Korrekturen am 19.12.2026
- Skills: AOE trifft jedes Health-Ziel nur einmal pro Einsatz; Trefferabfragen lösen Health auch über Parent-Objekte auf; DoT prüft den Health-Root und schützt vor mehrfacher Anwendung.
- Waffen: Nahkampf und Fernkampf lösen Health über Parent-Collider auf; Selbsttreffer bleiben ausgeschlossen.
- Gegner: Kontakt-Schaden erkennt auch Player-Collider unterhalb des Player-Roots.
- Dungeon-Layout: Im offenen Layout wird das Startfeld bei (0,0) garantiert erzeugt, damit der Spieler nicht direkt auf einem ausgelassenen Feld startet.
- Änderungen liegen auf `main`; die Dateien wurden nach dem Schreiben erneut von GitHub gelesen.
- Zusatzbericht: `projects/dungeon-city/unity-source/Docs/QA-REVIEW-2026-12-19.md`.
- Acht nachgereichte ZIP-Pakete geprüft; Inventar, Klassenkonflikte und Integrationsplan: `projects/dungeon-city/unity-source/Docs/ZIP-INVENTAR-UND-INTEGRATION-2026-12-19.md`. Keine ungeprüften Starter-Skripte importiert.
- Weitere fünf Dungeon-City-Archive (ReturnalHades MinPlayable/CompleteProject/Extras sowie ARPG Fantasy Plus/Ultra) geprüft. Alle gehören zum Projekt und bleiben Referenzquellen; Entscheidung je Paket und technische Gründe: `projects/dungeon-city/unity-source/Docs/ZIP-INTEGRATIONSAUDIT-2026-12-19.md`. Kein Direktimport der konkurrierenden Prototypen; Extras nur nach gezielter Anpassung.
- Loot-/HUD-Funktionen aus den Beta-Paketen in die aktive 3D-Architektur portiert: `DropsHUD.cs` erzeugt XP-, Gold- und zufällige Ausrüstungsdrops; `WavesFloors.cs` bindet Drops an normale Gegner und Bosse; `BootstrapFull.cs` hängt ein HUD für HP, XP, Level, Floor, Wave, Gegnerzahl und Gold an.
- Drops werden dem aktuellen Floor-Content untergeordnet und beim Floor-Wechsel entfernt.
- Import-/Testplan um Laufzeitchecks für Drops, Inventar und HUD ergänzt.
- Statische Nachprüfung nach dem Loot-/HUD-Port: 15 Runtime-Dateien, 55 Typdeklarationen, ausgeglichene Klammerstruktur und keine doppelten Typnamen im Source-Pack. Keine Unity-Kompilierung oder Play-Mode-Prüfung möglich.
- Noch offen: Touch-Steuerung für Android/iOS. XP-, Gold-, Ausrüstungsdrops und Health-/XP-/Wave-HUD sind implementiert, aber noch nicht in Unity kompiliert oder im Play Mode verifiziert.
- Diese Prüfung ist weiterhin statisch. Unity-Compile, Play Mode, Android-Build und Performance-Tests wurden nicht ausgeführt.

### Erste Unity-Testfassung vorbereitet (19.12.2026)
- Eigenständiger Unity-Projektordner angelegt: `projects/dungeon-city/Playable/`.
- Enthält die 15 aktiven Runtime-Skripte, den Editor-Szenengenerator, `Packages/manifest.json`, Unity-Projektversion und minimale Player-/Build-Settings.
- Zielversion: Unity 2022.3.20f1. Menü im Editor: `ARPG → Create Sample Scene`; danach Szene öffnen und Play drücken.
- Steuerung und Startanleitung: `projects/dungeon-city/Playable/README-TESTEN.md`.
- URP-Paket ist eingebunden; für den ersten Funktionstest ist bewusst Built-in als sichere Renderpipeline-Startkonfiguration dokumentiert. URP-Asset-Konfiguration folgt nach einem stabilen ersten Play-Test.
- **Nicht als getestet ausgeben:** Es gab hier keinen Unity-Editor, daher weder Unity-Kompilierung noch Play-Mode- oder Build-Test. Die Fassung ist startvorbereitet, nicht verifiziert.
 
### Offene Blocker vor dem echten Spieltest
1. Vollständige Unity-Projektwurzel mit `Assets/`, `Packages/` und `ProjectSettings/` auf dem Windows-PC öffnen bzw. bereitstellen.
2. Unity-Version und Packages prüfen; der bisherige Zielstand war Unity 2022.3.20f1.
3. Active Input Handling auf `Both` oder `Input Manager (Old)` stellen, da der Code die klassische Input-API verwendet.
4. In Unity kompilieren und Fehler aus der Console beheben.
5. Über `ARPG → Create Sample Scene` die Testszene erzeugen.
6. Movement, Boden-/Wandkollisionen, Gegnerkontakt, Nah-/Fernkampf, Skills, Boss, Portal und Floor-Wechsel im Play Mode testen.
7. Danach Android-Build und Performance prüfen.

### Nachtrag: Build-Vorbereitung und ArtPack v7 (19.12.2026)
- Die Unity-Testbasis erhielt einen automatisierbaren Windows-x64-Build-Einstieg: `projects/dungeon-city/Playable/BUILD-WINDOWS.bat` und `Assets/Editor/BuildWindows.cs`.
- Ausgabeziel des lokalen Unity-Builds: `Playable/Builds/Windows/DungeonCity.exe`.
- ArtPack v7 wurde vollständig geprüft (82 Dateien, 2.239.518 Byte entpackt). **Alle vermeintlichen Bilddateien sind ungültig**: HTML-Fehlerseiten, JSON-404-Antworten oder 33-Byte-Platzhalter. Kein Asset wurde in das Unity-Projekt importiert.
- Das ursprüngliche ArtPack-Skript schaltet TLS-Zertifikatsprüfungen ab (`ServerCertificateValidationCallback = { $true }`, `curl -k`) und markiert Downloads allein anhand Dateigröße als erfolgreich. Nicht weiterverwenden.
- Detaillierter Prüfbericht: `projects/dungeon-city/Playable/BUILD-STATUS-2026-12-19.md`.
- **Build weiterhin nicht vorhanden/verifiziert:** In der Arbeitsumgebung ist kein Unity Editor installiert. Es wurde keine EXE kompiliert und kein Play-Mode-Test durchgeführt. Der Windows-Build-Launcher ist vorbereitet, ersetzt aber keinen erfolgreichen Unity-Build.

## YouTube-Kanal – neuer Cash-Video-Kanal
- Kanalstart dokumentiert: `projects/youtube/kanal-start-2026-12-18.md`.
- Arbeitstitel: **Faktensog**; faceless, deutschsprachiges Storytelling über belegbare außergewöhnliche Ereignisse.
- Konzept umfasst Zielgruppe, automatisierten Produktionsablauf, Rechte-/Quellenregeln und fünf Videoideen samt Hooks.
- Status: Konzept steht; erstes Skript fertig: Bhopal-Skript liegt seit 24.12.2026 im Repo (`projects/youtube/bhopal-skript-2026-12-24.md`), von Janis freigegeben. Geschrieben von Lilly, da GPT/Claude das Skript trotz Aufgabe seit 18.12. nicht geliefert haben. Ca. 8–9 Minuten, 5 Hook-Varianten, Titel „Bhopal: Die Nacht, in der eine Stadt zur Giftwolke erwachte", Thumbnail-Text „DAS GIFT KAM NACHTS". Quellengeprüft (Broughton 2005, Britannica, Amnesty 2024, CHEMM/HHS).
- Nächster Schritt: Voiceover, Bildmaterial, Untertitel, Thumbnail – Janis prüft das fertige Video vor Upload ausdrücklich frei.
- Veröffentlichung bleibt bis zur ausdrücklichen Freigabe durch den Nutzer gesperrt.

## Ollama-Agent
- Vorhanden: Starter-Dokumentation mit Modellhinweisen und Python-Minimal-Agent.
- Nächster Schritt: Starter in ein gehärtetes, reproduzierbares Projekt überführen.
- Sicherheit: Agent auf einen ausdrücklich freigegebenen Workspace begrenzen; keine Zugangsdaten im Repo.

## Zusammenarbeit
- Dieses Repository ist die gemeinsame Dokumentationsquelle.
- Jeder Agent benötigt eine eigene autorisierte GitHub-Verbindung mit Zugriff auf dieses Repository.
- Ein Agent ohne Repository-Zugriff darf nicht behaupten, Dateien gelesen oder aktualisiert zu haben.

## Dungeon City – Asset-Integration (25.12.2026)
- Neu: `projects/dungeon-city/Playable/Assets/Scripts/DungeonAssetProps.cs` – platziert echte Props und Bäume aus den importierten kostenlosen Packs beim Levelbau ("Dungeon City → Level in Szene bauen", auch Level 2 und im Editor bei der Laufzeit-Generierung).
- EMBERHOLD FREE (`Assets/LowPolyDungeonFree/`): Wandfackeln (lit), Kohlenbecken, Fässer, Kisten, Truhen (ein Teil), Tische, Stühle, Schränke. Lite Dungeon Pack (`Assets/Gridness Studios/Elementary Dungeon Pack Lite/`): Kessel, Töpfe, Tränke, Regal, Banner, dazu Fallback für Fackel/Fass/Truhe/Tisch/Stuhl. Idyllic Fantasy Nature (`Assets/Idyllic Fantasy Nature/`): Broadleaf-/Willow-Bäume (nur grün – der lila Akzent ist seit dem visuellen Fix-Batch raus), ca. 7 m, mit LODs und Collider – ersetzen die Code-Bäume in `ReturnalBiome.Tree()`, Fallback bleibt der Code-Baum.
- Fehlertolerant: `AssetDatabase.LoadAssetAtPath` gibt null zurück, wenn ein Pack fehlt – dann still der alte Code-Weg, kein Compile-Fehler, keine NullReference, kein Log-Spam. Keine neuen Packages oder Abhängigkeiten.
- NICHT eingebaut: Fantasy Forest (nur heruntergeladen, nicht importiert), RPGAnimationsPackFREE (braucht geriggte Figur mit Animator – die Code-Figuren haben keinen).
- Noch offen (Janis in Unity): "Level in Szene bauen" + Strg+S, dann Play-Test. Gridness-Materialien sind Standard/Built-in und in URP pink bis zum Material-Upgrade.
- Statisch geprüft (Klammern, `#if UNITY_EDITOR`-Bilanz, keine doppelten Typen). Kein Unity-Compile oder Play-Mode-Test möglich – das bleibt Janis' Schritt auf dem PC.

## Dungeon City – Gegner- und Baum-Fix (25.12.2026, abends)
- Janis nach dem Asset-Umbau im Play Mode: keine Gegner mehr zu sehen, sie greifen ihn nicht mehr an; die neuen Idyllic-Bäume sind gelb ("scheiße").
- Diagnose aus dem Editor.log der Session (21:52 UTC): Der erste Compile schlug fehl (3× CS0103, `DungeonAssetProps` nicht gefunden – Dateien wurden eine nach der anderen kopiert), der nächste Compile war erfolgreich ("Tundra build success"), danach keine Fehler, keine Runtime-Exceptions, kein "Kein Player"-Fehler. Der Spawn-Pfad (`FloorController` → `UseSceneLevel` → `StartWaves` → `SpawnEnemy`) ist vom Asset-Umbau unberührt. Die Gegner spawnen also, Janis sieht sie nur nicht und sie kommen nicht zu ihm: (1) Die 7-m-Kronen der Pack-Bäume standen mitten in der Kampffläche und verdecken von der Top-Down-Kamera die 1,6–2,2 m grossen Gegner. (2) Aggro-Reichweite war nur 11 m – Gegner in fremden Räumen wanderten nur in ihrem Raum rum und kamen nie. (3) `SpawnEnemy` prüfte den Spawnpunkt nicht – Gegner konnten in einem Baumstamm oder einer Truhe spawnen und fanden keinen Weg raus.
- Zusätzlich 68× "The referenced script (Unknown) on this Behaviour is missing!" im Log beim Play-Start. Alle 10 geprüften Pack-Prefabs enthalten keine Skripte; die einzigen Skripte, die der Levelbauer in Masse in die Szene schreibt, sind `FireflyDrift` (70 Glühwürmchen) und `FaceCameraY` (12 SunRay-Strahlen). Die Referenzen sind beim Levelbau im Compile-Flux stale geworden – kosmetisch, die Glühwürmchen driften nur nicht mehr. Gegner/Wellen sind davon nicht betroffen (die werden zur Laufzeit erzeugt, nicht aus der Szene gelesen).
- Gelbe Bäume: Die "grünen" Blatt-Materialien sind gelb getönt – `Broadleaf_Green.mat` `_TopColor {r: 0,58, g: 0,75, b: 0}`, `Willow_Branch_Green.mat` `_TopColor {r: 0,88, g: 1, b: 0}` (Custom-Shader mit `_COLOR_OVERLAY`). Unter der warmen Sonne liest sich das als gelb.
- Fix: (1) Bäume kleiner (Skala 0,70–1,00 statt 0,85–1,25, `DungeonAssetProps.cs`) und nur noch 2 pro Raum an den Wänden statt 3 mitten im Raum (`ReturnalBiome.cs`, neuer `TreePointNearWall`). (2) Aggro 11 m → 18 m, Aggro-Verlust 16 m → 26 m (`Enemies.cs`). (3) Spawn: in der Hälfte der Fälle in Janis' Raum, Spawnpunkt muss begehbar sein (bis zu 8 Versuche, neuer `GridPathfinder3D.IsWalkableAt`, `WavesFloors.cs`). (4) `FloorController` heilt zur Laufzeit fehlende `FireflyDrift`/`FaceCameraY` an Firefly-/SunRay-Objekten wieder an (`RestoreBiomeScripts`, beide Level-Pfade). (5) Blatt-Tints auf dem PC auf dunkles Dungeon-Grün gestellt (`Broadleaf_Green.mat` und `Willow_Branch_Green.mat`: Top {r: 0,12, g: 0,45, b: 0,05}, Bottom {r: 0,08, g: 0,30, b: 0,04}).
- Janis' Schritt: Unity neu öffnen (sauberer Compile-Stand), "Dungeon City → Level in Szene bauen" + Strg+S (baut Bäume/Props neu und frischt alle Skript-Referenzen auf), dann Play: Gegner sichtbar + greifen an, Bäume dunkelgrün, keine Missing-Script-Warnungen. Statisch geprüft (Klammern, Referenzen). Kein Unity-Play-Test von hier möglich.

## Dungeon City – Visueller Fix-Batch (25.12.2026, abends)
- Janis schaut ins Spiel und will in einem Durchgang: (1) grüne Pflöcke weg, (2) Wiesen kleiner, aber alles viel grüner, (3) lilafarbene Objekte weg, (4) mehr Bäume, nur an den Rändern/Wänden, (5) Häuser sollen aussehen wie Häuser (Fassaden-Texturen), (6) Boden mit Steinen und richtigem Wasser.
- Grüne Pflöcke – identifiziert: Das waren die hohen, dünnen Gras-Objekte aus `ReturnalBiome.cs`: `GrassBlade`-Halme (1,0–1,6 m hoch, 0,05 m dick), `GrassTuft`-Büschel (bis 1,4 m hoch) und `Reed`-Schilf an den Teichen (1,2–1,8 m hoch, 0,06 m dick) – von der Top-Down-Kamera lesen sich die als grüne Pfähle. Fix: Halme jetzt 0,15–0,4 m hoch, 0,07 m dick (10–12 pro Büschel); Tufts flach und breit (0,3 m hoch, 1,3 m breit); Schilf komplett entfernt.
- Mehr Grün, kleinere Wiesen: Meadow-Patches 2,6 m → 1,4 m Boden; dafür Tufts 600 → 1000, Blade-Cluster 300 → 500, Moos-Patches 30 → 60 und satter grün (0,05/0,22/0,08). Boden grüner getönt in `Dungeon.cs` (nur wenn die Boden-Textur `ground_dark` ist – Jungle/Tech/Ice; bei Fire/Boss bleibt `floor_blood` rot). Auf Floor 1 (Fire-Theme) kommt das Grün von Gras/Moos, nicht vom Boden.
- Lila raus: `BroadleafTree_01_Purple` aus `DungeonAssetProps.TreePrefabs` entfernt; alle 14 pinken/lilafarbenen Akzente in `ReturnalBiome.cs` ersetzt (Pilze, Büsche, Alien-Pods, Kristalle, Baum-Orbs, Gras-Spitzen, Glühwürmchen, Glow-Runen, Neon-Schilder, Hausfenster, Schaukel-Sitz → grün/cyan/bernstein; Autorücklicht → rot). Einzige Ausnahme: der Kraken-Gegner/Boss in `WavesFloors.cs` bleibt lila mit pinken Augen – das ist eine Figur nach Janis' Concept-Art, kein Deko-Objekt. Portal ist cyan (`neon_veins`), unverändert.
- Mehr Bäume an den Rändern: 2 → 6 pro Raum, weiterhin nur über `TreePointNearWall` (1,2 m Abstand zur Wand), nie mitten in der Kampffläche; Skala 0,70–1,00 wie bisher; Idyllic-Bäume (grün) weiterverwendet, Fallback Code-Baum bleibt. Die Fixes aus Commit 546b8010 (Aggro 18 m, begehbare Spawns, Bäume an Wänden) sind nicht zurückgebaut.
- Häuser wie Häuser: Die Fassaden-Texturen (`building_facade`, `building_facade2`, `wall_facade`, `wall_metal`) liegen auf Janis' PC in `Assets/Resources/DungeonCity/` (verifiziert, mit .meta). Ursache der kahlen Klötze: (1) Die Tower-/MidRise-Basen hatten die Textur schon, aber ohne Tiling – eine Fassaden-Kopie wurde über 8–11 m Wand gestreckt; jetzt Tiling 2×3 (Tower) bzw. 2×2 (MidRise). (2) Die Ruinenhäuser (`House()`) hatten gar keine Textur, nur flaches Dunkelgrau – jetzt `building_facade` mit Tiling. (3) Erdgeschoss und Tower-Obergeschoss jetzt auch texturiert (`wall_metal`/`wall_facade`). Neuer Helper `PartTexOrColor`: Fehlt eine Textur, fällt er auf die bisherige dunkle Farbe zurück statt auf das weisse Material (kein Fehler, kein weisser Klotz).
- Steine: Neue `Stones()`/`Stone()` in `ReturnalBiome.cs` – graue Felsen/Kiesel (0,3–1,2 m, abgeflachte Kugeln), 6 pro Raum an den Wänden + 50 verstreut zwischen den Wiesen; kein Collider, Spawn-/Sonderstellen (`NearSpecial`) und Teiche (`NearPond`) bleiben frei, damit nichts blockiert.
- Richtiges Wasser: Drei Teiche statt zwei – (44,0,44) r6, (12,0,40) r4,5, neu (27,0,12) r4. Die alte flache Scheibe ist ersetzt durch: dunkle Tiefen-Scheibe (etwas grösser, dunkler Rand) + echte Wasseroberfläche (`PondWater`, prozedurale Riffel-Textur, einmal erzeugt) mit neuer Komponente `WaterSurface` (Textur-Offset scrollt, Scheibe pulsiert/schwankt leicht) + 8 Glitzerpunkte pro Teich mit neuer Komponente `WaterSparkle` (kreisen langsam um die Teichmitte). Kein Collider (Spieler watet durch), kein Sprite (Sprites aus `Sprite.Create` gehen beim Szenen-Speichern verloren), URP-tauglich, keine neuen Assets. Gras/Wiesen halten weiter Abstand (`NearPond`). `FloorController.RestoreBiomeScripts` heilt `WaterSurface`/`WaterSparkle` zur Laufzeit wieder an, wie schon `FireflyDrift`/`FaceCameraY`.
- Statisch geprüft (Klammern in allen 4 geänderten .cs-Dateien, kein Pink/Lila mehr in `ReturnalBiome.cs`, kein `building_facade`-Fehlerpfad ohne Fallback). Kein Unity-Compile oder Play-Mode-Test möglich – das bleibt Janis' Schritt auf dem PC.
- Janis' Schritt: Unity neu öffnen, "Dungeon City → Level in Szene bauen" + Strg+S, dann Play und prüfen: keine grünen Pflöcke, keine lilanen Objekte, kleinere Wiesen aber viel mehr Grün, mehr Bäume nur an den Wänden, Häuser mit Fassade, Steine auf dem Boden, animiertes Wasser in drei Teichen.

## Dungeon City – Fehler-Suche und -Fixes (26.12.2026)
- Janis (26.12.2026, 00:08 Uhr): "Fehler korrigieren, wenn du welche findest." Statische Prüfung des gesamten 3D-Stands (`Assets/Scripts/`, `Assets/Editor/`, `Packages/manifest.json`, Stand Commit da2ef609) durch drei Prüfer plus eigene Nachprüfung im Code. Kein Compile-Fehler, keine Endlosschleife, keine doppelten Typen. 20 echte, im Code belegte Fehler gefunden und gefixt, keine Refactorings, keine neuen Features, keine neuen Abhängigkeiten. Statisch geprüft (Klammern in allen geänderten .cs-Dateien). Kein Unity-Compile oder Play-Mode-Test möglich – das bleibt Janis' Schritt auf dem PC.
- Graues Viereck in der Kartenmitte – Ursache gefunden: `Dungeon.cs` `BuildSafeRoom` baute eine Plane ohne Material (Unity-Default = hellgrau), 8×8 m auf (30, 0, 34), y=0 koplanar mit den Bodentiles (Z-Fighting). Fix: `floor_blood`-Textur + 0,02 m höher. Gleicher Fehler bei `BuildTreasureRoom` (Plane ohne Material, (33, 0, 33)) und `BuildBossArena` (Plane mit Textur, aber koplanar y=0) – beide ebenfalls gefixt (Textur bzw. +0,02 m). Truhen-Körper/-Deckel (`ChestModel.Build`) und Vendor-Kapsel hatten ebenfalls kein Material (grau) – jetzt Holzbraun bzw. Gold.
- Stacheln machten nie Schaden: `Dungeon.cs` `BuildSpikeTrapRoom` liess die Zylinder als massive Collider – `SpikeDamage.OnTriggerEnter` kann auf einem soliden Collider nie feuern. Fix: `isTrigger = true` + kinematischer Rigidbody (Muster wie Cave-Teleporter / Quest-Item).
- Korridor-Floors (Floor 2, Layout rotiert): `Dungeon.cs` `BuildCorridors` legte Zellen, die beide Schleifen treffen, doppelt an (zwei identische Planes auf y=0, Z-Fighting). Fix: Zellen erst in einem `HashSet` sammeln, dann einmal legen – RNG-Reihenfolge und Layout (Seed) bleiben gleich.
- Fehlende Textur = weisses Material: `Core.cs` `CreateTexturedMaterial` gab bei fehlender Textur ein weisses Material zurück, nie null – alle `if (mat != null)`-Checks der Aufrufer waren tot. Fix: dunkler Fallback (0,05/0,05/0,06), damit eine fehlende Textur wie Schatten aussieht, nicht wie ein weisser/grauer Fleck.
- Spielertod = Soft-Lock: `Core.cs` `Health.Take` zerstörte den Spieler – kein Game-Over, kein Restart, kein `OnDeath`-Abonnement für den Spieler (nur Gegner-Drops/Wellen hören darauf). Kamera und HUD verlieren ihr Target, das Spiel läuft ohne Ausweg weiter. Fix (minimal, kein Game-Over-Screen): Der Spieler wird vor Ort mit vollem Leben wiederbelebt, 2 s unverwundbar ("Wiederbelebt!"). Ein richtiger Game-Over-Screen bleibt offen – Janis' Entscheidung.
- Welle endete, obwohl Gegner lebten: `WavesFloors.cs` `BindDeath` zählte jeden Kill (`kills++`), auch Trickle-Nachschub (alle 5 s) und Eliten – das Portal spawnt zu früh. Fix: nur die Gegner, die `Next()` für die Welle gespawnt hat, zählen (`countsTowardWave`; Trickle/Elite: false). Quest-Zählung (`OnEnemyKilled`) und Elite-Rhythmus (alle 15 Kills) zählen weiter alle Kills.
- Boss auf der falschen Etage: `WavesFloors.cs` `SpawnBoss` setzte y nicht auf die Spieler-Etage (anders als `SpawnEnemy`, das `spawnPos.y = player.position.y` macht) – auf Level 2 spawnte der Boss auf Floor 1 (y≈0) und kam nicht zum Spieler. Fix: `bossPos.y = player.position.y`, gleiches Muster wie `SpawnEnemy`.
- Quest-Item auf Level 2 unerreichbar: `QuestGiver.cs` `SpawnFetchItem` setzte `pos.y = 0.5f` fest – Bottich/Essen schwebten auf Level 2 (y=-10) 10 m über Janis, Trigger-Radius nur 2 m. Fix: `pos.y = player.position.y + 0.5f`.
- Quest-Geber stale `Instance`: `QuestGiver.cs` `OnDestroy` meldete nur das Event ab, setzte `Instance` nicht auf null – nach einer Zerstörung hätte `Ensure()` nie wieder einen neuen Quest-Geber gebaut. Fix: `if (Instance == this) Instance = null;`.
- Blut auf der falschen Etage: `BloodHit.cs` setzte Splat und Tropfen auf hartcodiert y=0,03/0,05 – ein Treffer in der Höhle (y=-8) oder auf Level 2 (y=-10) liess Tropfen 8–10 m nach oben teleportieren. Fix: Bodenhöhe aus der Trefferposition (`groundY = pos.y - 1f`, Trefferpunkt liegt ca. 1 m über dem Boden, s. `CombatApply.Deal`).
- Schüsse gingen durch Wände: `Weapons.cs` `WeaponRangedX.Fire` suchte nur den nächsten Treffer mit Health – nähere Wände ohne Health wurden ignoriert. Fix: nächster massiver Collider ohne Health (kein Trigger) blockt den Schuss; Trigger (Portale, Pickups) blocken nicht.
- Boss-Dash durch Wände: `Enemies.cs` `BossController.Dash` setzte `transform.position` direkt, ohne Kollisionsprüfung. Fix: vor jedem Schritt Raycast voraus – bei massiver Wand (ohne Health) stoppt der Dash.
- Bloom war nie an: `URPNeonSetupPlus.cs` `SetupURPVolume` rief `VolumeProfile.Add` per Reflection falsch auf (`GetMethod("Add", new[]{ Bloom })` – `Add<T>` ist generisch, der Aufruf liefert null → NullReferenceException) und `SetFloat` mit falscher Konstruktor-Stelligkeit (`MinFloatParameter` braucht 3, `ClampedFloatParameter` 4 Argumente, nicht 2). Beides wurde vom leeren `catch {}` in `Start()` geschluckt – das Volume blieb leer: kein Bloom, keine Color Adjustments, still und ohne Log. Fix: generisches `Add` per `MakeGenericMethod` (eigener Helper `AddToProfile`), Parameter direkt setzen (`value` + `overrideState = true`) statt neu zu konstruieren, `catch` loggt jetzt eine Warnung.
- URP-Pipeline doppelt erstellt: `Assets/Editor/EnsureURPPipeline.cs` rief `AssetDatabase.CreateAsset` ohne Existenzprüfung – existiert das Asset schon, schlägt der Aufruf fehl und die Pipeline bleibt nur im Speicher (weiter pink). Fix: erst `LoadAssetAtPath`, nur bei null neu erstellen.
- Manifest-Drift: `Packages/manifest.json` im Repo fehlte `com.unity.modules.animation` (1.0.0) – auf Janis' PC schon drin (Idyllic-Fantasy-Nature-Pack, `ButterflySpawn.cs`); bei einem Abgleich der Packages wäre der Compile wieder gebrochen. Fix: Modul ins Repo-Manifest aufgenommen. Hinweis: `imgui`/`physics` fehlen in beiden Manifests, sind aber nachweislich auch ohne Eintrag verfügbar (Spiel kompilierte und lief auf dem PC am 25.12. mit GUI- und Physics-Code) – nicht hinzugefügt, kein Beleg für einen Fehler.
- Rain-Fehler re-verifiziert: `DungeonWeather.cs` `BuildRain` ruft `rain.Stop(...)` vor `main.duration = 1f` auf, kein weiterer Schreibzugriff nach `Play()` – der Fix aus Commit 2210ec4 ist vollständig. Play-Bestätigung (Fehler wirklich weg) weiter offen.
- Geprüft, aber kein Fehler (kein Fix): `ItemType.Consumable` hat keinen Case in `InventoryUI.Equip` – Consumables entstehen aber nie (`CreateRandomItem`: `Random.Range(0, 3)`), nur toter Enum-Wert; was Consumables tun sollen, ist eine Design-Entscheidung, kein Bugfix. `EnemyElite` wird nirgends erzeugt (toter Code). `WavesFloors.cs` `UseSceneLevel` (`roomMaxs`-Längen) – kein Längen-Mismatch belegbar.
- Offen / Janis' Entscheidung: (1) Richtiger Game-Over-Screen statt Wiederbelebung (s.o.). (2) Das Next-Floor-Portal spawnt immer auf Floor 1 (0, 0,1, 3) – wird eine Welle in der Höhle/Level 2 geschafft, muss Janis erst über das Höhlen-Exit-Portal nach oben. (3) Wanddurchgang an der Stelle des grauen Vierecks – noch nicht gebaut. (4) Echte 3D-Figuren mit erkennbarer Form (Chamäleon-Schwanz/Kamm, Ghul-Klauen/Buckel) – von Janis auf später verschoben.
- Janis' Schritt: (a) Nur Play (kein Level-Neubau): Bloom, Schüsse, Blut, Wellen-Ende, Boss-Etage, Quest-Item, Tod, Boss-Dash, Rain-Fehler prüfen (siehe TASKS.md). (b) Danach "Dungeon City → Level in Szene bauen" + Strg+S, dann Play: graues Viereck weg, Stacheln machen Schaden, keine Z-Fighting-Flecken in Korridoren, Truhen/Vendor nicht mehr grau. Die Level-Fixes (Dungeon.cs) wirken erst nach dem Neubau, weil das Level in der Szene steht; die Laufzeit-Fixes wirken mit Play allein.
