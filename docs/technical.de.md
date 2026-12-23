# Technische Referenz von Lamek EQ

[Benutzerhandbuch](guide.de.md) · [Versión en español](tecnico.md)

Diese Referenz erklärt, was Lamek EQ intern macht, was es von Ihrem PC braucht und wie jedes Bedienelement funktioniert.
Sie ist technischer als das [Benutzerhandbuch](guide.de.md): Wenn Sie einen Rundgang Schritt für Schritt mit Screenshots
möchten, beginnen Sie mit dem Handbuch. Alles hier stammt aus dem Quellcode der aktuellen Version; die Bedienelemente
heißen wie in der deutschen Oberfläche der App.

**Inhalt**

1. [Was Lamek EQ ist und wie es funktioniert](#1-was-lamek-eq-ist-und-wie-es-funktioniert)
2. [Was es von Ihnen braucht](#2-was-es-von-ihnen-braucht)
3. [Die Verarbeitungskette](#3-die-verarbeitungskette)
4. [Funktionen, Karte für Karte](#4-funktionen-karte-für-karte)
5. [Profile und Geräte](#5-profile-und-geräte)
6. [Dateien, Einstellungen und Daten](#6-dateien-einstellungen-und-daten)
7. [Infobereich, Start mit Windows, Darstellung und Updates](#7-infobereich-start-mit-windows-darstellung-und-updates)
8. [Diagnose und Fehlerbehebung](#8-diagnose-und-fehlerbehebung)
9. [Deinstallation](#9-deinstallation)

---

## 1. Was Lamek EQ ist und wie es funktioniert

Lamek EQ ist eine Oberfläche und ein Konfigurationsgenerator für **Equalizer APO**, eine kostenlose Audio-Engine, die
sich als Audioeffekt (APO) in die Audio-Engine von Windows einklinkt, Ausgang für Ausgang. Lamek EQ liegt nicht im
Signalweg: Es übersetzt Ihre Einstellungen in eine Textdatei in der Syntax von Equalizer APO, und Equalizer APO wendet
sie auf alles an, was über den jeweiligen Ausgang spielt.

### Architektur

| Teil | Was er macht |
|---|---|
| `LamekEQ.exe` (WPF-App, .NET 8) | Zeigt die Einstellungen, speichert sie und schreibt die Konfiguration von Equalizer APO. |
| Equalizer APO | Wendet Filter, Faltungen und das Plugin in der Audio-Engine von Windows an, pro Ausgang. |
| `lamekeq.txt` | Die Datei, die Lamek EQ erzeugt und die aus der `config.txt` von Equalizer APO eingebunden wird. Ein `Device:`-Abschnitt pro Ausgang. |
| `dev-*`-Impulsantworten | WAV-Dateien für das 3D, von Lamek EQ für jeden Ausgang und jede unterstützte Abtastrate erzeugt. |
| `LamekEQDsp.dll` | Das eigene VST-2-Plugin von Lamek EQ, in C geschrieben, das Equalizer APO für die dynamischen Effekte und den Limiter lädt. |

Bei jeder Änderung wartet die App 450 ms ohne weitere Änderungen, speichert `settings.json` und schreibt `lamekeq.txt`
atomar neu (temporäre Datei, dann Umbenennen). Der Status der App zeigt „Angewendet um“ mit der Uhrzeit. Die
3D-Impulsantworten werden nur neu erzeugt, wenn sich die 3D-Einstellungen dieses Ausgangs ändern; EQ-Änderungen wirken
sofort.

### Was die App selbst verarbeitet

Lamek EQ verarbeitet Audio nur in vier Fällen, und nur im letzten davon das, was andere Programme abspielen:

- **Spektrumanalysator und Gehörschutz**: Sie hören eine Kopie des Mixes am Standardausgang über WASAPI-*Loopback*-
  Aufnahme mit. Dem Klang wird nichts hinzugefügt.
- **Vibrationstest**: spielt einen Sinuston auf dem gewählten Kopfhörer.
- **Labor**: spielt die Töne der Anpassung an Ihre Ohren und den Klang der 3D-Bühne. Der Blindvergleich spielt nichts
  ab: Er wechselt nur die Konfiguration.
- **Echtes 7.1**: nimmt auf, was Windows an VB-CABLE schickt, rendert es in 3D und spielt es auf Ihrem Kopfhörer ab. Nur
  in diesem Fall liegt die App im Signalweg.

### Was bei geschlossener App weiter funktioniert

Alles, was in `lamekeq.txt` steht, wendet Equalizer APO auch an, wenn Lamek EQ nicht läuft: Kopfhörerkorrektur,
Bänder, Modi, Bass, Plugin-Effekte, Loudness, Dialoge, Crossfeed, 3D, Balance und Mikrofon.

Folgendes braucht die laufende App (im Infobereich genügt): echtes 7.1, der Analysator, der Gehörschutz, der
automatische Modus pro App, die Tastenkürzel, das Menü im Infobereich, der Mixer und die Suche nach Updates. Beim
Beenden geht die Windows-Ausgabe, falls echtes 7.1 an war, zurück an Ihren Kopfhörer, und seine 3D-Einstellungen werden
wieder in `lamekeq.txt` geschrieben.

---

## 2. Was es von Ihnen braucht

### Equalizer APO installiert und auf jedem Ausgang aktiviert

Lamek EQ findet Equalizer APO in der Registrierung unter `HKLM\SOFTWARE\EqualizerAPO` (Werte `InstallPath` und
`ConfigPath`). Fehlen sie, versucht es `C:\Program Files\EqualizerAPO` und dessen Ordner `config`.

Equalizer APO zu installieren reicht nicht: Es muss mit seiner **Geräteauswahl** auf jedem Ausgang aktiviert
(`DeviceSelector.exe` seit Equalizer APO 1.4, davor `Configurator.exe`) und der PC neu gestartet werden. Die
Schaltfläche **Geräteauswahl** der App öffnet sie mit Administratorrechten; wird sie geschlossen, verbindet sich die App
neu mit der Geräteliste von Windows und liest alles erneut ein.

Um zu erkennen, ob ein Ausgang Equalizer APO hat, liest die App die registrierten Effekte des Geräts unter
`HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render\{GUID}\FxProperties` und prüft, ob einer davon
eine COM-Klasse ist, die von `EqualizerAPO.dll` bereitgestellt wird. Falls nicht, erhält der Ausgang das Kennzeichen
**Kein APO**, und ein Hinweis mit der Schaltfläche **Geräteauswahl öffnen** erscheint. Bei Mikrofonen wird der Zweig
`Capture` geprüft.

Das Handbuch erklärt es Schritt für Schritt unter [Bevor Sie beginnen: Equalizer APO](guide.de.md#1-bevor-sie-beginnen-equalizer-apo).

### Die einmalige Verbindung mit Equalizer APO

Beim ersten Mal macht die Schaltfläche **Mit Equalizer APO verbinden** zwei Dinge:

1. Sie hängt an `config\config.txt` eine Kommentarzeile und die Zeile `Include: <config folder>\LamekEQ\lamekeq.txt` an.
   Ist `config.txt` noch die Demo-Konfiguration, die Equalizer APO installiert (−6 dB Vorverstärkung,
   `Include: example.txt` und ein flacher `GraphicEQ`), wird sie als `config.txt.antes-de-lamekeq` gesichert und
   ersetzt. Enthält sie eigene Einstellungen, bleiben diese erhalten, und nur die Include-Zeile kommt hinzu.
2. Sie gibt dem aktuellen Benutzer Änderungsrechte auf den Ordner `config\LamekEQ`, und nur auf diesen. Da er unter
   `Program Files` liegt, braucht das meist eine UAC-Abfrage: Die App startet sich selbst mit erhöhten Rechten neu, mit
   `--setup-apo <config folder> <user SID>`.

Die Verbindung gilt als bereit, wenn `config.txt` die Datei einbindet, keine Include-Zeile des früheren Namens der App
(OpenAural) mehr vorhanden ist und der Ordner beschreibbar ist. Hat `config.txt` weitere aktive Zeilen, meldet der
Status, dass diese Einstellungen auf jedem Gerät zusätzlich zu Lamek EQ wirken.

**HeSuVi eingeschaltet.** Hat `config.txt` eine aktive `Include:`-Zeile, die auf HeSuVi verweist, kommt dessen
Virtualisierung auf allen Ausgängen zum 3D von Lamek EQ hinzu. Ein Hinweis auf der Oberfläche (und im
Startassistenten) bietet **HeSuVi ausschalten** an. Das macht aus der Zeile einen Kommentar, indem `# Lamek EQ (HeSuVi
desactivado):` davorgesetzt wird. Um sie wiederherzustellen, löschen Sie dieses Präfix. Die Dateien von HeSuVi bleiben
als Kopf auf der Karte Raumklang verfügbar.

### Ausgabeformat

- **Raumklang (Crossfeed und 3D) und Dialogklarheit** wirken nur, wenn der Ausgang **2 Kanäle** führt: Alle ihre Zeilen
  stehen innerhalb von `If: ... inputChannelCount == 2`. Ein Ausgang, der in Windows auf 5.1 oder 7.1 steht, bekommt
  diese Effekte nicht.
- **Abtastraten**: Das 3D hat Impulsantworten für 44.1, 48, 88.2, 96, 176.4 und 192 kHz. Bei jeder anderen Rate wird
  der 3D-Block nicht angewendet. Crossfeed hat exakte Koeffizienten für 32, 44.1, 48, 88.2, 96, 176.4, 192, 352.8 und
  384 kHz; bei anderen Raten verwendet es die für 48 kHz. Alle übrigen Filter und das Plugin funktionieren bei jeder Rate.
- **Freigabemodus**: Equalizer APO arbeitet in der gemeinsam genutzten Audio-Engine von Windows. Programme, die den
  Ausgang im exklusiven Modus oder über ASIO öffnen, umgehen sie und damit auch Lamek EQ.

### Das DSP-Plugin

Lautstärke+, Nachtmodus, dynamischer Bass, psychoakustischer Bass, Höhenbrillanz, Vibration sowie Noise-Gate und
Verstärkung des Mikrofons brauchen `LamekEQDsp.dll` neben `LamekEQ.exe`. Fehlt sie, zeigen diese Karten „Das Plugin
Lamek EQ DSP (LamekEQDsp.dll) liegt nicht neben der App, daher hat dies keine Wirkung.“, die Zeile `VSTPlugin` wird nicht
geschrieben, und der dynamische Bass fällt auf das feste Shelf zurück.

### VB-CABLE, nur für echtes 7.1

Echtes 7.1 braucht VB-CABLE (kostenlos, von VB-Audio). Die App sucht einen Ausgang, dessen Name mit „CABLE Input“
beginnt und „VB-Audio“ enthält, und verlangt, dass Windows ihn mit 6 oder mehr Kanälen mischt: Er muss in den
Soundeinstellungen auf 7.1 stehen. Solange etwas fehlt, zeigt die Karte die drei Schritte (installieren, auf 7.1 stellen,
einschalten) und beschreibt nur den aktuellen im Detail. Das Installationsprogramm von Lamek EQ kann es von der
offiziellen Website herunterladen und installieren, wenn Sie die Option anhaken.

### Windows-Lautstärke und Kopfhörerempfindlichkeit

Der Gehörschutz schätzt den Pegel am Ohr aus dem digitalen Signal, der Windows-Lautstärke des Ausgangs und davon, wie
laut Ihre Kopfhörer ein Vollaussteuerungssignal bei 100 % Lautstärke wiedergeben. Stimmt dieser letzte Wert nicht,
stimmt auch die Schätzung nicht; der Standardwert ist 100 dB SPL.

### Internet

Wird nur zum Suchen und Herunterladen von Korrekturen (AutoEQ und squig.link) und zur Suche nach Updates auf GitHub
verwendet. Alles andere funktioniert offline. Details unter [Datenschutz](#datenschutz).

---

## 3. Die Verarbeitungskette

Für jeden Ausgang mit aktivem Profil und eingeschalteten Effekten hat `lamekeq.txt` einen Abschnitt, der mit `Device:`
und der GUID des Geräts beginnt (in Klein- und in Großbuchstaben). Equalizer APO führt die Zeilen der Reihe nach aus,
daher ist dies die tatsächliche Verarbeitungsreihenfolge:

| Schritt | Was | Wo |
|---|---|---|
| 1 | `Preamp`: automatischer Vorverstärker gegen Übersteuern | Equalizer APO |
| 2 | Kopfhörerkorrektur (AutoEQ oder squig.link), pro Ohr, wenn sie getrennt pro Ohr ist, mit der Verstärkung jedes Kanals (Balance), und direkt danach die Anpassung an Ihre Ohren, für jedes Ohr eine eigene |
Equalizer APO |
| 3 | Ihre parametrischen Bänder | Equalizer APO |
| 4 | EQ des Klangmodus | Equalizer APO |
| 5 | Festes Bass-Shelf (wenn der Bass nicht dynamisch ist) | Equalizer APO |
| 6 | `LoudnessCorrection`: Loudness-Ausgleich | Equalizer APO |
| 7 | Dialogklarheit (Mid/Side, nur Stereo) | Equalizer APO |
| 8 | Crossfeed (Mid/Side, nur Stereo) oder 3D (Mid/Side-Faltung, nur Stereo und unterstützte Raten) | Equalizer APO |
| 9 | Plugin: Noise-Gate, psychoakustischer Bass, dynamischer Bass, Vibration, Höhenbrillanz, Nachtmodus und Lautstärke+, Limiter | `LamekEQDsp.dll` |

Nach allen Ausgängen folgt, falls aktiviert, der Abschnitt des Mikrofons und am Ende `Device: all`, damit alles, was in
`config.txt` danach kommt, wieder für alle Geräte gilt.

### Vereinfachtes Beispiel

Ein Ausgang mit AutoEQ-Korrektur, Modus Musik, 3D und dem Plugin. Die Werte für Vorverstärker und Korrekturfilter sind
Beispiele; die Zeilen für Modus Musik und Bass sind das, was dieser Modus erzeugt.

```
# Generado por Lamek EQ. No lo edites a mano: se sobrescribe al guardar.

# Headphones — Profile 1
Device: {ed4e4670-82a2-4d0f-8f35-52d6d1c7b925}; {ED4E4670-82A2-4D0F-8F35-52D6D1C7B925}
Preamp: -7.4 dB
# AutoEQ: Sennheiser HD 600 (oratory1990)
Filter: ON LSC Fc 105 Hz Gain 6.5 dB Q 0.7
Filter: ON PK Fc 2400 Hz Gain -2.8 dB Q 2.1
Filter: ON HSC Fc 9000 Hz Gain 1 dB Q 0.7
Filter: ON LSC Fc 100 Hz Gain 3 dB Q 0.707
# Envolvente 3D: virtualizador binaural en dominio mid/side (solo salidas estéreo)
If: sampleRate == 44100 and inputChannelCount == 2
Copy: L=L+R
Copy: R=L+-2*R
Channel: L
Convolution: dev-52d6d1c7b925/mid_44100.wav
Channel: R
Convolution: dev-52d6d1c7b925/side_44100.wav
Channel: all
Copy: L=L+R
Copy: R=L+-2*R
ElseIf: sampleRate == 48000 and inputChannelCount == 2
# ... the same block with mid_48000.wav and side_48000.wav, and so on up to 192000 ...
EndIf:
# Plugin Lamek EQ DSP (...) con limitador (techo −1 dBFS)
VSTPlugin: Library "C:\Program Files\EqualizerAPO\config\LamekEQ\LamekEQDsp-0123456789ab.dll" ChunkData "Qm9vc3Q9..."

# Restaurar: lo que venga después en config.txt vuelve a aplicarse a todos los dispositivos
Device: all
```

Die Kommentare, die die App in die Datei schreibt, sind auf Spanisch. So lesen Sie sie:

1. `Preamp` ist der automatische Vorverstärker (siehe unten).
2. `Filter:`-Zeilen sind Biquads zweiter Ordnung: `PK` Glocke, `LSC` Tiefen-Shelf, `HSC` Höhen-Shelf, mit Frequenz,
   Verstärkung und Q. Zuerst die Korrektur, dann Ihre Bänder, dann der Modus (hier das `HSC` bei 9 kHz von Musik) und
   zuletzt das Bass-Shelf.
3. Der 3D-Block wandelt L/R mit `Copy` in Mid/Side um (L wird zu L+R und R zu L−R), faltet jedes Signal mit seiner
   Impulsantwort und kehrt zu L/R zurück. Es gibt ein `If`/`ElseIf` pro Abtastrate; da es kein `Else` gibt, bekommt jede
   andere Rate oder Kanalzahl nichts.
4. `VSTPlugin` lädt die Plugin-Kopie und übergibt ihre Einstellungen in `ChunkData`: ein Text wie
   `Boost=0.500;Night=0.000;Bass=...`, base64-kodiert, jeder Wert zwischen 0 und 1.

### Der automatische Vorverstärker

Lamek EQ berechnet `Preamp` so, dass die Kette nie übersteuert, egal was Sie hinzufügen. Auf einem Raster von 48 Punkten
pro Oktave von 20 Hz bis 20 kHz sucht es die höchste Verstärkung aus:

- dem vollständigen EQ jedes Ohrs (Korrektur, Anpassung an Ihre Ohren, Bänder, Modus, Bass-Shelf und
  Kanalverstärkung), berechnet bei 48 kHz;
- plus der Verstärkung des 3D, angesetzt als 2·max(|Mid|, |Side|) und über ±1/12 Oktave leistungsgemittelt, damit sie
  nicht den schmalen Spitzen der Reflexionen folgt;
- plus der Anhebung der Dialogklarheit im Sprachband.

Das Ergebnis ist `Preamp = −(max(0, peak) + 0.3 dB + harmonics)`, wobei „harmonics“ 3 dB × Stärke des
psychoakustischen Basses plus 2 dB × Stärke der Höhenbrillanz reserviert. Es wird auf 0.1 dB gerundet. Ein Profil kann
außerdem eine zusätzliche Verstärkung tragen (`extraPreampDb`, nur negative Werte zählen), für die es im Fenster kein
Bedienelement gibt. Die `Preamp:`-Zeile der AutoEQ-Datei wird nicht verwendet: Lamek EQ übernimmt nur ihre Filter.

Der Vorverstärkerwert wird auch an das Plugin übergeben (Parameter `Pre`, bis 30 dB), damit seine Pegeldetektoren den
ursprünglichen Pegel des Titels beurteilen und nicht den abgesenkten.

---

## 4. Funktionen, Karte für Karte

In der Listenansicht gruppiert die App die Karten in **Anpassung**, **Extras**, **Klangtreue** und **Effekte**. Sie
werden hier in dieser Reihenfolge beschrieben: Anpassung, Klangtreue, Effekte und Extras.

**Gruppe Anpassung**

### Klangmodus

Ein Modus ist eine EQ-Ebene (die Abstimmung des Modus), die angewendet wird, solange er aktiv ist, plus Bass- und
3D-Werte, die bei seiner Wahl ins Profil kopiert werden und die Sie weiterhin anpassen können.

| Modus | Modus-EQ | Bass bei Auswahl | 3D bei Auswahl |
|---|---|---|---|
| Neutral | keiner | aus | aus |
| Musik | HSC 9 kHz +1 dB Q 0.7 | +3 dB, 100 Hz | Stereo, Breite 35 %, Raum 15 % |
| Film | PK 300 Hz −1 dB Q 0.8; PK 2.5 kHz +2 dB Q 1 | +6 dB, 80 Hz | 7.1, Breite 65 %, Raum 45 %, Center 75 %, hintere 65 % |
| Spiel | LSC 120 Hz −2.5 dB Q 0.7; PK 3.2 kHz +3 dB Q 0.9; HSC 8 kHz +1.5 dB Q 0.7 | aus | 7.1, Breite 80 %, Raum 12 %, Center 40 %, hintere 80 % |
| Sprache | LSC 160 Hz −6 dB Q 0.7; PK 3 kHz +3 dB Q 1; PK 6.5 kHz −1.5 dB Q 2 | aus | aus |
| Mein Klang | LSC 110 Hz (−6 bis +12 dB) Q 0.7; PK 2.2 kHz (±6 dB) Q 0.7; HSC 7 kHz (±8 dB) Q 0.7: je nach Profil | aus | unverändert |
| Eigene | keiner | unverändert | unverändert |

Beim Wechsel des Modus bleiben Ihre persönlichen Entscheidungen erhalten: fester oder dynamischer Bass, der Kopf (HRTF),
der Raumtyp und 7.1, falls Sie es gewählt hatten. Ein Modus mit 3D, und ebenso Neutral, schaltet Crossfeed aus. Die
Abstimmung des Modus ist nicht bearbeitbar (außer bei Mein Klang); Sie sehen sie im Diagramm hinzuaddiert.

### Equalizer-Frequenzgang

Zeichnet die Summe in dB aus Korrektur, Anpassung an Ihre Ohren, Ihren Bändern, Modus-EQ und Bass-Shelf (Kurve
**Gesamt**) sowie die Korrektur
allein (**Nur Kopfhörerkorrektur**). Berechnet wird sie aus den Biquad-Koeffizienten bei 48 kHz, 12 Punkte pro Oktave.
3D, Crossfeed, Dialoge, Loudness und die Effekte des Plugins sind nicht enthalten. Haben die Ohren verschiedene Filter,
ist **Gesamt** der Mittelwert beider in dB; die Kurve der Korrektur allein ist die des linken Ohrs.

### Parametrischer Equalizer

Ihre eigenen Bänder, angewendet nach der Kopfhörerkorrektur. Jedes Band ist ein Biquad aus dem „Audio EQ Cookbook“ von
RBJ, die Form, die Equalizer APO für `PK`, `LSC` und `HSC` mit Q verwendet.

| Parameter | Bereich |
|---|---|
| Typ | Glocke (`PK`), Tiefen-Shelf (`LSC`), Höhen-Shelf (`HSC`) |
| Frequenz | 20 Hz – 20 kHz |
| Verstärkung | −24 bis +24 dB |
| Q | 0.1 – 20 |

Ein neues Band beginnt als Glocke bei 1 kHz, 0 dB, Q 1. Jedes Band lässt sich ausschalten, ohne es zu löschen.
**Leeren** entfernt alle. Der Vorverstärker wird automatisch neu berechnet.

### Bassverstärkung

Ein Tiefen-Shelf mit Q 0.707.

| Parameter | Bereich | Standard |
|---|---|---|
| Stärke | 0 – 15 dB | 6 dB |
| Bis | 40 – 200 Hz | 90 Hz |
| Dynamisch | ja / nein | nein |

- **Fest**: ein `Filter: ON LSC` in Equalizer APO.
- **Dynamisch**: Das Shelf wandert ins Plugin, und seine Verstärkung folgt der Musik. Ein Detektor nimmt das
  Mittensignal ((L+R)/2), filtert es mit einem Tiefpass (Q 0.707) bei derselben Frequenz und misst seinen quadratischen
  Mittelwert mit einer Zeitkonstante von 50 ms. Würde der angehobene Bass −12 dBFS überschreiten, wird die Verstärkung
  mit einem weichen Knie von 6 dB und einem Verhältnis von 4:1 Richtung dieser Obergrenze zurückgenommen, nie unter 0 dB
  (das Shelf senkt nie ab). Attack 30 ms, Release 400 ms. Das Shelf ist ein Zustandsvariablenfilter (trapezoidales SVF),
  das Koeffizientenänderungen ohne Klicks verkraftet.

Ohne das Plugin arbeitet der dynamische Bass wie das feste Shelf.

### Psychoakustischer Bass

Fügt Obertöne des Tiefbasses hinzu, damit das Ohr den Grundton wahrnimmt, auch wenn der Treiber ihn nicht wiedergibt.
Braucht das Plugin.

| Parameter | Bereich | Standard |
|---|---|---|
| Stärke | 0 – 100 % | 50 % |
| Bass unter | 40 – 160 Hz | 100 Hz |

Verarbeitung: Mittensignal (L+R)/2 → Butterworth-Tiefpass 4. Ordnung bei der gewählten Frequenz → Vollweggleichrichter
(|x|, der die Oktave und weitere geradzahlige Obertöne erzeugt) → Butterworth-Hochpass 4. Ordnung bei derselben
Frequenz → Tiefpass 2. Ordnung beim 4-Fachen dieser Frequenz → Verstärkung 2 × Stärke → zu beiden Kanälen addiert.

### Höhenbrillanz

Ein Exciter: Er erzeugt Obertöne in den Höhen, statt den Höhenpegel anzuheben. Braucht das Plugin.

| Parameter | Bereich | Standard |
|---|---|---|
| Stärke | 0 – 100 % | 40 % |
| Höhen über | 2 – 8 kHz (Schritte von 100 Hz) | 4 kHz |

Verarbeitung, pro Kanal, um das Stereobild zu erhalten: Butterworth-Hochpass 4. Ordnung bei der gewählten Frequenz →
Vollweggleichrichter → Hochpass 4. Ordnung beim 1.4-Fachen dieser Frequenz (hält die tiefen Produkte des Gleichrichters
fern) → Tiefpass 2. Ordnung bei 18 kHz → Verstärkung 1.5 × Stärke → zum Signal addiert.

### Loudness-Ausgleich

Verwendet den eigenen Befehl `LoudnessCorrection` von Equalizer APO, der der Windows-Lautstärke dieses Ausgangs folgt:
Unterhalb der Referenzlautstärke erhält er Bässe und Höhen, während die Mitten sinken, entsprechend den Kurven gleicher
Lautstärke.

| Parameter | Bereich | Standard |
|---|---|---|
| Neutral bei Windows-Lautstärke | −40 bis 0 dB (Schritte von 1 dB) | die aktuelle Lautstärke beim ersten Einschalten |
| Stärke | 0 – 100 % | 50 % |

Erzeugte Zeile:
`LoudnessCorrection: State 1 ReferenceLevel <reference> ReferenceOffset 0 Attenuation <strength>`.
**Aktuelle Lautstärke verwenden** übernimmt die Windows-Lautstärke dieses Ausgangs, in dB, als Referenz.

### Lautstärke+

0 bis 12 dB Verstärkung (Standard 6 dB) im Plugin, vor seinem Limiter. Damit kann es lauter spielen als die 100 % von
Windows, ohne über −1 dBFS zu gehen. Braucht das Plugin.

### Nachtmodus

Ein Pegelangleicher im Plugin. Braucht das Plugin.

- Detektor: einpoliger quadratischer Mittelwert mit einer Zeitkonstante von 30 ms, mit wieder hinzugerechnetem
  Vorverstärker, um den ursprünglichen Pegel zu messen.
- Kompression oberhalb von −24 dBFS mit einem weichen Knie von 12 dB und einem Verhältnis von 1 + 4 × Stärke (von 1:1
  bis 5:1).
- Aufholverstärkung von 10 × Stärke dB, die leise Passagen anhebt; sie blendet zwischen −50 und −60 dBFS aus, damit das
  Grundrauschen nicht angehoben wird.
- Attack 10 ms, Release 250 ms. Die Ausgabe läuft durch den Limiter.

### Dialogklarheit

Wird in Equalizer APO verarbeitet, nur bei 2 Kanälen. Sie wandelt in Mid/Side um, legt eine Glocke bei 2.5 kHz mit Q 0.6
an, mit +6 × Stärke dB auf die Mitte (Mid) und −2 × Stärke dB auf die Seiten (Side), und kehrt zu L/R zurück. Stärke 0
bis 100 %, Standard 50 %. Das Anheben der Mitte verengt in diesem Band auch das Stereobild: Ein hart gepannter Klang
gelangt bei 50 % mit etwa −12 dB auf die andere Seite. Die Anhebung der Mitte ist in der Berechnung des Vorverstärkers
enthalten.

### Balance

Von −6 bis +6 dB. Ein positiver Wert senkt den linken Kanal ab, ein negativer den rechten; kein Kanal wird je angehoben.
Mit Balance, einer Korrektur pro Ohr oder einer Anpassung an Ihre Ohren, die sich zwischen den Seiten unterscheidet,
verwendet der Geräteabschnitt `Channel: L` und `Channel: R` mit einem eigenen
`Preamp` (in Equalizer APO addieren sich die Vorverstärker eines Kanals zum globalen) und danach `Channel: all` für die
gemeinsamen Filter.

**Gruppe Klangtreue**

### Ihre Kopfhörer (AutoEQ und squig.link)

Zwei Quellen, gewählt mit dem Umschalter **AutoEQ | squig.link**:

- **AutoEQ**: Die App lädt den Index `results/INDEX.md` des öffentlichen AutoEQ-Repositorys (GitHub) herunter und
  behält ihn 7 Tage. Die Suche ignoriert Groß-/Kleinschreibung und Akzente, verlangt jedes Wort und bevorzugt unter
  ähnlichen Ergebnissen die Quellen in dieser Reihenfolge: oratory1990, crinacle, Rtings, Innerfidelity, Headphone.com
  Legacy. Die Wahl eines Modells lädt seine Datei `ParametricEQ.txt` herunter und verwendet deren Filter.
- **squig.link**: Die App liest die Liste der squig.link-Websites und die `phone_book.json` jeder Datenbank (15 s
  Zeitlimit pro Datenbank), lässt Tester aus, die die seitenübergreifende Suche abgelehnt haben, und behält den Index 7
  Tage. Die Wahl einer Messung lädt diese und die **Zielkurve** herunter und berechnet eine eigene Korrektur.

Für squig.link gibt es 15 Zielkurven, die immer alle in der Liste stehen. Passt die gewählte nicht zur Art der
Messung, wird die erste dieser Art verwendet.

- **In-Ears und Ohrhörer**: Harman IE 2019, Super 22, Super 21, Crinacle Neutral 2023, Precogvision, RikudouGoku und
  Banbeucmas.
- **B&K 5128**: Diffuse Field, Diffuse Field −10 dB tilt, Harman MoA 2025 und JM-1 −10 dB tilt.
- **Over-Ear**: Harman 2015, KEMAR DF 10 dB tilt, Super OE und Sennheiser HD 600.

Die Anpassung für squig.link (`EqOptimizer`):

- Tastet Messung und Zielkurve auf einem Raster von 1/24 Oktave ab, glättet die Messung (stärker in den Höhen) und
  gleicht die Pegel zwischen 300 Hz und 3 kHz an.
- Gewichtet den Fehler: volles Gewicht von 30 Hz bis 6 kHz, abnehmend bis 16 kHz und null darüber.
- Begrenzt, was die Korrektur verlangt, auf +8 dB Anhebung und −15 dB Absenkung.
- Setzt ein Tiefen-Shelf (105 Hz) und ein Höhen-Shelf (10 kHz), dann bis zu 8 Glocken an der jeweils größten
  verbleibenden Abweichung, mit Q zwischen 0.4 und 6, und verfeinert alles per Koordinatenabstieg. Sie hört auf, wenn
  der gewichtete Fehler unter 0.4 dB fällt, und verwirft Filter unter 0.4 dB.

Weitere Optionen mit squig.link:

- **Mit N weiteren Messung(en) mitteln**: verwendet den normierten Mittelwert der Messungen anderer Tester desselben
  Modells.
- **Jedes Ohr getrennt korrigieren** (nur bei einer einzelnen Messung): passt den linken und rechten Kanal getrennt an
  und gleicht ihren Pegelunterschied in den Mitten aus, indem die lautere Seite abgesenkt wird. Der Schalter ist
  ausgeblendet, solange die Korrektur aus ist.
- **Messung ansehen** öffnet das Diagramm des Testers.

Der Schalter der Karte schaltet die Korrektur aus, ohne sie zu löschen; **Entfernen** löscht sie. Hat das Profil noch
einen automatischen Namen („Profil 1“), übernimmt es den Namen der Kopfhörer.

**Ein anderes Modell als Ziel.** Mit squig.link kann die Korrektur statt an eine Zielkurve an die Messung anderer Kopfhörer
angepasst werden; die Berechnung ist dieselbe. Die Ergebnisse sind nach Vergleichbarkeit geordnet: dieselbe Datenbank wie Ihre
Messung, eine andere desselben Typs und eine anderen Typs (der Messaufbau verändert die Kurve so stark wie ein Kopfhörer). Das
Profil speichert nur den Verweis auf das nachgebildete Modell.

### Messung und Zielkurve

Wird nur angezeigt, wenn für die Korrektur eine Messung vorliegt. Zeichnet die Messung (**Gemessen**), das **Ziel** und
die Messung plus den gesamten EQ des Profils (**Mit Ihrem EQ**), angeglichen zwischen 300 Hz und 3 kHz. Darunter steht
die gewichtete RMS-Abweichung von der Zielkurve ohne EQ und mit Ihrem EQ, mit derselben Gewichtung wie bei der
Anpassung. Bei einer Korrektur pro Ohr zeichnet sie jedes Ohr; das rechte in einer helleren Farbe.

Die Anpassung an Ihre Ohren ist in diesem Diagramm nicht enthalten: Sie gleicht Ihre Ohren aus, nicht die Kopfhörer.

### Labor

Vier Werkzeuge, jedes in einem eigenen Fenster, für den Ausgang, der beim Öffnen bearbeitet wird. Es ist immer nur
eines offen, den Vibrationstest mitgezählt. Sie öffnen sich nicht, solange echtes 7.1 auf diesem Kopfhörer läuft, und
die Werkzeuge, die Klang abspielen (Anpassung und Bühne), brauchen einen Ausgang mit 2 oder mehr Kanälen.

**Was Equalizer APO währenddessen bekommt.** Der Abschnitt dieses Ausgangs in `lamekeq.txt` wird mit einer
vorübergehenden Fassung des Profils geschrieben:

| Werkzeug | Was geschrieben wird | Wann |
|---|---|---|
| An Ihre Ohren anpassen | Nur die Kopfhörerkorrektur des Profils. | Während des Tests |
| Klangfinder | Die Fassung, die gerade spielt, mit angeglichener Lautstärke. Am Ende Ihr Klang oder das bisherige Profil. | Von **Starten** bis zum Schließen des Fensters |
| Blindvergleich | Die Option, die gerade spielt („1“ oder „2“), mit angeglichener Lautstärke. | Von **Starten** bis zur letzten Runde |
| 3D-Bühne | Das Profil ohne 3D und Crossfeed (sie würden doppelt angewendet). | Während der Wiedergabe |

Was sich nie ändert: die gespeicherten Einstellungen, die anderen Ausgänge und das Mikrofon. Ein Profilwechsel von
Hand oder durch eine Regel beendet die vorübergehende Fassung nicht. Ist das Werkzeug fertig, wird sein Fenster
geschlossen oder die App beendet, wird das gespeicherte Profil wieder geschrieben; wurde die App abrupt beendet,
erledigt das der nächste Start (siehe `test-running` in Abschnitt 6).

#### An Ihre Ohren anpassen

**Der Test** (`HearingTest`) folgt dem modifizierten Hughson–Westlake-Verfahren, zuerst mit dem linken und dann mit
dem rechten Ohr, bei 1, 2, 3, 4, 6 und 8 kHz und zuletzt bei 500 Hz. Jede Darbietung besteht aus drei sanften Impulsen
(insgesamt 0.94 s).

- **Schritte**: 10 dB leiser nach jedem gehörten Ton und 5 dB lauter nach jedem verpassten (10 dB, solange bei dieser
  Frequenz noch keiner gehört wurde). Die Schwelle ist der erste Pegel, der im Aufstieg zweimal gehört wird.
- **Anfangspegel**: −50 dBFS beim ersten Ton; bei den übrigen 20 dB über der vorherigen Schwelle, höchstens −30 dBFS.
- **Grenzen**: von −110 bis −20 dBFS. Zwei gehörte Töne beim niedrigsten oder zwei verpasste beim höchsten Pegel
  schließen diese Frequenz mit diesem Pegel ab, mit dem Hinweis, den Test bei anderer Lautstärke zu wiederholen. Nach
  24 Darbietungen gilt der niedrigste Pegel, der im Aufstieg gehört wurde.
- **Antwortfenster**: Ein Tastendruck zählt bis 1.9 s nach Beginn des Tons. Vor 0.13 s kann es keine Antwort sein, und
  die Darbietung wird wiederholt. Zwischen den Tönen liegt eine zufällige Pause von 0.55 bis 1.5 s, die neu beginnt,
  wenn währenddessen gedrückt wird.
- **Stille Kontrollen**: Sind seit der vorherigen mindestens drei Töne vergangen, ist jede Darbietung mit 22 %
  Wahrscheinlichkeit still. Ab vier Kontrollen, von denen über 34 % beantwortet wurden, gilt das Ergebnis als
  unzuverlässig.
- **Lautstärke**: Weicht die Windows-Lautstärke um mehr als 1 dB vom Anfangswert ab, wartet der Test, bis sie wieder
  stimmt.

**Von den Schwellen zum EQ** (`HearingFit`):

1. Von jeder Schwelle wird die Referenzkurve ISO 389-7 (junge Hörer, Freifeld) abgezogen: 4.4 dB bei 500 Hz; 2.4 bei 1
   kHz; −1.3 bei 2 kHz; −5.8 bei 3 kHz; −5.4 bei 4 kHz; 4.3 bei 6 kHz und 12.6 bei 8 kHz. Sie ist die richtige für
   Kopfhörer, die zu einer Zielkurve mit der Eigenverstärkung des Ohrs korrigiert sind.
2. Der Nullpunkt, für beide Ohren derselbe, ist der Median von 500 Hz, 1 kHz und 2 kHz des Ohrs, das diesen Bereich
   besser hört. So fallen die Lautstärke und die Empfindlichkeit der Kopfhörer weg, die unbekannt sind, und der
   Unterschied zwischen den Ohren bleibt erhalten. Was übrig bleibt, ist der Überschuss jedes Tons.
3. Verstärkung = min(9 dB, ½ × (Überschuss − 5 dB)) × Stärke, nie unter 0. Die 5 dB Toleranz decken die Unsicherheit
   des Tests ab. Nur die Hälfte wird zurückgegeben, weil laute Klänge auch bei erhöhter Schwelle fast normal gehört
   werden. **Stärke** reicht von 0 bis 100 % (Standard 70 %, also höchstens 6.3 dB).
4. Eine Glocke (`PK`) pro Frequenz, mit Q 1.4 unter 2.5 kHz und 2.4 darüber. Die Verstärkungen werden iterativ
   angepasst, damit die Gesamtkurve durch die gewünschten Werte läuft, und solche unter 0.2 dB werden verworfen.

**Das Ergebnis** nennt die Frequenz mit dem größten Unterschied zwischen den Ohren, wenn er 10 dB erreicht, und die
Höhen, wenn der mittlere Überschuss bei 6 und 8 kHz 12 dB erreicht. Erreicht ein Überschuss 35 dB, empfiehlt es eine
Hörkontrolle. Es ist kein medizinischer Test und liefert keine absoluten Pegel.

**Im Profil** werden die Schwellen, das Datum, die Stärke, die Filter und die damals aktive Korrektur gespeichert.
Ändern sich danach Modell, Quelle oder Zielkurve oder wird die Korrektur ausgeschaltet, meldet die Karte, dass der
Test wiederholt werden sollte.

#### Klangfinder

Zwölf Runden, vier pro Regler (abwechselnd Bass, Höhen und Stimmen). In jeder spielen zwei Fassungen, die sich nur in einem
Regler unterscheiden; die beiden anderen stehen auf ihrer besten Schätzung, und die Lautstärke ist wie beim Blindvergleich
angeglichen. Währenddessen gilt der Modus Mein Klang, und die Basseffekte sind aus.

Jeder Regler führt eine Wahrscheinlichkeitsverteilung über seinen Bereich, in Schritten von 0.5 dB. Jede Antwort aktualisiert
sie nach einem einfachen Modell: Bevorzugt wird die Fassung, die dem eigenen Geschmack näher ist, umso sicherer, je größer der
Unterschied; 5 % der Antworten sind Versehen. Die beiden Werte einer Runde liegen je nach Sicherheit 2 bis 5 dB beiderseits der
Schätzung. Das Ergebnis ist der Mittelwert, auf 0.5 dB gerundet; unter 1 dB gilt er als „gleich“. Wer keine Unterschiede hört,
landet nahe null.

#### Blindvergleich

Vergleicht zwei Optionen in 10 Runden, mit der Musik, die gerade läuft: die Profile des Ausgangs, **Ohne Effekte**
(ein leeres Profil) und, wenn es eine Korrektur gibt, **Nur Kopfhörerkorrektur** (einschließlich der Anpassung an Ihre
Ohren).

**Angeglichene Lautstärke** (`LoudnessMatch`). Die Lautheit jeder Option wird als Leistungsmittel des EQ beider Ohren
über ein typisches Musikspektrum geschätzt (flach bis 500 Hz, darüber −4 dB pro Oktave, von 31.5 Hz bis 16 kHz), mit
der K-Bewertung aus ITU-R BS.1770, plus dem automatischen Vorverstärker und der Verstärkung von Lautstärke+. Die
lautere wird auf die andere abgesenkt; angehoben wird nie etwas, sodass nichts übersteuern kann.

Das ist eine Schätzung, keine Messung Ihrer Musik. Sie nimmt an, dass 3D und Crossfeed den Pegel nicht ändern, und
zählt den dynamischen Bass als festes Shelf. Nicht berechnet wird, was Nachtmodus (das Fenster weist darauf hin),
Loudness-Ausgleich, Dialogklarheit, psychoakustischer Bass, Höhenbrillanz, Vibration und Limiter beitragen.

**Reihenfolge.** In jeder Runde wird neu ausgelost, welche Option „1“ ist. Gewechselt wird mit den Schaltflächen, den
Tasten 1 und 2 oder den Pfeiltasten, und wählen kann man erst, wenn man beide gehört hat. Vor dem Start werden beide
einmal geschrieben: Die Impulsantworten der letzten drei 3D-Einstellungen bleiben im Speicher, sodass der Wechsel in
beide Richtungen gleich lange dauert.

**Ergebnis.** Ein zweiseitiger Binomialtest über die Runden mit einer Vorliebe (**Kein Unterschied** zählt nicht): p =
2 × P(X ≥ k), mit X ~ B(n, ½). Einen klaren Gewinner gibt es bei p < 0.05, also wenn der reine Zufall das in weniger
als einem von zwanzig Fällen ergäbe: 9 von 10, 8 von 9 oder, ohne Gegenstimme, ab 6 von 6. Ist der Gewinner ein
Profil, macht eine Schaltfläche es aktiv.

#### 3D-Bühne

**Berechnung** (`OrbitScene`). Die App synthetisiert eine Schleife von etwa 3 s (**Rhythmus**, **Melodie** oder
**Schritte**; keine Aufnahmen) und berechnet sie vorab alle 5°, von 0 bis 180°, durch zirkuläre Faltung; die linke
Seite ist das Spiegelbild der rechten. Bei der Wiedergabe mischt sie nur die zwei benachbarten Winkel. Die App spielt
sie selbst über WASAPI im gemeinsamen Modus ab, vorn mit höchstens −20 dBFS RMS und mit Spitzen unter −3 dBFS.

**Kopf und Raum.** Zur Wahl stehen **Modell**, **KU 100** und die SOFA- oder HeSuVi-Datei des Profils. **Mit Raum**
verwendet den Raumtyp des Profils und dessen Anteil, mindestens 25 %; ohne Raum bleibt nur der Direktschall. Eine
HeSuVi-Datei bringt ihren eigenen Raum mit, und die Quelle wird auf ihre zwei nächsten Lautsprecher verteilt. Anders
als beim 3D der Karte Raumklang wird hier keine Klangfarbenkompensation angewendet.

**Um mich kreisen** dreht mit 40° pro Sekunde. **Ohne 3D (Vergleich)** wechselt zu einem einfachen
Links-rechts-Panorama.

**Rätsel.** Acht Runden, eine für jeden 45°-Sektor, in zufälliger Reihenfolge und bis zu etwa 16° neben der Sektormitte.

- Der Fehler ist der Winkel zwischen der Antwort und der wahren Richtung, von 0 bis 180°.
- Als Vertauschung von vorn und hinten zählt eine Antwort in der falschen Hälfte, deren Spiegelbild über 20° näher und
  höchstens 60° von der wahren Richtung entfernt liegt. Vertauschungen werden getrennt gezählt, und in den Mittelwert
  geht der Fehler des Spiegelbilds ein.
- **Ideal für Sie** markiert den Kopf mit dem kleinsten Wert aus mittlerem Fehler + 60° × Anteil der Vertauschungen,
  sobald mit zwei oder mehr gespielt wurde. Die Ergebnisse gehen beim Schließen des Fensters verloren.

**„…“ in meinem Profil verwenden** übernimmt diesen Kopf in das Profil, schaltet das 3D ein und Crossfeed aus.

**Gruppe Effekte**

### Vibration

Für Kopfhörer mit haptischen Treibern, die mit dem Tiefbass vibrieren. Sie verstärkt das Band, auf das diese reagieren.
Braucht das Plugin.

| Parameter | Bereich | Standard |
|---|---|---|
| Stärke | 0 – 100 % (bis etwa +14 dB im Band) | 50 % |
| Vibrationsbereich: Anfang, Spitze, Ende | 15 – 150 Hz (logarithmische Skala) | 15 – 80 Hz, Spitze 48 Hz |
| Zusätzliche Vibration | 0 – 100 % | 30 % |
| Nur Schläge | 0 – 100 % | 0 % |
| Dem Klangmodus folgen | ja / nein | ja |

Verarbeitung im Plugin, auf dem Mittensignal (L+R)/2:

- **Band**: bis zu 9 Bandpässe zweiter Ordnung, logarithmisch verteilt zwischen Anfang und Spitze sowie zwischen Spitze
  und Ende (etwa zwei pro Oktave), gewichtet mit 1 an der Spitze und 0.2 an den Rändern, mit Q zwischen 1.4 und 4 je
  nach Abstand. Ihre Summe wird auf Verstärkung 1 an der Spitze normiert und zum Signal **addiert**, daher wird keine
  Frequenz je abgesenkt. Ein Bereich schmaler als 5 % ist eine einzelne Glocke mit Q 2.
- **Zusätzliche Vibration**: nimmt die Oktave über der Spitze (Bandpass beim 2-Fachen der Spitze, Q 1), erzeugt mit
  einem Flipflop mit Hysterese eine Welle mit der halben Frequenz, glättet sie mit einem Tiefpass 4. Ordnung beim
  1.3-Fachen der Spitze und addiert sie.
- **Nur Schläge**: vergleicht die Kurzzeitleistung (30 ms) mit der Langzeitleistung (400 ms) und lässt die Vibration bei
  Einsätzen durch; ein gehaltener Basston hört auf zu vibrieren.
- **Eigener Limiter**: Das hinzugefügte Vibrationssignal überschreitet nie 0.35 der Vollaussteuerung (etwa −9 dBFS), mit
  1 ms Attack und 150 ms Release. Danach läuft es durch den Hauptlimiter.
- **Dem Klangmodus folgen**: multipliziert die Stärke mit 1 bei Film, Spiel und Eigene, mit 0.7 bei Musik und Mein Klang und mit 0 bei
  Sprache und Neutral.

Der **Vibrationstest…** spielt auf diesem Kopfhörer einen Sinuston von 15 bis 150 Hz, von Hand oder als Sweep über 30 s,
während Sie markieren, wo er am stärksten vibriert. Solange der Ton spielt, schreibt die App dieses Gerät mit
ausgeschalteten Effekten, damit der EQ den Test nicht färbt; Ihre gespeicherten Einstellungen ändern sich nicht, und wenn
Sie die App bei offenem Test schließen, wird beim Beenden wieder die normale Konfiguration geschrieben.

### Raumklang

Nur eine Wahl: **Aus**, **Crossfeed** oder **3D**. Beide formen das Stereobild und werden nie kombiniert: Das Einschalten
des einen schaltet das andere aus, und hatte ein Profil beides, wird nur das 3D geschrieben. Beide brauchen einen Ausgang
mit 2 Kanälen. Solange echtes 7.1 auf dem bearbeiteten Kopfhörer läuft, ist diese Wahl ausgeblendet (siehe „Echtes
7.1“ weiter unten). Das Handbuch behandelt es unter [Raumklang: 3D und
Crossfeed](guide.de.md#8-raumklang-3d-und-crossfeed).

Die Zeile **Jetzt mit Effekt: …** listet die Programme mit einer aktiven Audiositzung auf diesem Ausgang auf, ohne die
Systemklänge; bei echtem 7.1 die, die in das Kabel spielen. Sie wird alle 2 s aktualisiert, solange das Fenster
sichtbar ist, und erscheint nicht, wenn Raumklang aus ist. Ein Programm im exklusiven Modus oder mit ASIO umgeht
Equalizer APO. Unter **Kopf** öffnet ein Link die [3D-Bühne](#3d-bühne).

#### Crossfeed

Jedes Ohr bekommt einen Teil des gegenüberliegenden Kanals, tiefpassgefiltert und leicht verzögert, wie bei
Lautsprechern. Es ist in Mid/Side aufgebaut, damit zentrierte Klänge exakt ihre Klangfarbe behalten:

- Kreuzpfad X = g / (1 + s/ωc), ein Tiefpass erster Ordnung mit Eckfrequenz bei 700 Hz. Seine Gruppenlaufzeit von etwa
  0.2 ms wirkt als interaurale Verzögerung.
- Mit L' = L + X·R und R' = R + X·L, normiert auf die Verstärkung der Mitte (1 + X), bleibt die Mitte unberührt, und die
  Seite läuft durch (1 − X)/(1 + X): ein Tiefen-Shelf erster Ordnung, das das Stereobild nur im Bass verengt.
- Der Filter wird als `Filter: ON IIR Order 1 Coefficients b0 b1 1 a1` geschrieben, per bilinearer Transformation mit
  Vorverzerrung an der Eckfrequenz, für jede Abtastrate der Liste (siehe Abschnitt 2).

**Stärke** von 0 bis 100 % (Standard 50 %) bringt den Pegel des Kreuzpfads bei tiefen Frequenzen von −12 dB auf −4.5 dB
(Formel: −12 + 7.5 × Stärke). Die Karte zeigt diesen Wert als „Übersprechen … dB“.

#### 3D

Ein binauraler Virtualisierer: virtuelle Lautsprecher in einem Raum, für jedes Ohr gerendert und per Faltung angewendet.

**Wie es angewendet wird.** Da die Lautsprecheranordnung symmetrisch ist, reduziert sich alles auf zwei Impulsantworten,
*Mid* und *Side*: Mit M = L + R und S = L − R ist das linke Ohr = Mid∗M + Side∗S und das rechte Ohr = Mid∗M − Side∗S.
Das ist exakt gleichwertig dazu, jeden virtuellen Lautsprecher mit seinem eigenen Paar von Kopfantworten zu falten.
Lamek EQ erzeugt `mid_<fs>.wav` und `side_<fs>.wav` (Mono, 32-Bit-Float-WAV) für die sechs unterstützten Raten, im
Ordner `dev-<last 12 hex digits of the GUID>` jedes Ausgangs.

**Kopf (HRTF).** Eine Segmentauswahl **Modell · KU 100 · SOFA · HeSuVi**: immer nur eine Quelle, im Profil als eine
einzige Kopfdatei gespeichert (eine andere zu wählen ersetzt die vorherige). Darunter zeigt die Karte die verwendete
Quelle und nur das Feld der gewählten; Modell und KU 100 haben kein Feld.

- **Modell**: das Kugelkopfmodell von Brown und Duda (1998), Radius 8.75 cm, Schallgeschwindigkeit 343 m/s. Interaurale
  Verzögerung nach Woodworth und ein Kopfschattenfilter mit einem Pol und einer Nullstelle, bilinear transformiert.
  Gebrochene Verzögerungen mit einem gefensterten Sinc.
- **KU 100**: der Kunstkopf Neumann KU 100, gemessen im Datensatz SADIE II (Subjekt D1, University of York, Lizenz
  Apache 2.0). Er wird neben der App als `Hrtf\sadie-ii-d1.oahrtf` mitgeliefert.
- **SOFA**: AES69-Dateien „SimpleFreeFieldHRIR“ (SADIE II, HUTUBS, ARI, CIPIC-Konvertierungen…), gelesen mit PureHDF.
  **SOFA importieren…** behält nur die Richtungen innerhalb von ±15° um die Horizontalebene und speichert eine kompakte
  Kopie (`.oahrtf`) in `%APPDATA%\LamekEQ\hrtf`; eine Datei ohne Messungen innerhalb von ±30° Elevation wird abgelehnt.
  Für jede Richtung wird die nächstgelegene Messung (Großkreisabstand) verwendet und bei Bedarf neu abgetastet
  (Hann-gefensterter Sinc, 32 Nulldurchgänge pro Seite). Das Feld listet die `.oahrtf`-Kopien in diesem Ordner auf, die
  neueste zuerst (nach Änderungsdatum); eine davon zu wählen lädt sie, ohne die ursprüngliche SOFA-Datei erneut zu lesen.
- **HeSuVi**: eine HeSuVi-HRIR-WAV mit 7 oder 14 Kanälen (16/24/32-Bit-Integer oder 32/64-Bit-Float), die die Antwort
  jedes Lautsprechers einer 7.1-Anordnung auf jedes Ohr enthält. Gelesen wird höchstens 1 s. Jedes Paar wird
  symmetrisch gemacht (Mittelwert aus dem linken Lautsprecher und dem gespiegelten rechten), und der Center wird mit
  Verstärkung 2 übernommen, da HeSuVi ihn aufteilt. Bei Verwendung wird die Datei nach `%APPDATA%\LamekEQ\hrir`
  kopiert. Das Feld listet zuerst diese Kopien (die neueste zuerst nach Änderungsdatum), dann die noch nicht kopierten
  Dateien eines installierten HeSuVi (`config\HeSuVi\hrir`, gleicher Dateiname); **HeSuVi importieren…** öffnet den
  Dialog in diesem Ordner, falls er existiert. Eine HeSuVi-Datei bringt eigene Positionen und einen eigenen Raum mit,
  daher gelten **Bühnenbreite** und der Raum nicht und sind ausgeblendet, worauf das Feld hinweist. Lamek EQ liefert
  keine HeSuVi-Dateien mit.
- Ein Druck auf **SOFA** oder **HeSuVi** lädt die erste Datei seiner Liste (die neueste; bei HeSuVi ohne Kopien die
  erste des installierten HeSuVi). Bei leerer Liste öffnet sich der Importdialog; wird er abgebrochen, ändert sich der
  Kopf nicht. Das Laden einer SOFA- oder HeSuVi-Datei stellt Raumklang auf 3D. **Modell** und **KU 100** kehren zu den
  eingebauten Köpfen zurück; die importierten Kopien bleiben erhalten.

**Virtuelle Lautsprecher.**

| Anordnung | Lautsprecher |
|---|---|
| Stereo | vorderes Paar bei ±(20° + 25° × Breite), von 20° bis 45° |
| 5.1 | vorne + Center bei 0°, gespeist aus der Mitte, + hintere bei ±110°, gespeist aus der Seite, 12 ms verzögert |
| 7.1 | vorne + Center + seitliche bei ±90° (10 ms) + hintere bei ±145° (19 ms), jedes Paar −3 dB gegenüber den hinteren von 5.1 |

**Center-Kanal (Stimmen)** gibt dem Center eine Verstärkung von 0.6 × Pegel und **Hintere Kanäle (Ambiente)** von
0.8 × Pegel, beide von 0 bis 100 % (Standard 50 %). Die Verzögerungen halten die abgeleiteten Lautsprecher von den
vorderen getrennt.

**Bühne und Raum.** Der Raum ist ein Quader mit frühen Reflexionen nach der Spiegelquellenmethode bis zur 3. Ordnung
(Wände reflektierender als Boden und Decke) und einem diffusen Nachhall aus bei 6 kHz tiefpassgefiltertem Rauschen mit
exponentiellem Abklingen, unabhängig für jedes Ohr. Reflexionen und Nachhall laufen durch einen Butterworth-Hochpass 4. Ordnung
bei 150 Hz: Der Raum enthält keinen Bass.

| Raumtyp | Größe | Lautsprecher in | Hall (RT60, Raum 0 → 100 %) | Länge der Antwort |
|---|---|---|---|---|
| Studio | 5 × 4.2 × 2.8 m | 1.4 m | 0.12 → 0.28 s | 0.30 s |
| Wohnzimmer | 5.5 × 6.5 × 2.8 m | 1.8 m | 0.18 → 0.50 s | 0.30 s |
| Kino | 14 × 10 × 6 m | 4 m | 0.35 → 0.95 s | 0.70 s |

**Raum (Reflexionen und Hall)** von 0 bis 100 % (Standard 40 %) legt den Pegel von Reflexionen und Nachhall sowie die
RT60 fest. Bei Raum 0 dauern die Antworten 0.10 s, und nur der Direktschall bleibt. **Bühnenbreite** (Standard 50 %)
verschiebt das vordere Paar.

**Klangfarben- und Pegelausgleich.** Nach dem Erzeugen der Antworten kehrt ein minimalphasiges Filter ihre im
Bruchteil-Oktav-Raster geglättete Färbung um (begrenzt auf −12…+9 dB und außerhalb von 30 Hz – 16 kHz konstant
gehalten), sodass das 3D Raum hinzufügt, ohne die tonale Balance zu verändern; schmale Welligkeit bleibt absichtlich
unberührt. Danach wird der Pegel per Energie zwischen 200 Hz und 4 kHz für zentrierte und gepannte Quellen angeglichen,
sodass das Einschalten des 3D nicht lauter klingt als ausgeschaltet.

#### Echtes 7.1

Für Spiele und Filme mit echtem 5.1 oder 7.1. Windows schickt den Ton an „CABLE Input“ von VB-CABLE, auf 7.1
eingestellt; Lamek EQ nimmt ihn auf, setzt jeden Kanal in 3D und spielt ihn auf dem Kopfhörer dieser Karte ab. Die App
muss laufen.

- **Aufnahme**: WASAPI-Loopback auf dem Kabel mit einem Puffer von 30 ms, abgefragt (Polling), mit einer
  Timer-Auflösung von Windows von 1 ms, solange es läuft.
- **Verarbeitung**: Blöcke von 256 Samples und gleichmäßig partitionierte FFT-Faltung (Overlap-Save, FFT mit 512
  Punkten). Zwei Zweige laufen parallel: das gewöhnliche Stereo-3D auf dem vorderen Paar und ein diskreter Zweig, in dem
  jeder Kanal aus seinem eigenen virtuellen Lautsprecher spielt (vordere bei der gewählten Breite, seitliche bei ±90°,
  hintere bei ±145°, die Surround-Kanäle einer 5.1-Quelle bei ±110° und der Center). Solange die zusätzlichen Kanäle
  Klang führen (über etwa −100 dBFS), spielt der diskrete Zweig; nach 2 s Stille auf ihnen kehrt es mit einer
  Überblendung von 0.2 s zum Stereozweig zurück. Der LFE läuft durch einen Tiefpass 4. Ordnung bei 120 Hz, mit −6 dB,
  zeitlich mit dem Center abgeglichen, auf beide Ohren.
- **Ausgabe**: WASAPI im Freigabemodus an den Kopfhörer mit 30 ms Latenz. Da jedes Gerät mit seinem eigenen Takt läuft,
  tastet der Leser mit kubischer Interpolation (Catmull-Rom) in einem Verhältnis neu ab, das die Drift korrigiert,
  höchstens ±0.3 %. Die Gesamtverzögerung, die die Karte zeigt, ist eine Schätzung, etwa 80 ms.
- **Lautstärke**: VB-CABLE wendet keine eigene Lautstärke an, daher startet das Kabel mit der Lautstärke des Kopfhörers,
  und jede Änderung von Lautstärke oder Stummschaltung am Kabel wird auf den Kopfhörer übertragen.
- **Einstellungen**: Es verwendet die 3D-Einstellungen (Kopf, Raum, Breite…) des aktiven Profils dieses Kopfhörers,
  unabhängig von dessen Wahl unter Raumklang. Solange es läuft, werden 3D und Crossfeed dieses Kopfhörers in
  `lamekeq.txt` ausgelassen (die Brücke übernimmt das 3D); sein EQ, Bass, Vibration und der Rest bleiben in Equalizer
  APO. Analysator und Gehörschutz hören den Kopfhörer, nicht das Kabel.
- **Die Karte während des Betriebs**: Spielt die Brücke auf dem gerade bearbeiteten Kopfhörer, blendet die Karte
  Raumklang die Wahl Aus / Crossfeed / 3D, ihre Beschreibung und das Crossfeed-Feld aus, da sie nicht zählen, und zeigt
  immer die 3D-Optionen (Kopf, Lautsprecher, Bühne und Raum) mit einem Hinweis, dass die Brücke das 3D damit macht.
  **Virtuelle Lautsprecher** bleibt mit einem Hinweis sichtbar: Mit echtem 7.1 wirkt es nur auf den Stereozweig (was
  mit 2 Kanälen am Kabel ankommt, etwa Musik); der diskrete Zweig nutzt die echten Kanäle der Quelle. Wird die Brücke
  ausgeschaltet oder ein anderer Ausgang bearbeitet, ist die Karte wieder normal.
- **Schutzmechanismen**: Beim Ausschalten, beim Schließen der App oder bei einem Fehler geht die Windows-Ausgabe zurück
  an den Kopfhörer. Nach einem Fehler versucht es einmal erneut. War es an, startet es beim nächsten Start wieder; ist
  der Kopfhörer nicht mehr da, wird die Windows-Ausgabe vom Kabel weg verlegt. Wählen Sie von Hand eine andere Ausgabe,
  stoppt es.

**Gruppe Extras**

### Spektrumanalysator

Loopback-Aufnahme des Standardausgangs (oder des Kopfhörers mit echtem 7.1), nur solange die Karte aktiviert und das
Fenster auf dem Bildschirm ist. Ausgänge mit mehr als 2 Kanälen werden wie bei einem Downmix auf zwei zusammengefasst
(Center und Surround-Kanäle mit −3 dB, LFE weggelassen). FFT mit 4096 Samples und Hann-Fenster, Bänder von 1/6 Oktave
von 20 Hz bis 20 kHz, alle 33 ms aktualisiert, Skala von −84 bis −6 dBFS. Die Balken steigen schnell und fallen mit
etwa 36 dB/s; Spitzen werden etwa 1 s gehalten. Ein Watchdog prüft die Aufnahme alle 2 s und startet sie neu, wenn
Windows sie beendet hat, der Standardausgang gewechselt hat oder 10 s lang keine Daten ankamen.

### Gehörschutz

Standardmäßig an. Läuft im Hintergrund, solange die App läuft, auch bei geschlossenem Fenster. Alle 0.25 s:

1. Nimmt es das Spektrum aus der Loopback-Aufnahme und berechnet seinen A-bewerteten Pegel (IEC 61672) in dBFS.
2. Schätzt es den Pegel am Ohr: **dB(A) ≈ Ihre Kopfhörer bei 100 % + A-bewerteter Pegel in dBFS + Windows-Lautstärke in
   dB**. Die Lautstärke wird alle 2 s gelesen; ist der Ausgang stummgeschaltet oder gibt es keinen Lautstärkewert, wird
   nichts aufsummiert.
3. Summiert es die Dosis nach der Empfehlung für sicheres Hören von WHO / ITU-T H.870: 80 dB(A) für 40 Stunden pro Woche
   sind 100 %, mit einem Halbierungsparameter von 3 dB (je +3 dB halbieren die Zeit).

Die Woche ist die Summe der letzten 7 Tage. Mit **Bei 100 % warnen** erscheint die Warnung höchstens einmal am Tag.
**Ihre Kopfhörer bei 100 % Lautstärke** reicht von 85 bis 125 dB (Standard 100). Der Verlauf (Dosis und Sekunden pro
Tag, letzte fünf Wochen) wird in `hearing.json` gespeichert; Audio wird nie gespeichert. **Verlauf löschen** leert ihn.

### Mikrofon

Bearbeitet einen Aufnahmeeingang mit einem eigenen `Device:`-Abschnitt in `lamekeq.txt`. Equalizer APO muss auf diesem
Mikrofon aktiviert sein (Reiter Aufnahmegeräte der Geräteauswahl); andernfalls weist die Karte darauf hin. Es wirkt auf
jedes Programm, das davon aufnimmt.

| Bedienelement | Was es schreibt | Bereich / Standard |
|---|---|---|
| Trittschallfilter | `Filter: ON HPQ Fc 80 Hz Q 0.707` | ja / nein, Standard ja |
| Sprachverständlichkeit | Glocke bei 250 Hz mit −3 × Wert dB und Glocke bei 3.5 kHz mit +5 × Wert dB, beide Q 1 | 0 – 100 %, Standard 50 % |
| Noise-Gate | Plugin: Schwelle von −65 bis −35 dBFS, Expansion 1:4, höchstens −40 dB | 0 – 100 % (0 = aus), Standard 40 % |
| Verstärkung | Plugin: 0 bis +12 dB in den Limiter bei −1 dBFS | 0 dB |

Das Noise-Gate misst die Spitze mit 1 ms Attack und 50 ms Release, bleibt nach dem letzten Signal 80 ms offen, öffnet in
2 ms und schließt in 120 ms. Der Limiter des Plugins ist beim Mikrofon immer an. Ohne das Plugin wirken Trittschallfilter
und Sprach-EQ, nicht aber Noise-Gate und Verstärkung.

### Mixer

Listet die Audiositzungen am Standardausgang auf (Systemklänge eingeschlossen) und schreibt ihre Lautstärke (0 bis 100)
und Stummschaltung direkt in Windows. Wird alle 1.5 s aktualisiert, solange das Fenster auf dem Bildschirm ist.

### Automatischer Modus pro App

Alle 1.5 s betrachtet es das Programm im Vordergrund und die Programme mit einer aktiven Audiositzung am
Standardausgang. Die Regel des Programms im Vordergrund hat Vorrang; sonst die erste Regel, deren Programm gerade
abspielt. Ihr Modus wird auf das aktive Profil des Standardausgangs angewendet, und wenn die Regel nicht mehr gilt,
kehrt der vorherige Modus zurück. Ändern Sie den Modus von Hand, während eine Regel aktiv ist, hat Ihre Wahl Vorrang.
Namen werden ohne „.exe“ und ohne Beachtung der Groß-/Kleinschreibung verglichen.

### Tastenkürzel

Globale Tastenkürzel, mit `RegisterHotKey` an einem verborgenen Fenster registriert, sodass sie auch bei geschlossenem
Fenster funktionieren. Jedes braucht mindestens eine Zusatztaste (Strg, Alt, Umschalt oder Win). Verwendet ein anderes
Programm die Kombination bereits, wird sie als ungültig markiert.

| Aktion | Standard |
|---|---|
| Effekte an / aus | Ctrl+Alt+E |
| Nächster Klangmodus | Ctrl+Alt+M |
| Nächstes Profil | Ctrl+Alt+P |
| Nächster Audioausgang | Ctrl+Alt+O |

Sie wirken auf den Standardausgang. Der Moduswechsel folgt der Reihenfolge Neutral, Musik, Film, Spiel, Sprache, Mein Klang (nur wenn etwas eingestellt ist), Eigene. „Nächster Audioausgang“ überspringt ausgeblendete Ausgänge.

### Regeln zwischen Funktionen

Funktionen mit derselben Aufgabe sind eine einzige Auswahl:

| Auswahl | Möglichkeiten |
|---|---|
| Klangmodus | Neutral, Musik, Film, Spiel, Sprache, Mein Klang oder Eigene |
| Karte Bass | Aus, Verstärkung (fest oder dynamisch) oder Psychoakustisch |
| Karte Pegel | Normal, Lautstärke+ oder Nachtmodus |
| Karte Raumklang | Aus, Crossfeed oder 3D |
| Ziel der Korrektur | Eine Zielkurve oder ein anderes Modell |

- Ein Modus schaltet seine Bassverstärkung nicht ein, wenn das Profil den psychoakustischen Bass nutzt.
- Im Modus Sprache wird die Dialogklarheit nicht angewendet (ihre Einstellung bleibt für die anderen Modi erhalten).
- Was sich addieren kann, steht auf der Karte: Bassverstärkung mit Vibration, Verstärkung zusätzlich zum Bass aus Mein Klang,
  Färbung über einer Nachbildung und in Neutral noch eingeschaltete Effekte. **Nur die Korrektur lassen** setzt Neutral und
  schaltet Bass, Höhenbrillanz, Dialogklarheit, Crossfeed und 3D aus; Ihre Bänder, die Balance und der Pegel bleiben.
- Ein Profil aus einer früheren Version mit beiden Basseffekten oder mit Lautstärke+ und Nachtmodus wird unverändert angewendet,
  bis Sie eines wählen.

---

## 5. Profile und Geräte

- **Pro Ausgang**: Jeder Windows-Ausgang wird über die GUID seines Endpunkts erkannt und hat seine eigene Profilliste.
  Nur eines, das **aktive Profil**, wird in `lamekeq.txt` geschrieben. Ein Profilwechsel wirkt sofort.
- **Ausgänge ohne gespeichertes Profil**: Solange Sie an einem Ausgang nichts ändern, hat er keinen Abschnitt in
  `lamekeq.txt`, und Equalizer APO bekommt dafür nichts von Lamek EQ.
- **Effekte an** ausgeschaltet: Das Profil bleibt erhalten, aber sein Abschnitt wird nicht geschrieben.
- **+ Neu**, **Duplizieren** und **Löschen** (nur wenn mindestens ein weiteres Profil übrig bleibt) verwalten die Liste.
  Ein neues Profil beginnt flach, im Modus Eigene.

### Export und Import

**Exportieren…** speichert das Profil als `.lamekeq`: eingerücktes JSON mit Eigenschaftsnamen in camelCase und
Aufzählungswerten als Text, in einer Hülle:

```
{
  "format": "lamekeq-profile",
  "version": 1,
  "profile": { "name": "...", "mode": "Music", "bass": { ... }, "surround": { ... }, ... }
}
```

**Importieren…** akzeptiert `.lamekeq` und das ältere `.oaprofile` (Format `openaural-profile`), nimmt mehrere Dateien
auf einmal an, fügt sie dem gewählten Ausgang mit einer neuen ID hinzu und macht die letzte aktiv. Verweist das Profil
auf einen SOFA- oder HeSuVi-Kopf, den es auf diesem PC nicht gibt, wird dieser Verweis verworfen, und das 3D verwendet
das Kugelkopfmodell.

Die Anpassung an Ihre Ohren ist persönlich: Sie wird beim Exportieren nicht geschrieben und, falls eine Datei eine
enthält, beim Importieren verworfen.

### Reihenfolge und Sichtbarkeit der Ausgänge

Die Reihenfolge der seitlichen Liste ändern Sie durch Ziehen oder im Modus **Sortieren**; nie einsortierte Ausgänge
folgen danach, nach Namen. **Aus der Liste ausblenden** entfernt einen Ausgang aus der Liste, dem Menü im Infobereich
und dem Tastenkürzel für den nächsten Ausgang; seine Profile wirken weiterhin. Ein Doppelklick oder **Als
Windows-Ausgabe verwenden** macht ihn zum Standard (Rollen Konsole und Multimedia, wie „Als Standardgerät festlegen“ in
der Systemsteuerung Sound).

### Rückgängig und frühere Versionen

- **Rückgängig und Wiederholen**: bis zu 100 Schritte pro Ausgang, im Arbeitsspeicher, bis die App beendet wird. Änderungen am
  selben Teil des Profils mit weniger als 1.2 s Abstand sind ein Schritt. Ein Schritt betrifft nur die Profile, die er geändert
  hat.
- **Frühere Versionen**: liegen in `history.json`. Eine entsteht vor der ersten Änderung jeder Reihe (eine Reihe endet nach 10
  Minuten ohne Änderungen) und eine von jedem gelöschten Profil. Aufbewahrt werden alle der letzten 24 Stunden und die letzte
  jedes früheren Tages, bis zu 30 pro Profil und 200 insgesamt. Die Anpassung an Ihre Ohren ist nicht enthalten: Beim
  Zurückholen bleibt die vorhandene. Im Diagnosebericht stehen sie nicht.
- **Automatischer Modus pro App**: zählt nicht als Schritt. Endet die Regel, kommen Modus, Bass und Raumklang von vorher zurück.

---

## 6. Dateien, Einstellungen und Daten

### In Ihrem Benutzerordner: `%APPDATA%\LamekEQ`

| Datei oder Ordner | Inhalt |
|---|---|
| `settings.json` | Alle Einstellungen und Profile, auch die Anpassung an Ihre Ohren (Schwellen und Filter). Ist sie beschädigt, wird sie nach `settings.json.broken` kopiert, und die App startet mit Standardwerten. |
| `test-running` | Existiert nur, solange `lamekeq.txt` den Klang eines Tests enthält (Labor oder Vibrationstest). Wurde die App abrupt beendet, erkennt das der nächste Start, schreibt Ihr eigenes Profil wieder und löscht sie. |
| `hearing.json` | Verlauf des Gehörschutzes: Dosis und Sekunden pro Tag, fünf Wochen. |
| `history.json` | Frühere Versionen der Profile und gelöschte Profile, ohne die Anpassung an Ihre Ohren. |
| `autoeq-index.md`, `eq\` | AutoEQ-Index (7 Tage gültig) und heruntergeladene `ParametricEQ.txt`-Dateien. |
| `squig-index.json` | squig.link-Index (7 Tage gültig). |
| `downloads\` | Heruntergeladene Messungen und Zielkurven; werden wiederverwendet und sind offline verfügbar. |
| `hrtf\`, `hrir\` | Kopien importierter SOFA-Köpfe (kompaktes Format) und HeSuVi-Dateien. |
| `crash.log` | Unbehandelte Fehler, mit Datum und Uhrzeit. |

### Im Ordner von Equalizer APO: `<config>`

| Pfad | Inhalt |
|---|---|
| `config.txt` | Hauptdatei von Equalizer APO. Lamek EQ fügt nur seinen Kommentar und seine `Include:`-Zeile hinzu und macht auf Ihren Wunsch die von HeSuVi zum Kommentar. |
| `config.txt.antes-de-lamekeq` | Kopie der Demo-Konfiguration, nur wenn sie beim Verbinden darin stand. |
| `LamekEQ\lamekeq.txt` | Was Lamek EQ erzeugt. Nicht bearbeiten: Sie wird beim Speichern überschrieben. |
| `LamekEQ\dev-xxxxxxxxxxxx\` | `mid_<fs>.wav` und `side_<fs>.wav` des 3D jedes Ausgangs. Werden gelöscht, wenn dieser Ausgang das 3D nicht mehr verwendet. |
| `LamekEQ\LamekEQDsp-<hash>.dll` | Plugin-Kopie, benannt nach den ersten 12 Ziffern ihres SHA-256, damit eine von der Audio-Engine geladene DLL nie überschrieben werden muss. Alte Kopien werden gelöscht, sobald sie frei sind. |

### In der Registrierung

| Schlüssel | Verwendung |
|---|---|
| `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, Wert `LamekEQ` | Mit Windows starten: `"<path>\LamekEQ.exe" --minimized`. |
| `HKLM\SOFTWARE\EqualizerAPO` | Nur gelesen: wo Equalizer APO liegt. |
| `HKLM\...\MMDevices\Audio\Render` und `Capture` | Nur gelesen: ob Equalizer APO auf jedem Gerät aktiviert ist. |
| `HKLM\...\Uninstall\{7E3A2C5B-4F1D-4C8E-9B2A-6D5E4F3C2B1A}_is1` | Nur gelesen: ob diese Kopie die installierte ist (für Updates). |

### Datenschutz

Was ins Internet geht:

- AutoEQ-Suchen: Downloads von `raw.githubusercontent.com` (das öffentliche AutoEQ-Repository).
- squig.link-Suchen: die Liste der Websites, der Index jeder Datenbank, die Messungen und die Zielkurven.
- Suche nach Updates: eine Anfrage an die öffentliche API von GitHub und, wenn Sie aktualisieren, der Download des
  Installationsprogramms.
- Jede Anfrage trägt Namen und Version der App als User-Agent (`LamekEQ/<version>`).

Was Ihren PC nie verlässt: das Audio, die Pegel des Gehörschutzes, Ihre Einstellungen und Profile sowie der
Diagnosebericht, der nur auf Ihrem Desktop gespeichert wird. Die Schaltflächen, die Webseiten öffnen (Equalizer APO,
VB-CABLE, die Website von Lamek EQ, Versionshinweise), verwenden Ihren Browser.

Die Anpassung an Ihre Ohren wird nur in `settings.json` gespeichert. Sie ist weder in exportierten Profilen noch im
Diagnosebericht enthalten. Solange sie eingeschaltet ist, stehen ihre Filter wie der übrige EQ auch in `lamekeq.txt`,
denn das ist es, was Equalizer APO anwendet.

---

## 7. Infobereich, Start mit Windows, Darstellung und Updates

### Infobereich

Das Symbol neben der Uhr hat ein Menü, das bei jedem Öffnen neu aufgebaut wird. Unter **Einstellungen → Menü im
Infobereich** wählen Sie seine Abschnitte: **Ausgabegeräte** (Klick macht eines zum Standard), **Profile** und
**Hörmodi** des Standardausgangs, **Effekte an** und **App stummschalten**. **Kompakt** setzt jede Liste in ein
Untermenü, dessen Titel die aktuelle Wahl zeigt. **Lamek EQ öffnen**, **Einstellungen…** und **Beenden** sind immer da.

Mit **Beim Schließen des Fensters bleibt Lamek EQ neben der Uhr** (standardmäßig an) blendet das Schließen das Fenster
nur aus; schalten Sie es aus, beendet das Schließen die App. In beiden Fällen bleibt Ihr Klang eingestellt. Es kann nur
eine Instanz laufen: Ein erneuter Start holt das Fenster in den Vordergrund.

### Mit Windows starten

Schreibt den Wert `LamekEQ` in den `Run`-Schlüssel des aktuellen Benutzers, mit dem Argument `--minimized`: Die App
startet im Infobereich, ohne das Fenster zu zeigen. Administratorrechte sind nicht nötig. Das Installationsprogramm
schreibt denselben Wert, wenn Sie diese Option anhaken, daher kann jeder der beiden ihn entfernen.

### Darstellung

- **Design**: Wie Windows, Dunkel, Hell oder Reines Schwarz (OLED). **Akzentfarbe**: acht Möglichkeiten, die von
  Windows eingeschlossen.
- **Ansicht**: **Karten** (freie Anordnung, nebeneinander) oder **Liste**. Die Liste zeigt die vier Gruppen
  (Anpassung, Extras, Klangtreue, Effekte) als Zeilen mit den Namen ihrer sichtbaren Karten; eine Gruppe ohne sichtbare
  Karten erscheint nicht. Ein Klick auf eine Gruppe öffnet sie und zeigt nur ihre Karten, in voller Breite und in der
  Reihenfolge des Benutzers; **← Gruppen** führt zurück zur Liste. Gruppen werden nicht einzeln auf- und zugeklappt:
  Beim Wechsel zur Liste und beim Start der App beginnt man immer bei der Gruppenliste, und das Öffnen einer Gruppe
  oder das Zurückgehen scrollt den Bereich nach oben. Die geöffnete Gruppe wird nicht gemerkt, und
  `collapsedGroups` wird immer leer geschrieben. Mit
  **Oberfläche anpassen** verschieben, verbreitern oder blenden Sie Karten aus; **Layout zurücksetzen** stellt die
  ursprüngliche Reihenfolge wieder her.
- **Kette** (`view` = `Chain`): Die Schritte sind Kopfhörer (Ihre Kopfhörer, Messung), Klang (Modus, Frequenzgang, Bass und
  zugeklappt Equalizer, Höhen, Dialog und Vibration), Raumklang und Pegel (Pegel, Loudness, Balance). Der Stand jedes Schritts
  stammt aus dem bearbeiteten Profil, und das Dreieck erscheint bei denselben Hinweisen wie auf den Karten. Der offene Schritt
  wird nicht gemerkt.
- **Verzeichnis** (`view` = `Index`): dieselben Schritte und die Werkzeuge, in einer Spalte. Bei Modus, Bass, Equalizer und Dialog
  öffnet sich der Frequenzgang mit, bei den Kopfhörern ihre Messung. Die Suche unterscheidet weder Groß- und Kleinschreibung noch
  Akzente und berücksichtigt auch die Namen dessen, was in den Karten steckt. Die offene Funktion wird nicht gemerkt.
- **Cockpit** (`view` = `Cockpit`) und **Nach Zonen** (`view` = `Zones`): die Karten der Schritte 1 bis 4 der Kette und die
  Werkzeuge. Modus, Frequenzgang, Analysator und Messung haben keine Kachel: Sie stehen oben oder bei den Kopfhörern. Die
  Grafiken von Kopfhörern, Bass und Equalizer stammen aus dem echten Frequenzgang ihrer Filter mit den Werten des Profils; die
  übrigen veranschaulichen den Effekt. Der Schalter holt die zuletzt verwendete Art zurück (Verstärkung oder psychoakustisch,
  Lautstärke+ oder Nacht, 3D oder Crossfeed); bewegt man den Hauptregler einer ausgeschalteten Funktion, schaltet sie sich ein,
  und beides zählt als ein einziger Rückgängig-Schritt. Bei echtem 7.1 hat Raumklang keinen Schalter. Nach Zonen bleiben
  Equalizer und Balance, die ebenfalls keinen haben, offen, auch wenn sie auf null zurückgehen. Was offen oder ausgewählt ist,
  wird nicht gemerkt.
- **Standardansicht und Auswahlmenü**: `ui.layout` und `view` enthalten die Ansicht, mit der die App startet, `hiddenViews` die
  Namen derer, die das Auswahlmenü nicht anbietet. Die Standardansicht wird immer angeboten. Eine Neuinstallation beginnt mit `Cockpit`; vorhandene Einstellungen behalten ihre Ansicht, ohne gespeicherte gilt `Cards`. Ein Wechsel im Auswahlmenü wird
  nicht gespeichert.
- **Abwärtskompatibilität**: Der Modus Mein Klang und alle Ansichten außer Karten und Liste werden in eigenen Feldern gespeichert (`tasteMode`,
  `view`), mit „Custom“ und „Cards“ in den bisherigen, damit eine Version vor 1.1.0 die Datei lesen kann.
- **Sprache**: Englisch, Spanisch, Französisch, Deutsch, Italienisch und Portugiesisch (Brasilien).
- Das Fenster wird per Software gezeichnet, um bei manchen Grafiktreibern leere weiße Fenster zu vermeiden. Die
  Umgebungsvariable `LAMEKEQ_GPU_RENDER=1` schaltet die GPU wieder ein.
- Der Name der App verlinkt auf ihre Website, in Ihrer Sprache.

### Updates

Unter **Einstellungen → Updates**:

1. Ist **Automatisch nach Updates suchen** an, fragt die App 20 s nach dem Start und danach alle 12 Stunden die
   öffentliche API von GitHub nach der neuesten Version im Repository des Projekts. Entwürfe und Vorabversionen werden
   ignoriert. **Jetzt suchen** fragt von Hand.
2. Gibt es eine neuere Version, erscheint oben im Bereich ein Hinweis. **Später** meldet diese Version nicht mehr (eine
   spätere wird wieder gemeldet).
3. **Jetzt aktualisieren** lädt das Installationsprogramm nur herunter, wenn seine Adresse zu den eigenen
   Release-Downloads des Projekts gehört, und zwar nach `%TEMP%\LamekEQ-update`. Es prüft, dass seine Größe mit der von
   GitHub veröffentlichten übereinstimmt und, falls GitHub seinen SHA-256 angibt, dass der Hash übereinstimmt;
   andernfalls löscht es die Datei und installiert nichts.
4. Es führt sie mit Administratorrechten und den Argumenten `/SILENT /SUPPRESSMSGBOXES /NORESTART /NOCANCEL /UPDATE=1`
   aus. Lamek EQ schließt sich (echtes 7.1 gibt den Ton vorher an Ihren Kopfhörer zurück), und das
   Installationsprogramm öffnet es am Ende wieder, als Ihr Benutzer.

Mit `/UPDATE=1` lädt oder installiert das Installationsprogramm weder Equalizer APO noch VB-CABLE oder HeSuVi und behält die bei der
Installation gewählten Optionen. Ihre Einstellungen in `%APPDATA%\LamekEQ` rührt es nicht an. Eine nicht installierte
Kopie (die ZIP-Version) öffnet nur die Download-Seite.

### Installationsprogramm

**Ordner.** Lamek EQ hat immer einen eigenen Ordner. Existiert der gewählte nicht, ist er leer, heißt er „Lamek EQ“ oder
enthält er bereits `LamekEQ.exe`, wird er unverändert verwendet; andernfalls (Desktop, Downloads, Stammverzeichnis eines
Laufwerks…) wird `\Lamek EQ` angehängt. Eine frühere Installation wird dort aktualisiert, wo sie ist.

**Extras.** Die Seite „Das volle Erlebnis“ erklärt, wozu jedes Programm dient, und lädt die angehakten von ihren
offiziellen Websites: Equalizer APO (standardmäßig angehakt), HeSuVi und VB-CABLE, die in dieser Reihenfolge installiert
werden, jedes mit seinem eigenen Installationsprogramm. Bei Equalizer APO und HeSuVi wird zusätzlich der SHA-256 geprüft.
Bereits installierte sind ausgegraut, und HeSuVi braucht Equalizer APO, weil seine Dateien in dessen Ordner liegen.

### Startassistent und Tour

**Wann er erscheint.** Beim Start prüft die App, ob `settings.json` existiert, bevor sie sie lädt, und speichert den
Zustand in `ui.welcomeDone`:

| Wert | Bedeutung |
|---|---|
| `false` | Neue Installation (es gab keine `settings.json`). Der Assistent öffnet sich beim Start über dem Hauptfenster, das auch dann angezeigt wird, wenn die App minimiert gestartet wurde. Er bleibt fällig, bis er beendet oder übersprungen wird. |
| `true` | Beendet oder übersprungen. Er öffnet sich nicht mehr von selbst. |
| fehlt | Einstellungen aus einer Version vor dem Assistenten (ein Update). Er öffnet sich nicht von selbst. |

Das Schließen des Assistentenfensters auf beliebige Weise (**Assistent überspringen**, Esc, das X, **Fertig**,
**Jetzt nicht**, **Tour starten**) schreibt `true`. **Einstellungen → Startassistent → Assistent öffnen** öffnet
ihn jederzeit erneut (ist er schon offen, wird er nach vorne geholt). In der Demo-Instanz und beim Erzeugen der
Screenshots für die Dokumentation öffnet er sich nicht.

**Seiten.** Hallo → Ihr Setup → Was für ein Nutzer sind Sie? → einer der beiden Zweige. **Zurück** gibt es auf jeder
Seite nach der Prüfung, **Assistent überspringen** auf allen.

**Ihr Setup.** Liest den Zustand von Equalizer APO und das Format der Ausgänge neu und zeigt eine Zeile pro Prüfung
mit ihrer Schaltfläche zur Behebung. Blockierende Prüfungen ändern nur die Meldung („Ohne das ist nichts zu hören…“):
**Weiter** wird nie deaktiviert, und **Erneut prüfen** liest alles neu. VB-CABLE und HeSuVi erscheinen als optional: Fehlen sie, steht dort, wozu sie dienen,
sie zählen aber nicht als Warnung.

| Prüfung | Bestanden, wenn | Schaltfläche | Blockierend |
|---|---|---|---|
| Equalizer APO | Es ist installiert. | Equalizer APO herunterladen | ja |
| Verbindung mit Lamek EQ (wenn Equalizer APO installiert ist) | `config.txt` bindet `lamekeq.txt` ein (siehe Abschnitt 2). | Mit Equalizer APO verbinden | ja |
| Ausgabe, die gerade spielt: *Name* (wenn Equalizer APO installiert ist) | Equalizer APO ist auf dem Standardausgang aktiviert. | Geräteauswahl öffnen | ja |
| Stereoformat | Der Standardausgang hat 2 Kanäle (oder sein Format ist unbekannt). | Soundeinstellungen öffnen | nein |
| Kein Audioausgang (statt der beiden vorigen) | Windows hat keinen aktiven Ausgang. | — | ja |
| HeSuVi eingeschaltet (nur in diesem Fall angezeigt) | HeSuVi ist in `config.txt` nicht aktiv. | HeSuVi ausschalten | nein |
| Lamek EQ DSP-Plugin | `LamekEQDsp.dll` liegt neben der App. | — | nein |

**Zweig „Ich weiß, was ich tue“.** Schalter für **Was Sie verwenden** (Kopfhörer, IEMs, vibrierende Kopfhörer,
Lautsprecher; standardmäßig nur Kopfhörer) und **Was Sie suchen** (standardmäßig die ersten drei). **Übernehmen** lässt
genau diese Karten sichtbar, blendet die anderen aus und speichert; es ändert keine Klangeinstellung. Danach kommt die
Seite mit den Ansichten und dann die Übersicht.

| Antwort | Sichtbare Karten |
|---|---|
| Immer | Klangmodus, Equalizer-Frequenzgang |
| Kopfhörerkorrektur, mit Kopfhörern oder IEMs | Ihre Kopfhörer, Messung und Zielkurve, Labor |
| Equalizer, Bass, Höhen und Lautstärke | Parametrischer Equalizer, Bass, Höhenbrillanz, Loudness-Ausgleich, Pegel, Dialogklarheit, Balance |
| Raumklang, mit Kopfhörern, IEMs oder vibrierenden Kopfhörern | Raumklang |
| Vibrierende Kopfhörer | Vibration |
| Mikrofonverarbeitung | Mikrofon |
| Gehörschutz | Gehörschutz |
| Werkzeuge | Spektrumanalysator, Mixer, Automatischer Modus pro App, Tastenkürzel |

Danach listet **Das bekommen Sie** die sichtbaren Karten nach Gruppe auf und erklärt, wo man sie ändert; von dort aus
**Fertig** oder **Tour starten**. **Zurück** führt zu den Fragen, und erneutes Übernehmen ersetzt die vorige
Auswahl.

**Zweig „Führen Sie mich“.** Eine einzige Wahl der Nutzung und eine der Ausrüstung (standardmäßig Kopfhörer) sowie ein
optionales Feld mit dem Kopfhörermodell. Jede Nutzung entspricht einem Klangmodus:

| Nutzung | Modus |
|---|---|
| Musik | Musik |
| Spiele | Spiel |
| Filme und Serien | Film |
| Sprache und Anrufe | Sprache |
| Von allem etwas | Neutral |

**Weiter**:

1. Wählt in der Seitenliste den Windows-Standardausgang aus und setzt diesen Modus darauf, als würde er auf seiner
   Karte gewählt (mit den Bass- und 3D-Werten, die der Modus kopiert).
2. Lässt nur Klangmodus, Bass, Loudness-Ausgleich und Gehörschutz sichtbar; dazu Ihre Kopfhörer, Raumklang
   und Labor außer bei Lautsprechern, Vibration bei vibrierenden Kopfhörern, Dialogklarheit und Mikrofon bei Sprache und
   Anrufe sowie Dialogklarheit bei Filme und Serien.
3. Wurde ein Modell eingegeben (und ist die Ausrüstung nicht Lautsprecher), setzt er es in die AutoEQ-Suche der Karte
   Ihre Kopfhörer. Es wird keine Korrektur angewendet: Das Ergebnis wird auf der Karte gewählt.

Danach kommt die Seite mit den Ansichten, und die letzte bietet **Tour starten** oder **Jetzt nicht** an.

**Ansichten.** In beiden Zweigen die sechs Ansichten mit ihren Skizzen: Ein Klick legt die Standardansicht fest, der
Schalter, ob die Ansicht im Auswahlmenü steht. Es sind dieselben Bedienelemente wie unter **Einstellungen → Ansichten der
Oberfläche**: Sie wirken und werden sofort gespeichert, **Assistent überspringen** macht sie also nicht rückgängig.

**Tour.** Eine Ebene über dem Hauptfenster dunkelt es ab, bis auf einen Ausschnitt mit einem Ring um den erklärten
Teil, und daneben eine Sprechblase (rechts oder links, wenn Platz ist, sonst darunter oder darüber, immer im Fenster;
sie wird bei Größenänderungen neu platziert). Vor dem Start klappt sie die Seitenleiste auf, verlässt **Oberfläche
anpassen** und zeigt das Fenster, falls es im Infobereich war. Schritte: der Kopf der Seitenleiste (Name, Hilfe,
Einstellungen), die Ausgangsliste, der Status der Engine, die Profilleiste, **Effekte an**, der Kartenbereich,
**Oberfläche anpassen** und, zentriert und ohne Ausschnitt, das Symbol im Infobereich. Schaltflächen **Weiter**
(**Fertig** im letzten Schritt), **Zurück** (ab dem zweiten) und **Tour überspringen** (außer im letzten);
Tastatur: Esc beendet sie, → oder Eingabe geht vor, ← zurück. Die Tour ändert keine Einstellung.

Alles, was der Assistent wählt, sind Startwerte: Ausgeblendete Karten bleiben unter **Oberfläche anpassen**, und der
Modus wird auf seiner Karte geändert.

---

## 8. Diagnose und Fehlerbehebung

### Die Hinweise der Karte Raumklang

Steht Raumklang nicht auf Aus, prüft die Karte den Ausgang, den Sie bearbeiten, und zeigt das erste gefundene Problem,
in dieser Reihenfolge:

| Hinweis | Bedingung | Was zu tun ist |
|---|---|---|
| „Die Effekte dieses Profils sind aus…“ | Beim Profil ist **Effekte an** ausgeschaltet. | Oben einschalten. |
| „Auf diesem Ausgang ist Equalizer APO nicht aktiviert…“ | Equalizer APO ist installiert, aber nicht unter den Effekten dieses Ausgangs. | **Geräteauswahl**, den Ausgang anhaken und neu starten. |
| „Windows hat diesen Ausgang auf 5.1 / 7.1 / mono eingestellt…“ | Das Mixformat des Ausgangs hat nicht 2 Kanäle. | Soundeinstellungen → der Ausgang → Konfigurieren → Stereo. Für 7.1-Spiele echtes 7.1 verwenden. |
| „Dieser Ausgang läuft mit … kHz…“ | 3D ist gewählt, und die Rate des Ausgangs ist keine der sechs unterstützten. | Soundeinstellungen → der Ausgang → Eigenschaften → Erweitert. |
| „Sie stellen einen Ausgang ein, über den Windows gerade nicht spielt…“ | Der bearbeitete Ausgang ist nicht der Standardausgang (außer echtes 7.1 läuft darauf). | Den Ausgang doppelklicken oder den mit **Standard** markierten einstellen. |

Die Formathinweise haben die Schaltfläche **Soundeinstellungen öffnen**. Das Format wird einmal pro Gerätewechsel bei
Windows abgefragt.

### Der Diagnosebericht

**Einstellungen → Diagnosebericht → Bericht erstellen** erstellt einen Text mit:

- der Version von Lamek EQ, ob es die installierte oder eine portable Kopie ist, Architektur, Windows-Version, Sprache,
  Design, aktuelle Ansicht und die, mit der sie startet;
- Equalizer APO: ob es installiert ist, seine Pfade, ob `config.txt` Lamek EQ einbindet, ob die alte OpenAural-Zeile
  übrig ist, ob `config.txt` weitere Einstellungen hat, ob die Verbindung fehlt, Größe und Datum von `lamekeq.txt`,
  welche Plugin-Kopien bereitgestellt sind, ob das Plugin neben der App liegt und ob HeSuVi eingeschaltet ist;
- dem Standardausgang, dem Zustand von echtem 7.1 (Kabel gefunden und seine Kanäle) und dem aktuellen Hinweis von
  Raumklang;
- jedem Ausgang (auch ausgeblendeten): Markierungen `[PLAYING]`, `[EDITING]` und `[hidden]`, die letzten Zeichen seiner
  GUID, sein Format (Kanäle und Hz), ob er Equalizer APO hat, und für das aktive Profil: Effekte, Modus, Bass, Bänder,
  AutoEQ, Raumklang mit seinen Werten, Vibration, Dialoge, Loudness und ob es das Plugin braucht;
- dem Zustand des Mikrofons;
- dem Inhalt von `lamekeq.txt` und `config.txt` (bis zu 400 Zeilen je Datei, Zeilen über 300 Zeichen gekürzt). Jeder
  Filter der Anpassung an Ihre Ohren wird durch `(hearing fit: left out)` ersetzt.

Vor dem Speichern wird der Pfad Ihres Benutzerordners durch `%USERPROFILE%` und Ihr Benutzername durch `<user>` ersetzt.
Er wird auf dem Desktop als `LamekEQ-diagnostico-YYYYMMDD-HHMM.txt` gespeichert (oder im Datenordner, wenn es keinen
Desktop gibt), in die Zwischenablage kopiert, und der Explorer zeigt ihn markiert an. Die App sendet ihn nirgendwohin:
Sie entscheiden, ob Sie ihn senden.

### „Ich höre keinen Unterschied“: Checkliste

1. **Equalizer APO auf diesem Ausgang aktiv.** Kein Kennzeichen **Kein APO** in der Liste. Im Bericht:
   `Equalizer APO: yes` beim Ausgang.
2. **Verbindung hergestellt.** Der Status der Audio-Engine lautet „Mit Equalizer APO verbunden.“. Im Bericht:
   `config.txt includes Lamek EQ: yes` und `Needs setup (button in the app): False`.
3. **Sie bearbeiten den Ausgang, der spielt.** Im Bericht trägt derselbe Ausgang `[PLAYING]` und `[EDITING]`.
4. **Effekte an.** Im Bericht: `effects on`. Ist das Profil aus, existiert sein Abschnitt in `lamekeq.txt` nicht.
5. **Der Abschnitt ist geschrieben.** Die `lamekeq.txt` im Bericht muss eine `Device:`-Zeile haben, deren GUID so endet
   wie die `id …` dieses Ausgangs, und der Status der App muss „Angewendet um“ mit einer aktuellen Uhrzeit zeigen.
6. **Stereoformat für Raumklang und Dialoge.** Im Bericht: `format: 2 ch`. Bei 6 oder 8 Kanälen werden Crossfeed, 3D
   und Dialogklarheit nicht angewendet.
7. **Unterstützte Rate für das 3D.** `format: … 44100 / 48000 / 88200 / 96000 / 176400 / 192000 Hz`. Bei jeder anderen
   Rate wird das 3D nicht angewendet (Crossfeed schon, mit den Koeffizienten für 48 kHz).
8. **Das 3D steht in der Datei.** Suchen Sie nach Zeilen `Convolution: dev-…/mid_….wav`. Läuft echtes 7.1 auf diesem
   Kopfhörer, fehlen sie absichtlich: Die Brücke übernimmt das 3D.
9. **Plugin vorhanden.** Für Lautstärke+, Nachtmodus, dynamischen und psychoakustischen Bass, Höhenbrillanz, Vibration
   und das Noise-Gate des Mikrofons: `next to the app: True` und eine `VSTPlugin:`-Zeile in `lamekeq.txt`.
10. **Nichts umgeht Equalizer APO.** Ein Programm im exklusiven Modus oder mit ASIO läuft nicht durch die gemeinsam
    genutzte Engine von Windows.
11. **Weitere Einstellungen in `config.txt`.** Meldet der Status, dass `config.txt` weitere Einstellungen hat, wirken
    diese auf jedem Ausgang zusätzlich zu Lamek EQ und können den Effekt überdecken oder verdoppeln. Für
    eingeschaltetes HeSuVi gibt es einen eigenen Hinweis mit **HeSuVi ausschalten**.
12. **Absichtlich dezente Unterschiede.** Ein Moduswechsel ändert nur den Modus-EQ sowie die Bass- und 3D-Werte. Das 3D
    gleicht seine tonale Färbung aus und passt seine Lautheit an den Klang ohne 3D an, und der Vorverstärker senkt den
    Pegel, wenn Sie Anhebungen hinzufügen. Zwischen Modi, mit dem Ausgang auf 5.1/7.1 oder bei einer nicht unterstützten
    Rate, läuft der Unterschied daher auf ein paar dB EQ hinaus.

Das Handbuch hat weitere Fälle unter [Fehlerbehebung](guide.de.md#16-fehlerbehebung). Erklärt nichts davon das Problem,
erstellen Sie den Bericht und senden Sie ihn mit Ihrer Frage.

---

## 9. Deinstallation

Das Deinstallationsprogramm führt `LamekEQ.exe --uninstall-apo` aus (verborgen, wartet auf das Ende), was:

- die `Include:`-Zeile von Lamek EQ, ihren Kommentar und jede Zeile des früheren Namens (OpenAural) aus `config.txt`
  entfernt und Ihre übrigen Zeilen unverändert lässt;
- den Ordner `config\LamekEQ` löscht (und den alten Ordner `config\OpenAural`, falls vorhanden). Hat die Audio-Engine
  noch eine Plugin-Kopie geladen, lässt sie sich eventuell erst nach einem Neustart löschen; ohne die `Include:`-Zeile
  wird sie nicht mehr angewendet;
- den Wert `LamekEQ` aus dem `Run`-Schlüssel löscht (Mit Windows starten).

Was auf dem PC bleibt:

- `%APPDATA%\LamekEQ`: Einstellungen, Profile, Caches, Verlauf des Gehörschutzes und importierte Köpfe. Löschen Sie den
  Ordner von Hand, wenn Sie möchten.
- `config.txt.antes-de-lamekeq`, falls sie angelegt wurde: die ursprüngliche Demo-Konfiguration von Equalizer APO.
- Equalizer APO und VB-CABLE, die ihre eigenen Deinstallationsprogramme haben.
- Exportierte Profile, Diagnoseberichte auf dem Desktop und nach `%TEMP%\LamekEQ-update` heruntergeladene
  Installationsprogramme.
