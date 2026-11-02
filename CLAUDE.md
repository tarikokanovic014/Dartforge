# CLAUDE.md – DARTFORGE, Tariks Unity-Dartspiel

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
- **Version 1.2 (02.11.2026):** Tarik wollte GitHub „clean“, alles DARTFORGE nennen und Bilder. Umgesetzt: das
  ungenutzte Unity-Multiplayer-FPS-Template komplett entfernt (Assets, 14 Pakete wie Entities/Netcode/Addressables,
  NetCode-Settings, Build Profiles, Renderer-Features), Bundle-ID `com.Tarik.DARTFORGE`, README als Projektseite
  mit Banner und Website-Bildern (`docs/images/`), F12 = Screenshot nach `Bilder\DARTFORGE`.
  Das Repo soll auf GitHub **DARTFORGE** heißen (Umbenennen macht Tarik selbst unter Settings → General;
  `DesktopBuild.RepositoryUrl` zeigt schon auf `tarikokanovic014/DARTFORGE`, GitHub leitet alte Links weiter).
  Echte Spiel-Screenshots gibt es noch nicht: Wenn Tarik welche schickt, nach `docs/images/` legen und in der README
  bei „Bilder“ einbauen.
- **Version 1.3 (02.11.2026):** Tarik fand den LED-Ring „richtig hässlich“ (zu hell, Zahlenring nicht lesbar), wollte
  Board/Zahlenring/Surround wählbar, mehr Kulissen, ein schöneres Scoreboard und einen überarbeiteten Pfeil-Editor.
  Umgesetzt: `Environment/BoardLights.cs` (Lichtlayouts + URP-Lichtmodell, Tests prüfen Gleichmäßigkeit und gleiche
  Helligkeit aller Lichter; der alte Ring gab dem Zahlenring bis 7× so viel Licht wie dem Bull), LED-Ring jetzt
  außerhalb des Surrounds, dritte Beleuchtung „Bühnenlicht“. Vier Kulissen (`RoomVenues.cs`: Bar, Bühne, Keller,
  Wohnzimmer; Texturen in `Procedural/VenueTextures.cs`, werden im Hintergrund-Thread erzeugt, Wechsel live).
  Board-Look (`Board/BoardStyle.cs`, `Dartboard.ApplyAppearance/SetFace`): 4 Farbpaletten, 3 Spinnen, 3 Zahlenringe,
  5 Surround-Farben + Logo. Neue Seite „Board & Kulisse“ (`UI/BoardPage.cs`, Kamera `CameraMode.Showcase`).
  TV-Scoreboard (`UI/Scoreboard.cs`). Pfeil-Editor mit Reitern, Pfeil-Karten, Vorlagen-Dropdown, „Würfeln“ und
  Werte-Anzeige (`Darts/DartCharacter.cs`).
- **Bei jeder Änderung am Spiel `GameVersion.Current` erhöhen** (`Scripts/Core/GameVersion.cs`). Die Version steht im
  Menü, und der Desktop-Build merkt sich Version + Hash (siehe unten).
- **Pfadlänge (02.11.2026):** Tarik hat einmal das Branch-ZIP nach `Downloads\My-project-1-claude-…\My-project-1-claude-…`
  entpackt → `DirectoryNotFoundException … Library\PackageCache\com.unity.collections/entities` und als Folgefehler
  `Host type is not matching any asset type … TraceVirtualOffset.urtshader`. Ursache ist das 260-Zeichen-Limit von
  Windows (die damaligen Template-Pakete Entities/Collections waren tief verschachtelt, seit 1.2 sind sie weg), nicht unser Code. Lösung: Projekt nach
  `C:\DARTFORGE` o. ä. verschieben, `Library` löschen, im Hub neu hinzufügen (steht auch in der README).
- Sein lokaler Ordner war `Documents/My-project-1-main`, ein **ZIP-Download** von `main`, also kein Git-Klon.
  Neue Commits/PRs kommen dort nicht automatisch an. Empfohlen ist `C:\DARTFORGE`, am besten als Klon mit
  GitHub Desktop (dann nur noch „Pull“ drücken).

## Das Spiel (Kurzfassung, Details in README.md)

- Alles wird **prozedural** erzeugt (Board, Drahtspinne, Zahlen, Darts, Raum, Texturen, Sounds). Einstieg:
  `Assets/DartGame/Scripts/Core/DartGameBootstrap.cs`, Szene `Assets/DartGame/Scenes/DartGame.unity`.
