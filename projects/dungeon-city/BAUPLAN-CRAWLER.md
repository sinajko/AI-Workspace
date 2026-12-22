# BAUPLAN – Dungeon City als Diablo-Style Dungeon Crawler im Returnal-Universum

**Dungeon City IST dieser Crawler** – kein separates Projekt. Der Plan hier baut Dungeon City in diese Richtung aus.
Arbeitstitel für die Richtung: **VOIDLOOP** (Platzhalter – finaler Name wird noch festgelegt)
Status: Plan / Skript – wird von den KIs Schritt für Schritt abgearbeitet, erst nach dem Dungeon-City-Play-Test.
Stand: 2026-12-22

## 1. Vision (kurz)

- **Genre:** Top-Down-Dungeon-Crawler im Diablo-Stil, 3D, Unity.
- **Universum:** Returnal-inspiriert – fremder Planet, feindliche Biome, Zeit-Loop-Gefühl, alles will dich töten. **Wichtig:** Kein Original-Asset, kein Name, keine Musik und kein Text aus dem Spiel Returnal selbst übernehmen. Alles ist neu gebaut und nur vom Stil inspiriert (düster, außerirdisch, Cyberpunk). So gibt es keinen Ärger mit Marken/IP.
- **Look:** Düstere Grafik, Neon-Akzente, Nebel, Blut, Chaos. Muss ein Hingucker sein.
- **Steuerung:** Diablo-like – Maus-Klick zum Laufen, Fähigkeiten auf Tasten, Ausweichen/Dash.
- **Kampf:** Viele Gegnerwellen, Loot, Bosse, Aufleveln.
- **Sound:** Düstere Atmo, geiler Soundtrack, wuchtige SFX.

## 2. Was wir wiederverwenden (nicht neu erfinden)

Das Dungeon-City-3D-Source-Pack liegt schon im Repo und ist getestete Basis:

- `projects/dungeon-city/Playable/` – Unity-2022.3-Projekt, URP-Neon-Setup, Spawn- und Wellen-System, Gegner-KI mit 3D-A*-Pathfinding (`GridPathfinder3D.cs`, `EnemyPathFollower3D.cs`), Kampf, Loot-Drops, HUD.
- Neue Crawler-Logik kommt in `projects/dungeon-city/Playable/` dazu (gleiche Unity-Basis). Keine 2D-Dateien, kein altes 2D-Prototype-Zeug importieren.
- Regel: Erst kopieren und anpassen, was schon läuft – nur neu schreiben, was wirklich neu ist (Schusswaffen, Levelsystem, Biome, Boss-Phasen).

## 3. Die Bauphasen (in dieser Reihenfolge, eine nach der anderen)

Jede Phase endet mit einem Play-Test in Unity. Erst wenn die Phase läuft, kommt die nächste. Kein Phase-Springen.

### Phase 0 – Projekt-Setup (RC-01 bis RC-03)

| ID | Aufgabe | Fertig, wenn … |
|----|---------|----------------|
| RC-01 | Weiterbauen im bestehenden Unity-Projekt `projects/dungeon-city/Playable/` (Unity 2022.3 LTS, URP) – kein neues Projekt | Projekt öffnet fehlerfrei, URP aktiv |
| RC-02 | Ordnerstruktur anlegen: `Scripts/Player`, `Scripts/Enemies`, `Scripts/Loot`, `Scripts/Levels`, `Scripts/Rooms`, `Scripts/Audio`, `Scenes`, `Prefabs`, `Materials` | Alle Ordner da, keine leeren Platzhalter-Skripte |
| RC-03 | Neon-Basis übernehmen: URP-Volume (Bloom), dunkles Grundlicht, Nebel, Boden-Material | Szene sieht im Play Mode düster + Neon aus, nicht hellgrau |

### Phase 1 – Der erste Raum: 2 Abschnitte (RC-04 bis RC-08) ⭐ Startpunkt

Der erste spielbare Raum hat **zwei Abschnitte**:

1. **Gegnerraum** – Arena mit Spawn-Punkten, Wellen, Deckung und Loot.
2. **Bossraum** – abgetrennt durch ein Tor / eine Energiewand, öffnet sich erst, wenn der Gegnerraum leer ist.

| ID | Aufgabe | Fertig, wenn … |
|----|---------|----------------|
| RC-04 | Raum-Geometrie bauen: Boden, Wände, 2 Abschnitte, Tor dazwischen, Spawn-Punkte, 1 Kiste | Raum ist begehbar, Wände blocken, Tor ist sichtbar geschlossen |
| RC-05 | Tor-Logik: Tor öffnet sich nur, wenn alle Gegner im Gegnerraum tot sind; Bossraum bleibt bis dahin zu | Tor öffnet sich nach der letzten Welle, vorher nicht |
| RC-06 | Arena-System: Gegner spawnen in Wellen im Gegnerraum, Welle erst zu Ende, wenn alle tot sind | 3 Wellen laufen sauber hintereinander, HUD zeigt Welle x/3 |
| RC-07 | Kamera: Top-Down mit leichtem Winkel, folgt dem Spieler, zoomt im Bossraum etwas raus | Kamera ruckelt nicht, beide Abschnitte sind gut sichtbar |
| RC-08 | Play-Test Phase 1: Laufen, Tor, 3 Wellen, Bossraum betreten | Alles ohne Fehler in der Console, kein Hängenbleiben an Wänden |

