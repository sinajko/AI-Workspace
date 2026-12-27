# Amazon Luna als Decky-Plugin

Ehrlich vorweg: Das ist keine offizielle App. Luna läuft im Browser im
Vollbild, startet aber direkt aus dem Quick-Access-Menü (…-Taste) wie
ein echtes Plugin. Nicht auf einem echten Steam Deck getestet – dein
Test entscheidet.

Du brauchst: Decky Loader, Google Chrome (oder Edge), Amazon Prime
oder Luna-Abo, gutes WLAN (am besten 5 GHz).

## Schritt für Schritt

1. **Decky Loader muss installiert sein**
   Falls noch nicht: decky.xyz im Browser öffnen und den Installer
   ausführen. Danach erscheint im Quick-Access-Menü (…-Taste) ein
   Stecker-Symbol.

2. **Chrome installieren (nur falls noch nicht drauf)**
   Steam-Taste → Power → **Zum Desktop wechseln**.
   Discover öffnen (App-Store) → Google Chrome suchen → Installieren.
   Einmal öffnen und auf luna.amazon.de mit deinem Amazon-Konto
   einloggen. Dann bist du im Plugin schon eingeloggt.

3. **Plugin kopieren**
   ZIP `amazon-luna-decky.zip` aufs Deck bringen und entpacken.
   Den Ordner `amazon-luna` in diesen Ordner kopieren:
   `~/homebrew/plugins/`
   (im Dateimanager: Home → homebrew → plugins; versteckte Ordner
   mit Strg+H anzeigen, falls nötig).

   Alternativ im Gaming-Modus: …-Taste → Decky → Zahnrad →
   „Plugin aus ZIP installieren" und die ZIP auswählen, falls deine
   Decky-Version das anbietet.

4. **Decky neu starten**
   …-Taste → Decky → Zahnrad → **Decky Loader neu starten**.
   Oder Deck einmal neu starten.

5. **Luna starten**
   …-Taste drücken → Decky (Stecker) → **Amazon Luna** →
   **Amazon Luna starten**.
   Luna öffnet sich im Vollbild. Einloggen und spielen.

6. **Beenden**
   …-Taste → Decky → Amazon Luna → **Luna beenden**.
   Oder den Browser wie ein Spiel über die Steam-Taste schließen.

## Probleme?

- **Plugin taucht nicht auf:** Liegt der Ordner wirklich in
  `~/homebrew/plugins/amazon-luna` und gibt es darin `plugin.json`,
  `main.py` und `dist/index.js`? Dann Decky neu starten.
- **„Kein Chrome/Edge gefunden":** Chrome im Desktop-Modus über
  Discover installieren (Schritt 2), dann Plugin erneut öffnen.
- **Schwarzer Bildschirm:** Chrome einmal im Desktop-Modus öffnen,
  Cache leeren, Luna neu starten.
- **Controller geht nicht:** Luna immer aus dem Gaming-Modus über
  das Plugin starten, nicht aus dem Desktop.
- **Ruckelt:** 5-GHz-WLAN nutzen, näher an den Router, andere
  Downloads stoppen.

## Deinstallieren

Ordner `~/homebrew/plugins/amazon-luna` löschen und Decky neu starten.

## Startoptionen

Im Plugin gibt es jetzt ein Feld **Eigene Startoptionen**, wie die
Startoptionen bei Steam-Spielen. Was du da einträgst, wird beim
Luna-Start an Chrome angehängt und gespeichert. Beispiel:
`--disable-gpu-sandbox`. Leer lassen geht auch. Ein `%command%`
brauchst du nicht, das wird automatisch entfernt.

## Framegen mit Luna (LSFG-VK)

So läuft Framegen auf dem Deck: **Lossless Scaling** (bei Steam,
kostenpflichtig) liefert die Technik, das Decky-Plugin **LSFG-VK**
macht daraus einen Vulkan-Layer. Bei normalen Spielen trägt man
`~/lsfg %command%` als Startoption ein.

Im Luna-Plugin ist das jetzt eingebaut: **Framegen Aus / 2x / 3x / 4x**
plus **Performance-Modus**. Das Plugin zeigt dir auch, ob LSFG-VK und
Lossless Scaling gefunden wurden, setzt die passenden Einstellungen
beim Start und bringt Chrome auf Vulkan.

Voraussetzungen:
1. Lossless Scaling bei Steam kaufen und installieren.
2. Decky-Plugin LSFG-VK installieren und dort einmal „Install
   lsfg-vk" drücken.
