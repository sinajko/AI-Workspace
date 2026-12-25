# SINJAI Workspace – Status

Stand: 25.12.2026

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
- EMBERHOLD FREE (`Assets/LowPolyDungeonFree/`): Wandfackeln (lit), Kohlenbecken, Fässer, Kisten, Truhen (ein Teil), Tische, Stühle, Schränke. Lite Dungeon Pack (`Assets/Gridness Studios/Elementary Dungeon Pack Lite/`): Kessel, Töpfe, Tränke, Regal, Banner, dazu Fallback für Fackel/Fass/Truhe/Tisch/Stuhl. Idyllic Fantasy Nature (`Assets/Idyllic Fantasy Nature/`): Broadleaf-/Willow-Bäume (grün, lila Akzent), ca. 7 m, mit LODs und Collider – ersetzen die Code-Bäume in `ReturnalBiome.Tree()`, Fallback bleibt der Code-Baum.
- Fehlertolerant: `AssetDatabase.LoadAssetAtPath` gibt null zurück, wenn ein Pack fehlt – dann still der alte Code-Weg, kein Compile-Fehler, keine NullReference, kein Log-Spam. Keine neuen Packages oder Abhängigkeiten.
- NICHT eingebaut: Fantasy Forest (nur heruntergeladen, nicht importiert), RPGAnimationsPackFREE (braucht geriggte Figur mit Animator – die Code-Figuren haben keinen).
- Noch offen (Janis in Unity): "Level in Szene bauen" + Strg+S, dann Play-Test. Gridness-Materialien sind Standard/Built-in und in URP pink bis zum Material-Upgrade.
- Statisch geprüft (Klammern, `#if UNITY_EDITOR`-Bilanz, keine doppelten Typen). Kein Unity-Compile oder Play-Mode-Test möglich – das bleibt Janis' Schritt auf dem PC.
