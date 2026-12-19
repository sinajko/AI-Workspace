# Changelog

## 2026-12-17
- Upload `DUNGEON CITY.zip` untersucht; RAR-Inhalt mit 36 weiteren Paketarchiven ausgewertet.
- Kuratiertes 3D-ARPG-Source-Pack lokal erstellt: 15 C#-Dateien, Editor-Szenengenerator und Import-/Prüfdokumentation.
- README und Prüf-/Importdokumentation des 3D-ARPG-Stands in GitHub angelegt.
- Health-Initialisierung vereinheitlicht und externe Aufrufe von privatem `Awake()` entfernt.
- Floor-Objekte, Gegner, Spezialräume und Portal unter einem Content-Root verwaltet; Portal-Trigger auf das Portalobjekt verschoben.
- Boss-Floor-Logik an den Floor-Index gebunden; Gegner-Spawns auf erreichbare Bodenflächen gelegt.
- 3D-A*-Grid mit Priority-Heap, Boden-/Hinderniserkennung und EnemyPathFollower integriert.
- Sample-Scene-Generator von doppelter Kamera- und Feedback-Erzeugung bereinigt.
- URP-/Built-in-Shader-Fallback ergänzt.
- Workspace-Status und Handover auf den 3D-ARPG-Stand aktualisiert.
- Hinweis: Source-Pack-ZIP ist im Chat als Download erstellt, aber noch nicht in GitHub abgelegt.
- Ältere 2D-Pathfinding-Dateien bleiben getrennt erhalten und werden nicht mit dem 3D-Projekt gemischt.
- Unity-Kompilierung, Editor- und Android-Tests sind noch offen.
