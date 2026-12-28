# Dungeon City Modelle – 28.12.2026

Aus Sinajkos Konzeptbildern gebaut, exakt als Vorlage, nicht abgeschweift:
- 14 Kreaturen einzeln: Crawler, ShooterDrone, Spitter, Jumper, KrakenAuge, Schlange, GepanzerterMann, KrakenGhul, FledermausKatze, Wurm, Spinne, KleineFledermaus, KleineSpinne, Ratte
- Held (Mantel, Neon-Axt, Visor) und KrakenBoss (Cyber-Kraken, Neon-Tentakel)
- Alle Figuren animiert: Idle, Laufen, Schlagen, Springen, Ducken
- Echte Texturen aus den Bildern (Teal-Haut, Panzer, Metall, Neon, Stein), keine Code-Farben
- Umgebung: Steinboden, Runenkreis/-weg, Portal, Saeulen, Monolith, Mauer, Treppe, Feuer, roter Kreis, Farn, Runen-Decals

## In Unity eingebaut
`DungeonCityModelleEditor.cs` (liegt in beiden Projekten unter `Assets/Editor/`):
- Stellt beim ersten Oeffnen alle Modelle als echte, bearbeitbare Objekte in die Szene, unter `Janis_Level/DungeonCity_Modelle` (wird nie geloescht, Hand-Aenderungen bleiben, Ctrl+S).
- Menue `Dungeon City/Modelle in Szene stellen` baut die Aufstellung neu.
- Materialien werden aus den Texturen erzeugt (URP Lit, Augen/Neon/Portal leuchten), Animator mit Idle-Clip wird gesetzt.
- Gilt fuer das Hauptspiel (Downloads/Dungeon-City-Playable) und Plan B (planb).

## Ehrlich
Stilisierte Low-Poly-Zeichentrick-Modelle nach Vorlage, nicht fotorealistisch. FBX/PNG sind binaer und nicht im Repo (GitHub-Verbindung kann nur Text); Liste mit Groessen/SHA in `LISTE.md`, Bau-Skripte daneben.
