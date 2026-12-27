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

import decky

LUNA_URL = "https://luna.amazon.de"

# Reihenfolge: Chrome zuerst, Edge als Alternative.
BROWSERS = [
    ("com.google.Chrome", "Google Chrome"),
    ("com.microsoft.Edge", "Microsoft Edge"),
]

# Fensterparameter aus dem Anleitungsvideo (Steam-Deck-Aufloesung, Kiosk).
BROWSER_ARGS = [
    "--window-size=1024,640",
    "--force-device-scale-factor=1.25",
    "--device-scale-factor=1.25",
    "--no-first-run",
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
    return {
        "HOME": _deck_home(user),
        "USER": user,
        "LOGNAME": user,
        "XDG_RUNTIME_DIR": f"/run/user/{uid}",
        # Xwayland unter Gamescope; Chrome/Edge laufen damit im Game Mode.
        "DISPLAY": ":0",
        "PATH": "/usr/local/bin:/usr/bin:/bin",
    }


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
    if isinstance(data.get("performance_mode"), bool):
        out["performance_mode"] = data["performance_mode"]
    return out

def _save_settings(settings: dict) -> None:
    path = _settings_path()
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8") as fh:
        json.dump(settings, fh)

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
            _as_user_cmd(user, ["pgrep", "-f", "luna.amazon.de"]), timeout=10.0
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
        flatpak_cmd = ["flatpak", "run"]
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
        try:
            # Abgekoppelt starten, damit der Browser unabhaengig vom
            # Plugin-Backend weiterlaeuft.
            subprocess.Popen(
                argv,
                stdout=subprocess.DEVNULL,
                stderr=subprocess.DEVNULL,
                stdin=subprocess.DEVNULL,
                start_new_session=True,
            )
        except OSError as exc:
            decky.logger.error(f"Luna-Start fehlgeschlagen: {exc}")
            return {"ok": False, "message": f"Start fehlgeschlagen: {exc}"}
        return {"ok": True, "message": f"Luna startet mit {name} ..."}

    async def stop_luna(self) -> dict:
        """Laufenden Luna-Browser beenden."""
        user = _deck_user()
        code, _ = await _run(
            _as_user_cmd(user, ["pkill", "-f", "luna.amazon.de"]), timeout=10.0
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
