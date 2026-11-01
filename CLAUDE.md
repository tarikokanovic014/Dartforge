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
- **Stand 01.11.2026 (später):** Tarik hat gesagt „passe alles an die Website an“ und will das Spiel per
  Doppelklick vom Desktop starten. Umgesetzt: DARTFORGE-Branding im Spiel, Shanghai + Bob's 27,
  Website-Presets, Ein-Klick-Desktop-Build (`Editor/DesktopBuild.cs`), Website-Texte auf „spielbereit“.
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
- Die UI ist im Website-Design (`UIKit.cs`: Farben + `Fonts` mit Anton/Space Grotesk/JetBrains Mono aus
  `Resources/DartGame/Fonts/`; die TTFs sind per `.gitattributes` bewusst **nicht** in LFS, damit sie im
  GitHub-ZIP landen). Hauptmenü im Hero-Stil, Ladebildschirm mit Zähler 000 → 180, Score-Pops am Pfeil.
- **Desktop-Spiel:** Menü **DARTFORGE → Desktop-Spiel bauen** (beim ersten Öffnen fragt Unity automatisch).
  Baut nur die Dart-Szene mit Mono nach `Builds/DARTFORGE/`, setzt ein generiertes Logo-Icon, überspringt den
  Addressables-Build des Templates (per Reflection) und legt per PowerShell eine Verknüpfung auf den Desktop.
- Produktname ist jetzt `DARTFORGE`, Firma `Tarik` (ProjectSettings). `DartLibrary` übernimmt alte Darts einmalig
  aus dem früheren Speicherordner `DefaultCompany/My project (1)`.

## Die Website (entstanden im Claude-Chat)

- Quellcode liegt in **`website/`** (Vite + React 19 + three.js + GSAP 3.15 + Lenis + Komponenten aus
  React Bits). Starten: `cd website && npm install && npm run dev`. Build: `npm run build` erzeugt eine
  einzige HTML-Datei (`vite-plugin-singlefile`).
- Veröffentlicht als Claude-Artifact (nur für Tarik sichtbar, solange er es nicht teilt):
  https://claude.ai/artifact/DBy1y62pj39DPi5bHMQnpK
- Inhalt: 3D-Board zum Selberwerfen (Klick = Wurf, echte Punktzählung), Scroll-Kamerafahrt mit 3 Darts
  in die T20 → „180“, Checkout-Rechner, 3D-Pfeil-Editor mit Flugbahn-Vorschau, Spielmodi, Roadmap.

### Branding (auf der Website festgelegt, im Spiel übernommen)

- **Name: „DARTFORGE“** – ursprünglich Claudes Arbeitstitel; auf Tariks Wunsch („passe alles an die Website an“)
  jetzt auch im Spiel verwendet. Falls er den Namen ändern will: `DesktopBuild.ProductName`, ProjectSettings
  (`productName`), Texte in `GameUI.cs` und das Neon-Schild in `RoomBuilder.cs`.
- Slogan: „Schmiede deinen Pfeil. Wirf die 180.“
- Farben: Hintergrund `#070708`, Rot `#ff3b3b` (Board-Rot `#e3262f`), Grün `#16a35a`, Creme `#efe3c4`,
  Grau-Text `#8d8b93`. Das passt schon gut zu `UIKit.cs` (Accent ≈ Rot, Green, Cream).
- Schriften: **Anton** (Überschriften), **Space Grotesk** (Text), **JetBrains Mono** (Labels/Zahlen).

### Abgleich Website ↔ Spiel

| Thema | Website | Spiel |
| --- | --- | --- |
| Spielmodi | 501 (+301), Cricket, Around the Clock, Shanghai, Bob's 27, Training | alle vorhanden (+701) |
| Mitspieler | Roadmap Phase 4: „Gegen Freunde – lokal und online“ | lokal bis 4 Spieler + CPU, **kein Online** (Phase 4 = „jetzt“) |
| Pfeil-Editor | 5 Materialien, 3 Barrel-Formen, 3 Grips, Presets (Torpedo Pro, Stealth, Goldfinger, Old School, Ice) | mehr Optionen; die 5 Presets sind Vorlagen (`DartCatalog.CreateWebsitePresets`, Gewichte per Test abgesichert) |
| Checkout-Hilfe | eigener JS-Rechner (`website/src/lib/score.js`) | `Gameplay/Checkout.cs`. **Das Spiel ist die Referenz** |

Website-Status: Pill „Spielbereit · v1.0“, Roadmap mit `done`-Flag pro Phase (`ROADMAP` in `website/src/App.jsx`),
Phasen 1–3 fertig, Phase 4 „jetzt“.

## Repo-Hinweise

- `.gitattributes` nutzt Git LFS für Audio/Binärdateien des Templates. Das Dartspiel braucht keine
  LFS-Dateien, weil alles prozedural ist. Beim Committen nur die eigenen Dateien hinzufügen.
- `website/node_modules` und `website/dist` werden nicht committet (`website/.gitignore`).
