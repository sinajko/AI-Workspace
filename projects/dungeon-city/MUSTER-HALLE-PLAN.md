# Muster-Halle Südwest – Level-Design-Plan

Stand: 27.12.2026, 00:43 Uhr. Janis: „wir müssen die lvl richtig
designen … ich dachte du kannst das" – gewählt: „Eine Halle als
Muster richtig schön machen". Nur die Südwest-Halle (Spawn) wird
umgestaltet. Die anderen drei Hallen bleiben unverändert, bis
Janis das Muster abnimmt. Wege bleiben exakt Janis' Zeichnung
(DrawingLines), Terrain-Höhen, Waldboden-Wege, kein Nebel, keine
fliegenden Objekte, keine Pipes/Kreise.

## Fehler bisher

Jede Halle wurde mit Zufalls-Streuung vollgepackt: pro Raum-Zone
18 Wiesen, 12 Pilze, 12 Büsche, 8 Pods, 7 Kristalle, 6 Bäume,
dazu 210 Pack-Gras, 800 Halm-Büschel, Schrott, Wrack-Autos,
10 Ruinenwände, 6 Monolithen, 14 Glyphen-Steine, Häuser-Ring
ohne Lücken. Alles überall = nichts wirkt gestaltet.

## Zonen (lokale Hallen-Koordinaten, Halle 0..57 x 0..57)

Wege (Zeichnung) in dieser Halle: West-Kurve (3,-1)→(15,24)→
(24,27)→(47,34)→(54,60), Vertikale x=22, Abzweig x=40 nach Süden.
Spawn (0,0), Kamera schaut von Süden nach Norden.

1. **Spawn-Platz** (Südwest-Ecke, x 0..10, z 0..14): frei und
   lesbar. Auto daneben, Weg-Kurve führt nach Norden. Blickfang
   im Vordergrund: Leuchtpilz-Gruppe + warme Laterne an der
   Kurve, dahinter Häuser der Westseite und der Torbogen.
   Kein Zufalls-Kram im Sichtfeld.
2. **Stadtstraße** (entlang der Kurve z≈24..34): Häuser beidseitig
   mit Lücken (Markt-Lücke bleibt), Laternenketten + Neon-Schilder
   wie Trailer/Stray, aber dosiert. Straße selbst komplett frei.
3. **Markt + Quest** (Mitte, x 20..32, z 24..36): Marktstände,
   Brunnen, Questgeber, Safe Room – ein Platz, eine Gruppe,
   warmes Licht. Kein Schrott, keine Pods/Kristalle hier.
4. **Park + Fluss** (West/Nordwest, x 0..18, z 36..57): Bäume in
   Gruppen am Rand, Farn/Moos am Ufer, Statuen-Fragment als
   Ziel. Ruhige Zone, wenig Objekte.
5. **Kampfplatz** (Ost-Mitte, x 38..54, z 6..24): bewusst offen,
   damit Wellen lesbar kämpfen. Nur Rand: eine Ruinenwand,
   Kristall-Gruppe in der Ecke, Truhen-Ecke an der Ostwand.
6. **Tore** (Ost x=57, z 24..36; Nord z=57, x 24..36): Blickachsen
   frei, Monolithen flankieren statt zu blockieren, Wasserfälle
   an der Nord-Klippe als Hintergrund (Trailer).
7. **Nordrand-Skyline**: Häuser mit Lücken statt geschlossener
   Wand, damit Klippen/Wasserfälle dahinter wirken.

## Regeln

- Weniger, aber gruppiert: Deko steht in Gruppen an Rändern,
  Ecken und Plätzen – nie einzeln zufällig in der Fläche.
- Plätze und Kampfplatz bleiben frei; Wege komplett frei.
- Eine Lichtsprache: warmes Bernstein (Stadt/Fenster/Laternen)
  gegen tiefes Teal (Alien-Glow, Pilze, Wasser). Kein Pink als
  Fläche, kein Hellblau, kein grüner Nebel.
- Asset-Modelle statt Code-Designs, wo vorhanden.
- Vom Spawn muss man in 3 Sekunden sehen: Weg, Laterne,
  Leuchtpilze vorn, Häuserzeile, Torbogen, Klippen hinten.

## Umsetzung 27.12.

- ReturnalBiome.MusterHall: Zufalls-Dichten in der Muster-Halle
  stark runter (Wiesen/Pilze/Büsche/Pods/Kristalle/Bäume/Gras),
  kein Schrott, nur ein Wrack-Auto, Ruinenwände 10→4 an festen
  Rand-Plätzen, Monolithen 6→3, Glyphen-Steine 14→5,
  Glow-Spitzen 48→14.
- BuildCity Muster: Lücken in Nord-/Seiten-/Süd-Reihe
  (Skyline statt Wand), Stadtstraße-Häuser bleiben.
- DungeonMusterHalle.Compose: kuratierte Gruppen – Spawn-Vista
  (Laternen-Paar + Pilz-Gruppen), Markt-Rand (Kisten/Fässer als
  eine Gruppe), Park-Farne, Kampfplatz-Ecke (Kristalle+Farne),
  Tor-Flanken (Farne/Moos). Alles abseits der Wege, ClearPaths
  räumt danach trotzdem.
- Bau-Version erhöht, Editor baut Szene selbst neu (Backup
  vorher, Janis_Level unberührt).

## Abnahme

Janis Play-Test entscheidet. Erst wenn die Muster-Halle gefällt,
wird das Prinzip (Zonen + Gruppen + Lücken) auf die anderen
drei Hallen übertragen – jede mit eigener Identität
(Nordwest Stadt, Osten Ruinen).
