# Dungeon City – Plan B: Neuaufbau

Stand: 27.12.2026. Entscheidung von Sinajko: Dungeon City neu
aufbauen, strukturiert, eine Sache nach der anderen. Die alte
spielbare Version bleibt als Rückfall erhalten, Plan B wird daneben
aufgebaut und ersetzt sie erst, wenn er besser ist.

## Referenz

Konzeptbilder (27.12.2026, gespeichert als Vorlage):
- Enemy Types: Crawler, Shooter Drone, Spitter, Jumper
- Held mit Mantel vor Tor, Lava gegen Teal
- Waffen, Kraken, Ghul mit rotem Schwert
- Kreaturen-Sammlung (Spinne, Schlange, Fledermaus u. a.)
- Runensteine und Wand mit grünen Runen

## Stil: Zeichentrick (Entscheidung 27.12.2026, 19:52 Uhr)

Sinajko: „ich will es im zeichentrick style bauen"

- **Zeichentrick/Cartoon statt fotorealistisch.** Keine
  realistischen PBR-Texturen, kein Fotorealismus als Ziel.
- Kräftige, klare Farben: Teal/Grün gegen Amber/Lava-Orange
  bleibt als Farbwelt, aber satt und flächig wie im Cartoon.
- Klare Silhouetten: Held, Monster, Häuser, Bäume und Felsen
  müssen schon an der Form erkennbar sein, große Formen,
  wenig Kleindetail, übertriebene Proportionen wo es hilft.
- Toon-Shading mit klaren Licht-/Schattenstufen statt weicher
  realistischer Verläufe, dazu dunkle Outline an Figuren und
  wichtigen Objekten, damit alles wie gezeichnet wirkt.
- Handgemalte/flächige Texturen (hand-painted), einfache
  Muster statt Foto-Texturen. Wasser, Lava und Runen leuchten
  kräftig und klar, Effekte als Cartoon-Blitze, Sterne und
  Rauchwolken statt realistischer Partikel.
- Die Konzeptbilder sind **Form-Referenz**, nicht Stil-Referenz:
  Crawler, Shooter Drone, Spitter, Jumper, Held mit Mantel,
  Kraken und Runensteine werden als cartoonige Figuren mit
  denselben erkennbaren Formen gebaut, nicht fotorealistisch
  nachgebaut.
- UI, Schrift und Icons ebenfalls Zeichentrick: dicke Konturen,
  kräftige Farben, gut lesbar.
- Assets nur, wenn sie zum Zeichentrick-Stil passen und
  kostenlos/CC0 sind. Realistische Packs werden nicht
  verwendet oder erst auf Toon-Material/Outline umgestellt.
  Lieber einfache eigene Cartoon-Formen als fremde
  Realismus-Modelle.
- Inspiriert von Returnal und Stray nur bei Weltaufbau und
  Stimmung, keine Original-Assets, kein realistischer Look.

## Spielgefühl: wie Diablo

- Top-Down-Kamera, Klicken zum Laufen und Angreifen, Fähigkeiten auf
  Tasten, Ego-Modus (V) bleibt als Zusatz.
- Wellen und Zonen statt leerer Fläche, Loot fällt sichtbar zu Boden:
  Gold, Waffen, Rüstung, Heiltränke, seltene Teile mit Leuchtstrahl.
- Level-Up mit Auswahl 1 von 3, Inventar, Ausrüstung mit Werten,
  Seltenheitsstufen (normal, magisch, selten, legendär).
- Stadt als sicherer Hub mit Questgeber und Händler, draußen Kampf.
- Minimap, Lebens-/Mana-Kugeln unten wie Diablo, Fähigkeitenleiste.

## Level: 200 x 200 Meter

- Eine große Welt, keine Trennungen in der Mitte.
- Zonen: Stadt (Spawn, Markt, Quest, Händler), Wald/Ruinen,
  See und Fluss mit Brücken, Lava-Zone, Boss-Arena, Tor als Ziel.
- Wege exakt nach Sinajkos Zeichnung, Fluss direkt am See,
  Brücken an Wegkreuzungen. Nichts steht im Weg.
