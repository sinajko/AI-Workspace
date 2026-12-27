## Dungeon City - Gemini-Fixes Bruecken/Wasser/Failsafe (27.12.2026)
- Gemini als Mitarbeiter (Janis: "mach ihn zu deinem mittarbeiter", keine Extra-Kosten, Browser-Weg): Code-Paket geprueft, 3 Probleme. Eingebaut: (1) Bruecken ein durchgehender Geh-Collider statt 7 Planken-Collider, Deck buendig zu beiden Ufern mit Neigung, unsichtbare Seiten-Stopper, Planken nur Optik. (2) Failsafe einheitliche Bodenabfrage DungeonRiver.GroundHeightAtWorld statt DungeonHeight, erst bei y < Boden-2,5 oder y < -5, Wasser separat legitim. (3) Fluss am See-Auslauf exakt LakeWaterY 2,02 angekoppelt, Flussbett folgt WaterY (0,55 m unter Wasser statt fest -0,8), NavMeshObstacle Wasser/See (carving).
- Bau-Version 2026122716. Test: Play Bruecken laufen (kein Haengen), seitlich nicht runterfallen, Fluss/See waten ohne Teleport, Wasser liegt im Bett. Compiler-Log kontrolliert (Regel 16:23).

## Dungeon City - Spielbare Version wieder live (27.12.2026, 17:10 Uhr)
- Janis: "bitte mach die spielbare version wieder live". Phase-1-Reduktion zurueckgenommen: LevelPhase.Current=5 (voll: Monster/Wellen, Haeuser, Biome/Deko/Assets, Muster-Halle/Reel/Blender-Tor, Berge, Sonderraeume, Questgeber/Auto/Wetter/Polish, Waende/Huegel/Natur).
- Behalten: Level 160x200, neue Wege nach wege_1.png, Fluss/See/Bruecken, keine Trennungen in der Mitte. Bau-Version 2026122715 (Editor baut Szene neu, Backup, Janis_Level unberuehrt).
- Test: Unity anklicken (rekompilieren, Szene neu), Play -> START GAME: Monster kommen, Haeuser/Deko sichtbar, Fluss/Bruecken da. Compiler-Log kontrolliert (Regel 16:23).

- [ ] See-Form testen (Janis 27.12. 17:05 "der see ist nichtmal so wie ich ihn gezeichnet habe"): Unity anklicken, Szene baut neu (Version 2026122714, Backup, Janis_Level bleibt), Bearbeiten-Uebersicht: See NW exakt Bildform (bis West-/Nordrand, Suedost-Spitze, gerade Suedkante, Bach-Zunge), Erhebung/Becken darunter, Bach-Anschluss. Play -> START: See + Fluss folgen.
- [ ] Fluss sichtbar testen (Janis 27.12. 17:01 "fluesse sehe ich keine" + Bearbeiten-Modus): Unity anklicken, Szene baut sich neu (Version 2026122713, Backup, Janis_Level bleibt), Bearbeiten-Uebersicht: See NW, blauer Fluss, Bruecken an Weg-Kreuzungen. Play -> START: Fluss folgen, Bruecken laufen. Urteil abwarten.
- [ ] Fluss testen (Janis 27.12. 16:36): See NW erhoeht, Wasser fliesst, Bruecken wo Fluss Wege kreuzt, Flussbett eingeschnitten. Play -> START, Fluss folgen, Bruecken laufen. Urteil abwarten.
- [ ] Neue Wege testen (Janis 27.12. 16:27 wege_1.png): rote Linien exakt als Wege auf 160x200, alte braune Wege ersetzt, nur Phase 1 Boden. Play -> START, Wege wie Bild. Urteil abwarten.
- [ ] REGEL (Janis 27.12. 16:23): Nach jeder Fertigung Editor.log auf Compiler-Fehler kontrollieren (Tundra build success, keine error CS), erst dann Fertig-Meldung. Bei Fehler erst fixen, erneut Log pruefen.
- [ ] Phase 1 ohne Mittel-Trennung testen (Janis 27.12. 16:22): Play -> START, ein grosses 160x200-Level, keine Trennung in der Mitte, nur Aussen-Grenzen, intensive Wege. Urteil abwarten.
- [ ] Phase 1 Level 160x200 testen (Janis 27.12. 16:21 "mach das level 160 x 200"): Play -> START, Boden 160x200 m, intensive Wege proportional skaliert (seine Zeichnung), Spawn auf Weg, Grenzen aussen. Nur Boden, keine Monster/Deko. Urteil abwarten.
- [ ] Phase 1 Wege intensiver testen (Janis 27.12. 16:21 "mach die wege intensiver"): Play -> START, Wege deutlich heller/breiter/schaerfere Kante, exakt seine Zeichnung, sonst nur Boden. Urteil abwarten, Phase 2 erst nach OK.
- [ ] Phase 1 Boden testen (Janis 27.12. 16:15 strukturierter Neuaufbau): Play -> START, nur flacher Boden + Waldboden-Wege (Zeichnung), keine Monster/Haeuser/Deko/Baeume/Felsen/Waende. Urteil abwarten, Phase 2 Waende erst nach OK. Plan projects/dungeon-city/PHASEN-PLAN.md, Schalter LevelPhase.Current=1.
- [ ] Amazon-Luna-Decky-Plugin auf Steam Deck testen (Sinajko 27.12. 13:42): Plugin liegt in projects/amazon-luna-decky/, Ordner amazon-luna nach ~/homebrew/plugins/ kopieren, Decky neu starten, Luna aus Quick-Access-Menue starten, Startoptionen/Framegen pruefen. Details projects/amazon-luna-decky/ANLEITUNG.md.
- [ ] Blender-Ruinen-Tor pruefen (Janis 27.12. 00:50 "kannst du was mit blender anfangen?" - "ja klar"): Play -> START, eigenes Blender-Modell (ueberwuchertes Tor, gebrochener Ring, Glyphen) als Blickfang oestlich der Spawn-Kurve in Muster-Halle, Wege frei, Console "Blender-Ruinen-Tor in Muster-Halle". Details STATUS.md oben.
- [ ] Reel-Technik Muster-Halle pruefen (Janis 27.12. 00:46, Reel DhZ-atpKWaC): Play -> START, Muster-Halle nass (Pfuetzen spiegeln Laternen/Fenster), PBR-Ziegel an Ruinen, Lichtkegel an Laternen, Bloom + Bernstein/Teal-Grading nur Suedwest, instanzierte Steine/Pilze, FPS ok, Wege frei. Andere Hallen unveraendert. Details STATUS.md oben.
- [ ] Muster-Halle Suedwest pruefen (Janis 27.12. 00:43, eine Halle als Muster): Play -> START, vom Spawn Weg/Laternen/Pilz-Gruppen/Haeuserzeile/Torbogen/Klippen sehen, Zonen statt Zufalls-Kram, Kampfplatz offen, Skyline mit Luecken, Wege frei. Andere 3 Hallen unveraendert. Urteil abwarten, erst dann Prinzip uebertragen. Plan: projects/dungeon-city/MUSTER-HALLE-PLAN.md, Details STATUS.md oben.
- [ ] NPCs schlagen nicht mehr mit pruefen (Janis 27.12. 00:38): Play -> START, neben Questgeber/Vendor klicken/schlagen, NPCs bleiben Idle (keine Axt, kein Glow-Ring), Held schlaegt normal. Details STATUS.md oben.
- [ ] Code-Check Log pruefen (Janis 27.12. 00:30): Unity oeffnen, Console keine Missing-Script-Warnungen mehr, Play ohne Fehler. Details STATUS.md oben.
- [x] Janis Bearbeitung gesichert (27.12. 00:27): Szene 00:27:10 gespeichert (135 MB, Version 2026122702), Backup SampleScene-backup-janis-20261227.unity.bak auf PC, Auto-Backup vor jedem Auto-Neubau eingebaut. Eigene Sachen unter Janis_Level bleiben immer.
- [ ] Keine fliegenden Objekte pruefen (Janis 27.12. 00:21): Play + Bearbeiten-Ansicht, keine schwebenden Kristalle/Sporen/Gluehwuermchen/Voegel/Staub. Details STATUS.md oben.
- [ ] Editor-Ansicht = Play-Stand pruefen (Janis 27.12. 00:20 alte Wege in Bearbeiten-Ansicht): Unity-Fenster anklicken, Editor baut Szene selbst neu + speichert, neue saubere Wege auch in Bearbeiten-Ansicht, Janis_Level unveraendert. Details STATUS.md oben.
- [ ] Wege sauber pruefen (Janis 27.12. 00:18 "die wege sind immernoch kacke"): Play -> START, Wege als sauberer Waldboden in Bodentextur, exakt Zeichnungs-Linien, weiche Kanten, keine Flecken/Stoesse/Baender, komplett frei. Details STATUS.md oben.
- [ ] NOTFALL "alles weg" (Janis 27.12. 00:16): Play -> START GAME, Ladebalken laeuft durch alle 4 Hallen, Console "Halle fertig" x4 + "Level fertig gebaut", Welt da, Wege frei. Details STATUS.md oben.
- [x] Compiler-Fehler gefixt (Janis 27.12. 00:14): 'vine' + 'BuildFloor' CS0103. Test: Play, keine Fehler.
- [x] Echtes Moos statt Kreise (Janis 27.12. 00:11): CC0-Moos-Textur Poly Haven Forest Leaves 02, Flecken an Ruinen/Felswaenden/Baumstaemmen/Haus-Sockeln/Flussufern + Alien-Farne (Returnal Biom 1). QUELLEN-MOOS.txt. Test: Play, Moos an Wänden/Sockeln/Ufern, keine Kreise.
## Naechster Schritt – StrayPipe/gruene Kreise weg pruefen (27.12.2026, 00:10 Uhr)
- [ ] Play -> START GAME: keine StrayPipe-Rohre mehr, keine gruenen runden Kreise (Moos-Huegelchen) mehr. Details STATUS.md oben.

## Naechster Schritt – Waldboden-Wege pruefen (26.12.2026, 23:59 Uhr)
- [ ] Play -> START GAME: Ladebalken laeuft, Wege sind weicher Waldboden (keine Platten/Bordsteine), Raender laufen weich aus, Wege komplett frei und sauber (auch Gras/Steine/Deko am Rand weg), Bruecken/Tore ok. Details STATUS.md oben.

