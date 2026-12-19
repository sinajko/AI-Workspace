# Dungeon City – Quellenprüfung

Der Upload enthält mehrere Entwicklungsstände und Baupakete. In `Dateien.rar` liegen 36 weitere ZIP-Pakete. Das zentrale Gameplay-Paket `ARPG_Full_Build.zip` ist ein 3D-Top-Down-ARPG mit CharacterController, Rigidbody und XZ-Bewegung.

## Ausgewählte Quellen
- `ARPG_Full_Build.zip`: Basis für die Gameplay-Skripte.
- `ARPG_Full_Build_AwakeOnlyFix.zip`: Fixvorlage für Bootstrap und Wave-System.
- `ARPG_Full_Build_SceneAddOn.zip`: Vorlage für den Szenengenerator, bereinigt um doppelte Kamera- und Feedback-Erzeugung.

## Nicht vermischen
- `ARPG_Full_Build_FixedCore.zip` führt einen Namespace nur für einen Teil der Dateien ein.
- `ARPG_Full_Build_Waves_UsingFix.zip` setzt diesen Teil-Namespace voraus.
- `Dateien/ARPG/scripts/` und `DungeonCity_CleanupTool/scripts/` enthalten alternative bzw. doppelte Typen.
- Frühere 2D-Implementierungen gehören nicht zum aktiven Projekt. Der separate 2D-Pathfinding-Ordner und die zugehörigen 2D-Projektdokumente wurden aus dem aktiven Repository entfernt. Das Originalarchiv bleibt nur als unveränderte Referenz erhalten.

## Korrekturen im Source Pack
1. Health wird mit `Health.Initialize(maximumHealth)` initialisiert; private `Awake()`-Methoden werden nicht von außen aufgerufen.
2. Dungeon-Geometrie, Spezialräume, Gegner und Portale werden über einen gemeinsamen Floor-Content-Container verwaltet.
3. `PortalNext` sitzt direkt auf dem Portal.
4. Boss-Floors werden über den Floor-Index ausgelöst.
5. Gegner werden bevorzugt auf erreichbaren Boden-Zellen gespawnt.
6. 3D-A* nutzt Boden-Raycasts, Hindernisabfrage, Diagonal-Kantenschutz und einen Priority-Heap.
7. Testszene erzeugt keine zweite Kamera-Nachführung oder doppelte Feedback-Komponente.
8. Materialerzeugung hat URP-/Built-in-Shader-Fallback.
9. Skills und Waffen lösen Health auch über Parent-Collider auf; AOE-Duplikattreffer und Selbsttreffer werden verhindert.
10. Gegnerkontakt erkennt Player-Collider unterhalb des Player-Roots.
11. Das Startfeld des offenen Layouts wird garantiert erzeugt.

## Fehlende Unity-Projektbestandteile
`ProjectSettings/`, `Packages/manifest.json`, echte Szenen, Prefabs und `.meta`-Dateien sind im aktiven Source Pack nicht enthalten. Daher sind Unity-Compile- und Laufzeittests noch nicht möglich.
