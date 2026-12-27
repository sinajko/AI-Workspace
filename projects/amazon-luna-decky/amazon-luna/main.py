"""Amazon Luna – Decky-Plugin-Backend.

Startet Chrome/Edge (Flatpak) im Kiosk-Vollbild auf luna.amazon.de.
Keine offizielle App: Luna laeuft im Browser, sieht aber aus wie eine App.

Das Backend laeuft als root (Decky), der Browser muss aber als normaler
Deck-Benutzer in dessen Gamescope-Sitzung laufen. Darum werden alle
Befehle per ``runuser`` als Deck-Benutzer ausgefuehrt.
"""

import asyncio
import json
import os
import shlex
import pwd
import subprocess
import time

import decky

LUNA_URL = "https://luna.amazon.de"
VERSION = "4.0.0"
# Klammer-Trick: Das Muster steht so in der eigenen Befehlszeile (runuser),
# darf sich aber nicht selbst treffen. Vorher meldete pgrep immer "laeuft",
# dadurch startete das Plugin gar nichts ("Luna laeuft schon").
RUN_PATTERN = "[l]una[.]amazon[.]de"

# Reihenfolge: Chrome zuerst, Edge als Alternative.
BROWSERS = [
    ("com.google.Chrome", "Google Chrome"),
    ("com.microsoft.Edge", "Microsoft Edge"),
]

# Steam Deck nativ 1280x800, Skalierung 1, Kiosk-Vollbild.
BROWSER_ARGS = [
    "--window-size=1280,800",
    "--force-device-scale-factor=1",
    "--device-scale-factor=1",
    "--no-first-run",
    "--ozone-platform=x11",
    "--disable-dev-shm-usage",
    "--kiosk",
    LUNA_URL,
]


def _deck_user() -> str:
    user = getattr(decky, "DECKY_USER", None) or os.environ.get("DECKY_USER")
    if user and user != "root":
        return user
    return "deck"


def _deck_home(user: str) -> str:
    home = getattr(decky, "DECKY_USER_HOME", None) or os.environ.get(
        "DECKY_USER_HOME"
    )
    if home:
        return home
    try:
        return pwd.getpwnam(user).pw_dir
    except KeyError:
        return f"/home/{user}"


def _user_env(user: str) -> dict:
    """Umgebung fuer Programme in der Gamescope-Sitzung des Deck-Benutzers."""
    try:
        uid = pwd.getpwnam(user).pw_uid
    except KeyError:
        uid = 1000
    env = {
        "HOME": _deck_home(user),
        "USER": user,
        "LOGNAME": user,
        "XDG_RUNTIME_DIR": f"/run/user/{uid}",
        "DBUS_SESSION_BUS_ADDRESS": f"unix:path=/run/user/{uid}/bus",
        # Xwayland unter Gamescope; Chrome/Edge laufen damit im Game Mode.
        "DISPLAY": ":0",
        "PATH": "/usr/local/bin:/usr/bin:/bin:/var/lib/flatpak/exports/bin",
    }
    # Echte Werte aus der laufenden Gamescope-/Steam-Sitzung uebernehmen,
    # falls vorhanden (DISPLAY kann z. B. :1 sein, Wayland-Socket fehlt sonst).
    session = _session_env(uid)
    # v4: Werte aus Steam/pressure-vessel sind innen gueltig, auf dem
    # Host aber nicht (XAUTHORITY=/run/pressure-vessel/... existiert
    # dort nicht). Solche Werte verwerfen statt weiterreichen.
    for key in list(session):
        if "pressure-vessel" in session[key]:
            del session[key]
    if session.get("XAUTHORITY") and not os.path.exists(session["XAUTHORITY"]):
        del session["XAUTHORITY"]
    env.update(session)
    # DBus immer auf den echten Session-Bus des Benutzers zwingen.
    # Ein uebernommener Wert zeigte auf einen nicht existierenden
    # Socket: "Failed to get portal proxy: No such file" (v3).
    bus = f"/run/user/{uid}/bus"
    if os.path.exists(bus):
        env["DBUS_SESSION_BUS_ADDRESS"] = f"unix:path={bus}"
    env["XDG_RUNTIME_DIR"] = f"/run/user/{uid}"
    return env