## Naechster Schritt – Ladebalken pruefen (26.12.2026, 23:57 Uhr)
- [ ] Play -> START GAME: Ladebildschirm (Titelbild + DUNGEON CITY) mit Ladebalken, Prozent und Status-Text laeuft echt durch (Held, 4 Hallen, Terrain, Wege, Haeuser, Gegner), kein Freeze, danach nahtlos Spiel. Console ohne Fehler. Details STATUS.md oben.

## Dungeon City – Wege aufgeraeumt + Code-Check (26.12.2026, 23:48 Uhr)
- Janis: „schau das nichts im weg rum steht auf den wegen raeume mal ein bischen auf. und chek den code auf fehler"
- Editor.log geprueft (Stand 1c857f8, Play lief): keine Compile-Fehler, keine Laufzeit-Exceptions, keine Warnungen aus eigenen Scripts (nur CS0618 aus Free_Rocks-ImageEffects). Zeichnungs-Wege gebaut (61/68/76/53 Stuecke), Asset-Haeuser 84, Code-Fallbacks 0, Held Mann mit Ruestung, Hoehen-Terrain aktiv. Aber: „1508 Sachen vom Weg gerauemt" – Sweep musste sehr viel schieben.
- Fehler gefunden: (1) Editor-Levelbau raeumte VOR Mimic/Veridian/Kakteen/NewWorld/JanisAssets4/SafeRoom – danach platzierte Sachen standen wieder auf Wegen. Sweep ans Ende von BuildHalf verlegt. (2) Sonderraeume/Kulisse werden nach dem Hallen-Sweep gebaut – finaler Sweep mit Welt-Segmenten + Hoehen-Korrektur (reground) ueber alle Hallen-Roots, Play + Editor. (3) Geschobenes konnte auf dem naechsten Wegstueck landen (Kurven/Kreuzungen) – ClearPaths jetzt 3 Durchlaeufe. Keep-Liste um MountainBackdrop/DrivableCar/MeadowGrass/BoundaryCollider ergaenzt.
- Statischer Check: Klammern aller Scripts balanciert, keine doppelten Klassennamen, Questgeber (24,30) 2,0 m neben Wegmitte, Auto/Spawn/Cyborg/SafeRoom frei. Nur statische Checks, kein Unity-Lauf.
- Test: Play -> START, Wege komplett frei, Console „Sachen vom Weg gerauemt", keine Fehler. Editor: Level in Szene bauen + Strg+S, Wege frei.

## Dungeon City – Wege frei + Assets statt Code-Designs (26.12.2026, 23:39 Uhr)
- Janis: „und dann seh ich ueberall solche sachen mittem im weg stehen.. ersetze alle code basierten designs durch asets die wir haben"
- Wege frei: IsOnPath haelt jetzt zusaetzlich 0,9 m Abstand zur Wegkante (alle Platzierungen), Ost-Verbinder durchs Tor wird auch freigehalten, und ein Raeum-Sweep nach jedem Hallenbau (DungeonPaths.ClearPaths, Play + Editor) schiebt jede Gruppe, deren Mitte auf einem Weg liegt, seitlich vom Weg (Wege/Bruecken/Haeuser/Tore/Markt bleiben). Console meldet Anzahl.
- Assets statt Code: schneller Gegner (Chamaeleon) jetzt Ghoul-Pack, Brute jetzt MonsterMutant (Code nur Fallback ohne Pack; Ghoul/Swamper/Mutant/Mimic waren schon Pack, Boss-Krake bleibt Code, kein passendes Asset), Questgeber + Vendor jetzt Warrior-Asset-Modell statt Code-Figur/Kapsel, Stray-Kisten/Tonnen jetzt Pack-Props. Haeuser/Baeume/Felsen waren schon Asset-first mit Code nur als Fallback.
- Ehrlich: Monolithen/Ruinenwaende/Torbogen/Kristalle/Leuchtpilze bleiben Code-Teile (kein passendes Pack-Modell da), Auto bleibt Code (kein fahrbares Asset), Boss-Krake Code. Nur statische Checks, kein Unity-Lauf.
- Test: Play -> START, Wege komplett frei befahrbar, Console „Sachen vom Weg gerauemt", Gegner Pack-Modelle, Questgeber/Vendor Modell.

## Dungeon City – Nur eingezeichnete Wege (26.12.2026, 23:38 Uhr)
- Janis: „ok jetzt mach die alten wege weg und lass nurnoch die von mir eingezeichneten." Entfernt: alter Ring, alte Hauptstrassen-Avenue (z=22,5), Markt-Abzweig, alte Abzweige (Safe Room/Level-2-Bogen), Tor-Platz-Scheiben (Ost/Nord) und End-Platz-Scheibe.
- Bleibt nur das Netz je Halle: Sued-/Nord-Querachse (z=12/42), Laengsachsen x=10/17/47, Mittelachse x=27 jetzt durchgehend 12..42 (Safe Room/Questgeber daneben), Diagonalen, D-Schleife Osten. Anschluesse: Ost-Verbinder 47,27 -> 70,27 auf Ost-Laengsachse, Nord-Verbinder ab (27,42), Spawn-Abzweig (1,1)->(7,12) nur Suedwest (Spawn/Auto ans Netz).
- Haeuserzeile + Stray-Deko (Schilder/Kabel/Lichterketten/Laternen/Randsteine) + Torbogen von alter Avenue an Sued-Querachse z=12 verlegt (Haeuser z=5,1/18,9, Terrain-Plateaus mitgezogen). Wege folgen Terrain, Bruecken an Fluss-Kreuzungen, Props meiden Wege per IsOnPath (nur noch Netz-Segmente).
- Balance/Janis_Level unberuehrt. Nur statische Checks, kein Unity-Lauf.
- Test: Play -> START, nur Netz-Wege sichtbar (kein Ring, keine Avenue z=22,5), Spawn/Auto aufs Netz, Tore/Bruecken, Haeuser an Sued-Querachse.

# Aufgaben – SINJAI Workspace

Stand: 26.12.2026

Es gibt nur eine aktive Aufgabe. Alles andere ist pausiert, bis diese Aufgabe abgehakt ist. Maßgeblich für den Projektstand ist zusätzlich `STATUS.md`.

## Naechster Schritt – Wege-Netz + Pink/Zacken pruefen (26.12.2026, 23:05 Uhr)
- [ ] Play -> START + Editor-Uebersicht (Alle Hallen zeigen): Wege als Netz wie rote Zeichnung (Querachsen Sued/Nord, Laengsachsen, Diagonalen, D-Schleife Ost je Halle), Pflaster folgt Terrain-Hoehen, Bruecken wo Wege Fluesse kreuzen, Tore offen. NICHTS pink (auch nicht oben links aussen), keine schwarzen Zacken aussen. Terrain-Hoehen wie 23:00-Eintrag. Details STATUS.md oben.

## Naechster Schritt – Hoehen-Terrain pruefen (26.12.2026, 23:00 Uhr)
- [ ] Play -> START: Terrain nicht mehr eben – vom Spawn Huegel/Senken sichtbar, Hauptstrasse steigt auf ca. 1-1,5 m und faellt zu Bruecken ab. Huegel hochlaufen (Kamera folgt Hoehe), in Senke runter (kein Teleport), Auto Rampen hoch, Gegner laufen Huegel hoch/runter ohne Schweben/Versinken, Loot/Truhen auf Boden, Haeuser/Props nicht schwebend, Tore/Fluesse/Bruecken ok, Console „Hoehen-Terrain aktiv“, FPS/Konsole ok. Details STATUS.md oben.

## Naechster Schritt – Held Mann mit Ruestung + Selbst-Audit pruefen (26.12.2026, 22:50 Uhr)
- [ ] Play -> START: Held ist Mann mit Ruestung (Quaternius Warrior, CC0), laeuft/rennt/schlaegt mit eigenen Animationen, Neon-Axt in der Hand statt Schwert, Cyan-Visier, Mantel-Schuerze, dunkler Trailer-Tint. Console „Held als Mann mit Ruestung“. Kein Start-Banner mehr. Wasserfaelle an Nord-Klippen, mehr/groessere Pfuetzen auf Hauptstrasse. V = Ego unveraendert. Details STATUS.md oben.

## Naechster Schritt – Held als echtes Modell + Trailer-Look pruefen (26.12.2026, 22:49 Uhr)
- [ ] Play -> START: Held ist echtes Cyborg-Modell (keine Polygon-Kugeln), laeuft/rennt/schlaegt mit DoubleL-Animationen, Cyan-Visier, Mantel, Neon-Axt in der Hand, Energie-Ring. Hauptstrasse wie Trailer: Pink/Cyan-Neon, Leuchtpilze am Rand. Console „Held als echtes Modell“. V = Ego unveraendert. Details STATUS.md oben.

## Naechster Schritt – Felswaende (Returnal) + Stray-Stadt pruefen (26.12.2026, 22:49 Uhr)
- [ ] Play -> START: grosse ueberwucherte Felswaende/Klippen als Weltgrenze (zwei Reihen, Moos/Ranken/Leuchtpilze), Tore offen. Hauptstrasse wie Stray: senkrechte Neon-Schilder, Kabel mit Haengelaternen ueber der Strasse, Klima-Kaesten/Rohre/Plakate, Kisten/Tonnen/Pflanzen am Rand, warm Bernstein gegen Teal. Kein Nebel/Pink/Hellblau. Details STATUS.md oben.

## Naechster Schritt – Deko-Felsen zurueck, Mauer bleibt weg pruefen (26.12.2026, 22:42 Uhr)
- [ ] Unity-Fenster anklicken (rekompilieren), Play -> START: Felsgruppen in allen 4 Hallen sichtbar (Ecken/Raender/Park/Ruinen, Console „Deko-Felsen je Halle ...“), KEINE Felsmauer/Felsring, Grenze unsichtbar, Tore/Wege/Hauptstrasse/Fluesse frei, grosse Felsen fest (nicht durchlaufen). Details STATUS.md oben.

## Naechster Schritt – Sunray wirklich weg pruefen (26.12.2026, 22:33 Uhr)
- [ ] Unity-Fenster anklicken (rekompilieren): Console meldet ggf. entfernte Sunray-Objekte aus der Szene. Play -> START: keine Lichtstrahlen mehr (weder Sonnenstrahlen-Sprites noch Cyan-Strahlen an den Nord-Toren), Hauptstrasse/Haeuser unveraendert. Details STATUS.md oben.

