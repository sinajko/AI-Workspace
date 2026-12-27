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

Stil: dunkel, Teal/Grün gegen Amber/Lava-Orange, nasse Steinböden,
leuchtende Runen, organische Monster mit Leuchtaugen. Inspiriert von
Returnal und Stray, keine Original-Assets.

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

1. Boden: 200x200, eine Bodentextur, Wege intensiv und sauber,
   Spieler läuft, Kamera sitzt, Minimap zeigt Wege.
2. Wände: Außenbegrenzung als Felsen/Ruinen, Tore, keine
   unsichtbaren Wände mitten im Level.
3. Hügel: echtes Terrain mit Höhen, See auf Erhebung, Senken,
   Rampen, alles begehbar, kein Fallen durch den Boden.
4. Bäume, Wiese, Felsen: Natur in Gruppen, nicht zufällig
   gestreut, Wege und Sichtachsen frei.
5. Fluss: See exakt nach Zeichnung, Fluss fließt vom See,
   Brücken an Kreuzungen, Wasser-Texturen, Ufer.
6. Häuser: Stadt mit echten Asset-Häusern, Markt, Questgeber,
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
- Nur kostenlose/CC0-Assets, Quellen dokumentiert.

## Regeln

- Exakt Sinajkos Zeichnungen, Overlay-Check vor Fertig-Meldung.
- Änderungen auch im Bearbeiten-Modus sichtbar.
- Eigene Sachen unter Janis_Level bleiben immer.
- Kein Preis, kein Upload, kein Posten ohne Sinajkos OK.
