# Amazon Luna für Decky Loader

Decky-Plugin, um Amazon Luna auf dem Steam Deck direkt aus dem
Quick-Access-Menü (…-Taste) zu starten. Luna läuft dabei in
Chrome/Edge im Kiosk-Vollbild auf luna.amazon.de.

Keine offizielle App von Amazon. Nicht auf einem echten Steam Deck
getestet.

## Download

Dieses Repo ist privat, Download geht nur eingeloggt mit dem
GitHub-Konto. Oben auf **Code** → **Download ZIP** klicken, ZIP
entpacken, dann aus `projects/amazon-luna-decky/` den Ordner
`amazon-luna` nach `~/homebrew/plugins/` kopieren. Danach Decky
Loader neu starten.

Ausführliche deutsche Anleitung: [ANLEITUNG.md](ANLEITUNG.md)

## Funktionen

- Amazon Luna starten und beenden
- Eigene Startoptionen für Chrome
- Optional Framegen (Aus / 2x / 3x / 4x) mit Lossless Scaling und
  Decky LSFG-VK, falls installiert
- Statusanzeige für Browser, LSFG-VK und Lossless Scaling

## Voraussetzungen

- Steam Deck mit Decky Loader
- Google Chrome oder Microsoft Edge (Flatpak)
- Amazon Prime oder Luna-Abo
- Gutes WLAN, am besten 5 GHz

Von Sinajko.

## Version 2.0.0

Fix: Plugin dachte immer, Luna läuft schon, und startete nichts.
Jetzt mit Diagnose-Button, Log-Datei `~/amazon-luna.log` und
Fehleranzeige im Menü. Alte Version deinstallieren, neue ZIP
installieren (siehe ANLEITUNG.md).