## Naechster Schritt – Runray + Rock-Wall weg pruefen (26.12.2026, 22:32 Uhr)
- [ ] Play -> START: keine Runen-Linien/Glow-Runen/SunRays mehr, keine Rock-Wall/Felsring um die Hallen. Grenze unsichtbar (man laeuft nicht raus, Tore offen). Hauptstrasse weiter Blickfang, alle Haeuser Assets. Details STATUS.md oben.

## Naechster Schritt – Alle Haeuser Asset-Modelle + Hauptstrasse Blickfang (26.12.2026, 22:28 Uhr)
- [ ] Play -> START (Nebel aus, klare Sicht): ALLE Haeuser echte Asset-Modelle, keine Code-Box mehr (Nord 6 + Seiten 8 + Sued 4 + grosses Haus + Hauptstrassen-Zeile 5 je Halle = 24 West / 25 Ost, 98 gesamt, plus Veridian/Village/Huette). Hauptstrasse vom Spawn Blickfang: Haeuser dicht/gross beidseitig an der Avenue, Laternen/Lichterketten/Torbogen/Pflaster, Blickachse zum Tor/Endplatz frei. Console-Log "Asset-Haeuser gesamt ..., Code-Fallbacks 0". Ost Ruinen dunkel/schief, ein Haus umgekippt als Asset. Wege/Tore/Fluesse frei, nichts pink, FPS ok. Details STATUS.md oben.

## Naechster Schritt – Nebel aus, klare Sicht (26.12.2026, 22:27 Uhr)
- [ ] Play -> START: kein Nebel, keine Boden-Nebel-Schwaden, klare Sicht auf ganze Map (Level-Design beurteilen). Banner "BIOM 1: OVERGROWN RUINS" bleibt. Licht/Himmel leicht abgedunkelt, nicht grell/flach. Nebel spaeter: Schalter FogEnabled in BiomeMoodZone (ReturnalBiome.cs) auf true. Details STATUS.md oben.

## Naechster Schritt – Boden + Monster-Audio pruefen (26.12.2026, 22:24 Uhr)
- [ ] Play -> START: Held steht auf dem Boden, faellt nicht durch. Stehen bleiben, laufen, springen, ueber Bruecke/Plateau/Tore. Monster erst hoeren, wenn sie nah sind, nicht alle auf einmal am Spawn. Details STATUS.md oben.

## Naechster Schritt – Nebel richtig pruefen (26.12.2026, 22:22 Uhr)
- [ ] Play -> START: Banner "BIOM 1: OVERGROWN RUINS" bleibt. Nebel jetzt neutrales Grau-Blau statt gruen, Stadt/Haeuser klar sichtbar, Ferne weich weg. Boden-Nebel weiche geschichtete Schwaden mit Drift, Wege lesbar. V = Ego, Nebel reduziert. Alle 4 Hallen, FPS/Konsole ok. Details STATUS.md oben.

## Naechster Schritt – Biom-1-Transformation sichtbar pruefen (26.12.2026, 22:18 Uhr)
- [ ] Play -> START: Banner "BIOM 1: OVERGROWN RUINS" muss kommen (Beweis neuer Code). Vom Spawn aus: dunkler Moos/Stein-Boden statt Wiese, dichter gruener Nebel, dunkle Haeuser/Baeume, grosse Ruinenwaende/Monolithen/Torbogen, Teal-Glow + warmes Fensterlicht, Post/Bloom aktiv. Alle 4 Hallen, Wege/Tore frei, FPS/Konsole ok, keine AvatarBuilder-Warnung mehr. Details STATUS.md oben.

## Naechster Schritt – Biom-1-Design einheitlich pruefen (26.12.2026, 22:14 Uhr)
- [ ] Play -> START, alle 4 Hallen: eine ueberwucherte Ruinen-Welt wie Returnal Biom 1 (Ruinenwaende mit Kreis-Loechern, Moos, Boden-Nebel, Teal-Glow dosiert, warmes Fenster-/Laternenlicht), Ost nur waermer statt rot/Magenta, nichts pink/hellblau, Wege/Tore/Fluesse frei, FPS/Konsole ok. Details STATUS.md oben.

## Naechster Schritt – Volle doppelte Map sehen (26.12.2026, 22:04 Uhr)
- [ ] Unity oeffnen: Dialog "Map doppelt so gross" mit "Ja, alle 4 Hallen bauen" bestaetigen (baut + speichert alle 4 Hallen, Janis_Level bleibt). Danach Editor-Uebersicht zeigt 120x120. Play -> START: Banner + Leucht-Saeulen, durch Nord-Tor in Nord-Hallen laufen/fahren. Details STATUS.md oben.

## Naechster Schritt – Compiler + neue Assets pruefen (26.12.2026, 22:02 Uhr)
- [ ] Unity oeffnen, Play -> START: kein Compiler-Fehler-Dialog. Neue Assets sichtbar: VillagePack-Haeuser/Brunnen/Zaeune West, Ruine Ost, Holotna-Baeume/Felsen/Gras, Free Tree, Demo-Fichten, Berg-Kulisse hinter Nord-Hallen. Nichts pink, Wege/Tore frei. Details STATUS.md oben.

## Naechster Schritt – Echte Gebaeude-Modelle pruefen (26.12.2026, 21:32 Uhr)
- [ ] Play -> START: Sued-Haeuser + Turm-Plaetze sind echte Quaternius-Modelle (CC0), Fenster warm, Ost dunkle Ruinen, Kenney-Laternen/Banner dran, nichts pink, Wege/Tore frei. Details STATUS.md oben.

## Die eine Aufgabe – Dungeon City in Unity testen

- [x] `projects/dungeon-city/Playable/` auf dem Windows-PC in Unity 2022.3.20f1 öffnen, kompilieren und im Play Mode testen. Play-Test am 25.12.2026 bestanden ("Es funktioniert", kein Fehler in der Console).

Schritte:
1. Playable-Ordner in Unity 2022.3.20f1 öffnen, Unity-Version und Packages prüfen.
2. Active Input Handling auf `Both` oder `Input Manager (Old)` stellen, da der Code die klassische Input-API nutzt.
3. Kompilieren und alle Fehler aus der Console beheben.
4. Über `ARPG → Create Sample Scene` die Testszene erzeugen, Szene öffnen und Play drücken.
5. Im Play Mode prüfen: Bewegung, Kollisionen, Gegner, Nah-/Fernkampf, Skills, Boss, Drops, HUD und Floor-Wechsel.
6. Ergebnis, Testprotokoll und offene Fehler in `STATUS.md` dokumentieren.

Fertig, wenn: Der Play Mode läuft und das Ergebnis mit Fehlerliste in `STATUS.md` steht. Erst dann abhaken. Statische Prüfung allein zählt nicht.

## Nächster Schritt – Visuellen Fix-Batch im Play Mode prüfen

- [ ] In Unity "Dungeon City → Level in Szene bauen" + Strg+S, dann Play: (1) keine grünen Pflöcke mehr (Gras flach/kurz, Schilf weg), (2) keine lilafarbenen Objekte mehr, (3) Wiesen kleiner, aber insgesamt viel mehr Grün, (4) mehr Bäume, nur an den Wänden, (5) Häuser mit Fassade (Fenster erkennbar, keine kahlen Klötze), (6) Steine auf dem Boden, (7) echtes animiertes Wasser in drei Teichen. Siehe STATUS.md "Dungeon City – Visueller Fix-Batch". Gridness-Materialien sind Standard/Built-in und in URP pink bis zum Material-Upgrade (Edit → Render Pipeline → URP → Upgrade Project Materials).
- [ ] Danach weiterhin offen: Gegner- und Baum-Fix prüfen – (1) Gegner sichtbar und greifen an, (2) Bäume dunkelgrün statt gelb, (3) keine "referenced script is missing"-Warnungen mehr in der Console (25.12.2026, siehe STATUS.md "Dungeon City – Gegner- und Baum-Fix").

## Nächster Schritt – Fehler-Suche vom 26.12.2026 im Play Mode prüfen

Janis (26.12.2026, 00:08 Uhr): "Fehler korrigieren, wenn du welche findest." 20 echte Fehler gefunden und gefixt, Details in STATUS.md "Dungeon City – Fehler-Suche und -Fixes (26.12.2026)".

- [ ] Nur Play (kein Level-Neubau nötig): (1) Bloom/Color-Grading sichtbar (dunkler, satter Look)? (2) Schüsse gehen nicht mehr durch Wände? (3) Blut bleibt auf dem Boden der Höhle/Level 2 statt 8 m nach oben zu schweben? (4) Welle endet erst, wenn alle Wellengegner tot sind (Portal nicht zu früh)? (5) Boss spawnt auf Janis' Etage (auch Level 2)? (6) Quest-Item (Bottich/Essen) auf Level 2 erreichbar? (7) Tod = Wiederbelebung vor Ort mit vollem Leben, 2 s unverwundbar (kein Soft-Lock mehr)? (8) Boss-Dash stoppt an Wänden? (9) Rain-Fehler "Setting the duration..." endgültig weg (Fix in 2210ec4, hier re-verifiziert)?
- [ ] Mit Level-Neubau ("Dungeon City → Level in Szene bauen" + Strg+S, dann Play): (1) graues Viereck in der Kartenmitte weg (Safe-Room-Plane hat jetzt Textur)? (2) Stacheln machen Schaden beim Drüberlaufen? (3) keine Z-Fighting-Flecken mehr in Korridor-Floors? (4) Truhen und Vendor nicht mehr grau?

## Nächster Schritt – Gegner-Texturen + Wege im Play Mode prüfen (26.12.2026)

Janis (26.12.2026, 11:33 Uhr): "Kannst du dich um die richtigen Texturen kümmern für die Gegner? Ich möchte, dass wir heute die Level designen und richtige Wege einbauen, wo man langlaufen kann." Beides gebaut, Details in STATUS.md "Dungeon City – Gegner-Texturen + Wege (26.12.2026)". Janis (26.12.2026, 12:05 Uhr, Präzisierung): Boden und Wege aus den gestern runtergeladenen Asset-Packs bauen, nicht nur aus Code-Primitiven – und die ungenutzten Packs (Cyborg-Pawn, Inferno, Armory, PurePoly) sinnvoll einbauen, wo es ohne großes Risiko geht. Details in STATUS.md "Dungeon City – Wege + Waffen + Lava aus den Asset-Packs (26.12.2026)". Alle 14 Dateien auch auf Janis' PC kopiert und per Read-Back verifiziert (26.12.2026, 12:26 Uhr).