def _session_env(uid: int) -> dict:
    """DISPLAY/Wayland/DBus aus Gamescope- oder Steam-Prozess lesen."""
    wanted = ("DISPLAY", "WAYLAND_DISPLAY", "XDG_RUNTIME_DIR",
              "DBUS_SESSION_BUS_ADDRESS", "XAUTHORITY", "XDG_SESSION_TYPE",
              "XDG_CURRENT_DESKTOP")
    found = {}
    try:
        pids = [d for d in os.listdir("/proc") if d.isdigit()]
    except OSError:
        return found
    for pid in pids:
        try:
            if os.stat(f"/proc/{pid}").st_uid != uid:
                continue
            with open(f"/proc/{pid}/comm", encoding="utf-8", errors="replace") as fh:
                comm = fh.read().strip().lower()
            if comm not in ("gamescope", "steam", "steamwebhelper", "kwin_wayland"):
                continue
            with open(f"/proc/{pid}/environ", "rb") as fh:
                raw = fh.read().split(b"\0")
            for item in raw:
                if b"=" not in item:
                    continue
                key, _, value = item.partition(b"=")
                key = key.decode("utf-8", "replace")
                if key in wanted and value:
                    found.setdefault(key, value.decode("utf-8", "replace"))
            if "DISPLAY" in found and "WAYLAND_DISPLAY" in found:
                break
        except OSError:
            continue
    return found


def _log_path(user: str) -> str:
    return os.path.join(_deck_home(user), "amazon-luna.log")


def _log_tail(user: str, lines: int = 12) -> str:
    try:
        with open(_log_path(user), encoding="utf-8", errors="replace") as fh:
            return "".join(fh.readlines()[-lines:]).strip()
    except OSError:
        return ""


def _as_user_cmd(user: str, argv: list) -> list:
    """Befehl als Deck-Benutzer ausfuehren (Backend selbst laeuft als root)."""
    if os.geteuid() == 0 and user != "root":
        env = _user_env(user)
        env_args = [f"{key}={value}" for key, value in env.items()]
        return ["runuser", "-u", user, "--", "env", *env_args, *argv]
    return argv


async def _run(argv: list, timeout: float = 15.0):
    proc = await asyncio.create_subprocess_exec(
        *argv,
        stdout=asyncio.subprocess.PIPE,
        stderr=asyncio.subprocess.STDOUT,
    )
    try:
        out, _ = await asyncio.wait_for(proc.communicate(), timeout)
    except asyncio.TimeoutError:
        proc.kill()
        return 124, ""
    return proc.returncode, out.decode("utf-8", "replace")


SETTINGS_FILE = "settings.json"
DEFAULT_SETTINGS = {"launch_options": "", "framegen": 0, "performance_mode": True}

def _settings_path() -> str:
    base = getattr(decky, "DECKY_PLUGIN_SETTINGS_DIR", None) or os.path.join(
        _deck_home(_deck_user()), ".config", "amazon-luna-decky")
    return os.path.join(base, SETTINGS_FILE)

def _load_settings() -> dict:
    try:
        with open(_settings_path(), encoding="utf-8") as fh:
            data = json.load(fh)
    except (OSError, ValueError):
        data = {}
    out = dict(DEFAULT_SETTINGS)
    if isinstance(data.get("launch_options"), str):
        out["launch_options"] = data["launch_options"][:500]
    if data.get("framegen") in (0, 2, 3, 4):
        out["framegen"] = data["framegen"]
    if data.get("settings_version") != 4:
        # v4: einmalig Framegen aus, damit der erste Start ohne
        # lsfg-Wrapper getestet wird (v2 starb mit Framegen an).
        out["framegen"] = 0
    if isinstance(data.get("performance_mode"), bool):
        out["performance_mode"] = data["performance_mode"]
    return out

def _save_settings(settings: dict) -> None:
    path = _settings_path()
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8") as fh:
        json.dump({**settings, "settings_version": 4}, fh)

def _lsfg_status(user: str) -> dict:
    home = _deck_home(user)
    wrapper = os.path.join(home, "lsfg")
    layer_dirs = [os.path.join(home, ".local/share/vulkan/implicit_layer.d"),
                  os.path.join(home, ".local/share/vulkan/explicit_layer.d")]
    layer = any(os.path.isdir(d) and any("lsfg" in f.lower() for f in os.listdir(d))
                for d in layer_dirs)
    dll_paths = [
        os.path.join(home, ".local/share/Steam/steamapps/common/Lossless Scaling/Lossless.dll"),
        os.path.join(home, ".steam/steam/steamapps/common/Lossless Scaling/Lossless.dll"),
        os.path.join(home, ".local/share/Steam/steamapps/common/Lossless Scaling/lsfg-vk.dll"),
    ]
    return {"wrapper": os.path.isfile(wrapper), "layer": layer,
            "lossless_scaling": any(os.path.isfile(x) for x in dll_paths)}


