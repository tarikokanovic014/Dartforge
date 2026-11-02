# DARTFORGE – das realistische Dartspiel

*Schmiede deinen Pfeil. Wirf die 180.* · Version 1.1 · Unity 6000.6.2f1 (URP)

Ein Steeltip-Dartspiel mit echter Flugphysik, einem Board nach Turniermaßen und einem **Pfeil-Editor**, in dem du
deine eigenen Darts baust. Alles (Board, Darts, Raum, Texturen, Sounds) wird beim Start im Code erzeugt.

## In 4 Schritten spielen

1. **Herunterladen:** oben auf dieser Seite den grünen Button **Code → Download ZIP** klicken.
2. **Nach `C:\` entpacken:** Rechtsklick auf die ZIP-Datei → *Alle extrahieren…* → als Ziel nur **`C:\`**
   eintippen → *Extrahieren*. Den neuen Ordner auf `C:` in **`DARTFORGE`** umbenennen.
   In `C:\DARTFORGE` liegen dann direkt `Assets`, `Packages` und `ProjectSettings`.
   *Wichtig: kurzer Pfad! In `Downloads\…\…` gibt es Fehler (siehe [Probleme](#wichtig-kurzer-projektpfad-windows)).*
3. **Unity Hub:** *Add → Add project from disk →* `C:\DARTFORGE` → öffnen. Das erste Laden dauert ein paar Minuten.
4. Unity fragt **„Soll DARTFORGE jetzt als richtiges Desktop-Spiel gebaut werden?“** → **Jetzt bauen**.
   Danach liegt **DARTFORGE** auf dem Desktop: Doppelklick, und das Spiel startet ohne Unity.

Neue Version? Siehe [Updates holen](#updates-holen-ganz-einfach) – Unity bietet danach selbst an, das
Desktop-Spiel zu aktualisieren.

## Was liegt wo?

| Ordner | Inhalt |
| --- | --- |
| `Assets/DartGame/` | **das Spiel** (Code, Szene, Schriften, Tests) |
| `website/` | die DARTFORGE-Website (Vite + React + three.js) |
| `README.md`, `CLAUDE.md` | diese Anleitung und Notizen für die Weiterarbeit mit Claude |
| alles andere in `Assets/` (`Art`, `Audio`, `Scenes`, `Scripts` …) | Reste des ursprünglichen Unity-Multiplayer-Templates, vom Spiel nicht benutzt |

## Desktop-Spiel im Detail

Menü **DARTFORGE → Desktop-Spiel bauen** (oder die Frage beim Öffnen). Später jederzeit wieder, die Verknüpfung
auf dem Desktop bleibt gleich.

Der Build landet in einem festen Ordner außerhalb des Projekts (Windows: `%LOCALAPPDATA%\DARTFORGE\Spiel`).
Die Verknüpfung auf dem Desktop funktioniert deshalb auch dann weiter, wenn du den Projektordner durch einen neuen
Download ersetzt. Der Build enthält nur die Dart-Szene, nutzt das Mono-Backend (keine Zusatzmodule nötig) und bekommt
das DARTFORGE-Logo als Symbol. Weitere Menüpunkte: **Desktop-Spiel starten**, **Build-Ordner öffnen** und
**Neue Version holen (Anleitung)**.

## Updates holen (ganz einfach)

Am bequemsten mit [GitHub Desktop](https://desktop.github.com/):

1. **Einmalig:** GitHub Desktop installieren, anmelden, *File → Clone repository → My-project-1*, als
   *Local path* **`C:\DARTFORGE`** eintragen → *Clone*. Den Ordner im Unity Hub mit *Add → Add project from disk*
   hinzufügen.
2. **Bei jedem Update:** In GitHub Desktop *Fetch origin* und dann *Pull origin* klicken.
3. Projekt in Unity öffnen. Unity merkt, dass sich das Spiel geändert hat, und fragt:
   **„Soll das Desktop-Spiel jetzt auf den neuen Stand gebracht werden?“** → *Jetzt aktualisieren*. Fertig, das
   Desktop-Symbol startet ab dann die neue Version.

Ohne GitHub Desktop geht es auch: auf GitHub *Code → Download ZIP*, entpacken, alten Ordner ersetzen, in Unity
öffnen. Die Frage nach dem Aktualisieren kommt genauso. Die aktuelle Version steht oben rechts im Hauptmenü
(„Spielbereit · V1.1“) und in den Einstellungen.

## Wichtig: kurzer Projektpfad (Windows)

Das Projekt enthält Unity-Pakete mit sehr tief verschachtelten Ordnern (Entities, Collections aus dem
ursprünglichen Template). Windows erlaubt normalerweise nur 260 Zeichen pro Pfad. Liegt das Projekt in einem langen
Pfad – zum Beispiel ein entpacktes ZIP in `Downloads\My-project-1-claude-…\My-project-1-claude-…` –, kann Unity die
Pakete nicht entpacken. In der Console stehen dann Fehler wie:

- `DirectoryNotFoundException: Could not find a part of the path "…\Library\PackageCache\com.unity.collections…"`
- `Host type is not matching any asset type at Path Packages/com.unity.render-pipelines.core/…/TraceVirtualOffset.urtshader`
  (Folgefehler, weil die Pakete unvollständig sind)

**Lösung:** Unity schließen, den Ordner mit `Assets`, `Packages` und `ProjectSettings` an einen kurzen Ort
verschieben, z. B. `C:\DARTFORGE`, dort den Ordner `Library` löschen (Unity baut ihn neu) und das Projekt im
Unity Hub über *Add → Add project from disk* neu hinzufügen. Der erste Start dauert dann etwas länger.

## Im Editor spielen

1. Beim ersten Öffnen wird die Szene `Assets/DartGame/Scenes/DartGame.unity` automatisch geladen.
   Falls nicht: Menü **DARTFORGE → Dart-Szene öffnen** (oder **DARTFORGE → Im Editor spielen**).
2. **Play** drücken. Beim Start wird das Sisal-Board „gepresst“ (Ladebildschirm mit Zähler 000 → 180).

## Steuerung

| Aktion | Realistisch (Standard) | Einfach |
| --- | --- | --- |
| Zielen | Maus bewegen | Maus bewegen |
| Werfen | Linke Taste halten, Maus kurz **zurückziehen** und zügig **nach oben schnippen**, dabei loslassen | Linksklick |
| Konzentrieren (ruhigere Hand) | Rechte Maustaste halten (lässt nach einigen Sekunden nach) | Rechte Maustaste |
| Zoom | Mausrad | Mausrad |
| Pause | Esc oder „II“ | Esc oder „II“ |

Bei der realistischen Steuerung zählt die Geste wie ein echter Wurfarm: Ein zu langsamer Schnipp lässt den Dart
tiefer einschlagen, ein zu schneller höher, und eine seitliche Bewegung zieht ihn zur Seite. Die Anzeige
„Wurf“ rechts unten zeigt nach jedem Wurf, wie nah du an deiner idealen Wurfkraft warst. Mit
„Wurfkraft automatisch kalibrieren“ passt sich das Spiel an dein persönliches Tempo an – entscheidend ist dann,
wie **gleichmäßig** du wirfst. Die Schwierigkeit (Einsteiger / Fortgeschritten / Profi) bestimmt, wie stark
Fehler in der Geste und das natürliche Handzittern durchschlagen.

## Spielmodi

- **501 / 301 / 701** – Straight- oder Double-In, Double-, Master- oder Single-Out, Legs („First to“),
  Checkout-Vorschläge wie auf einer Profi-Tabelle (z. B. 170 = `T20 · T20 · Bull`, 140 = `T20 · T20 · D10`,
  110 = `T20 · Bull`; gleiche Logik wie der Checkout-Rechner der Website), Überwerfen, Statistiken
  (3-Dart-Average, First 9, 180er, Doppelquote, höchstes Finish).
- **Cricket** – 15–20 und Bull, Punkte auf eigenen geschlossenen Zahlen, Rundenlimit 20, MPR-Statistik.
- **Around the Clock** – 1 bis 20, dann Bull.
- **Shanghai** – Runde *n* wird auf die Zahl *n* gespielt (7 oder 20 Runden). Single, Double und Triple derselben
  Zahl in einer Aufnahme gewinnen sofort („Shanghai!“), sonst gewinnt die höchste Punktzahl.
- **Bob's 27** – Doppel-Training: Start mit 27 Punkten, dann D1 bis D20 und Bull. Jeder Treffer bringt den
  Doppelwert, eine Runde ohne Treffer kostet ihn. Bei null oder weniger ist man raus.
- **Freies Training** – beliebig werfen, Average mitzählen, ideal zum Testen neuer Darts.

Bis zu vier Spieler, jeweils **Mensch oder CPU** (sechs Stärken von „Anfänger, Ø ~28“ bis „Weltklasse, Ø ~100“).
Die CPU wirft mit derselben Flugphysik und zielt taktisch (Checkout-Wege, Setup-Würfe, Cricket-Strategie).
Nach jeder Aufnahme geht die Kamera zum Board, die Darts werden gezogen und hinterlassen Einstichlöcher im Sisal.
Die Kreidetafeln im Dartschrank zeigen den Spielstand. Wie auf der Website springt jede Punktzahl direkt am Pfeil
auf („T20 +60“), eine 180 gibt es mit Fanfare und Applaus, ab 100 Punkten ein „TON!“.

## Pfeil-Editor

Im Hauptmenü **Pfeil-Editor** öffnen. Die fünf Pfeile der Website (**Torpedo Pro** 22 g, **Stealth** 24 g,
**Goldfinger** 23 g, **Old School** 20 g, **Ice** 21 g) sind als Vorlagen dabei; ihre Barrels sind so berechnet,
dass das Gewicht genau stimmt. Dazu kommen neun Pfeile **im Stil bekannter Profis** – die Namen sind bewusst
abgewandelt, es sind weder die echten Spieler noch ihre offiziellen Darts: *Luke Lidler* (23 g, schwarz/gold),
*Mike van Gerben* (23 g, grün), *Phil Tayler* (26 g, silberne Ringe), *Gerwin Preis* (23 g, eisblau),
*Peter Rite* (22 g, bunt), *Luke Humfrey* (24 g, titan/blau), *Mike Smyth* (23 g, rot), *Fallon Shamrock* (20 g, pink)
und *Ray van Barnfeld* (23 g, orange). Schon gebaute Darts bleiben erhalten. Der Dart dreht sich in einem Fotostudio; mit gedrückter linker
Maustaste drehst du die Ansicht, mit dem Mausrad zoomst du.

- **Barrel:** Material (Tungsten 97/95/90/80 %, Nickel-Silber, Messing), Form (gerade, Torpedo, Bombe, Tropfen,
  tailliert), Länge, Durchmesser, Griffzone (glatt, Ringe, Haifisch, Mikro-Rillen, Rändelung, Ringe + Rändel),
  Grifftiefe, Beschichtung (Natur, Schwarz PVD, Gold/TiN, Blau, Rot, Grün, Kupfer, Titan, Chrom), farbige Rillen.
- **Spitze:** Länge, Schliff (glatt, geriffelt, Diamant), schwarz beschichtet.
- **Schaft:** Nylon, Aluminium, Carbon (mit Alu-Top), Titan; Länge; Farbe.
- **Flight:** Form (Standard, Klein Standard, Slim, Kite, Birne), Folienstärke, Motiv (einfarbig, zweifarbig,
  Streifen, Rand, Flammen, Punkte, Schachbrett, Trikolore, Verlauf, Zielscheibe, Stern), drei Farben,
  bis zu drei Initialen, glänzend/matt.

Die Werte unten zeigen das **echte Gewicht** (Barrel + Spitze, so wie es auf der Verpackung steht), das
Gesamtgewicht, die Länge und den Schwerpunkt. Alles wird aus der tatsächlichen Geometrie und der Dichte der
Materialien integriert – dieselben Profile erzeugen auch das 3D-Modell. Ein 48 × 6,8 mm Barrel aus 90 % Tungsten
wiegt so z. B. realistische ~23 g, ein 50 × 8,6 mm Messing-Barrel ~18 g.

Änderungen werden automatisch gespeichert (`dart_designs.json` im `Application.persistentDataPath`).
„Testwurf“ startet sofort ein Training mit dem Dart. Im Spiel-Setup wählt jeder Spieler seinen eigenen Dart.
Menü **DARTFORGE → Gespeicherte Darts zurücksetzen** stellt die Vorlagen wieder her.

## Was das Spiel realistisch macht

- **Board nach WDF/PDC-Maßen:** 451 mm Durchmesser, Bull 12,7 / 31,8 mm, Triple 99–107 mm, Double 162–170 mm,
  Board-Mitte 1,73 m hoch, Abwurflinie 2,37 m. Zahlenfolge 20-1-18-4-13-6-10-15-2-17-3-19-7-16-8-11-14-9-12-5.
- **Sisal-Textur** mit Faserenden, Faserbündeln, ungleichmäßiger Färbung, Kontaktschatten an den Drähten,
  Abnutzung rund um T20/Bull/T19 und alten Einstichlöchern (einstellbar), 2K oder 4K, plus Normal-Map.
- **3D-Drahtspinne und Drahtzahlen** aus Metall mit Reflexionen.
- **Flugphysik (6 Freiheitsgrade):** Schwerkraft, Luftwiderstand, Normalkräfte an Flights, Barrel und Schaft
  (auch bei großen Anstellwinkeln), daraus Stabilität und Dämpfung; Kreiseleffekt der Drehung. Darts
  „schwänzeln“ nach unsauberem Abwurf und kommen mit leicht hängendem Heck im Board an. 1 % mehr Wurftempo
  bedeutet ~1 cm höher im Board – wie in echt.
- **Aufprall:** Eindringtiefe abhängig von der Energie, Nachschwingen im Board, Durchhängen durch das Eigengewicht,
  Abpraller an Drähten (etwa einer von 200 Darts um die T20), Abrutschen vom Draht ins Nachbarfeld,
  Treffer auf Flights, Schaft oder Barrel bereits steckender Darts, „Robin Hood“, Catchring, Schrank, Wand, Boden.
  Herunterfallende Darts klappern physikalisch über den Boden.
- **Licht & Bild:** Board-Strahler mit weichen Schatten oder LED-Ringlicht, Pendelleuchten, rotes DARTFORGE-Neon,
  DARTFORGE-Aufdruck auf dem Fangring,
  Echtzeit-Reflexionen, ACES-Tonemapping, Bloom, Tiefenunschärfe, Vignette, Filmkorn.
- **Sound:** Alle Geräusche werden beim Start synthetisiert – das dumpfe „Tock“ im Sisal, das metallische „Pling“
  am Draht, Klappern am Boden, Applaus bei 180 und Game Shot, leise Kneipenatmosphäre.

## Projektstruktur

```
Assets/DartGame/
  Scenes/DartGame.unity         Szene (enthält nur den DartGameBootstrap)
  Scripts/                      Assembly DartGame.Runtime
    Board/                      Board-Geometrie, Wertung, Board-Objekt
    Darts/                      Dart-Design, Profile, Massen-/Aero-Modell, Bibliothek, Darstellung
    Physics/                    Flugsimulation, Abwurf-Löser, Aufprall, Flugobjekt
    Gameplay/                   Regeln (X01, Cricket, Shanghai, Bob's 27 …), Checkout, CPU, Wurf, Spielablauf, Kamera, Pfeil-Editor
    Procedural/                 Meshes, Texturen (Sisal, Holz, Flights, Kreide …), Strich-Schrift
    Environment/                Raum, Licht, Post-Processing
    Audio/                      Klangsynthese und Wiedergabe
    UI/                         Menüs und HUD (UI Toolkit)
  Editor/                       Menü „DARTFORGE“ (Szene öffnen, Desktop-Spiel bauen)
  Tests/Editor/                 EditMode-Tests (Wertung, Regeln, Checkouts, Physik, Meshes, Texturen, Sounds)
  Resources/DartGame/           Basis-Materialien (URP Lit), UI-Theme, PanelSettings, Schriften (Fonts/)
website/                        Quellcode der DARTFORGE-Website (Vite + React + three.js)
```

Die Tests laufen im **Test Runner** (Window → General → Test Runner → EditMode).

Das ursprüngliche Multiplayer-Template des Projekts bleibt unverändert erhalten; das Dartspiel ist davon
unabhängig.

## Hinweise

- Getestet wurde die Logik (Wertung, Regeln inkl. Shanghai und Bob's 27, Checkouts, Physik, Gewichte der
  Website- und Profi-Pfeile, Mesh-Orientierung, Texturen, Klangsynthese) mit 44 automatischen Tests. Ein Durchlauf im
  Unity-Editor selbst war in der Entwicklungsumgebung nicht möglich – falls beim ersten Öffnen oder beim Build
  etwas auffällt, bitte die Konsole prüfen.
- Das Spiel heißt jetzt im ganzen Projekt **DARTFORGE** (Produktname, Fenstertitel, Menü). Weil Unity den
  Speicherordner nach Firma/Produkt benennt, werden vorher gebaute Darts beim ersten Start automatisch aus dem
  alten Ordner („DefaultCompany/My project (1)“) übernommen.
- Die Einstellung „Ultra-Texturen 4K“ und „Board-Abnutzung“ wirken beim nächsten Start.

## Danksagung

Schriften: **Anton**, **Space Grotesk** und **JetBrains Mono** (SIL Open Font License, Lizenztexte in
`Assets/DartGame/Resources/DartGame/Fonts/`).

Die Strich-Schrift (Board-Zahlen, Neon-Schild, Kreidetafel, Flight-Initialen) basiert auf den Hershey-Fonts:
*The Hershey Fonts were originally created by Dr. A. V. Hershey while working at the U. S. National Bureau of
Standards. The format of the Font data in this distribution was originally created by James Hurt, Cognition,
Inc., 900 Technology Park Drive, Billerica, MA 01821.* SVG-Umwandlung von Windell H. Oskay
(Evil Mad Scientist Laboratories), bereitgestellt im MIT-lizenzierten Paket „hersheytext“.