3. Im Luna-Plugin Framegen auf **2x** und Performance-Modus **an**
   stellen, Luna neu starten.

Ehrliche Grenzen: Luna ist ein Video-Stream, kein echtes Spiel auf
dem Deck. Framegen kann nur Zwischenbilder aus dem Stream rechnen,
und nur, wenn Chrome wirklich über Vulkan läuft. Es kann Latenz
(Verzögerung) und Bildfehler bringen, gerade bei schnellen Spielen.
Die Stream-FPS von Luna bleiben die Basis, 4x macht aus 30 FPS keine
echten 120. Wenn es ruckelt oder komisch aussieht: Framegen aus,
Luna läuft dann wie vorher.

## Version 2.0.0 – startet nichts? (27.12.2026)

Fehler in Version 1: Das Plugin dachte immer, Luna läuft schon,
und hat darum gar nichts gestartet. Dazu kamen fehlende
Sitzungs-Einstellungen (DISPLAY/Wayland/DBus) und kein Log.

Neu in 2.0.0: Start wirklich ausführen, echte Sitzungs-Werte aus
Gamescope übernehmen, Log-Datei `~/amazon-luna.log`, Fehler werden
im Menü angezeigt, Button **Diagnose anzeigen**.

Update:
1. Alte Version deinstallieren: …-Taste → Decky → Amazon Luna →
   Zahnrad/Entfernen, oder Ordner `~/homebrew/plugins/amazon-luna`
   löschen. Decky neu starten.
2. Neue ZIP `amazon-luna-decky.zip` (Version 2.0.0) wie vorher
   installieren: Entwicklermodus → Plugin aus ZIP installieren.
3. Amazon Luna öffnen, **Diagnose anzeigen** drücken: Browser,
   DISPLAY und Log müssen da stehen.
4. **Amazon Luna starten**. Wenn es wieder nicht startet, steht
   jetzt der Fehler im Menü und im Log – den Text an Lilly schicken.

## Version 3.0.0 – Chrome sofort wieder zu (27.12.2026)

Fehler in 2.0.0: „Cannot autolaunch D-Bus without X11 $DISPLAY“.
DISPLAY/DBus standen zwar außen, wurden aber nicht in die
Flatpak-Sandbox von Chrome durchgereicht. Dazu lief der
lsfg-Wrapper davor, weil Framegen auf 2x stand.

Neu in 3.0.0: `flatpak run` bekommt jetzt `--env=DISPLAY`,
`--env=DBUS_SESSION_BUS_ADDRESS`, `--env=XDG_RUNTIME_DIR` (und
XAUTHORITY/Wayland, falls vorhanden). Framegen wird beim Update
einmalig auf **Aus** zurückgesetzt: erst ohne Framegen testen,
danach im Menü wieder 2x einstellen, wenn Luna läuft.

Update wie vorher: alte Version entfernen, Decky neu starten,
neue ZIP (3.0.0) installieren, **Amazon Luna starten**.
Fenstergröße ist jetzt **1280×800** (Steam Deck nativ),
Skalierung 1, Kiosk-Vollbild.

## Version 4.0.0 – D-Bus-Portal-Fehler (28.12.2026)

Fehler in 3.0.0: „Failed to initialize (is the Flatpak D-Bus portal
working?): Failed to get portal proxy: Could not connect: No such
file", Chrome Code 1. Ursache: Version 3 hat den Host-Pfad
`/run/user/1000/bus` per `--env` in die Flatpak-Sandbox gezwungen.
Innen existiert der nicht – Flatpak hat dort seinen eigenen
Portal-Proxy. Dazu kam ein `XAUTHORITY`-Pfad aus Steams
pressure-vessel, der auf dem Host nicht existiert.

Neu in 4.0.0: DBus/XDG_RUNTIME_DIR/XAUTHORITY werden nicht mehr in
die Sandbox gezwungen, außen steht der korrekte Bus
`unix:path=/run/user/1000/bus`. Flatpak bekommt `--socket=x11`,
`--socket=wayland`, `--socket=session-bus` und Portal-Freigaben
(`--talk-name=org.freedesktop.portal.*`). Nur DISPLAY/Wayland gehen
per `--env` rein. Framegen wird einmalig wieder auf Aus gesetzt.

Update: alte Version entfernen, Decky neu starten, neue ZIP
(4.0.0) installieren, **Diagnose anzeigen** (DBus muss
`unix:path=/run/user/1000/bus` zeigen), dann **Amazon Luna starten**.