### Phase 2 – Der Mainchar (RC-09 bis RC-13)

| ID | Aufgabe | Fertig, wenn … |
|----|---------|----------------|
| RC-09 | Bewegung Diablo-like: Klick zum Laufen (Maus), WASD als Alternative, Dash/Rolle mit Cooldown | Bewegung fühlt sich direkt an, kein Rutschen |
| RC-10 | Schusswaffe: Projektil-Waffe (z. B. Plasmagewehr), Feuern auf Maus-Ziel, Munition/Nachladen oder Hitze | Waffe trifft, Schaden stimmt, Nachladen funktioniert |
| RC-11 | Schwert: Nahkampf-Schwert, Schwung mit Fläche vor dem Char, eigener Schaden, eigene Reichweite | Schwert trifft nur Gegner in Reichweite, Animation/Feedback spürbar |
| RC-12 | Waffenwechsel: Taste zum Wechseln zwischen Schusswaffe und Schwert, HUD zeigt aktive Waffe | Wechsel geht jederzeit, keine Waffe feuert im falschen Modus |
| RC-13 | Leben / Schaden / Tod: HP, Schaden-Feedback (Blitz, Zahl), Tod → Respawn im Raum / Game Over | HP-Balken stimmt, Tod ist klar erkennbar |

### Phase 3 – Gegner (RC-14 bis RC-18)

| ID | Aufgabe | Fertig, wenn … |
|----|---------|----------------|
| RC-14 | 4 Gegnertypen: Läufer (schnell, schwach), Tank (langsam, viel HP), Schütze (Fernkampf), Springer (springt auf den Spieler) | Alle 4 Typen verhalten sich unterschiedlich, Pathfinding läuft |
| RC-15 | Gegner-KI: Verfolgen, Angreifen, Abstand halten (Schütze), Ausweichen bei Dash | Kein Gegner läuft durch Wände, kein Gegner bleibt stecken |
| RC-16 | Wellen-System ausbauen: Mix pro Welle, steigende Zahl und HP, Anzeige im HUD | Welle 3 ist spürbar schwerer als Welle 1 |
| RC-17 | Chaos-Feedback: Bluteffekte, Hitstop, Treffer-Sound, Gegner-Zerfall bei Tod | Treffer fühlen sich wuchtig an, nicht nach Watte |
| RC-18 | Play-Test Phase 3: alle Typen + 5 Wellen ohne Fehler | Keine Console-Fehler, keine feststeckenden Gegner |

### Phase 4 – Loot (RC-19 bis RC-22)

| ID | Aufgabe | Fertig, wenn … |
|----|---------|----------------|
| RC-19 | Drops: Gegner droppen Gold, Waffen und Heilung – mit Chance und Seltenheit (normal / selten / episch) | Drops fallen sichtbar, Seltenheit ist an Farbe erkennbar |
| RC-20 | Aufsammeln: Laufen drüber oder Taste, Gold zählt hoch, Heilung heilt, Waffen landen im Inventar | Kein Drop geht verloren, Zähler stimmen |
| RC-21 | Waffen-System: verschiedene Waffen mit Schaden, Tempo, Reichweite (Schusswaffen + Schwerter) | Waffen unterscheiden sich spürbar, nicht nur im Namen |
| RC-22 | Kisten & Shop-Platzhalter: Kiste im Raum dropt garantiert Loot | Kiste öffnet sich einmal, Inhalt stimmt |

### Phase 5 – Aufleveln (RC-23 bis RC-26)

| ID | Aufgabe | Fertig, wenn … |
|----|---------|----------------|
| RC-23 | XP-System: Gegner geben XP, XP-Balken im HUD, Level-Up mit Effekt und Sound | XP zählt richtig, Level-Up ist sichtbar und hörbar |
| RC-24 | Level-Belohnung: bei jedem Level-Up 1 Punkt frei verteilbar (Schaden / Tempo / HP / Tempo der Waffe) | Punkte wirken sofort, kein Neustart nötig |
| RC-25 | Level-Kurve: XP-Bedarf steigt pro Level, Gegner-Level skaliert mit Raum/Biom | Kurve fühlt sich fair an, kein Grind-Wall in Phase 1 |
| RC-26 | Anzeige: Level, XP, Stats im HUD und in einem kleinen Charakter-Fenster | Alle Werte stimmen mit den echten Stats überein |

### Phase 6 – Der Boss (RC-27 bis RC-30)

