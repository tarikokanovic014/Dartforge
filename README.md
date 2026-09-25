# DARTS – realistische Dart-Simulation (Unity 6 · URP)

Ein Steeltip-Dartspiel mit echter Flugphysik, einem nach Turniermaßen gebauten Sisal-Board und einer
**Dart-Werkstatt**, in der du deine eigenen Dartpfeile Teil für Teil zusammenbaust. Das Gewicht, der
Schwerpunkt und das Flugverhalten jedes Darts werden aus Material und Form berechnet.

Alles wird beim Start prozedural erzeugt: Board, Drahtspinne, Zahlen, Darts, Flights, Raum, Texturen und
sogar die Geräusche. Es werden keine externen Modelle, Texturen oder Audiodateien benötigt.

## Starten

1. Projekt mit **Unity 6000.6.2f1** öffnen (die im Projekt eingestellte Version).
2. Beim ersten Öffnen wird die Szene `Assets/DartGame/Scenes/DartGame.unity` automatisch geladen.
   Falls nicht: Menü **Dart Game → Dart-Szene öffnen** (oder **… öffnen und spielen**).
3. **Play** drücken. Beim Start wird das Sisal-Board „gepresst“ (Texturerzeugung, ca. 1–3 Sekunden).

Die Dart-Szene steht in den Build-Einstellungen an erster Stelle, ein Build startet also direkt das Dartspiel.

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
  Checkout-Vorschläge (z. B. `T20 T20 Bull`), Überwerfen, Statistiken (3-Dart-Average, First 9, 180er,
  Doppelquote, höchstes Finish).
- **Cricket** – 15–20 und Bull, Punkte auf eigenen geschlossenen Zahlen, Rundenlimit 20, MPR-Statistik.
- **Rund um die Uhr** – 1 bis 20, dann Bull.
- **Freies Training** – beliebig werfen, Average mitzählen, ideal zum Testen neuer Darts.

Bis zu vier Spieler, jeweils **Mensch oder CPU** (sechs Stärken von „Anfänger, Ø ~28“ bis „Weltklasse, Ø ~100“).
Die CPU wirft mit derselben Flugphysik und zielt taktisch (Checkout-Wege, Setup-Würfe, Cricket-Strategie).
Nach jeder Aufnahme geht die Kamera zum Board, die Darts werden gezogen und hinterlassen Einstichlöcher im Sisal.
Die Kreidetafeln im Dartschrank zeigen den Spielstand.

## Dart-Werkstatt

Im Hauptmenü **Dart-Werkstatt** öffnen. Der Dart dreht sich in einem Fotostudio; mit gedrückter linker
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
Menü **Dart Game → Gespeicherte Darts zurücksetzen** stellt die Vorlagen wieder her.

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
- **Licht & Bild:** Board-Strahler mit weichen Schatten oder LED-Ringlicht, Pendelleuchten, Neon-Schild,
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
    Gameplay/                   Regeln (X01, Cricket, …), Checkout, CPU, Wurfsteuerung, Spielablauf, Kamera, Werkstatt
    Procedural/                 Meshes, Texturen (Sisal, Holz, Flights, Kreide …), Strich-Schrift
    Environment/                Raum, Licht, Post-Processing
    Audio/                      Klangsynthese und Wiedergabe
    UI/                         Menüs und HUD (UI Toolkit)
  Editor/                       Menü „Dart Game“
  Tests/Editor/                 EditMode-Tests (Wertung, Regeln, Checkouts, Physik, Meshes, Texturen, Sounds)
  Resources/DartGame/           Basis-Materialien (URP Lit), UI-Theme und PanelSettings
```

Die Tests laufen im **Test Runner** (Window → General → Test Runner → EditMode).

Das ursprüngliche Multiplayer-Template des Projekts bleibt unverändert erhalten; das Dartspiel ist davon
unabhängig.

## Hinweise

- Getestet wurde die Logik (Wertung, Regeln, Checkouts, Physik, Kalibrierung, Mesh-Orientierung, Texturen,
  Klangsynthese) mit 33 automatischen Tests; der Code wurde gegen die Unity-6000.6-APIs kompiliert. Ein Durchlauf
  im Unity-Editor selbst war in der Entwicklungsumgebung nicht möglich – falls beim ersten Öffnen etwas auffällt,
  bitte die Konsole prüfen.
- Die Einstellung „Ultra-Texturen 4K“ und „Board-Abnutzung“ wirken beim nächsten Start.

## Danksagung

Die Strich-Schrift (Board-Zahlen, Neon-Schild, Kreidetafel, Flight-Initialen) basiert auf den Hershey-Fonts:
*The Hershey Fonts were originally created by Dr. A. V. Hershey while working at the U. S. National Bureau of
Standards. The format of the Font data in this distribution was originally created by James Hurt, Cognition,
Inc., 900 Technology Park Drive, Billerica, MA 01821.* SVG-Umwandlung von Windell H. Oskay
(Evil Mad Scientist Laboratories), bereitgestellt im MIT-lizenzierten Paket „hersheytext“.
