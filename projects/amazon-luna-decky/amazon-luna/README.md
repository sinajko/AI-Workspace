# Amazon Luna (Decky-Plugin)

Startet Amazon Luna aus dem Quick-Access-Menü des Steam Decks:
Chrome/Edge (Flatpak) im Kiosk-Vollbild auf https://luna.amazon.de.
Keine offizielle App.

- `plugin.json` – Plugin-Metadaten
- `main.py` – Python-Backend (Browser suchen, Luna starten/beenden)
- `src/index.tsx` – Frontend (Status + Start-/Beenden-Button)
- `dist/index.js` – gebautes Frontend

Bauen: `npm install && npm run build`
Installieren: Ordner nach `~/homebrew/plugins/` kopieren, Decky neu
starten. Deutsche Anleitung liegt im übergeordneten Ordner.