- [ ] In Unity "Dungeon City → Level in Szene bauen" + Strg+S, dann Play: (1) Gegner haben Haut statt flacher Farbe – Chamäleon grüne Schuppen, Ghul fleckig-verrottet, Brute dunkle Platten, Krake/Boss violett glänzend mit Saugnapf-Punkten, (2) Steinwege aus echten EMBERHOLD-Platten (Flagstone, ab und zu Worn/Cracked/Cobble) mit BorderCourse-Bordsteinen als Ring durch alle 6 Räume, Abzweige zum Spawn, Safe Room und Level-2-Bogen, (3) keine Bäume/Props/Gras auf den Wegen, (4) Gegner spawnen nicht auf den Wegen, (5) Wege auf Level 2 genauso da, (6) Gegner tragen echte Schwerter (PurePoly/Armory) statt des Code-Schwert-Würfels – der Held behält seine Neon-Axt, (7) Lava-Tümpel in der Boss-Ecke (Raum 5) und in Raum 2, mit Lavasteinen und Kohlenbecken, (8) Cyborg-Wache im Safe Room (Roboter-Figur, steht neben dem Questgeber) – sieht sie gut aus, bewegt sie sich?
- [ ] Falls etwas pink aussieht (Gridness-/PurePoly-/Armory-Materialien sind teils Standard/Built-in): Edit → Render Pipeline → URP → Upgrade Project Materials. Falls die Lava pink ist: Inferno-Lava ist ein Unity-6-Shadergraph, in 2022.3 evtl. kaputt – dann Bescheid sagen, die prozedurale Lava greift dann (siehe STATUS.md).

## Nächster Schritt – Flüsse statt Seen im Play Mode prüfen (26.12.2026)

Janis (26.12.2026, 12:32 Uhr): "Das Wasser sollen keine Seen sein, sondern kleine Flüsse, wo auch Brücken drüber gehen." Gebaut, Details in STATUS.md "Dungeon City – Flüsse statt Seen (26.12.2026)". PC-Kopie verifiziert (5 .cs-Dateien, Byte-Zahlen + Read-Back auf dem PC).

- [ ] In Unity "Dungeon City → Level in Szene bauen" + Strg+S, dann Play: (1) keine Seen mehr – stattdessen zwei schmale Flüsse (Westfluss durch R0/R3 von Süd nach Nord, Ostfluss durch R2/R5 mit Quell-Becken bei (43,45)), (2) 4 Holzbrücken, wo die Wege die Flüsse kreuzen – begehbar, der Spieler läuft ÜBER den Fluss, (3) Wasser blockiert: kein Durchwaten mehr, nur über die Brücken, (4) Wege verbunden, kein Raum abgeschnitten, (5) keine Bäume/Props/Spawns im Fluss, Brücken frei, (6) Wasser fliesst sichtbar in eine Richtung (Textur-Scroll + Glitzer flussabwärts).
- [ ] Falls eine Brücke fehlt oder der Weg an einer Kreuzung blockiert ist: Bescheid sagen (welche Brücke, welcher Weg). Falls etwas pink aussieht: Edit → Render Pipeline → URP → Upgrade Project Materials.

## Nächster Schritt – Echte SFX statt Game-Boy-Sound im Play Mode prüfen (26.12.2026)

Janis (26.12.2026, 12:37 Uhr): "Schau mal wegen Sound FX, das hört sich alles so Gameboy-mässig an." Alle SFX waren bisher im Code synthetisiert (Sinus/Rauschen). Jetzt echte Aufnahmen (CC0, Kenney + OpenGameArt), Details in STATUS.md "Dungeon City – Echte SFX statt Game-Boy-Sound (26.12.2026)". Die Audiodateien liegen nur auf dem PC (`Assets/Resources/DungeonCitySFX/`, 16 OGG, ca. 230 KB) – NICHT im Repo (GitHub-Verbindung lädt nur Text). Der Code lädt sie per `Resources.Load` und fällt still auf den synthetisierten Sound zurück, wenn eine Datei fehlt. PC-Kopie folgt nach dem Push (PC ist online).

- [ ] In Unity Play drücken (kein Level-Neubau nötig, nur Play – die Sounds hängen an den bisherigen Aufrufpunkten): (1) Schwert-Schwung = echter Swish statt Rauschen? (2) Plasma-Schuss = kurzer Laser statt Piep? (3) Treffer/Crit = echter Metall-Impact? (4) Tod/Boss-Tod = dumpfer Impact / tiefe Explosion? (5) Level-Up = aufsteigender PowerUp-Sound statt Sinus-Arpeggio? (6) Portal = Phaser-Sweep? (7) Donner = echtes Rumpeln (2 s)? (8) Gegner-Growls = echte Zombie-Groans statt Säge-Synth? (9) Pickups: Gold = echte Münzen, XP/Heil/Item = Bestätigungs-Chimes statt Piepsen? (10) Musik bleibt wie bisher (synthetisierte 48-s-Dunkel-Loop, nicht angefasst).
- [ ] Falls ein Sound weiterhin nach Game Boy klingt: Bescheid sagen, welcher – dann greift dort noch der synthetisierte Fallback (Datei fehlt oder Import noch nicht fertig – nach dem Kopieren Unity einmal neu starten, damit der Import fertig ist).

## Nächster Schritt – Trennwände raus + Terrain-Umbau im Play Mode prüfen

Janis (26.12.2026, 13:18 Uhr): "Kannst du die Trennwände im Level entfernen, nur die äußeren sollen da sein." Zusatz (13:21 Uhr): "Das Terrain muss anders aufgebaut werden, es ist ja einfach alles wahllos irgendwohin platziert worden, die Gebäude stehen mitten im Weg rum." Details in STATUS.md "Dungeon City – Trennwände raus + Terrain-Umbau (26.12.2026)".

- [ ] In Unity "Dungeon City → Level in Szene bauen" + Strg+S, dann Play: (1) keine Trennwände mehr – nur die 4 Außenwände, das Level ist eine große offene Halle? (2) Überall begehbar, keine unsichtbaren Wände, keine Phantom-Kollisionen? (3) Flüsse + 4 Brücken noch ok (Flüsse laufen jetzt frei, ohne Wanddurchlässe)? (4) Wege frei – keine Gebäude, Bäume oder Props auf den Steinwegen? (5) Häuser nur an den Rändern (Südwand + Ostwand), Sichtachsen von den Wegen frei? (6) Fackeln an den Außenwänden (je 3 pro Seite, 4 mit Flickerlicht)? (7) Lava sichtbar – nicht mehr im Turm versteckt (Boss-Ecke + Raum 2)? (8) Spielplatz ist weg (kommt erst wieder, wenn ein Platz frei ist)?

## Nächster Schritt – Eine große Ebene + Lava-Felsen kleiner im Play Mode prüfen (26.12.2026)

Janis (26.12.2026, 15:40 Uhr): "Kannst du diese Lava Dinger da, diese Riesenteile, die da im Level stehen, kannst du die ein bisschen kleiner machen? Und die so an die Ränder ziehen?" Zusatz: "weil das geht in die untere Ebene" (die Felsen ragten unter den Boden in Level 2). Dann erst: "Die untere Ebene müssen wir eh mal wegmachen, weil ich will mich erstmal eine Ebene widmen." Korrektur (15:41 Uhr): "Benutz lieber die untere Ebene und tu die an die erste Ebene dran. Dass wir eine größere Ebene haben." Details in STATUS.md "Dungeon City – Eine große Ebene + Lava-Felsen kleiner (26.12.2026)".

- [ ] In Unity "Dungeon City → Level in Szene bauen" + Strg+S, dann Play: (1) ein großes Level – Ost-Halle hängt östlich daneben, Durchgang in der gemeinsamen Wand (12 m breit, Licht drin), überall begehbar, kein Loch und kein Portal nach unten? (2) Verbinder-Steinweg durch den Durchgang, Ringe in beiden Hallen, Brücken über die Flüsse in beiden Hallen? (3) Fackeln nur an den echten Außenwänden (je 3 an Süd/Nord/West/Ost des großen Levels, keine an der gemeinsamen Wand)? (4) Lava-Felsen klein (1,0–1,5 m) und an den Rändern neben den Tümpeln, nichts ragt unter den Boden? Lava-Tümpel + Kohlenbecken noch sichtbar und glühend (jetzt in beiden Hallen)? (5) Wellen laufen endlos auf der großen Ebene weiter – "WELLE GESCHAFFT!", nächste Welle nach 3 s, Boss (Krake) alle 5 Wellen, Spawns in beiden Hallen, Gegner finden durch den Durchgang? (6) Questgeber, Safe Room, Cyborg-Wache, Loot/Truhen wie bisher (West-Halle), Quest-Items erreichbar?
- [ ] "Dungeon City → Level 2 darunter bauen" baut nichts mehr (stillgelegt, nur Log-Hinweis) – die zweite Halle kommt jetzt mit "Level in Szene bauen" daneben. Altes Level 2 unter dem Boden wird beim Neubau und beim Play entfernt.

## Nächster Schritt – Schöne Welt + Hauptweg im Play Mode prüfen (26.12.2026)

Janis (26.12.2026, 15:44 Uhr): "Jetzt nimm das alles und mach eine schöne Welt draus." Zusatz (15:45 Uhr): "Ein Weg, der von vorne bis hinten durchgeht." Details in STATUS.md "Dungeon City – Schöne Welt + Hauptweg (26.12.2026)".

- [ ] In Unity "Dungeon City → Level in Szene bauen" + Strg+S, dann Play: (1) Hauptstraße erkennbar – breiterer Weg (3,4 m) vom Spawn durch die West-Halle, durchs Tor bis ans hintere Ende der Ost-Halle (End-Platz vor Haus 2), mit Laternen und Randsteinen als Führung? (2) West-Halle = Stadt: Marktplatz am Safe Room (Stände, Bänke, Banner), Lagerfeuer-Platz, Brunnen, Park-Ecke, warmes Licht? (3) Ost-Halle = Wildnis: Friedhof, Ruinen, kaputter Karren, mehr Kristalle/Leuchtpilze, kaltes Cyan-Licht? (4) Durchgang als Tor: Säulen + Balken, Banner, Kohlenbecken, Wegweiser, Runen-Ring? (5) Flussufer mit Steinen/Schilf, Brücken frei (Hauptweg-Brücken breiter)? (6) Nichts blockiert: Hauptstraße/Ring/Abzweige begehbar, Wellen/Boss/Quest/Loot wie bisher, Gegner finden durchs Tor? (7) FPS ok (neue Deko + wenige neue Lichter)?
- [ ] Falls etwas pink aussieht (Gridness-Banner/Tränke): Edit → Render Pipeline → URP → Upgrade Project Materials. Falls Deko im Weg steht oder eine Laterne im Fluss: Bescheid sagen, wo.