- Sichtachsen: vom Spawn Tor/See sehen, Brücken als Orientierung,
  Licht führt zum Ziel statt Wegweiser.

## Vorgehen: Phasen, eine nach der anderen

Jede Phase: bauen, Compiler-Log kontrollieren, im Bearbeiten-Modus
sichtbar, Sinajko testet in Play, erst nach OK nächste Phase.
Nichts alles auf einmal hinknallen.

1. Boden: 200x200, eine handgemalte Cartoon-Bodentextur, Wege
   intensiv und sauber, Toon-Shading/Outline von Anfang an
   festlegen, Spieler läuft, Kamera sitzt, Minimap zeigt Wege.
2. Wände: Außenbegrenzung als Felsen/Ruinen, Tore, keine
   unsichtbaren Wände mitten im Level.
3. Hügel: echtes Terrain mit Höhen, See auf Erhebung, Senken,
   Rampen, alles begehbar, kein Fallen durch den Boden.
4. Bäume, Wiese, Felsen: Natur in Gruppen, nicht zufällig
   gestreut, Wege und Sichtachsen frei.
5. Fluss: See exakt nach Zeichnung, Fluss fließt vom See,
   Brücken an Kreuzungen, Wasser-Texturen, Ufer.
6. Häuser: Stadt mit Cartoon-Häusern, Markt, Questgeber,
   Händler, Licht warm gegen Teal.
7. Monster: Crawler, Shooter Drone, Spitter, Jumper, Ghul,
   Kraken als Boss. Erkennbare Formen, Animationen, Wellen.
8. Loot und Systeme: Drops, Inventar, Level-Up-Auswahl,
   Fähigkeiten, Sound, Feinschliff.

## Zusammenarbeit

- Lilly baut, hält den Stand, kontrolliert nach jeder Fertigung
  das Compiler-Log, kopiert auf den PC, pflegt TASKS/STATUS.
- Gemini ist Mitarbeiter: prüft Code und Design, schlägt konkrete
  Fixes vor, Lilly baut sie ein. Verbindung über Sinajkos Chrome
  mit seinem Abo, keine extra Kosten, kein API-Key.
- Sinajko entscheidet Design, testet in Play, gibt OK pro Phase.
- Nur kostenlose/CC0-Assets, Quellen dokumentiert, und nur
  Assets im Zeichentrick-Stil oder auf Toon umstellbar.

## Regeln

- Exakt Sinajkos Zeichnungen, Overlay-Check vor Fertig-Meldung.
- Änderungen auch im Bearbeiten-Modus sichtbar.
- Eigene Sachen unter Janis_Level bleiben immer.
- Kein Preis, kein Upload, kein Posten ohne Sinajkos OK.

## Stand Phase 2 (27.12.2026, 20:22 Uhr)

Sinajko: „letz go." Gemini-Vorschlag umgesetzt: Außenwände und
Tor-Landmark gegenüber vom Spawn.

- Ruinenmauer rundum bei ±100 m, Segmente 5–9 m hoch, Mooskappen,
  Ecktürme, düsterer Zeichentrick (dunkler Stein, Teal, Amber).
- Tor Nord: Pfeiler, Bogen, leuchtendes Teal-Portal (geschlossen),
  Fackeln mit Licht, Wegsteine vom Spawn Richtung Tor.
- Collider an allen Mauern/Tor, Held läuft per CharacterController
  und kommt nicht raus, NavMeshObstacle (carving) als Basis.
- Code: PlanBBootstrap.cs im Projekt Downloads/Dungeon-City-Plan-B,
  auf PC kopiert und größenverifiziert (8.753 Bytes).
- Ehrlich: Unity hat das Plan-B-Projekt noch nicht geöffnet
  (kein Library-Ordner), Compiler-Log ist noch vom alten Projekt.
  Test: Unity Hub → Add → Dungeon-City-Plan-B → Play, gegen die
  Mauer laufen, Tor im Norden sehen. Danach Compiler-Log prüfen.
