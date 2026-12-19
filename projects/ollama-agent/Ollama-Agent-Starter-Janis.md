# Dein eigener Agent mit Ollama – Starter für morgen

Für Janis, Windows + PowerShell + Python/pip + Unity (Dungeon City).
Ziel: ein lokaler Agent, der Dateien lesen/schreiben und Befehle ausführen kann – ohne Cloud, ohne GPT-Abo pro Anfrage. Ehrlich dazu: lokal ist er schwächer als ChatGPT bei langen Agenten-Läufen. Kleine Aufgaben, ein Tool nach dem anderen, dann klappt es gut.

## 1. Installieren (5 Minuten)

PowerShell als Admin ist nicht nötig, normale PowerShell reicht:

```powershell
# 1. Ollama von ollama.com herunterladen und installieren (Windows-Setup)
# 2. Prüfen, ob der Server läuft:
ollama --version
ollama list
```

## 2. Welches Modell? Nach deinem Speicher wählen

Nicht raten – `ollama show <modell>` muss unter **Capabilities** `tools` zeigen, sonst kann der Agent keine Tools rufen.

| Dein Speicher | Nimm zuerst | Befehl |
|---|---|---|
| 16 GB RAM / 8–12 GB VRAM | `qwen3.5:9b` – ca. 7 GB, Tools + 256K Kontext, guter Allrounder für Code + Agent | `ollama pull qwen3.5:9b` |
| 16 GB, Alternative | `gemma4:12b` – ca. 8 GB, sehr zuverlässige Tool-Calls in Tests | `ollama pull gemma4:12b` |
| 24 GB VRAM | `qwen3.8:27b` – ca. 18 GB, stärkstes dichtes Modell für Agenten | `ollama pull qwen3.8:27b` |
| 24 GB, Code-Spezialist | `qwen3-coder:30b` – ca. 19 GB, nur 3,3B Parameter aktiv pro Token | `ollama pull qwen3-coder:30b` |

Finger weg zum Start von `qwen2.5-coder` und `deepseek-coder-v2` für Agenten: Sie geben Tool-Calls oft nur als Text zurück, Ollama lehnt sie teilweise ganz ab.

**Neu im Dezember 2026:** `qwen4` (35B, nur 3B aktiv) ist der neue Default in vielen Rankings, aber der Download ist 37 GB – erst später, wenn der 9B-Agent läuft.

**Kontext hochsetzen – wichtig für Agenten:**
Ollama startet sonst mit nur 4K Kontext, Agenten brauchen mindestens 64K.

```powershell
$env:OLLAMA_CONTEXT_LENGTH="65536"
ollama serve
# oder dauerhaft in den Windows-Umgebungsvariablen setzen
```

## 3. Schnellste Route – gar kein Code schreiben

Wenn du morgen erst mal sehen willst, ob lokal was taugt:

```powershell
ollama launch opencode --model qwen3.5:9b
# Alternative: ollama launch claude --model qwen3.5:9b
```

Das ist ein fertiger Coding-Agent (Dateien lesen, editieren, Befehle ausführen) auf deinem lokalen Modell. Wenn der gut läuft, brauchst du Route 4 gar nicht.

## 4. Eigener Agent in Python – lauffähiger Minimal-Agent

Ordner anlegen, nur in diesem Ordner darf der Agent arbeiten:

```powershell
mkdir ollama-agent; cd ollama-agent
mkdir workspace
pip install ollama
```

Datei `agent.py` – kopieren, speichern, starten mit `python agent.py`:

```python
# agent.py – Minimal-Agent mit Ollama, nur Standard-Lib + ollama-Paket
# Erlaubt: Dateien in ./workspace lesen/schreiben/auflisten, Befehle dort ausführen.
# Start: python agent.py
# Modell hier wechseln, wenn du mehr VRAM hast (siehe Tabelle oben).
import os, subprocess
from ollama import chat

MODEL = "qwen3.5:9b"
WORKSPACE = os.path.join(os.path.dirname(__file__), "workspace")

def safe_path(name: str) -> str:
    p = os.path.abspath(os.path.join(WORKSPACE, name))
    assert p.startswith(os.path.abspath(WORKSPACE)), "Nur im workspace erlaubt"
    return p

def read_file(filename: str) -> str:
    """Datei aus dem workspace lesen."""
    with open(safe_path(filename), encoding="utf-8") as f:
        return f.read()

def write_file(filename: str, content: str) -> str:
    """Datei im workspace schreiben (überschreibt)."""
    p = safe_path(filename)
    os.makedirs(os.path.dirname(p) or WORKSPACE, exist_ok=True)
    with open(p, "w", encoding="utf-8") as f:
        f.write(content)
    return f"Gespeichert: {filename} ({len(content)} Zeichen)"

def list_files() -> str:
    """Dateien im workspace auflisten."""
    out = []
    for root, _, files in os.walk(WORKSPACE):
        for fn in files:
            out.append(os.path.relpath(os.path.join(root, fn), WORKSPACE))
    return "\n".join(out) or "(leer)"

def run_command(command: str) -> str:
    """Einen Befehl im workspace ausführen, max. 30 s."""
    r = subprocess.run(command, shell=True, cwd=WORKSPACE,
                       capture_output=True, text=True, timeout=30)
    return (r.stdout + r.stderr)[:4000] or "(keine Ausgabe)"

TOOLS = [read_file, write_file, list_files, run_command]

messages = [{
    "role": "system",
    "content": ("Du bist ein lokaler Coding-Agent für Unity (C#). "
                "Arbeite in kleinen Schritten: erst Datei lesen, dann ändern, "
                "dann kurz erklären was du geändert hast. "
                "Schreibe nur in den workspace, frage bei Befehlen außerhalb nicht nach, sondern lehne ab. "
                "Temperatur ist niedrig, antworte auf Deutsch, Code-Kommentare auf Deutsch.")
}]

print(f"Ollama-Agent bereit ({MODEL}). 'exit' zum Beenden.")
while True:
    user = input("\nDu: ").strip()
    if user.lower() in ("exit", "quit"):
        break
    messages.append({"role": "user", "content": user})
    while True:
        resp = chat(model=MODEL, messages=messages, tools=TOOLS,
                    options={"temperature": 0})
        messages.append(resp.message)
        if not resp.message.tool_calls:
            print(f"\nAgent: {resp.message.content}")
            break
        for call in resp.message.tool_calls:
            fn = globals()[call.function.name]
            result = fn(**call.function.arguments)
            print(f"  [Tool] {call.function.name} -> {str(result)[:120]}")
            messages.append({"role": "tool", "content": str(result),
                             "tool_name": call.function.name})
```

Testen in 2 Minuten:

```
Du: liste die dateien auf
Du: schreibe eine Datei test.txt mit "Hallo Ollama"
Du: lies die Datei test.txt
```

## 5. Erste echte Aufgabe für morgen: Dungeon City A*

Lege deine beiden fertigen Dateien in `ollama-agent/workspace/`:
- `Dungeon-City-Spieler-Prototyp.md`
- `Dungeon-City-Enemy-AI-Wave-System.md`

Dann dieser Prompt an deinen Agenten (oder an OpenCode):

> Lies beide Dateien. Baue ein 2D-A*-Pathfinding für Unity, das zu EnemyAI.cs passt: Gegner umgehen Wände/Hindernisse im Dungeon, statt direkt auf den Spieler zu laufen. Liefere AStarPathfinding.cs + eine kleine Grid-Erklärung + Einbau-Anleitung wie bisher. Mobile-tauglich, keine neuen Abhängigkeiten. Ersetze nichts Bestehendes, nur neue Datei.

Tipp: Lass ihn zuerst nur den Plan + die Datei-Struktur ausgeben, dann erst Code schreiben. Lokale Modelle verlieren bei sehr langen Ausgaben den Faden – in 2–3 Schritten bauen ist zuverlässiger als alles auf einmal.

## 6. Was der Agent können soll – und was nicht

**Sinnvoll lokal:**
- Unity-C#-Skripte schreiben / erklären / kleine Fehler finden
- Dateien im Projektordner lesen, umschreiben, auflisten
- Wiederkehrende Aufgaben: z. B. Wave-Balancing, Texte für den YouTube-Kanal entwerfen

**Lieber weiter mit ChatGPT:**
- Lange Agenten-Läufe über viele Dateien, komplexes Refactoring
- Wenn es schnell gehen muss oder die Antwort stimmen muss

**Sicherheit:**
- Agent nur auf einen Projektordner begrenzen (wie oben in `agent.py`)
- Keine Passwörter, keine API-Keys in Prompts oder Dateien
- Ollama hört standardmäßig nur auf `localhost:11434` – so lassen

## Quellen (Stand Dezember 2026)
- Modell-Vergleich nach VRAM: https://cohorte.co/blog/best-ollama-models-for-coding
- Tool-Calling-Tutorial (Python): https://kusuma.dev/en/blog/build-cli-ai-agent-ollama-tool-calling-python/
- Lokale Agenten im Test (Windows 11, Ollama 0.40): https://markaicode.com/build-ai-agents-ollama-tool-calling-guide/