## Nächster Schritt – Lichtbögen im Play Mode prüfen (26.12.2026)

Janis (26.12.2026, 15:48 Uhr): "Kannst du mal gucken, diese Lichtbögen, die da sind, kann man das machen, dass das ein geiler Lichtbogen ist oder kann man da schönere Effekte mit einbauen?" Details in STATUS.md "Dungeon City – Lichtbögen (26.12.2026)".

- [ ] In Unity "Dungeon City → Level in Szene bauen" + Strg+S, dann Play und Gewitter abwarten (erster Einschlag nach ca. 8–15 s, danach alle 12–25 s): (1) Blitz als gezackter Lichtbogen mit Nebenästen statt starrer Würfel-Segmente, jedes Mal anders? (2) Heller weiß-cyaner Kern mit breitem Glühen (Bloom), schnelles Flackern und Formwechsel (Restrikes) statt gleichmäßigem Ausblenden? (3) Einschlag sichtbar am Boden (6–15 m vom Spieler) mit Flash-Licht, Funken und Brandfleck, Donner kurz danach? (4) Am Tor springen kleine Cyan-Lichtbögen zwischen den Torsäulen (meist über die ganze Öffnung, manchmal nur ein Teilstück), dezent und nicht dauerhaft blendend, Durchgang bleibt frei? (5) FPS ok, keine Console-Fehler?
- [ ] Falls der Blitz zu dick/dünn, zu hell oder das Tor zu wild ist: Bescheid sagen, dann werden Breite/Intensität/Häufigkeit nachgestellt.

## Nächster Schritt – Licht-Pass + lilane Sachen im Play Mode prüfen (26.12.2026)

Janis (26.12.2026, 15:52 Uhr): „Nur das mit dem Licht müssen wir noch machen, ne?" und „Guck mal nach diesen lilanen Sachen auch." Beides gebaut, Details in STATUS.md „Dungeon City – Licht-Pass + lilane Sachen weg (26.12.2026)". Pinke Pack-Materialien werden jetzt automatisch auf URP umgestellt – kein manuelles „Upgrade Project Materials" mehr nötig.

- [ ] In Unity „Dungeon City → Level in Szene bauen" + Strg+S, dann Play: (1) nichts mehr lila/pink – Gridness-Props (Kessel, Töpfe, Tränke, Regal, Banner), Gegner-Waffen, Regen, Markt/Friedhof/Ruinen/Tor? (2) Licht besser: Sonne schräg von oben mit weichen Schatten, alles gut lesbar, Atmosphäre noch dunkel genug? (3) West warm / Ost kalt, Lava-Glühen und Tor-Cyan noch erkennbar, Neon glüht ohne auszubrennen? (4) FPS ok, keine Console-Fehler?
- [ ] Falls zu hell/dunkel oder Schatten zu hart/weich: Bescheid sagen, Lichtwerte werden nachgestellt (Geschmackssache).

## Nächster Schritt – Terrain-Batch im Play Mode prüfen (26.12.2026)

Janis (26.12.2026, 15:55–15:57 Uhr) nach dem Play-Test: „Ich sehe überall jetzt weiße Bäume und überall so grüne Kreise. Was sollen diese grünen Kreise sein? Soll das Wiese sein?" + „Wenn es Wiese sein soll, dann mach bitte Wiese draus. Dass es aussieht wie Wiese." + „Wieso steht da einfach irgendwo ein Regal rum, Alter?" + „Müssen das alles einzelne Texturen sein, auch der Boden, oder kannst du da nicht eine Textur draus machen?" + „Und warum hängen da so Flaggen aus dem Level raus?" + Banner „viel kleiner machen". Dazu (15:59–16:00 Uhr): „Ich würde gerne, dass das Terrain halt geil aussieht. ... Guck mal auch wegen den Felsen, dass die Felsen an den Wänden sind. Also dass nicht eine Mauer eine Wand ist, sondern dass Felsen da sind." + „Gibt's nicht irgendein Asset, dass man das Terrain so erstellen kann, auch mit Bergen? Und so weiter." Alles in einem Batch gefixt, Details in STATUS.md „Dungeon City – Terrain-Batch: weiße Bäume, eine Boden-Textur mit echter Wiese, Props/Banner, Felsring + Berg-Kulisse (26.12.2026)".

- [ ] In Unity „Dungeon City → Level in Szene bauen" + Strg+S, dann Play: (1) Bäume wieder dunkelgrün/braun statt weiß (beide Hallen, Park-Ecke; toter Baum am Friedhof darf grau bleiben)? (2) Keine grünen Kreise mehr – Boden ist eine große Textur mit eingemalter Wiese/Erde/Moos, West mehr Wiese, Ost dunkleres Moos, Erde an Wegen/Flüssen/Häusern? (3) Wiese liest sich von oben sofort als Wiese (Pack-Gras, Blumen, Halme)? (4) Regal/Möbel nur noch in sinnvollen Gruppen (Markt-Lager, Haus-Vorplatz, Wand-Lager, Alchemie-Ecke), nichts einzeln mitten in der Halle? (5) Banner klein und sauber an Wänden/Tor-Säulen/Marktständen, nichts ragt aus dem Level? (6) Felsring statt Mauer: große Felsen entlang aller Außenwände, Durchgang/Tor/Flüsse/Fackeln frei und sichtbar? (7) Berg-Kulisse über der Felswand sichtbar, Level steht in einer Landschaft statt in einer Box, Terrain wirkt insgesamt „geil"? (8) Nichts pink, Licht noch gut, FPS ok, keine Console-Fehler?

## Nächste Schritte – Asset-Packs (nicht jetzt, erst nach dem Play-Test oben)

Was nicht sauber passt, wurde NICHT halb eingebaut:
- [ ] RPG-Animationen (DoubleL) auf die Cyborg-Figur legen: Die .anim-Clips brauchen eine geriggte Figur mit Animator – die gibt es jetzt (Cyborg-Pawn). In Unity: einen RPG-Walk/Attack-Clip dem Cyborg-Animator zuweisen und prüfen, ob er läuft und zum Laufen passt. Erst dann als Gegner-Bewegung nutzen.
- [ ] Cyborg-Pawn als Brute-Ersatz: Wenn die Wache im Safe Room gut aussieht und sich bewegt, denselben Prefab als Körper für den Brute-Gegnertyp verdrahten (statt HumanoidBuilder) – mit Fallback auf die Code-Figur. Vorher prüfen: Das Prefab hat kein Avatar-Feld (m_Avatar leer) – falls die Konsole eine Avatar-Warnung zeigt oder die Figur steif steht, erst den Avatar in Unity zuweisen.
- [ ] Lava-Schaden: Die Lava-Tümpel sind vorerst nur Deko (kein Schaden). Wenn Janis will: Trigger + Schaden beim Reingehen (wie die Stacheln).
- [ ] Fantasy-Armory-Rüstung für den Helden: Das Pack hat Helme/Schulterplatten/Schilde – als nächstes, wenn Janis will, statt der Code-Schulterplatten.
- [ ] Inferno-VFX (FX_Smoke/FX_Dust/FX_Fog) in der Boss-Ecke prüfen – Rauch über der Lava, wenn die Shader in 2022.3 laufen.

## Nicht anfangen, bis die Aufgabe fertig ist

- Keine neuen Audits, keine neuen ZIP-Pakete, kein 2D-Prototyp.
- Keine Touch-Steuerung, kein Android-Build.
- Kein YouTube-Skript, kein Ollama-Agent.

## Pausiert

Alle früheren Aufgaben sind pausiert. Die vollständige Liste steht in der Version vom 19.12.2026 in der History.


## Nächster Schritt – SFX, Held, Krake, Janis_Level, Sonne/Wasser/Wiese prüfen (26.12.2026)

Janis (26.12.2026, 16:02–16:05 Uhr): „Schau auch nochmal nach den Soundeffekten. Und nach der Spielfigur, dass die Spielfigur langsam mal so aussieht wie die Figur, die da sein soll." + „Und dann brauchen wir ein richtiges Kraken-Ding. Das sieht auch immer noch komisch aus." + „Ja, aber ich will das ja auch selber einbauen können." + „Denk auch an den Lichteffekt, an das Wasser, an die Wiese, an den Weg, an die Bäume, an die Felsen." + „Guck mal, was du damit gemacht hast mit der Sonne. Das sieht auch komisch aus. Das ist einfach nur so ein Fleck auf dem Boden." + „Bäume sind immer noch grün" + „Und das Wasser sieht immer noch grün aus." + „Und denk an die Wiese." Alles in einem Batch, Details in STATUS.md „Dungeon City – SFX-Check, Held wie Konzept, echte Krake, Janis_Level, Sonne/Wasser/Wiese/Bäume (26.12.2026)".

- [ ] In Unity „Dungeon City → Level in Szene bauen" + Strg+S, dann Play: (1) Sounds besser/vollständiger – Schritte, Spieler-Treffer, Dash/AOE/Beam, Wellen-Start, Boss-Gebrüll, Regen hörbar, nichts nervt, nichts zu laut? (2) Held sieht aus wie die Konzeptfigur (Mantel, Rüstung, Visor, Neon-Axt, Energie-Ring), Animation flüssig (Laufen, Angriffs-Bogen, Mantel schwingt)? (3) Krake sofort als Krake erkennbar (Dom, Augen, 8 Tentakel mit Saugnäpfen), Tentakel wellen sich, vordere schlagen zu, Boss bedrohlich? (4) „Janis_Level" ist in der Hierarchy da; etwas hineinziehen, Strg+S, neu bauen – es ist noch da? (5) Kein Lichtfleck mehr auf dem Boden, Licht gleichmäßig, Schatten von der Sonne da? (6) Wasser dunkelblau statt grün (Flüsse + Brunnen), Glanz bleibt? (7) Wiese liest sofort als Wiese (dichteres Gras, mehr Blumen), Bäume dunkelgrün statt hell, Stämme braun? (8) Weg/Felsen/Licht/Wasser sonst unverändert gut, FPS ok, keine Console-Fehler?
- [ ] RPGAnimationsPackFREE ist nur heruntergeladen, NICHT importiert. Wenn echte Animationen gewünscht: Janis importiert das Pack selbst (Package Manager → My Assets → Import), dann wird verdrahtet. Die prozedurale Animation trägt bis dahin.

