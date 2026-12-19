# SINJAI – lokaler KI-Musikvideo-Workflow
Stand: 18.12.2026
Status: Konzept und Produktionsablauf definiert; lokale ComfyUI-/Modellinstallation noch zu prüfen.

## Ziel
Musikvideos mit dem Nutzer als wiedererkennbarem KI-Rapper im düsteren Comic-/Graphic-Novel-Look produzieren. Grundlage sind ein eigener Song des Nutzers, eigene Referenzfotos und eine Szenenliste. Der Rapper soll über alle Einstellungen hinweg dieselbe Identität, Kleidung und Bildsprache behalten.

## Bekannte lokale Basis
- Windows-PC mit NVIDIA RTX 4070 Ti (12 GB VRAM), 64 GB RAM und FFmpeg.
- Conda-Umgebung `sinjai` (Python 3.10).
- LivePortrait wurde bereits eingerichtet.
- Ollama / Modell `sinajko-ai` ist vorhanden, ist aber kein Videogenerator.
- ComfyUI wurde in früheren Plänen erwähnt; Installation und Startfähigkeit sind NICHT bestätigt.
- Wan 2.2, MuseTalk und weitere Videomodelle sind NICHT als lokal installiert bestätigt.


## Visuelle Referenzen – erste Sichtprüfung der hochgeladenen Videos
Die beiden hochgeladenen MP4-Dateien wurden technisch geprüft; exemplarische Frames wurden angesehen.

### Stilreferenz (40 Sekunden, 910×512)
- Monochromer, düsterer, filmischer Look.
- Rapper im seitlichen Close-up mit Kapuze vor einem klassischen Studiomikrofon.
- Realistisch wirkende, malerisch-texturierte Graphic-Novel-Anmutung; sichtbare feine Kratzer/Schraffuren im Gesicht.
- Starker Kontrast, dunkler fast schwarzer Hintergrund, weiches gerichtetes Licht.
- Wichtig: nicht automatisch knallbunt oder überzeichnete Cartoon-/Anime-Optik machen. Primär Schwarz-Weiß/Graustufen und nur gezielte Farbakzente, wenn sie in der Stilreferenz vorkommen.

### Personenreferenz (27,98 Sekunden, 512×910)
- Sichtbarer Referenzframe zeigt den Nutzer mit dunkler Baseball-Cap, rechteckiger Brille, kurzem Bart/Schnurrbart und dunkler Jacke.
- Diese Merkmale sind für das Identity Kit als vorläufige Referenzmerkmale zu verwenden.
- Ein einzelner Frame reicht nicht für ein belastbares Identitätsmodell. Vor der finalen Charakter-Fixierung weitere klare Frames aus dem Video auswählen (frontal, 3/4, Profil, neutrales Licht).
- Für die Comic-Umsetzung Gesichtsproportionen und Brille erhalten; Stil übertragen, nicht die Identität des Stilvorlagen-Rappers übernehmen.

## Zielarchitektur
1. **SINJAI Director** – nimmt Song, Text, BPM und gewünschte Länge entgegen; zerlegt den Song in Intro, Verse, Hook, Bridge und Outro.
2. **Identity Kit** – erstellt und verwaltet freigegebene Referenzbilder des Nutzers: Front, 3/4-Profil, Seitenprofil, Ganzkörper sowie feste Kleidung/Accessoires. Keine Identitätsänderung zwischen Szenen.
3. **Storyboard Builder** – erstellt pro Abschnitt Shotliste, Bildprompt, Bewegungsanweisung, Kamerabewegung und ungefähre Zeitmarke.
4. **Comic Look / Keyframes** – erzeugt stilisierte Keyframes im konsistenten Graphic-Novel-Look. Feste Stilmerkmale: klare Tuschekonturen, kontrollierte Schraffur, harte Licht-Schatten-Flächen, begrenzte Farbpalette, filmische Komposition. Kein Wechsel zwischen Anime, 3D und Fotorealismus.
5. **Video Engine** – ComfyUI mit Wan 2.2 TI2V-5B als erster lokaler Kandidat für kurze Image-to-Video-Clips. 5B ist für begrenzten VRAM deutlich realistischer als 14B. In 4–6-Sekunden-Shots arbeiten, zunächst niedrige/mittlere Auflösung testen und native Offloading-Funktionen nutzen.
6. **Performance / Lip-Sync** – MuseTalk 1.5 als separater Test für Audio-gesteuerte Mundbewegungen. Zuerst an einem kurzen Close-up mit der Stimme des Nutzers testen. Bei Comic-Gesichtern ist die Qualität nicht garantiert; MuseTalk verändert einen Gesichtsbereich und kann den gezeichneten Stil beeinträchtigen. Nicht ungeprüft auf alle Szenen anwenden.
7. **Edit & Finish** – FFmpeg für Shot-Reihenfolge, Song-Sync, Übergänge, Farblook, Untertitel/Typografie, Sound und Export. Finales Video erst nach Sichtprüfung rendern.