| ID | Aufgabe | Fertig, wenn … |
|----|---------|----------------|
| RC-27 | Boss-Gegner: groß, viel HP, eigene Angriffe (Sprungangriff, Fernkampf-Salve, Beschwören von Kleingegnern) | Boss ist klar erkennbar und spielt sich anders als normale Gegner |
| RC-28 | Boss-Phasen: ab 50 % HP wird der Boss schneller/aggressiver, neue Attacke dazu | Phasenwechsel ist sichtbar (Farbe, Sound, Anzeige) |
| RC-29 | Boss-Belohnung: garantierter seltener Loot + viel Gold + großer XP-Schub | Belohnung kommt nur bei Boss-Tod, nicht vorher |
| RC-30 | Play-Test Boss: kompletter Durchlauf Gegnerraum → Tor → Boss → Loot | Durchlauf ohne Fehler, Boss ist schaffbar aber fordernd |

### Phase 7 – Biome (später, nach dem ersten Raum)

- Biome 2 und 3 als neue Räume mit eigener Farbwelt, eigenem Licht und eigenen Gegner-Skins (gleiche KI, anderes Aussehen).
- Pro Biom: 1 Gegnerraum + 1 Bossraum, gleiches Grundgerüst wie Phase 1.
- Erst anfangen, wenn Phasen 1–6 sauber laufen. Kein Biom vor dem ersten fertigen Raum.

### Phase 8 – Atmosphäre & Sound

- Düsteres Licht, Nebel, Partikel (Staub, Funken), Blut-Spuren nach Kämpfen.
- Musik: dunkler Synth/Ambient-Loop; SFX: Schüsse, Schwert, Treffer, Level-Up, Boss.
- Sound-Quellen nur frei nutzbar: z. B. freesound.org (CC), OpenGameArt Audio, oder selbst gemacht (FL Studio/Suno – passt zu Janis' Setup).
- Kein Sound aus Returnal oder anderen Spielen übernehmen.

### Phase 9 – Devlog & Kanal (YouTube Agent Skill)

- Nach jedem fertigen Raum: kurzer Devlog mit dem YouTube Agent Skill (`/yt-script`, `/yt-package`, `/yt-audit`) – Hook, Titel, Thumbnail.
- Erster Devlog nach Phase 1: „Der erste Raum steht – Bossraum inklusive".
- Kanal: Faktensog ist für Dokus; Devlogs laufen über @Sinajko (Gaming-Kanal).

## 4. Texturen & Assets – woher?

Nur frei nutzbare Quellen, Lizenzen in eine `ASSETS.md` schreiben:

- **Kenney.nl** (CC0) – Prototypen-Texturen, UI, 3D-Modelle.
- **OpenGameArt.org** – Texturen/Modelle, Lizenz je Asset prüfen (CC0/CC-BY bevorzugen).
- **ambientCG.com** (CC0) – PBR-Texturen (Metall, Boden, Wände).
- **Poly Haven** (CC0) – Texturen und HDRI-Licht.
- **Quaternius** (CC0) – Low-Poly-Modelle.
- **itch.io** – Free-Asset-Packs, Lizenz je Pack prüfen.
- **Selbst gemacht:** Neon-Materialien per Code/Shader (wie bei Dungeon City: Runtime-Primitives + Bloom), eigene Concept Art als Referenz für Gegner.
- **Niemals:** Assets aus Returnal, Diablo oder anderen kommerziellen Spielen – auch nicht „nur kurz zum Testen".

## 5. Arbeitsregeln für die KIs

1. **Eine Phase nach der anderen.** Kein Springen, keine Parallel-Baustellen.
2. **Kleine Commits, klare Namen** (`feat(crawler): ...`, `fix(crawler): ...`).
3. **Nach jeder Phase: Play-Test auf dem PC, Fehler als Text zurückmelden.** Keine ZIPs hin und her, nur geänderte Dateien + Fehlertext.
4. **Kein 2D-Zeug** – das Projekt ist 3D Top-Down wie Dungeon City.
5. **Keine privaten Daten** ins Repo (kein echter Name, keine Jobbezeichnung, keine E-Mails, keine Passwörter).
6. **TASKS.md ist die Baustellen-Tafel:** Jede fertige Phase wird dort abgehakt, STATUS.md aktualisiert.
7. **Wenn etwas unklar ist:** in TASKS.md als Frage an Janis schreiben, nicht raten.

## 6. Definition of Done (gilt für alles)

- Unity öffnet ohne Fehler, Play Mode läuft ohne Console-Fehler.
- Die Phase ist im Repo, nicht nur lokal.
- Janis hat den Play-Test auf dem PC gemacht und „ok" gesagt (oder Fehlertext geschickt).

## 7. Offene Punkte (entscheidet Janis)

- Finaler Name statt VOIDLOOP?
- Finaler Name: Dungeon City bleiben oder neuer Name (z. B. VOIDLOOP)?
- Erste Waffe: Plasmagewehr + Energieschwert, oder andere?
- Schwierigkeit: eher Diablo-leicht oder Returnal-hart?