## Nächster Schritt – Compiler-Fehler-Fix prüfen (26.12.2026)

Janis (26.12.2026, 16:07 Uhr): Unity-Dialog „contains compilation errors", CS1061 receiveShadow. Tippfehler in 5 Dateien gefixt (receiveShadows), Details in STATUS.md „Dungeon City – Compiler-Fehler-Fix receiveShadows (26.12.2026)".

- [ ] Unity neu öffnen: kein Fehler-Dialog mehr, Console ohne rote Fehler? Dann „Level in Szene bauen" + Strg+S, Play: Flaggen klein und sauber, Bäume dunkelgrün, Terrain/SFX/Held/Krake/Janis_Level sichtbar?

## Nächster Schritt – Flaggen/Bäume/Wiese/Returnal-Polish + Play baut immer frisch (26.12.2026)

Janis (26.12.2026, 16:12 Uhr): „Kümmer dich mal um die Flaggen. Und um die Bäume, dass die endlich wieder grün sind. Und um die Wiese. Dass alles voll mit Wiese ist. Und denk an Returnal, ey." Details in STATUS.md „Dungeon City – Flaggen/Bäume/Wiese/Returnal-Polish + Runtime-Selbstheilung (26.12.2026)".

- [ ] Einfach Play drücken (KEIN „Level in Szene bauen" nötig – Play baut jetzt immer frisch aus dem Code, alter Szenen-Stand kann nicht mehr erscheinen; „Janis_Level" bleibt): (1) Flaggen klein (ca. 1,1 m), flach an Felswand/Tor/Markt, nichts hängt in der Luft oder aus dem Level? (2) Bäume klar grün (dunkles Dungeon-Grün), Stämme braun, beide Hallen? (3) Alles voll Wiese – dichtes Gras + Blumen überall außer Wegen/Flüssen/Plätzen? (4) Returnal-Look: Felsen/Berge, Leuchtpilze/Pods/Kristalle, kalter Nebel, warmes Stadtlicht West gegen kaltes Ost? (5) Nichts pink, FPS ok, keine Console-Fehler?
- [ ] Für den Editor-Stand weiterhin: „Dungeon City → Level in Szene bauen" + Strg+S. Eigene Sachen gehören unter „Janis_Level" – nur die überleben jeden Neuaufbau und erscheinen auch im Play.

## Nächster Schritt – Felsen an den Rändern, Spawn frei, kein Durchlaufen prüfen (26.12.2026)

Janis (26.12.2026, 16:14 Uhr): „Manche Bäume sind jetzt verschwunden unter dem Felsen. Und ich spawne auch im Felsen." + „Ja, die Felsen müssen ein bisschen mehr an die Ecken ran." + „Ich kann auch durch die Felsen laufen." Details in STATUS.md „Dungeon City – Felsen an die Ränder, Spawn/Bäume frei, kein Durchlaufen (26.12.2026)".

- [ ] Einfach Play drücken: (1) Spawn frei auf dem Weg, nicht im Felsen? (2) Kein Baum verschwindet im Felsen, Bäume sichtbar vor der Felswand? (3) Felswand geschlossen an den Rändern/Ecken, frisst keine Spielfläche mehr, Durchgang/Flüsse/Fackeln/Banner frei? (4) Innen-Felsen (Felsgruppen/Geröll) nicht mehr durchlaufbar, Gegner laufen drumherum statt hindurch? (5) FPS ok, keine Console-Fehler?

## Faktensog – Bhopal-Video (Janis' Go vom 26.12.2026)

Janis: „Du könntest jetzt auch weiter an den Videos arbeiten, ne?" – Voiceover, Bilder, Video-Entwurf, Thumbnail und YouTube-Texte sind gebaut (Details: `projects/youtube/bhopal-produktion-2026-12-26.md`).

- [ ] Janis hört/schaut den Entwurf (`your_files/faktensog-bhopal/bhopal-video-entwurf.mp4`, 8:50 Min.): Stimme ok? Tempo ok? Bilder ok?
- [ ] Optional: Untertitel einbrennen, dezente Hintergrundmusik (lizenzfrei), Feinschnitt.
- [ ] Upload erst nach Janis' ausdrücklichem Ja. Vorher nichts hochladen.

## Nächster Schritt – Sichtbare Schüsse + alle SFX überarbeitet prüfen (26.12.2026)

Janis (26.12.2026, 16:18 Uhr): „Kannst du auch gucken, dass man sieht, wenn man schießt?" + „Und die Treffer müssen sich nicht anhören wie so komische. Bearbeite mal die Soundeffekte, ohne Scheiß, alle." Details in STATUS.md „Dungeon City – Sichtbare Schüsse + SFX-Overhaul (26.12.2026)".

- [ ] Einfach Play drücken und kämpfen: (1) Schüsse als dicke Cyan-Bolzen mit Schweif + Mündungsblitz + Einschlag-Funken klar sichtbar? (2) Boss (Krake) schießt rote Bolzen – Ankündigung + Ausweichen geht? (3) Beam (R) als sichtbarer Strahl, AOE (F) mit Schockwelle, Schwertbogen sichtbar? (4) Treffer klingen satt/fleischig statt Metall-„Pling", kein Sound komisch/schrill/zu laut oder zu leise, Schritte gleichmäßig? (5) FPS ok, keine Console-Fehler?

## Nächster Schritt – Ego-Perspektive als Umschalter prüfen (26.12.2026)

Janis (26.12.2026, 16:22 Uhr): „Wie wäre das jetzt, wenn ich hingehen will und sage, mach mir daraus eine Ego-Perspektive?" Umschalter vorgeschlagen, Janis: „Okay, mach mal." Details in STATUS.md „Dungeon City – Ego-Perspektive als Umschalter (26.12.2026)".

- [ ] Einfach Play drücken (Start wie bisher in Diablo-Ansicht), dann V: (1) Ego-Perspektive auf Kopfhöhe, Einblendung „Ego-Perspektive", Maus schaut (Cursor gefangen), Held-Körper nicht im Bild, Waffe/Axt unten rechts sichtbar (1 = Axt, 2 = Gun)? (2) WASD relativ zur Blickrichtung, Shift Sprint, Leertaste Sprung, Linksklick schießt/schlägt ins Fadenkreuz (Bolzen + Mündungsblitz + Treffer-Marker), Rechtsklick/Q Dash, F AOE, R Beam in Blickrichtung? (3) Welt von unten: Felsen/Häuser/Berge/Wiese sehen gut aus, nichts schwebt, keine Löcher, HUD + Fadenkreuz lesbar? (4) V zurück: Einblendung „Diablo-Ansicht", Top-Down wie vorher, Maus frei; ESC im Ego-Modus geht ebenfalls zurück und gibt die Maus frei? (5) Gegner/Wellen/Boss/Quest/Loot unverändert, FPS ok, keine Console-Fehler?
- [ ] Falls Maus zu schnell/langsam, Waffe zu groß/klein oder Kamera zu hoch/niedrig: Bescheid sagen, dann wird nachgestellt. Ego ist PC-Modus; Top-Down bleibt Mobile-Standard.

## Nächster Schritt – Ego-Kamera höher prüfen (26.12.2026)

Janis (26.12.2026, 16:30 Uhr, nach Play-Test, Ego-Modus läuft): „Aber die Kamera muss höher sein. Die ist zu weit unten." Augenhöhe 1,65 m → 2,00 m angehoben (FirstPersonMode.cs), Viewmodel steigt mit der Kamera.

- [ ] Play drücken, V: Kamera jetzt auf Kopfhöhe (2,00 m), Fadenkreuz/Schüsse und Waffe unten rechts passen, nichts wirkt zu hoch/niedrig?

## Nächster Schritt – Schlag/Gegner/Axt/Felsen/Auto/Quest/Loot/Blut prüfen (26.12.2026, 16:31–16:33 Uhr)

Janis Play-Test-Feedback: Schlag-„Strich", schwebende Gegner, Axt geiler, durch Felsen laufen, Auto fahren (bestätigt „Ja"), Sachen auf dem Weg, Questgeber im Boden + nicht ansprechbar, Loot als Waffe/Herz, Blut wie Blut. Alles in einem Batch gebaut, Details in STATUS.md.

- [ ] Play, START: Top-Down Axt schlagen (dicker Pink/Cyan-Bogen, kein Strich), Gegner-Füße auf Boden/Brücke, Felsen fest, Wege frei, Questgeber sichtbar + „E – Reden" (Dialog, im Ego Tasten 1/2), Auto am Spawn mit E einsteigen, WASD/Shift/Leertaste fahren, Gegner überfahren, E aussteigen, Loot (Waffe/Herz/Münzen) + Blut (Spritzer/Lachen) prüfen. Dann V: Ego-Bogen vor Kamera, Axt fett, Auto-Verfolgerkamera, Quest-Dialog per Tasten. Console-Fehler melden.

## Nächster Schritt – Neue Assets prüfen (26.12.2026, 16:54 Uhr)

Janis: „Guck mal ich habe ein paar Assets reingeladen guck mal, ob du damit was Geiles anfangen kannst." Gefunden + eingebaut, Details in STATUS.md „Dungeon City – Neue Assets eingebaut".

- [ ] Play, START: (1) Fallen-Truhen (2 pro Halle, abseits der Wege) – nah rangehen, Truhe wackelt, Mimic-Wesen bricht raus, jagt dich, beißt, Loot (Item + Gold) nach Kill? (2) Schwere Gegner sind jetzt echte MonsterMutant-Monster mit Lauf-/Angriffs-/Treffer-Animation statt Code-Ghul? (3) Vogelschwärme kreisen über beiden Hallen? (4) Echte Veridian-Häuser an der West-Stadt-Kante (fest, nicht auf Wegen)? (5) Cyborg-Wächter im Safe Room mit RPG-Idle + Dialog-Gesten (DoubleL)? (6) Nichts pink, keine roten Console-Fehler, FPS ok?
- [ ] ALP GrassFlowersFREE ist nur Texturen/Terrain-Demo ohne Prefabs – nicht eingebaut, Wiese bleibt wie sie ist. DoubleL-Clips gehen nicht auf den Helden (Code-Figur ohne Skelett, Key-Art-Look bliebe sonst nicht) – sie laufen auf dem Cyborg.

