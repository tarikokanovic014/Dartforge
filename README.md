<p align="center">
  <img src="docs/images/banner.png" alt="DARTFORGE – Schmiede deinen Pfeil. Wirf die 180." width="100%">
</p>

<p align="center">
  <b>Ein realistisches Steel-Tip-Dartspiel mit eigenem Pfeil-Editor – gebaut mit Unity 6.</b><br>
  Version 1.3 · Unity 6000.6.2f1 (URP) · Windows
</p>

---

DARTFORGE ist ein Dartspiel mit echter Flugphysik, einem Board nach Turniermaßen und einer Werkstatt, in der du
deine eigenen Darts baust. Alles – Board, Drahtspinne, Darts, Raum, Texturen und Sounds – wird beim Start im Code
erzeugt. Am Ende liegt das Spiel als **DARTFORGE** auf deinem Desktop: Doppelklick, und es startet ohne Unity.

## Features

- 🎯 **Echte Wurfphysik** – 6-DoF-Flugsimulation, Luftwiderstand, Flights, Abpraller am Draht, „Robin Hood“
- 🛠️ **Pfeil-Editor** – Barrel, Spitze, Schaft und Flight selbst bauen, mit echtem Gewicht und Schwerpunkt
- 🏟️ **Vier Kulissen** – Dart-Bar, Turnier-Bühne, Hobbykeller, Wohnzimmer
- 🎨 **Dein Board** – Board-Farben, Drahtspinne, Zahlenring, Surround und Licht frei wählbar
- 🏆 **Sechs Spielmodi** – 501/301/701, Cricket, Around the Clock, Shanghai, Bob's 27, freies Training
- 🤖 **Bis zu 4 Spieler** – Mensch oder CPU in sechs Stärken (Ø ~28 bis Ø ~100)
- 🧮 **Checkout-Hilfe** – dieselbe Logik wie der Checkout-Rechner der Website
- 🖥️ **Desktop-Spiel per Klick** – Unity baut das Spiel und legt eine Verknüpfung auf den Desktop

## Bilder

| | |
| --- | --- |
| <img src="docs/images/website-hero.jpg" alt="Startseite der DARTFORGE-Website"> | <img src="docs/images/website-checkout.jpg" alt="Checkout-Rechner mit markierten Feldern"> |
| **DARTFORGE** – 3D-Board zum Selberwerfen | **Checkout-Rechner** – der Weg wird auf der Scheibe markiert |
| <img src="docs/images/website-editor.jpg" alt="Pfeil-Editor mit Flugbahn-Vorschau"> | <img src="docs/images/website-modes.jpg" alt="Übersicht der Spielmodi"> |
| **Pfeil-Editor** – Material, Form und Grip wählen | **Spielmodi** – vom 501 bis zum Doppel-Training |

*Die Bilder stammen von der DARTFORGE-Website. Im Spiel speichert **F12** einen Screenshot nach
`Bilder\DARTFORGE` – damit kommen hier bald auch Bilder direkt aus dem Spiel dazu.*

## In 4 Schritten spielen

