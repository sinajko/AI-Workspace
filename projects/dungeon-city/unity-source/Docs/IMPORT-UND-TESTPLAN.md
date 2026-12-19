# Import- und Testplan – 3D ARPG

## Import
1. Den Inhalt von `unity-source/Assets/` in den `Assets/`-Ordner des echten Unity-Projekts kopieren.
2. Nur diesen kuratierten Stand importieren; nicht zusätzlich die alternativen Ordner `Dateien/ARPG/scripts/` oder `DungeonCity_CleanupTool/scripts/` importieren.
3. Unity importieren lassen und Console auf Compile-Fehler prüfen.
4. Im Menü `ARPG → Create Sample Scene` eine Testszene erzeugen.
5. Falls nur das neue Input System aktiv ist, `Active Input Handling` auf `Both` oder `Input Manager (Old)` stellen, da die Scripts die klassische Input-API verwenden.

## Wegfindung
- `FloorController` erstellt `GridPathfinder3D` automatisch.
- Das Grid wird nach dem Erzeugen von Boden und Spezialräumen aufgebaut.
- Boden wird per Raycast erkannt; nicht-triggernde Collider dienen als Hindernisse.
- Renderer ohne Collider werden nicht als Hindernis erkannt.
- Standard-Zellgröße: 1 Meter; EnemyAI und Boss verwenden `EnemyPathFollower3D`.

## Editor-Tests
- [ ] Projekt importiert ohne Compilerfehler.
- [ ] Testszene hat genau eine Kamera und einen Bootstrap.
- [ ] Player bewegt sich und bleibt auf der Bodenfläche.
- [ ] Gegner spawnen auf erreichbaren Flächen.
- [ ] Gegner umgehen eine Testwand mit Collider.
- [ ] Unerreichbare Ziele verursachen keine Endlosschleife.
- [ ] Kontakt-Schaden und Cooldown funktionieren.
- [ ] Nach Gegner-Tod erscheint genau ein Portal.
- [ ] Normale Gegner erzeugen XP- und Gold-Pickups.
- [ ] XP-Pickups erhöhen XP und lösen beim Schwellenwert ein Level-up aus.
- [ ] Gold-Pickups erhöhen den Goldbestand im Player-Inventar.
- [ ] Item-Drops werden eingesammelt und erscheinen im Inventar (Tab); Ausrüstung lässt sich in den passenden Slot legen.
- [ ] Boss-Gegner erzeugen garantierten Ausrüstungsdrop und größere XP-/Gold-Mengen.
- [ ] Drops werden beim Floor-Wechsel mit dem alten Floor entfernt.
- [ ] Portal reagiert nur in seiner Nähe auf Taste E.
- [ ] Floor-Wechsel entfernt alte Gegner, Geometrie, Spezialräume und Portal.
- [ ] Floor 5 spawnt den Boss.
- [ ] Boss-Verfolgung, AOE und Dash funktionieren.

## Feature-Checks vor Mobile
- Implementiert im Source-Pack: XP-, Gold- und zufällige Ausrüstungsdrops bei Gegner-Tod.
- Implementiert im Source-Pack: IMGUI-HUD für Health, XP, Level, Floor, Wave, Gegnerzahl und Gold.
- Noch offen: Touch-Steuerung für Android/iOS; Tastatur-/Maussteuerung bleibt für den Editor-Test verfügbar.
- Die neuen Funktionen sind noch nicht in Unity kompiliert oder im Play Mode getestet; alle oben genannten Laufzeittests bleiben offen.

## Mobile-Tests
- [ ] Android-Build erstellen.
- [ ] Grid-Aufbauzeit pro Floor messen.
- [ ] CPU- und Speicherverbrauch bei maximaler Gegnerzahl prüfen.
- [ ] Speicher nach mehreren Floor-Wechseln kontrollieren.

Unity-Kompilierung, Laufzeit und Android-Tests sind noch nicht ausgeführt.
