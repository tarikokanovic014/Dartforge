# CLAUDE.md – Tariks Unity-Dartspiel (Arbeitstitel „DARTFORGE“)

Diese Datei ist die Übergabe aus einem längeren Claude-Chat (31.10.–01.11.2026), in dem die Website zum
Spiel entstanden ist. Lies sie zuerst, dann die `README.md` (beschreibt das Spiel selbst ausführlich).

## Zusammenarbeit mit Tarik

- **Immer auf Deutsch antworten**, locker und verständlich. Tarik ist HTL-Schüler (Betriebsinformatik) und
  baut das Spiel als eigenes Projekt.
- Tarik testet selbst im **Unity-Editor (6000.6.2f1, URP)** auf Windows. Du kannst Unity hier nicht starten:
  - Code gegen die Unity-6000.6-APIs schreiben, reine Logik in testbare Klassen (siehe `Tests/Editor`).
  - Neue Logik mit **EditMode-Tests** absichern.
  - Am Ende jeder Änderung kurz sagen, **was er im Editor ausprobieren soll** und worauf er in der Konsole achten soll.
- **Stand 01.11.2026:** Das Spiel läuft bei Tarik lokal. Was als Nächstes kommt, erzählt er dir selbst.
- Sein lokaler Ordner ist `Documents/My-project-1-main`, ein **ZIP-Download** von `main`, also kein Git-Klon.
  Neue Commits/PRs kommen dort nicht automatisch an. Wenn das nervt: ihm vorschlagen, das Repo einmal
  richtig zu klonen (z. B. mit GitHub Desktop) und danach nur noch „Pull“ zu drücken.

## Das Spiel (Kurzfassung, Details in README.md)

- Alles wird **prozedural** erzeugt (Board, Drahtspinne, Zahlen, Darts, Raum, Texturen, Sounds). Einstieg:
  `Assets/DartGame/Scripts/Core/DartGameBootstrap.cs`, Szene `Assets/DartGame/Scenes/DartGame.unity`.
- Ordner: `Board/` (Geometrie, Wertung), `Darts/` (Design, Profile, Massen-/Aero-Modell), `Physics/`
  (6-DoF-Flugsimulation, Aufprall), `Gameplay/` (Regeln X01/Cricket/Rund um die Uhr/Training, Checkout,
  CPU, Wurfsteuerung, Kamera, Werkstatt), `Procedural/`, `Environment/`, `Audio/`, `UI/` (UI Toolkit).
- Reine Regel-Logik (`GameModes.cs`, `Checkout.cs`, `BoardGeometry.cs`) ist Unity-frei und getestet.
- Das ursprüngliche Multiplayer-Template (`Assets/Scripts/...`) **nicht anfassen**. Das Dartspiel ist davon unabhängig.
- In der UI steht als Titel noch **„DARTS“** (`GameUI.cs`, Zeilen ~149 und ~502).

## Die Website (entstanden im Claude-Chat)

- Quellcode liegt in **`website/`** (Vite + React 19 + three.js + GSAP 3.15 + Lenis + Komponenten aus
  React Bits). Starten: `cd website && npm install && npm run dev`. Build: `npm run build` erzeugt eine
  einzige HTML-Datei (`vite-plugin-singlefile`).
- Veröffentlicht als Claude-Artifact (nur für Tarik sichtbar, solange er es nicht teilt):
  https://claude.ai/artifact/DBy1y62pj39DPi5bHMQnpK
- Inhalt: 3D-Board zum Selberwerfen (Klick = Wurf, echte Punktzählung), Scroll-Kamerafahrt mit 3 Darts
  in die T20 → „180“, Checkout-Rechner, 3D-Pfeil-Editor mit Flugbahn-Vorschau, Spielmodi, Roadmap.

### Branding (auf der Website festgelegt, im Spiel noch nicht übernommen)

- **Name: „DARTFORGE“ ist nur ein Arbeitstitel**, den Claude vorgeschlagen hat (Tarik hatte noch keinen).
  Im Spiel nichts umbenennen, ohne Tarik zu fragen.
- Slogan: „Schmiede deinen Pfeil. Wirf die 180.“
- Farben: Hintergrund `#070708`, Rot `#ff3b3b` (Board-Rot `#e3262f`), Grün `#16a35a`, Creme `#efe3c4`,
  Grau-Text `#8d8b93`. Das passt schon gut zu `UIKit.cs` (Accent ≈ Rot, Green, Cream).
- Schriften: **Anton** (Überschriften), **Space Grotesk** (Text), **JetBrains Mono** (Labels/Zahlen).

### Was die Website verspricht und was das Spiel (noch) nicht hat

Die Website stellt die Features ausdrücklich als „geplant / in Entwicklung“ dar. Wenn du Features baust,
Website und Spiel möglichst angleichen:

| Thema | Website | Spiel |
| --- | --- | --- |
| Spielmodi | 501 (+301), Cricket, Around the Clock, **Shanghai**, **Bob's 27**, Training | 501/301/701, Cricket, Rund um die Uhr, Training. **Shanghai und Bob's 27 fehlen** |
| Mitspieler | Roadmap Phase 4: „Gegen Freunde – lokal und online“ | lokal bis 4 Spieler + CPU, **kein Online** |
| Pfeil-Editor | 5 Materialien, 3 Barrel-Formen, 3 Grips, Steel/Swiss Point, 3 Schäfte, 4 Flights, 4 Designs, Presets (Torpedo Pro, Stealth, Goldfinger, Old School, Ice) | deutlich mehr Optionen (Werkstatt). Die Presets könnten Werkstatt-Vorlagen werden |
| Checkout-Hilfe | eigener JS-Rechner (`website/src/lib/score.js`) | `Gameplay/Checkout.cs`. **Das Spiel ist die Referenz** |

Roadmap auf der Website: Phase 1 Board & Wurfphysik (als „jetzt“ markiert) → Phase 2 Pfeil-Editor →
Phase 3 Spielmodi & Stats → Phase 4 Gegen Freunde. Wenn sich der Stand ändert, kann die Roadmap
in `website/src/App.jsx` (Konstante `ROADMAP`) angepasst werden.

## Repo-Hinweise

- `.gitattributes` nutzt Git LFS für Audio/Binärdateien des Templates. Das Dartspiel braucht keine
  LFS-Dateien, weil alles prozedural ist. Beim Committen nur die eigenen Dateien hinzufügen.
- `website/node_modules` und `website/dist` werden nicht committet (`website/.gitignore`).