1. **Herunterladen:** oben auf dieser Seite **Code → Download ZIP** klicken.
2. **Nach `C:\` entpacken:** Rechtsklick auf die ZIP-Datei → *Alle extrahieren…* → als Ziel nur **`C:\`**
   eintippen → *Extrahieren*. Den neuen Ordner (z. B. `DARTFORGE-main`) in **`DARTFORGE`** umbenennen.
   In `C:\DARTFORGE` liegen dann direkt `Assets`, `Packages` und `ProjectSettings`.
3. **Unity Hub:** *Add → Add project from disk →* `C:\DARTFORGE` → öffnen. Das erste Laden dauert ein paar Minuten.
4. Unity fragt **„Soll DARTFORGE jetzt als richtiges Desktop-Spiel gebaut werden?“** → **Jetzt bauen**.
   Danach liegt **DARTFORGE** auf dem Desktop.

Im Editor spielen geht auch: Szene `Assets/DartGame/Scenes/DartGame.unity` öffnen (Menü **DARTFORGE → Dart-Szene
öffnen**) und **Play** drücken.

## Updates holen

Am bequemsten mit [GitHub Desktop](https://desktop.github.com/):

1. **Einmalig:** GitHub Desktop installieren, anmelden, *File → Clone repository → DARTFORGE*, als
   *Local path* **`C:\DARTFORGE`** eintragen → *Clone*. Den Ordner im Unity Hub hinzufügen.
2. **Bei jedem Update:** in GitHub Desktop *Fetch origin* und dann *Pull origin* klicken.
3. Projekt in Unity öffnen. Unity merkt, dass sich das Spiel geändert hat, und fragt:
   **„Soll das Desktop-Spiel jetzt auf den neuen Stand gebracht werden?“** → *Jetzt aktualisieren*.

Ohne GitHub Desktop: neues ZIP herunterladen, entpacken und den alten Ordner ersetzen – die Frage kommt genauso.
Deine gebauten Darts bleiben dabei erhalten. Die aktuelle Version steht im Hauptmenü und in den Einstellungen.

Das Desktop-Spiel liegt in einem festen Ordner (`%LOCALAPPDATA%\DARTFORGE\Spiel`), die Verknüpfung bleibt also
auch bei neuen Downloads gültig. Im Unity-Menü **DARTFORGE** gibt es außerdem *Desktop-Spiel bauen*,
*Desktop-Spiel starten*, *Build-Ordner öffnen* und *Neue Version holen (Anleitung)*.

## Steuerung

| Aktion | Realistisch (Standard) | Einfach |
| --- | --- | --- |
| Zielen | Maus bewegen | Maus bewegen |
| Werfen | Linke Taste halten, Maus kurz **zurückziehen** und zügig **nach oben schnippen**, dabei loslassen | Linksklick |
| Konzentrieren (ruhigere Hand) | Rechte Maustaste halten | Rechte Maustaste |
| Zoom | Mausrad | Mausrad |
| Pause | Esc oder „II“ | Esc oder „II“ |
| Screenshot | F12 | F12 |

Bei der realistischen Steuerung zählt die Geste wie ein echter Wurfarm: Ein zu langsamer Schnipp lässt den Dart
tiefer einschlagen, ein zu schneller höher, eine seitliche Bewegung zieht ihn zur Seite. Die Anzeige „Wurf“ rechts
unten zeigt nach jedem Wurf, wie nah du an deiner idealen Wurfkraft warst. Mit „Wurfkraft automatisch kalibrieren“
passt sich das Spiel an dein Tempo an – entscheidend ist dann, wie **gleichmäßig** du wirfst.

## Spielmodi

| Modus | Kurz erklärt |
| --- | --- |
| **501 / 301 / 701** | Straight- oder Double-In, Double-, Master- oder Single-Out, Legs („First to“), Checkout-Vorschläge (170 = `T20 · T20 · Bull`), Statistiken (Average, First 9, 180er, Doppelquote) |
| **Cricket** | 15–20 und Bull schließen, Punkte auf eigenen offenen Zahlen, MPR-Statistik |
| **Around the Clock** | 1 bis 20, dann Bull |
| **Shanghai** | Runde *n* auf die Zahl *n*; Single + Double + Triple in einer Aufnahme gewinnt sofort |
| **Bob's 27** | Doppel-Training: Start mit 27, D1 bis D20 und Bull, eine Runde ohne Treffer kostet den Doppelwert |
| **Freies Training** | beliebig werfen, ideal zum Testen neuer Darts |

Die CPU wirft mit derselben Flugphysik und zielt taktisch (Checkout-Wege, Setup-Würfe, Cricket-Strategie).
Nach jeder Aufnahme werden die Darts gezogen und hinterlassen Einstichlöcher im Sisal. Jede Punktzahl springt direkt
am Pfeil auf („T20 +60“), eine 180 gibt es mit Fanfare und Applaus.

## Board & Kulisse

Im Hauptmenü **Board & Kulisse** öffnen (oder in den Einstellungen). Links stellst du ein, rechts siehst du sofort
das Ergebnis:

| Was | Auswahl |
| --- | --- |
| **Kulisse** | **Dart-Bar** (Neon, Pendelleuchten, Flaschenregal, Kreidetafeln im Schrank) · **Turnier-Bühne** (schwarze Bühne, rote LED-Streifen, LED-Anzeigetafeln mit dem Spielstand) · **Hobbykeller** (Ziegelwand, Beton, Leuchtstoffröhren, zerschossene Spanplatte) · **Wohnzimmer** (Tapete, Holzvertäfelung, Teppich, Nussbaum-Schrank) |
| **Licht** | Board-Strahler · LED-Ringlicht · Bühnenlicht (zwei Spots von links und rechts) |
| **Board-Farben** | Klassisch (rot/grün) · Champion (rot/blau) · Retro · Midnight |
| **Drahtspinne** | Rund · Blade (dünn) · Schwarz |
| **Zahlenring** | Silberdraht · Golddraht · Weiß gedruckt (am besten lesbar) |
| **Surround** | Schwarz · Rot · Blau · Grün · Grau, mit oder ohne DARTFORGE-Aufdruck |

Alle drei Lichter leuchten das Board gleich hell aus (per Test abgesichert). Der LED-Ring sitzt außerhalb des
Surrounds und strahlt gleichmäßig nach innen, der Zahlenring wird nicht mehr überstrahlt.

## Pfeil-Editor

Im Hauptmenü **Pfeil-Editor** öffnen. Rechts gibt es vier Reiter (**Barrel · Spitze · Schaft · Flight**), unten
siehst du Gewicht, Länge, Schwerpunkt, die Verteilung der Masse und wie der Pfeil fliegt (Balance, Stabilität,
Luftwiderstand). Links liegen deine Pfeile; über **Vorlage laden** holst du dir eine frische Kopie jeder Vorlage,
**Würfeln** baut einen Zufallspfeil. Als Vorlagen dabei:

- die fünf Pfeile der Website: **Torpedo Pro** (22 g), **Stealth** (24 g), **Goldfinger** (23 g),
  **Old School** (20 g), **Ice** (21 g)
- neun Pfeile **im Stil bekannter Profis** (Namen bewusst abgewandelt, keine echten Spieler oder offiziellen Darts):
  *Luke Lidler*, *Mike van Gerben*, *Phil Tayler*, *Gerwin Preis*, *Peter Rite*, *Luke Humfrey*, *Mike Smyth*,
  *Fallon Shamrock*, *Ray van Barnfeld*

Einstellbar sind Barrel (Material von Messing bis 97 % Tungsten, fünf Formen, sechs Griffzonen, neun
Beschichtungen), Spitze, Schaft (Nylon, Alu, Carbon, Titan) und Flight (fünf Formen, elf Motive, drei Farben,
Initialen). Das angezeigte **Gewicht** wird aus der echten Geometrie und Materialdichte berechnet – ein
48 × 6,8 mm Barrel aus 90 % Tungsten wiegt realistische ~23 g. „Testwurf“ startet sofort ein Training mit dem Dart.

## Was das Spiel realistisch macht

- **Board nach WDF/PDC-Maßen:** 451 mm Durchmesser, Board-Mitte 1,73 m hoch, Abwurflinie 2,37 m.
- **Sisal-Textur** mit Faserbündeln, Abnutzung rund um T20/Bull/T19 und alten Einstichlöchern (2K oder 4K).
- **3D-Drahtspinne und Drahtzahlen** aus Metall mit Reflexionen.
- **Flugphysik mit 6 Freiheitsgraden:** Schwerkraft, Luftwiderstand, Kräfte an Flights, Barrel und Schaft,
  Kreiseleffekt. 1 % mehr Wurftempo bedeutet ~1 cm höher im Board – wie in echt.
- **Aufprall:** Eindringtiefe nach Energie, Nachschwingen, Abpraller am Draht, Treffer auf steckende Darts,
  herunterfallende Darts klappern über den Boden.
- **Licht & Sound:** Board-Strahler, LED-Ring oder Bühnenlicht, Bloom und Tiefenunschärfe; alle Geräusche
  werden beim Start synthetisiert.
- **Scoreboard wie im Fernsehen:** Spieler, Legs und Rest in einer Tafel, der Spieler am Oche rot markiert,
  darunter die drei Pfeile der Aufnahme und der Checkout-Weg.

## Projektaufbau

| Ordner | Inhalt |
| --- | --- |
| `Assets/DartGame/` | **das Spiel**: Code, Szene, Schriften, UI-Theme, Tests |
| `Assets/Settings/` | Render-Einstellungen (URP) |
| `website/` | die DARTFORGE-Website (Vite + React + three.js) |
| `docs/images/` | Bilder für diese Seite |

```
Assets/DartGame/
  Scenes/DartGame.unity     Szene (enthält nur den DartGameBootstrap)
  Scripts/
    Board/                  Geometrie, Wertung
    Darts/                  Design, Profile, Massen-/Aero-Modell, Bibliothek
    Physics/                Flugsimulation, Aufprall
    Gameplay/               Regeln, Checkout, CPU, Wurf, Kamera, Pfeil-Editor
    Procedural/             Meshes, Texturen, Strich-Schrift
    Environment/ Audio/ UI/ Raum & Licht, Klangsynthese, Menüs (UI Toolkit)
  Editor/                   Menü „DARTFORGE“ (Szene öffnen, Desktop-Spiel bauen)
  Tests/Editor/             EditMode-Tests (Window → General → Test Runner)
