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
- **Version 1.1 (01.11.2026, abends):** Tarik fand Setup-Menü und Spielansicht hässlich (Screenshots) und hat einen
  Website-Fehler gemeldet. Umgesetzt: UI überarbeitet (Setup/Einstellungen/Ergebnis als ganze Seiten, deckende
  Farben, dunkles Control-Theme), roter Farbstich weg (Neon-Licht reichte bis zum Board), dunkler Schrank,
  Kreide-Text passt immer, kleinere Score-Pops, neun Profi-Pfeile mit abgewandelten Namen, einfacheres Updaten,
  Checkout-Marker der Website repariert und Checkout-Logik Website = Spiel.
- **Bei jeder Änderung am Spiel `GameVersion.Current` erhöhen** (`Scripts/Core/GameVersion.cs`). Die Version steht im
  Menü, und der Desktop-Build merkt sich Version + Hash (siehe unten).
- **Pfadlänge (02.11.2026):** Tarik hat einmal das Branch-ZIP nach `Downloads\My-project-1-claude-…\My-project-1-claude-…`
  entpackt → `DirectoryNotFoundException … Library\PackageCache\com.unity.collections/entities` und als Folgefehler
  `Host type is not matching any asset type … TraceVirtualOffset.urtshader`. Ursache ist das 260-Zeichen-Limit von
  Windows (die Template-Pakete Entities/Collections sind tief verschachtelt), nicht unser Code. Lösung: Projekt nach
  `C:\DARTFORGE` o. ä. verschieben, `Library` löschen, im Hub neu hinzufügen (steht auch in der README).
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
- **Desktop-Spiel:** Menü **DARTFORGE → Desktop-Spiel bauen**. Baut nur die Dart-Szene mit Mono nach
  `%LOCALAPPDATA%\DARTFORGE\Spiel` (fester Ordner, überlebt neue ZIP-Downloads), setzt ein generiertes Logo-Icon,
  überspringt den Addressables-Build des Templates (per Reflection), legt per PowerShell eine Desktop-Verknüpfung an
  und schreibt `build-info.txt` (Version + MD5 über `.cs/.tss/.ttf/.asmdef` von `Assets/DartGame`). Beim Öffnen des
  Projekts fragt Unity automatisch: erster Build (einmal pro Version) bzw. „Desktop-Spiel aktualisieren?“, wenn
  sich der Hash geändert hat. Updates holt Tarik am besten mit GitHub Desktop (Menü „Neue Version holen“).
- **UI-Details:** `DartPanelSettings.asset` hat `forceGammaRendering: 1`, damit Transparenz wie im Browser aussieht
  (im Linear-Farbraum wirkten Panels durchsichtig/grau). Flächen trotzdem deckend (`UIKit.Card`, `UIKit.Tint`).
  Dropdowns/Textfelder/Slider/Toggles/Scrollbars sind in `Resources/DartGame/DartTheme.tss` dunkel gestylt.
  Setup, Einstellungen und Ergebnis sind ganze Seiten (`GameUI.Page`), Auswahlen als `UIKit.Segmented`/`Stepper`.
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
| Pfeil-Editor | 5 Materialien, 3 Barrel-Formen, 3 Grips, Presets (Torpedo Pro, Stealth, Goldfinger, Old School, Ice) + 9 Profi-Stil-Pfeile | mehr Optionen; Website-Presets und Profi-Pfeile sind Vorlagen (`DartCatalog.CreateWebsitePresets` / `CreateProPresets`, Gewichte per Test abgesichert) |
| Checkout-Hilfe | `website/src/lib/score.js` | `Gameplay/Checkout.cs`. **Gleiche Kostenfunktion**, für 2–170 identische Wege (bei Änderungen beide anpassen und vergleichen) |

Profi-Pfeile: Namen **immer abgewandelt** lassen (Tariks Wunsch, keine echten Namen): Luke Lidler, Mike van Gerben,
Phil Tayler, Gerwin Preis, Peter Rite, Luke Humfrey, Mike Smyth, Fallon Shamrock, Ray van Barnfeld.

Website-Status: Pill „Spielbereit · v1.1“, Roadmap mit `done`-Flag pro Phase (`ROADMAP` in `website/src/App.jsx`),
Phasen 1–3 fertig, Phase 4 „jetzt“. Checkout-Marker: Position und GSAP-Animation liegen auf getrennten `<g>`
(`Dartboard.jsx`), sonst bleiben die Marker nach einem Wechsel des Restes an der alten Stelle stehen.

## Repo-Hinweise

- `.gitattributes` nutzt Git LFS für Audio/Binärdateien des Templates. Das Dartspiel braucht keine
  LFS-Dateien, weil alles prozedural ist. Beim Committen nur die eigenen Dateien hinzufügen.
- `website/node_modules` und `website/dist` werden nicht committet (`website/.gitignore`).
