# Dungeon City - strukturierter Neuaufbau (Phasen-Plan)

Janis, 27.12.2026 16:15 Uhr: "wir haben da zuviel zeugs gemacht.
lass uns erst mal das terrain machen ohne monster. erstmal nur
das level erstellen und aufbauen. nicht einfach nur hinknallen
und testen. das muss mehr strukturiert passieren. erstmal nur
der boden. dann waende. huegel, baeume wiese felsen. wir haben
alles auf einmal geschaffen. und so kamen wir garnicht dazu
alles stueck fuer stueck zu optimieren"

Regel: Eine Phase nach der anderen. Janis testet jede Phase
im Play und gibt sein OK, erst dann kommt die naechste Phase.
Nichts wird geloescht - alles bleibt im Code und wird nur
nicht gebaut, solange seine Phase nicht dran ist.
Schalter: Assets/Scripts/LevelPhase.cs (Current).

## Phase 1 - Boden (AKTIV, wartet auf Janis' Test)
- Nur Boden: flach, eine Textur fuer die ganze 120x120-Map,
  Waldboden-Wege exakt nach Janis' Zeichnung, sauber, keine
  Flecken von Haeusern/Fluessen, keine Leucht-Adern.
- Spieler zum Laufen (Top-Down + Ego V), Ladebalken.
- Unsichtbare Grenz-Collider bleiben (nicht aus der Map laufen).
- KEINE Monster, Haeuser, Deko, Baeume, Felsen, sichtbaren
  Waende, Fackeln, Questgeber, Auto, Wetter, Sonderraeume.
- Test: Play -> START, nur Boden + Wege sehen, laufen,
  Wege folgen, Urteil: Boden schoen/sauber?

## Phase 2 - Waende (erst nach OK zu Phase 1)
- Sichtbare Aussenwaende/Tore/Fackeln, optimieren, testen.

## Phase 3 - Huegel (erst nach OK zu Phase 2)
- Terrain-Hoehen an (DungeonHeight), Wege/Haeuser folgen,
  Spawn/Kamera/Gegner-Hoehen pruefen, testen.

## Phase 4 - Baeume, Wiese, Felsen (erst nach OK zu Phase 3)
- Natur dosiert und gruppiert statt Zufalls-Streuung,
  Wege frei, testen.

## Phase 5 - Rest (erst nach OK zu Phase 4)
- Haeuser, Deko, Moos, Blender-Tor, Reel-Technik,
  Questgeber/Auto/Wetter, Monster/Wellen - Stueck fuer
  Stueck zurueck, jedes mit Test.

## Konzeptbilder (Referenz, 27.12.2026)
Janis hat fuenf Konzeptbilder gefunden und geschickt, nur
gespeichert, nichts gebaut. Vorlage fuer spaetere Phasen:
Enemy Types (Crawler, Shooter Drone, Spitter, Jumper), Held
mit Mantel vor Tor (Lava gegen Teal), Waffen/Kraken/Ghul,
Kreaturen, Runensteine. Bilder liegen lokal bei Lilly
(your_files/dungeon-city-konzept/), nicht im Repo.

## Regel: Compiler-Log kontrollieren
- REGEL (Janis 27.12. 16:23): Nach jeder Fertigung Editor.log auf Compiler-Fehler kontrollieren (Tundra build success, keine error CS), erst dann Fertig-Meldung. Bei Fehler erst fixen, erneut Log pruefen.

## Fluss (27.12. 16:36, Janis Bild)
- See NW erhoeht, Fluss fliesst, Bruecken an Weg-Kreuzungen. Gelaende selbst: Janis_Level fuer eigene Sachen, Hoehen aus Code.