- Ordner: `Board/` (Geometrie, Wertung, Board-Look), `Darts/` (Design, Profile, Massen-/Aero-Modell, Charakter),
  `Physics/` (6-DoF-Flugsimulation, Aufprall), `Gameplay/` (Regeln X01/Cricket/Rund um die Uhr/Training, Checkout,
  CPU, Wurfsteuerung, Kamera, Werkstatt), `Procedural/`, `Environment/` (Kulissen, Board-Lichter), `Audio/`,
  `UI/` (UI Toolkit; `GameUI` ist partial: `Scoreboard.cs`, `BoardPage.cs`).
- Kulissen: Jede braucht hinter dem Board eine „weiche“ Fläche von mindestens ±`RoomBuilder.CabinetHalf` bei
  `CabinetBackZ` (Physik: Fehlwürfe bleiben dort stecken) und darf für Anzeigetafeln `AddDisplay` benutzen
  (Index 0 = linke Zeilen, 1 = rechte Zeilen von `WriteChalkboards`). Raumgröße/Physik ist für alle gleich.
- Reine Regel-Logik (`GameModes.cs`, `Checkout.cs`, `BoardGeometry.cs`) ist Unity-frei und getestet.
- Das ursprüngliche Multiplayer-Template ist seit 1.2 **entfernt** (mit Tariks Zustimmung). `Assets/` enthält nur noch
  `DartGame/` und `Settings/` (URP: `PC_RPAsset`, `PC_Renderer` ohne Renderer-Features, `DefaultVolumeProfile`,
  Global Settings). Pakete: Input System, URP, Test Framework, uGUI, IDE-Pakete, Module. Neue Pakete nur bei Bedarf.
- Die UI ist im Website-Design (`UIKit.cs`: Farben + `Fonts` mit Anton/Space Grotesk/JetBrains Mono aus
  `Resources/DartGame/Fonts/`; die TTFs sind per `.gitattributes` bewusst **nicht** in LFS, damit sie im
  GitHub-ZIP landen). Hauptmenü im Hero-Stil, Ladebildschirm mit Zähler 000 → 180, Score-Pops am Pfeil.
- **Desktop-Spiel:** Menü **DARTFORGE → Desktop-Spiel bauen**. Baut nur die Dart-Szene mit Mono nach
  `%LOCALAPPDATA%\DARTFORGE\Spiel` (fester Ordner, überlebt neue ZIP-Downloads), setzt ein generiertes Logo-Icon,
  legt per PowerShell eine Desktop-Verknüpfung an
  und schreibt `build-info.txt` (Version + MD5 über `.cs/.tss/.ttf/.asmdef` von `Assets/DartGame`). Beim Öffnen des
  Projekts fragt Unity automatisch: erster Build (einmal pro Version) bzw. „Desktop-Spiel aktualisieren?“, wenn
  sich der Hash geändert hat. Updates holt Tarik am besten mit GitHub Desktop (Menü „Neue Version holen“).
  Seit 1.3.1 prüft der Build vorher, ob `DARTFORGE.exe` noch läuft, und schließt es auf Nachfrage (sonst kam
  „Copying the file failed … being used by another process“ für `DARTFORGE.exe`/`dstorage.dll`).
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

Website-Status: Pill „Spielbereit · v1.3“, Roadmap mit `done`-Flag pro Phase (`ROADMAP` in `website/src/App.jsx`),
Phasen 1–3 fertig, Phase 4 „jetzt“. Checkout-Marker: Position und GSAP-Animation liegen auf getrennten `<g>`
(`Dartboard.jsx`), sonst bleiben die Marker nach einem Wechsel des Restes an der alten Stelle stehen.

## Repo-Hinweise

- `.gitattributes` hat noch die LFS-Regeln aus dem Template (Audio/Bilder/Binärdateien). Das Dartspiel braucht keine
  LFS-Dateien, weil alles prozedural ist. Schriften und `docs/images/*` sind bewusst davon ausgenommen
  (`-filter -diff -merge binary`), damit sie im GitHub-ZIP und auf der Projektseite wirklich ankommen.
- README-Bilder der Website wurden mit Playwright aus `website/dist/index.html` aufgenommen (Chromium mit
  SwiftShader, `.preloader` abwarten, `.cursor` ausblenden); das Banner ist eine eigene HTML-Seite im Website-Stil.
- `website/node_modules` und `website/dist` werden nicht committet (`website/.gitignore`).