## Nächster Schritt – Ghoul + Alien-Kakteen prüfen (26.12.2026, 16:59 Uhr)

Janis: „Ich habe noch mehr importiert." Gefunden: Ghoul (AnkleGrabber) + 3D Sci-fi Alien Cactus. Eingebaut, Details in STATUS.md.

- [ ] Play, START: (1) Kleiner schneller Ghoul-Beißer taucht in den Wellen auf, rennt/beißt/animiert richtig, Füße auf Boden, nicht pink? (2) Leuchtende Alien-Kakteen-Gruppen an den Rändern (Ost mehr als West), nicht auf Wegen, fest (nicht durchlaufen)? (3) Keine roten Console-Fehler, FPS ok?

## Nächster Schritt – Hausdesign-Pass prüfen (26.12.2026, 17:02 Uhr)

Janis: „Mach einfach an dem weiter und guck mal wegen dem Hausdesign nochmal, ja?" Einheitlicher Hausstil für West-Stadt (Code-Häuser + Türme + Veridian) und Ost-Ruinen, Details in STATUS.md „Dungeon City – Hausdesign-Pass".

- [ ] Einfach Play drücken (Play baut frisch aus dem Code), durch die West-Stadt laufen und mit dem Auto fahren, dann V für Ego: (1) Code-Häuser, Türme und die 3 Veridian-Häuser wirken wie eine Stadt (Stein/Holz/Putz, Schindeldächer, warme Fenster, Fensterläden/Blumenkästen, Hausnummern, Laternen, Schornsteinrauch)? (2) Vorgärten mit Zaun/Tor vor den Häusern, Tor offen, Zaun fest (nicht durchlaufen/durchfahren), Wege/Brücken/Tor/Spawn/Quest/Auto-Strecke frei? (3) Veridian-Häuser stehen jetzt wirklich da (2 an der Westwand, 1 Südost-Ecke), Front zur Straße, Füße auf dem Boden, nicht im Turm/Weg? (4) Ost-Halle: Ruinen und umgekipptes Gebäude gleiche Bauart wie West, nur kaputt (Trümmer, Brandspuren, kaputte Zäune, Ranken, Leuchtpilze)? (5) Nichts pink, nichts schwebt/sinkt, FPS ok, keine roten Console-Fehler?

## Nächster Schritt – Returnal-Leveldesign prüfen (26.12.2026, 18:11 Uhr)

Janis: „schau dir auch mal bitte returnal an .. und dann unser level design :) bau das mal schöhn :)" Gebaut, Details in STATUS.md „Dungeon City – Returnal-Leveldesign".

- [ ] Einfach Play drücken: (1) Dunkle Alien-Monolithen mit leuchtenden Kreis-Löchern und Glyphen an Ecken/Rändern, von Spawn/Hauptstraße aus sichtbar, fest (nicht durchlaufen), nichts auf Wegen? (2) Torbogen über der Hauptstraße (West + Ost), Durchfahrt mit Auto frei, Ranken/Glühkugeln hängen darüber? (3) Statuen-Fragment mit leuchtendem Auge + schiefer Mast mit Kabeln? (4) Schwebende Kristalle + Sporen in der Luft, Glyphen-Steine an den Rändern, Leucht-Adern im Boden? (5) West grün-blau wie überwucherte Ruinen, Ost rot wie Wüste (roter Boden/Nebel, Magenta-Licht), Stimmung wechselt beim Durchs-Tor-Laufen? (6) V Ego: sieht es von unten aus wie Returnal? FPS ok, keine roten Console-Fehler?

## Häuser: eine Textur (Janis, 2026-12-26 18:14 Uhr)
- [x] Code-Häuser West + Ruinen Ost + Türme: EINE prozedurale Atlas-Textur (1024x1024) statt vieler Einzel-Texturen – Putz/Stein/Holz/Schindeln/Ziegel, warmes/dunkles/Teal-Fenster, Tür, Rahmen, Fundament, Fensterladen in einer Textur; Teile zeigen per UV-Remap auf ihre Region, Stilfarbe tönt dieselbe Textur, Fenster-Glow über Emission desselben Atlas.
- [ ] Janis-Test: Play – Häuser sehen aus wie vorher (Fenster warm leuchtend), Ruinen dunkel, keine pinken Flächen, FPS ok.
- Hinweis: Veridian-Prefabs behalten ihre Pack-Materialien (ohne Eingriff in Pack-Assets nicht auf eine Textur zu bringen), bleiben farblich angeglichen.

## Dungeon City – Echtes Gameplay-Video (26.12.2026, 18:35 Uhr)