```

## Probleme & Lösungen

- **Rote Fehler beim ersten Öffnen** (`DirectoryNotFoundException … Library\PackageCache`): Der Projektpfad ist zu
  lang (Windows erlaubt 260 Zeichen). Unity schließen, Projekt nach `C:\DARTFORGE` verschieben, dort den Ordner
  `Library` löschen und im Unity Hub neu hinzufügen.
- **Darts zurücksetzen:** Menü **DARTFORGE → Gespeicherte Darts zurücksetzen**. Gespeichert werden sie unter
  `%USERPROFILE%\AppData\LocalLow\Tarik\DARTFORGE`.
- **Sonst etwas komisch?** Einen Screenshot der Console (Window → General → Console) machen und mitschicken.

## Danksagung

Schriften: **Anton**, **Space Grotesk** und **JetBrains Mono** (SIL Open Font License, Lizenztexte in
`Assets/DartGame/Resources/DartGame/Fonts/`).

Die Strich-Schrift (Board-Zahlen, Neon-Schild, Kreidetafel, Flight-Initialen) basiert auf den Hershey-Fonts:
*The Hershey Fonts were originally created by Dr. A. V. Hershey while working at the U. S. National Bureau of
Standards. The format of the Font data in this distribution was originally created by James Hurt, Cognition,
Inc., 900 Technology Park Drive, Billerica, MA 01821.* SVG-Umwandlung von Windell H. Oskay
(Evil Mad Scientist Laboratories), bereitgestellt im MIT-lizenzierten Paket „hersheytext“.

---

<p align="center"><sub>DARTFORGE · ein Unity-Projekt von Tarik</sub></p>