## Produktionsablauf (MVP)
### A. Eingang
- Song als WAV bevorzugt (MP3 als Alternative).
- Lyrics als TXT/SRT, BPM und Songlänge.
- Der Nutzer stellt 5–10 gut beleuchtete Referenzfotos bereit; nur für seine eigene Darstellung.
- Einmalig Look festlegen: Kleidung, Frisur/Bart, Schmuck, Farbpalette und wiederkehrende Bildmerkmale.

### B. Song strukturieren
- Songlänge und Beat-/Taktstruktur erfassen.
- Lyrics in Abschnitte aufteilen.
- Hook und markante Zeilen priorisieren.
- Pro Abschnitt Shots mit Zeitfenster und Kameraperspektive planen.
- Nicht jede Textzeile wörtlich bebildern; Performance, Atmosphäre und erzählerische Motive abwechseln.

### C. Testproduktion
Erst einen 20–30-Sekunden-Prototyp bauen:
1. Ein comic-stilisiertes Front-/3/4-Porträt des Nutzers erstellen und Identität prüfen.
2. Ein Close-up als Performance-Keyframe und ein Ganzkörper-Keyframe erzeugen.
3. Je einen kurzen Wan-Clip aus den Keyframes generieren.
4. MuseTalk-Lip-Sync nur auf dem Close-up testen.
5. Ergebnisse mit Originalsong anhören und auf Mundbewegung, Identität, Flackern und Stiltreue prüfen.
6. Erst nach bestandenem Test die restlichen Szenen produzieren.

### D. Schnitt und Export
- Clips nach Song-Timeline schneiden.
- Hook mit den stärksten Performance-Shots belegen.
- Zwischen Close-up, Halbtotalen, Ganzkörper und erzählerischen Inserts wechseln.
- Beat-Schnitte und Übergänge sparsam einsetzen.
- Export zunächst 1080p, H.264, Audio passend zur Quelldatei; Plattformformat (16:9 oder 9:16) vorab festlegen.

## Hardware-Strategie für RTX 4070 Ti 12 GB
- Mit Wan 2.2 TI2V-5B und ComfyUI-Offloading starten; offizielle ComfyUI-Dokumentation nennt 8 GB als mögliche Untergrenze für die 5B-Variante mit Offloading.
- Kurze Clips, reduzierte Auflösung und kleine Batch-Größen verwenden.
- 14B-Workflows zunächst nicht als Standard einplanen; sie sind für 12 GB VRAM kein sinnvoller erster Produktionsweg.
- Zwischen den Stufen Modelle entladen und VRAM freigeben.
- Modellgewichte und Custom Nodes erst nach erfolgreichem Basistest ergänzen.

## SINJAI-Projektstruktur (Vorschlag)
```
projects/music-video/
  WORKFLOW.md
  identity/
    README.md
    references/          # lokal, nicht ungefragt ins Git committen
  songs/
    <song-id>/
      lyrics.txt
      song-metadata.md
      storyboard.md
      prompts/
      renders/
      edit/
  workflows/
    comfyui/
  docs/
    install-checklist.md
    quality-checklist.md
```

Große Medien, persönliche Referenzfotos, Songs und Modellgewichte gehören standardmäßig NICHT ins GitHub-Repo. Im Repo bleiben Workflows, Konfigurationen ohne Secrets, Shotlisten und Dokumentation.

## Qualitätscheck vor jedem finalen Export
- Sieht der Nutzer in jedem Shot eindeutig wie dieselbe Person aus?
- Bleiben Frisur, Gesicht, Kleidung und Accessoires stabil?
- Bleibt der Graphic-Novel-Look ohne Stilwechsel oder starkes Flackern erhalten?
- Sind Mundbewegungen bei sichtbarem Rappen plausibel synchron?
- Sind Hände, Zähne, Augen und Mikrofon frei von auffälligen Generierungsfehlern?
- Sitzen Schnitte und Performance auf Beat und Songstruktur?
- Sind alle verwendeten Bilder, Stimmen und Samples zur Nutzung freigegeben?

## Offene technische Prüfungen
- [ ] Prüfen, ob ComfyUI auf diesem PC bereits installiert und startfähig ist.
- [ ] Installationsstatus und Modellverfügbarkeit von Wan 2.2 TI2V-5B prüfen.
- [ ] MuseTalk 1.5 lokal installieren und mit einem kurzen Comic-Close-up testen.
- [ ] LivePortrait-Installation gegen die vorhandene `sinjai`-Umgebung prüfen; als Zusatzwerkzeug behandeln, nicht als vollständige Musikvideo-Engine.
- [ ] Ersten 20–30-Sekunden-Prototyp erstellen und Qualität/Renderzeiten messen.

## Quellen / technische Referenzen
- ComfyUI Wan 2.2 Workflow: https://docs.comfy.org/tutorials/video/wan/wan2_2
- MuseTalk (offizielles Repository): https://github.com/TMElyralab/MuseTalk
- Wan 2.2 TI2V-5B ist laut ComfyUI-Dokumentation Text-/Image-to-Video; für diesen Workflow wird primär Image-to-Video mit kontrollierten Keyframes verwendet.