Janis hat echtes Gameplay aufgenommen (Win+G) und als nicht gelistet hochgeladen (https://youtu.be/NI8ioi1V9Yc). Wunsch: nur das Gameplay rausschneiden, kein Programm drumherum.

- [x] Rohmaterial heruntergeladen (2:29 Min., 1920x1014, Ton stumm), exakt auf den Game-View gecroppt (keine Unity-Editor-Oberflaeche in keinem Frame, visuell geprueft), Scene-View-Anfang (0-21 s) rausgeschnitten.
- [x] Schnitt fertig: `your_files/dungeon-city-gameplay/dungeon-city-gameplay.mp4` (1920x1080, 1:43 Min., Synth-Loop, Titel nur fuer Sichtbares: Kampf/Ego-Modus/Stadt/Faehigkeiten/Top-Down Fluesse+Bruecken; kein Auto/Mimic im Material), `thumbnail.jpg` (echtes Standbild), `youtube-texte.md`. Details: `projects/youtube/dungeon-city-gameplay-2026-12-26.md`.
- [ ] Janis schaut den Schnitt an. Upload auf YouTube @Sinajko erst nach seinem ausdruecklichen Ja.

- Gameplay-Video mit Sprachuntermalung ansehen (dungeon-city-gameplay-voice.mp4), dann Upload entscheiden.

## Map doppelt so groß (Janis, 2026-12-26 19:41 Uhr)
- [x] Spielfläche verdoppelt: 2x2 Hallen statt 2, Arena 120x120 m (x/z -3..117) statt 120x60, Fläche exakt x2. Südwest Stadt (Spawn/Safe Room/Quest/Auto), Südost Crimson, Nordwest Stadt, Nordost Crimson; Durchgänge + Verbinder-Wege + Tor-Plätze an allen gemeinsamen Wänden, Hauptstraße weiter durchgehend, Nord-Verbinder als geprüfte Route.
- [x] Alles skaliert mit: 24 Spawn-Zonen (Spawns in Spielernähe), Pathfinder 120x120, eine Boden-Textur 2048x2048 (Quadrant je Halle), Felsring/Berge um die neue Map, Mimic/Vögel/Kakteen/Veridian je Halle, Trickle-Cap 16, Truhen-Cap 5.
- [ ] Janis-Test: Play, Hauptstraße abfahren, durchs Ost-Tor und Nord-Tor, Nord-Hallen ansehen – fühlt es sich doppelt so groß an, FPS ok, keine roten Fehler?

## Neue Assets sichten + anwenden (Janis, 2026-12-26 19:55 Uhr)
- [x] 8 neue Packs gesichtet (TerrainDemoScene_URP, Vegetation Part1, Yughues Cobble, Swamper, GreenBug Stumps, RTS Sci-Fi, Ultimate Nature Starter, Wood Cabin). Compile-Blocker gefunden+behoben: TerrainDemo-Demo-Skripte brauchten Unity VisualScripting – Scripts-Ordner in Papierkorb (wiederherstellbar).
- [x] Verwendet: Swamper neuer Gegner-Typ (15% der Nahkämpfer, Brute 25→10%), RTS-Strukturen/Türme/Wracks Ost, Ultimate-Nature Fichten/Klippen/Pilze/Büsche/Stämme, Vegetation-Kakteen/Agaven Ost + Blumentöpfe West, echte Stümpfe, Holzhütte Nordwest, TerrainDemo-Felsen/Konifere.
- [x] Aussortiert (nicht gelöscht): TerrainDemo-Szene/Terrain/Licht/UI, RTS Plasma-FX/UI, Yughues (nur Texturen + nicht importierte .unitypackage), Swamper-Stand/Demo-Szene.
- [ ] Janis-Test: Play, alle 4 Hallen – Swamper-Gegner animiert/Füße am Boden, Sci-Fi-Strukturen Ost, Fichten/Stümpfe/Holzhütte West/Nordwest, nichts pink/auf Wegen, FPS/Konsole ok?

## Map-Größe sichtbar machen (Janis, 2026-12-26 20:01 Uhr)
- [x] Ursache geprüft: Map war in Play wirklich 120x120 (Editor.log: Compile ok, AlwaysFreshBuild, 4 Hallen, Boden-Textur 2048x2048), aber Nord-Hallen hinter Nordwand/Nebel nicht zu sehen/finden, Spawn-Halle unverändert.
- [x] Fix: Leucht-Säulen über beiden Nord-Toren, Laternen-Spur + Wegweiser ab (27,42)/(87,42), Start-Banner „MAP DOPPELT SO GROSS!" im HUD.
- [ ] Janis-Test: Play → START: Banner oben? Leucht-Säulen im Norden sichtbar? Laternen-Spur folgen, durchs Nord-Tor in die Nordwest-Stadt – jetzt doppelt so groß spürbar? (Scene-Ansicht zeigt altes Level, bis „Level in Szene bauen" + Strg+S.)

## Nord-Tor-Zugang freigeräumt (Janis, 2026-12-26 20:05 Uhr)
- [x] Ursache: Felsring ließ nur Zentren 20,5..39,5 aus – die bis 6 m hohen, tangential gestreckten Nachbar-Felsen (Zentren 20/41, Fußabdruck + voller Collider, auf beiden Seiten der gemeinsamen Wand) ragten in die 12-m-Toröffnung. Dazu Regal-Gruppe bei x=20 an der Nordwand, Banner bei x=33 mitten im Nord-Tor, Monolithen bei x=20 (Nord) und x=36 (Süd-Durchgang der Nord-Hallen).
- [x] Fix an allen vier Toren: kein Fels-Zentrum 17,5..42,5, Nachbar-Felsen werden gemessen aus der Schneise 21..39 (Tor + 3 m je Seite) gerückt, Collider erst danach (Pack-Ring + Code-Fallback). Regal-Gruppen/Banner bei offenem Tor daneben statt darin, Monolithen westlich daneben, Wegweiser/Laternen am Nord-Tor aus der Fahrspur.
- [ ] Janis-Test: Play, Leucht-Säulen folgen, durchs Nord-Tor laufen und fahren – Schneise jetzt breit frei?

## Komplettes Leveldesign überarbeitet (Janis, 2026-12-26 20:10 Uhr)
- [x] Gebäude dichter + Häuser größer: Türme 5,0→5,6 m Grundfläche, Höhe x1,28 (10–14 m); Süd-Häuser 4,5x4,0→5,6x4,9 m, Höhe x1,5 (6,0–8,3 m, 2–3 Stockwerke); großes Haus 7x5x2,9→7,6x6,2x5,6 m (2 Stockwerke); Veridian Höhe x1,38; umgekipptes Haus größer. Eine Haus-Textur bleibt, Fenster warm, Türen 2,0 m. Markt 3. Stand, Laternen alle 8 m (Pink/Cyan wie Trailer), Lichterketten über der Hauptstraße.
- [x] Felsen weiter weg: Außen-Seiten Felsfront 2,6 m hinter die Wandlinie + höher (Klippen-Kulisse), Tor-Seiten niedriger an der Wandlinie, Innen-Felsen 5→3 kleiner, Geröll 14→7 weiter von Wegen. Tor-Schneisen bleiben breit frei, Berge bleiben.
- [x] Wasser-Effekt: halbtransparent + Normal-Map-Gegen-Scroll + Glanz, Schaum-Streifen an beiden Ufern, Schaum/Spritzer an Brückenpfeilern und Quelle, Brunnen-Fontäne + Ripple-Ringe, mehr Glitzer mit der Strömung.
- [x] Animationen: Held Tempo gedeckelt/geglättet, Gegner-Treiber (Mutant/Ghoul/Swamper) Spieler gecacht + Tempo geglättet, Swamper-Füße am Boden, Cyborg-Gesten Crossfade, Vögel Banking, Kraken geglättet + Tentakel über Boden, Banner/Schilder/Bäume/Lichterketten Wind, Neon-Flackern, Auto Räder sauber + Karosserie-Roll/Pitch. Ehrlich: Pack-Todes-Animationen laufen weiter nicht (Health zerstört sofort), Code-Held hat kein echtes Rig (keine Knie), Gras-Wind nur an Bäumen/Bannern (kombiniertes Gras-Mesh, Performance).
- [ ] Janis-Test: Play → START (kein Neubau nötig): Stadt dichter/größere Häuser? Felsen-Abstand ok, Tore frei? Wasser an Fluss/Brücke/Brunnen ansehen, Animationen (Held/Gegner/Banner/Neon/Auto), Ego V, FPS/Konsole ok?

## Compilation-Fehler gefixt (Janis, 2026-12-26 20:15 Uhr)
- [x] Fehler aus Editor.log: `DungeonNewAssets.cs(650,23)` + `(656,23)` CS1061 – `AnimationClipPlayable.SetAnimationClip` gibt es in Unity 2022.3.20f1 nicht (Cyborg-Gesten-Crossfade aus dem Leveldesign-Batch 2fb3c33).
- [x] Fix: freien Mixer-Eingang per Disconnect/DestroyPlayable durch ein neues AnimationClipPlayable mit dem Clip ersetzen + neu verbinden, Blend-Gewichte bleiben. Alle Skripte auf SetAnimationClip gegreppt – keine weiteren Stellen.
- [ ] Janis-Test: Unity neu öffnen / Play – kein Fehlerdialog mehr, Cyborg-Gesten blenden weich?

## Axt-Design (Janis, 2026-12-26 20:18 Uhr)
- [x] Sichtung: neu importiert nur Free_Rocks (20:02 Uhr) + Skybox (20:12 Uhr), kein Waffen-Asset; Editor.log ohne neue Compile-Fehler (nur CS0618-Warnungen der alten ImageEffects).
- [x] Neuer gemeinsamer Axt-Bau `DungeonAxe.cs`: Sichel-Doppelklinge in Schichten (Stahl/Pink-Energie/Cyan-Schneide), Energie-Adern am Stiel, Kern-Orb in rotierendem Ring, schwebende Runen-Splitter, Klingen-Trails, Partikel. Held + Ego-Viewmodel + Loot-Axt (Seltenheitsfarbe) nutzen denselben Bau.
- [ ] Janis-Test: Play → START, schlagen (Top-Down), V Ego und schlagen, Loot-Axt ansehen – Axt geil genug, Trails sichtbar, FPS/Konsole ok?

## Visual-Polish-Pass (Janis, 2026-12-26 20:20 Uhr)
- [x] Himmel: Janis' Skybox (Sunset, dunkel getönt) im Editor, prozeduraler Nachthimmel als Fallback; Mond + Halo, Sterne, schwebende Sporen um den Spieler (`DungeonPolish.cs`).
- [x] Post: Bloom-Scatter, Sättigung +14, Vignette, dezente chromatische Aberration + Filmkorn.
- [x] Held Boden-Glow-Ring, Gegner-Visor größer, Schuss-Glow/Trail dicker, Loot-Lichtsäulen, HUD Neon-Rand/Segment-Balken/Niedrig-HP-Vignette, Titel Neon-Glow + Alpha-Zeile.
- [ ] Janis-Test: Play → START: Himmel/Mond/Sterne/Sporen sichtbar? Look wie Trailer? HUD/Titel geil? FPS/Konsole ok?

## Axt neu – klassische Streitaxt (Janis, 2026-12-26 20:43 Uhr)
- [x] Sichel-Doppelklinge/Orbit-Splitter verworfen („sieht nichma aus wie ne axt"). DungeonAxe.cs neu: Holzstiel + Lederwicklung, eine große breite Klinge mit geschwungener Schneide (extrudiertes Profil), Hammer-Rückseite, Auge + Keil, Neon nur Akzent (Cyan-Schneide, Pink-Linie in der Klinge, kleiner Kern im Kopf), Trail dezent, Partikel sparsam. Held/Ego/Loot gleicher Bau, Animation/Balance unverändert.
- [ ] Janis-Test: Play → START, schlagen (Top-Down), V Ego und schlagen – sieht jetzt aus wie eine Axt?

## Nächster Schritt – Wege geiler + alle Häuser im Play Mode prüfen (26.12.2026, 21:23 Uhr)

Janis: „bau die wege geiler .. und denk an die häuser alle.." Details in STATUS.md „Dungeon City – Wege geiler + alle Häuser (26.12.2026)".

- [ ] Play → START (kein Level-Neubau nötig): (1) Hauptstraße abfahren – leuchtende Runen-Linien am Rand (Cyan West, Magenta Ost), Fugen, Pfützen mit Glanz, Kanaldeckel? (2) Nebenwege/Verbinder/Tor-Plätze gleicher Look, alles befahrbar, nichts steht im Weg? (3) Häuser in allen 4 Hallen: Neon-Traufkante, Türlaternen, Steinplatten zur Tür, Moos-Sockel, Hängekörbe – auch Veridian + Holzhütte, Ruinen dunkel/kaputt aber lesbar? (4) Nichts pink, keine schwebenden Teile, FPS/Konsole ok?

## Nächster Schritt – Texturen vervielfältigt im Play Mode prüfen (26.12.2026, 21:25 Uhr)

Janis: „du hast einzelne textuzrenb nur einla verwendet. vervielfälltige sie und bau sie ein wo sie passen" Details in STATUS.md „Dungeon City – Texturen vervielfältigt (26.12.2026)".

- [ ] Play → START: (1) Wege/Plätze mit wechselndem Kopfsteinpflaster (Yughues-Varianten) statt überall gleich? (2) Häuser mit Fassaden-Schild über der Tür, Ruinen mit verwittertem Rest? (3) Außenmauern abwechselnd Fels/alte Stadtmauer/Neon-Adern, Ruinen-Mauern mit Fassaden-Texturen, Friedhof dunkler Blut-Boden? (4) Nichts pink, FPS ok?

## Nächster Schritt – Spielfigur mittig im Play Mode prüfen (26.12.2026, 21:25 Uhr)

Janis: „die spielfigur ist auch nicht in der mitte des games glaub ich" Details in STATUS.md „Dungeon City – Spielfigur mittig (26.12.2026)".

- [ ] Play → START: Held exakt in der Bildmitte (stehen, laufen, kämpfen, Boss-Welle)? V Ego: Crosshair mittig, Waffe unten rechts? Zoom/Steuerung wie bisher?

## Nächster Schritt – Alle Hallen im Editor sehen/bearbeiten (26.12.2026, 21:26 Uhr)

Janis: „wieso kann ich nicht alle ebenen sehen auch die die hinter dem tor sind? so kann ich sie ja garnicht bearbeiten"

- [ ] In Unity oben im Menü: **Dungeon City → Level in Szene bauen** (baut alle 4 Hallen in die Szene und stellt die Übersicht ein), dann **Strg+S**. Danach jederzeit **Dungeon City → Alle Hallen zeigen (Übersicht)** für die Gesamtansicht. Eigene Sachen in der Hierarchy unter **Janis_Level** ziehen + Strg+S – bleibt beim Neubau und im Play erhalten.

## Nächster Schritt – Glow-Büsche + Terrain-Höhen im Play Mode prüfen (26.12.2026, 21:29 Uhr)

Janis: „glow bush sieht auch immernoch kacke aus" + „und das terrain ist auch immernoch gleich eben ."

- [ ] Play → START: (1) Büsche echte dunkle Büsche mit kleinen Beeren-Punkten statt Leucht-Klumpen? (2) Hügel an Rändern/Ecken, begehbarer Hügel mit Rampe pro Halle (hochlaufen/fahren)? (3) Boden wirkt durch Schattierung hügelig, Wege/Tore/Flüsse eben und frei? FPS/Konsole ok?

- Wege EXAKT nach Janis' Zeichnung (26.12. 23:45): rote Linien aus wege.png vermessen (Map-Ecken SW/SE/NW/NE, affine Bild->Welt-Umrechnung, Overlay-Check), als Welt-Polylinien in DungeonPaths.DrawingLines, je Halle geclippt gebaut. Regelmaessiges Netz, Verbinder, Tor-Plaetze und Laternen-Spur entfernt; Wand-Oeffnungen an Naht-Kreuzungen seiner Linien; Laternen/Stray/Haeuserzeile an seine Linien gehaengt. Bogen oben war ausserhalb der Map gezeichnet, auf Nordrand z=114 geklemmt. Abweichung ca. 1-2 m (Handzeichnung + Perspektive). Play/Editor-Test offen.
