# Dungeon City – ArtPack v7 Prüfung

Datum: 19.12.2026  
Quelle: `DungeonCity_ArtPack_NoPython_Windows_v7.zip`

## Ergebnis

**Nicht in Unity importieren.** Das Paket enthält keine einzige valide Texturdatei. Die Build-Protokolldatei meldet zwar „FERTIG“, prüft aber nur, ob eine Datei existiert und größer als 0 Byte ist. HTTP-Fehlerseiten werden dadurch als Downloads akzeptiert.

Geprüft wurden 82 Dateien mit insgesamt 2.239.518 Byte entpacktem Inhalt.

- Dateien mit 33 Byte: leere/fehlgeschlagene Download-Platzhalter.
- Dateien mit 94 Byte: JSON-Fehlerantwort `not_found`.
- Dateien mit ca. 48 KB: HTML-Webseiten statt PNG-Bilddaten.
- Das Muster tritt in den 2K- und 4K-Ordnern sowie im Download-Cache auf.
- Das PowerShell-Skript setzt `ServerCertificateValidationCallback = { $true }` und verwendet `curl -k`. Damit wird die Zertifikatsprüfung abgeschaltet. Das ist unsicher und wird nicht übernommen.

## Sortierung / Entscheidung

| Bereich | Ergebnis | Aktion |
|---|---|---|
| DungeonStone | ungültige Dateien | quarantänisieren, neu beschaffen |
| MetalWall | ungültige Dateien | quarantänisieren, neu beschaffen |
| BloodFloor | ungültige Dateien | quarantänisieren, neu beschaffen |
| MagicRunes | ungültige Dateien | quarantänisieren, neu beschaffen |
| NeonEnergy | HTML statt PNG | quarantänisieren, neu beschaffen |
| CobbleAlt | HTML statt PNG | quarantänisieren, neu beschaffen |
| Unity-Editor-Generator | Quelltext vorhanden | erst nach echten Texturen verwenden |
| Build-Log | falscher Erfolgsstatus | nicht als Build-Nachweis verwenden |

## Auswirkung auf Dungeon City

Diese ZIP ist ein fehlgeschlagener Asset-Download, kein fertiges ArtPack und kein Unity-Spiel-Build. Es wird nichts davon in `Playable/Assets` importiert. Die vorhandene Unity-Testprojektstruktur bleibt unverändert.

## Build-Status

Die Playable-Struktur enthält Unity-Projektdateien und Laufzeitcode, aber diese Umgebung hat keinen Unity Editor. Es wurde hier kein Windows-Player kompiliert und kein EXE- oder Play-Mode-Test ausgeführt. Ein echter Build muss mit Unity 2022.3 LTS erstellt und anschließend im Spiel getestet werden.

Ein automatisierbarer Windows-Build-Einstieg liegt neben diesem Bericht:
- `projects/dungeon-city/Playable/BUILD-WINDOWS.bat`
- `projects/dungeon-city/Playable/Assets/Editor/BuildWindows.cs`

Das Skript meldet Fehler, wenn Unity den Build nicht erfolgreich erstellt. Es ist kein Beleg dafür, dass der Build bereits funktioniert.