class Plugin:
    async def _find_browser(self):
        """Ersten installierten Browser (Chrome/Edge Flatpak) suchen."""
        user = _deck_user()
        for app_id, name in BROWSERS:
            code, _ = await _run(
                _as_user_cmd(user, ["flatpak", "info", app_id]), timeout=10.0
            )
            if code == 0:
                return app_id, name
        return None, None

    async def _is_running(self) -> bool:
        user = _deck_user()
        code, _ = await _run(
            _as_user_cmd(user, ["pgrep", "-f", RUN_PATTERN]), timeout=10.0
        )
        return code == 0

    async def get_status(self) -> dict:
        """Status fuer das Frontend: Browser installiert? Luna laeuft?"""
        app_id, name = await self._find_browser()
        running = await self._is_running() if app_id else False
        return {
            "installed": app_id is not None,
            "browser": name or "",
            "running": running,
            "url": LUNA_URL,
            "settings": _load_settings(),
            "lsfg": _lsfg_status(_deck_user()),
            "version": VERSION,
            "log_tail": _log_tail(_deck_user()),
        }

    async def get_settings(self) -> dict:
        return _load_settings()

    async def save_settings(self, launch_options: str = "", framegen: int = 0,
                            performance_mode: bool = True) -> dict:
        settings = {
            "launch_options": str(launch_options or "")[:500],
            "framegen": framegen if framegen in (0, 2, 3, 4) else 0,
            "performance_mode": bool(performance_mode),
        }
        try:
            _save_settings(settings)
        except OSError as exc:
            return {"ok": False, "message": f"Speichern fehlgeschlagen: {exc}", **settings}
        return {"ok": True, "message": "Einstellungen gespeichert.", **settings}

    async def start_luna(self) -> dict:
        """Luna im Kiosk-Vollbild starten."""
        app_id, name = await self._find_browser()
        if not app_id:
            return {
                "ok": False,
                "message": (
                    "Kein Chrome oder Edge gefunden. Bitte im Desktop-Modus "
                    "ueber Discover Google Chrome installieren."
                ),
            }
        if await self._is_running():
            return {"ok": True, "message": "Luna laeuft schon."}

        user = _deck_user()
        settings = _load_settings()
        # Eigene Startoptionen (wie Steam-Startoptionen), %command% wird entfernt.
        try:
            extra = [a for a in shlex.split(settings["launch_options"])
                     if a not in ("%command%", "%COMMAND%")]
        except ValueError:
            extra = settings["launch_options"].split()
        browser_args = [*BROWSER_ARGS[:-1], *extra, LUNA_URL]
        flatpak_cmd = ["flatpak", "run",
                       "--socket=x11", "--socket=wayland",
                       "--socket=session-bus",
                       "--talk-name=org.freedesktop.portal.Desktop",
                       "--talk-name=org.freedesktop.portal.Flatpak"]
        # v4, Kern-Fix: DBUS_SESSION_BUS_ADDRESS, XDG_RUNTIME_DIR und
        # XAUTHORITY NICHT per --env in die Sandbox zwingen. Flatpak
        # setzt innen selbst seinen Portal-Proxy (/run/flatpak/bus);
        # der Host-Pfad /run/user/1000/bus existiert innen nicht und
        # Chrome starb mit "Failed to initialize (is the Flatpak
        # D-Bus portal working?): Failed to get portal proxy: Could
        # not connect: No such file" (v3). Aussen (fuer flatpak run
        # selbst) stehen die korrekten Werte in _user_env.
        # Nur DISPLAY/Wayland muessen innen ankommen (v2-Fehler).
        session = _user_env(user)
        for key in ("DISPLAY", "WAYLAND_DISPLAY"):
            if session.get(key):
                flatpak_cmd.append(f"--env={key}={session[key]}")
        framegen = settings["framegen"]
        if framegen:
            # LSFG-VK: neue + alte Env-Namen, damit beide Plugin-Versionen greifen.
            env = {
                "LSFGVK_ENV": "1",
                "LSFGVK_MULTIPLIER": str(framegen),
                "LSFGVK_PERFORMANCE_MODE": "1" if settings["performance_mode"] else "0",
                "ENABLE_LSFG": "1",
                "LSFG_MULTIPLIER": str(framegen),
                "LSFG_PERFORMANCE_MODE": "1" if settings["performance_mode"] else "0",
            }
            flatpak_cmd += [f"--env={k}={v}" for k, v in env.items()]
            # Browser auf Vulkan bringen, sonst sieht LSFG-VK keine Frames.
            browser_args = ["--enable-features=Vulkan", "--use-angle=vulkan",
                            *browser_args]
        flatpak_cmd += [app_id, *browser_args]
        lsfg = _lsfg_status(user)
        if framegen and lsfg["wrapper"]:
            # Decky-LSFG-Wrapper wie bei Spielen: ~/lsfg <befehl>
            flatpak_cmd = [os.path.join(_deck_home(user), "lsfg"), *flatpak_cmd]
        argv = _as_user_cmd(user, flatpak_cmd)
        decky.logger.info(f"Starte Luna mit {name}: {' '.join(argv)}")
        log_path = _log_path(user)
        try:
            log_fh = open(log_path, "a", encoding="utf-8")
            log_fh.write(f"\n=== Luna-Start {time.strftime('%Y-%m-%d %H:%M:%S')} "
                         f"mit {name}: {' '.join(argv)}\n")
            log_fh.flush()
        except OSError:
            log_fh = subprocess.DEVNULL
        try:
            proc = subprocess.Popen(
                argv, stdout=log_fh, stderr=subprocess.STDOUT,
                stdin=subprocess.DEVNULL, start_new_session=True,
            )
        except OSError as exc:
            decky.logger.error(f"Luna-Start fehlgeschlagen: {exc}")
            return {"ok": False, "message": f"Start fehlgeschlagen: {exc}"}
        # Kurz warten: Stirbt der Browser sofort, Fehler ehrlich melden
        # statt "startet ..." zu sagen und nichts zu zeigen.
        for _ in range(30):
            if proc.poll() is not None:
                break
            await asyncio.sleep(0.1)
        if proc.poll() is not None and not await self._is_running():
            tail = _log_tail(user, 6)
            decky.logger.error(f"Luna sofort beendet (Code {proc.returncode}): {tail}")
            return {"ok": False,
                    "message": (f"{name} ist sofort wieder zu (Code "
                                f"{proc.returncode}). Log: ~/amazon-luna.log"
                                + (f" Letzte Zeilen: {tail}" if tail else ""))}
        return {"ok": True, "message": f"Luna startet mit {name} ..."}

    async def diagnose(self) -> dict:
        """Diagnose fuer das Menue: Browser, Sitzung, Log."""
        user = _deck_user()
        app_id, name = await self._find_browser()
        env = _user_env(user)
        lines = [
            f"Plugin-Version: {VERSION}",
            f"Benutzer: {user}, Home: {_deck_home(user)}",
            f"Browser: {name or 'keiner gefunden'} ({app_id or '-'})",
            f"Luna laeuft: {'ja' if await self._is_running() else 'nein'}",
            f"DISPLAY: {env.get('DISPLAY', '-')}, "
            f"WAYLAND_DISPLAY: {env.get('WAYLAND_DISPLAY', '-')}",
            f"XDG_RUNTIME_DIR: {env.get('XDG_RUNTIME_DIR', '-')}",
            f"DBus: {env.get('DBUS_SESSION_BUS_ADDRESS', '-')}",
            f"XAUTHORITY: {env.get('XAUTHORITY', '(keins, ok)')}",
        ]
        tail = _log_tail(user, 8)
        if tail:
            lines.append("Log (~/amazon-luna.log):\n" + tail)
        else:
            lines.append("Log: noch leer (~/amazon-luna.log)")
        return {"ok": app_id is not None, "message": "\n".join(lines)}

    async def stop_luna(self) -> dict:
        """Laufenden Luna-Browser beenden."""
        user = _deck_user()
        code, _ = await _run(
            _as_user_cmd(user, ["pkill", "-f", RUN_PATTERN]), timeout=10.0
        )
        if code == 0:
            return {"ok": True, "message": "Luna beendet."}
        return {"ok": False, "message": "Luna laeuft nicht."}

    async def _main(self):
        decky.logger.info("Amazon Luna Plugin geladen.")

    async def _unload(self):
        decky.logger.info("Amazon Luna Plugin entladen.")

    async def _uninstall(self):
        decky.logger.info("Amazon Luna Plugin deinstalliert.")
