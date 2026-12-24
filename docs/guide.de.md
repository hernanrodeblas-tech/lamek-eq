# Lamek-EQ-Benutzerhandbuch

*Seit der ersten Klage*

[← Zurück zur README](../README.en.md) · [Guía en español](guia.md) · [English guide](guide.md)

Ein Rundgang durch die App, Karte für Karte. Die Screenshots erzeugt die App selbst (`tools\capture-media.ps1`), daher
entsprechen sie immer der aktuellen Version.

**Inhalt**

1. [Bevor Sie beginnen: Equalizer APO](#1-bevor-sie-beginnen-equalizer-apo)
2. [Das Fenster](#2-das-fenster)
3. [Ihre Kopfhörer korrigieren](#3-ihre-kopfhörer-korrigieren)
4. [Die Diagramme lesen](#4-die-diagramme-lesen)
5. [Klangmodi](#5-klangmodi)
6. [Parametrischer Equalizer](#6-parametrischer-equalizer)
7. [Bass](#7-bass)
8. [Raumklang: 3D und Crossfeed](#8-raumklang-3d-und-crossfeed)
9. [Lautstärke: Loudness, Lautstärke+ und Nachtmodus](#9-lautstärke-loudness-lautstärke-und-nachtmodus)
10. [Balance](#10-balance)
11. [Stimme: Dialoge und Mikrofon](#11-stimme-dialoge-und-mikrofon)
12. [Analysator und Gehörschutz](#12-analysator-und-gehörschutz)
13. [Automatisierung: Profile, Modus pro App, Tastenkürzel und Infobereich](#13-automatisierung)
14. [Die Oberfläche anpassen](#14-die-oberfläche-anpassen)
15. [Designs und Einstellungen](#15-designs-und-einstellungen)
16. [Fehlerbehebung](#16-fehlerbehebung)

---

## 1. Bevor Sie beginnen: Equalizer APO

Lamek EQ verarbeitet den Ton nicht selbst: Es erstellt die Konfiguration für **Equalizer APO**, eine kostenlose Engine,
die im Soundsystem von Windows arbeitet. Deshalb gibt es keine Latenz und kein virtuelles Gerät, und Ihr Klang bleibt
eingestellt, auch wenn die App geschlossen ist.

**Das Installationsprogramm von Lamek EQ erledigt das für Sie.** Auf seiner Seite „Das volle Erlebnis“ können Sie drei
kostenlose Programme anderer Autoren anhaken, die es von deren offiziellen Websites lädt:

- **Equalizer APO** (erforderlich): die Engine. Ohne sie öffnet sich Lamek EQ, ändert aber nichts an dem, was Sie hören.
- **VB-CABLE** (optional): ein virtueller 8-Kanal-Lautsprecher für [echtes 7.1](#echtes-71) in Spielen und Filmen.
- **HeSuVi** (optional): Dutzende weitere Köpfe und Räume für [3D](#kopf).

Lamek EQ wird immer in einem eigenen Ordner installiert: Wählen Sie den Desktop, legt es dort einen Ordner „Lamek EQ“
an. Mit dem Installationsprogramm geht es bei Schritt 2 weiter; wenn Sie das ZIP nutzen oder diese Seite übersprungen
haben, beginnen Sie mit Schritt 1:

1. Laden Sie [Equalizer APO](https://sourceforge.net/projects/equalizerapo/) herunter und installieren Sie es.
2. Am Ende öffnet sich sein **Configurator**. Haken Sie die Ausgänge an, auf denen Lamek EQ wirken soll (Kopfhörer,
   Lautsprecher…), und starten Sie neu.
   - Bei **Bluetooth**-Kopfhörern haken Sie beide Einträge an, falls es zwei gibt (Stereo und Freisprechen).
   - Wenn Sie später einen weiteren Ausgang hinzufügen, öffnen Sie ihn erneut aus Lamek EQ über **Geräteauswahl**.
3. Öffnen Sie Lamek EQ. Klicken Sie im Feld **Audio-Engine** (unten links) auf **Mit Equalizer APO verbinden** und
   bestätigen Sie die Administratorabfrage. Sie erscheint nur einmal.

Wenn alles bereit ist, zeigt das Feld **Mit Equalizer APO verbunden**.

## 2. Das Fenster

<img src="media/en/main-dark.png" alt="Hauptfenster" width="900">

- **Links, Audioausgänge**: alle Windows-Ausgänge mit einer Zusammenfassung ihres Profils. **Standard** markiert den
  Standardausgang von Windows; **Kein APO** warnt, dass Equalizer APO darauf nicht aktiviert ist (siehe
  [Fehlerbehebung](#16-fehlerbehebung)). **Ziehen** Sie die Ausgänge in Ihre Reihenfolge (das Menü im Infobereich folgt
  ihr), ein **Doppelklick** macht einen zum Windows-Ausgang, und ein **Rechtsklick** bietet dasselbe in einem Menü.
  Mit **Sortieren** verschieben Sie sie mit Pfeilen (⤒ setzt einen ganz nach oben) und **blenden** nicht genutzte mit
  dem Auge **aus**: Sie verschwinden aus der Liste, dem Infobereich und dem Tastenkürzel für den nächsten Ausgang.
  Klicken Sie danach auf **Fertig**; „Ausgeblendet: N“ bringt Sie zurück in diesen Modus.
- **Oben**: der Ausgang, den Sie bearbeiten, der Schalter **Effekte an** (die gesamte Verarbeitung dieses Ausgangs auf
  einmal) und **Oberfläche anpassen**.
- **Profil**: Jeder Ausgang kann mehrere benannte Profile haben. **+ Neu** erstellt ein leeres, **Duplizieren** kopiert
  das aktuelle, um Varianten auszuprobieren, und **Löschen** entfernt es. Das ausgewählte Profil ist das, was Sie hören.
  **Exportieren…** speichert es in einer `.lamekeq`-Datei (Kopie, anderer PC oder zum Teilen), **Importieren…** fügt
  es dem gewählten Ausgang hinzu.
- **Karten**: Jede Funktion ist eine Karte. Alles wirkt sofort; es gibt keine Speichern-Schaltfläche.
- **Hilfe**: Die Schaltfläche **?** oben öffnet diese Anleitung in der App, mit Inhaltsverzeichnis und Suche. Jede Karte
  hat außerdem ein kleines **?** in ihrer Ecke, das direkt die Erklärung dieser Funktion öffnet.

### Rückgängig und frühere Versionen

Die drei Symbole oben führen beim Ausgang, den Sie gerade einstellen, zurück:

- **Rückgängig** und **Wiederholen** (Strg+Z und Strg+Y): jede Änderung an einem Profil, Schritt für Schritt. Auch ein gerade
  gelöschtes Profil kommt so zurück. Das Ziehen eines Reglers zählt als ein Schritt. In einem Textfeld macht Strg+Z zuerst
  die Eingabe rückgängig.
- **Frühere Versionen**: Lamek EQ bewahrt das Profil so auf, wie es vor jeder Reihe von Änderungen war, auch über Tage hinweg,
  ebenso gelöschte Profile. **Anhören** probiert eine Version aus, ohne etwas zu speichern; **Zurückholen** stellt sie wieder
  her, und der bisherige Stand kommt in die Liste. **Diese Versionen vergessen** löscht alle für diesen Ausgang.

Was der automatische Modus nach App ändert, zählt nicht als Schritt.

## 3. Ihre Kopfhörer korrigieren

<img src="media/en/cards/Headphones-search-dark.png" alt="Kopfhörersuche" width="450">

Geben Sie Marke und Modell unter **Ihre Kopfhörer** ein und wählen Sie ein Ergebnis. Es gibt zwei Quellen:

- **AutoEQ**: fertige Korrekturen aus Labormessungen, etwa 8.800 Modelle. Die schnellste Option. Die Suche ignoriert
  Groß-/Kleinschreibung und Leerzeichen: „hd600“ findet „HD 600“.
- **squig.link**: über 40.000 Messungen von Testern, vor allem In-Ears. Lamek EQ berechnet eine Korrektur zur
  **Zielkurve**, die Sie aus 15 wählen: sieben für In-Ears und Ohrhörer (Harman IE 2019, Super 22, Crinacle Neutral
  2023…), vier für Messungen mit B&K 5128 (Diffusfeld, Harman MoA 2025, JM-1…) und vier für Over-Ear-Kopfhörer (Harman
  2015, KEMAR DF, Super OE, Sennheiser HD 600). Im Zweifel behalten Sie die vorgeschlagene. Außerdem bietet es:
  - **Mitteln** mit den Messungen anderer Tester desselben Modells, damit Sie weniger von einem einzelnen Exemplar
    abhängen.
  - **Jedes Ohr getrennt korrigieren**, mit eigenen Filtern und eigenem Pegel für jede Seite. Die Option erscheint bei
    einer einzelnen Messung und eingeschalteter Korrektur.

Der Schalter der Korrektur schaltet sie ein oder aus, ohne sie zu verlieren; **Entfernen** nimmt sie aus dem Profil.

### Labor

Die Karte **Labor** (Gruppe Klangtreue) vereint vier Werkzeuge, die Ihnen zuhören. Jedes öffnet sich mit **Öffnen** in
einem eigenen Fenster und arbeitet mit dem Ausgang, den Sie gerade einstellen. Ihr gespeichertes Profil ändert sich
erst, wenn Sie ein Ergebnis übernehmen, und nach dem Schließen des Fensters klingt alles wieder wie zuvor. Wenn Sie
echtes 7.1 auf diesen Kopfhörern nutzen, schalten Sie es zuerst aus.

**An Ihre Ohren anpassen.** Ein Test von etwa vier Minuten sucht den leisesten Ton, den jedes Ohr hört, und macht
daraus einen sanften EQ für Sie.

1. Wenden Sie zuerst die Korrektur Ihrer Kopfhörer an. Ohne sie kann der Test Ihre Ohren nicht von Ihren Kopfhörern
   unterscheiden.
2. Suchen Sie sich einen ruhigen Ort und setzen Sie die Kopfhörer richtig herum auf. Drücken Sie **Beispiel anhören**
   und stellen Sie die Windows-Lautstärke so ein, dass es leise, aber deutlich klingt. Danach lassen Sie sie
   unverändert: Ändert sie sich, wartet der Test, bis Sie sie zurückstellen.
3. Drücken Sie **Ich höre ihn** oder die Leertaste, sooft Sie einen Ton hören, und sei er noch so schwach. Raten Sie
   nicht: Manchmal spielt absichtlich nichts, um zu prüfen, ob das Ergebnis verlässlich ist.
4. Am Ende sehen Sie eine Kurve pro Ohr und den Unterschied zwischen beiden. Ist etwas schiefgegangen (Lautstärke zu
   hoch oder zu niedrig, zu viele Antworten bei Stille), sagt Ihnen ein Hinweis, wie Sie den Test wiederholen.
   **Stärke** bestimmt, wie viel angewendet wird, und **In diesem Profil nutzen** übernimmt es.

Eine fast flache Kurve ist eine gute Nachricht: Es gibt nichts auszugleichen. Auf der Karte können Sie die Anpassung
ausschalten, ihre Stärke ändern oder sie entfernen; wenn Sie die Korrektur Ihrer Kopfhörer ändern, wiederholen Sie den
Test.

**Dies ist kein medizinischer Test**: Wenn Sie etwas beunruhigt, wenden Sie sich an eine Fachperson für Hörgesundheit.
Die Anpassung ist privat: Sie bleibt auf Ihrem PC, ist nie Teil eines exportierten Profils und wird im Diagnosebericht
weggelassen.

**Klangfinder.** Findet mit Ihrer eigenen Musik, wie viel Bass, Stimme und Höhen Sie mögen.

1. Spielen Sie Musik ab, die Sie gut kennen, und klicken Sie auf **Starten**.
2. In jeder der 12 Runden hören Sie zwei Fassungen, „1“ und „2“, gleich laut. Sagen Sie, welche Ihnen lieber ist, oder dass
   Sie keinen Unterschied hören. Was sich ändert, wird nicht verraten, damit nur Ihr Ohr entscheidet.
3. Vergleichen Sie am Ende **Mit Ihrem Klang** und **Wie zuvor**. **In diesem Profil nutzen** übernimmt ihn in den Modus **Mein Klang**, wo
   Sie ihn von Hand weiter anpassen können.

**Blindvergleich.** Finden Sie heraus, welches von zwei Profilen Ihnen wirklich besser gefällt, ohne zu wissen,
welches gerade spielt. Sie können auch mit **Ohne Effekte** oder **Nur Kopfhörerkorrektur** vergleichen.

1. Spielen Sie Musik ab, die Sie gut kennen, wählen Sie die beiden aus und drücken Sie **Starten**. Lamek EQ gleicht
   ihre Lautstärke an, denn das Lautere wirkt immer besser.
2. Es gibt 10 Runden. In jeder verstecken sie sich zufällig hinter „1“ und „2“: Wechseln Sie, sooft Sie möchten
   (Tasten 1 und 2), und sagen Sie, sobald Sie beide gehört haben, welches Sie bevorzugen, oder **Kein Unterschied**.
3. Gibt es einen klaren Gewinner, können Sie ihn gleich dort aktivieren. **Kein klarer Gewinner** heißt, dass auch
   Raten dieses Ergebnis liefern könnte: Behalten Sie das einfachere.

**3D-Bühne.** Bewegen Sie einen Klang um Ihren Kopf und finden Sie den 3D-Kopf, der zu Ihren Ohren passt.

- Drücken Sie **Abspielen**, ziehen Sie den Lautsprecher auf dem Kreis und schließen Sie die Augen: Es sollte von
  draußen klingen, nicht in Ihrem Kopf. Mit **Ohne 3D (Vergleich)** hören Sie den Unterschied.
- **Rätsel: Woher kommt es?** spielt den Klang aus acht verborgenen Richtungen, und Sie zeigen auf jede davon. Es
  nennt Ihren mittleren Fehler und wie oft Sie vorn und hinten vertauscht haben, was oft vorkommt.
- Spielen Sie es mit mindestens zwei Köpfen: Der mit dem kleinsten Fehler und den wenigsten Vertauschungen erhält die
  Markierung **Ideal für Sie**. **„…“ in meinem Profil verwenden** übernimmt ihn in das 3D.

<table><tr>
<td><img src="media/en/lab-ear-dark.png" alt="Ergebnis der Anpassung an Ihre Ohren"></td>
<td><img src="media/en/lab-blind-dark.png" alt="Ergebnis eines Blindvergleichs"></td>
<td><img src="media/en/lab-stage-dark.png" alt="3D-Bühne"></td>
</tr></table>

### Wie ein anderes Modell klingen

Bei Kopfhörern aus **squig.link** bietet **Wie es klingen soll** zwei Wege, von denen Sie einen wählen:

- **Zielkurve**: eine neutrale Referenz mit mehr oder weniger Bass. Die übliche Wahl.
- **Anderes Modell**: Suchen Sie Kopfhörer, die Ihnen gefallen, und Lamek EQ gibt Ihren deren tonale Balance.

Jedes Ergebnis sagt, wie verlässlich es ist: **derselbe Tester** wie bei Ihren, gut vergleichbar; **anderer Tester**, ungefähr;
**andere Messart**, nur ein grober Anhalt. Wählen Sie möglichst das erste.

Nachgebildet wird nur die Balance zwischen Bass, Mitten und Höhen. Breite der Bühne, Details und Komfort hängen von der
Bauweise ab. Auch Bass, den Ihre Kopfhörer nicht wiedergeben können, entsteht so nicht. Färben Modus oder Effekte den Klang
zusätzlich, sagt das ein Hinweis, und **Nur die Korrektur lassen** schaltet sie aus.

## 4. Die Diagramme lesen

<img src="media/en/cards/EqGraph-dark.png" alt="Equalizer-Frequenzgang" width="900">

**Equalizer-Frequenzgang** zeigt, was Ihr EQ bewirkt: Die durchgezogene Linie ist die Summe (Korrektur, Anpassung an
Ihre Ohren, Modus, Bass und Bänder; der Mittelwert beider Ohren, wenn sie sich unterscheiden), die gestrichelte nur
die Kopfhörerkorrektur.

<img src="media/en/cards/Measurement-dark.png" alt="Messung und Zielkurve" width="900">

**Messung und Zielkurve** zeigt Ihre Kopfhörer unverändert (grau), wohin sie kommen sollten (gestrichelt) und das
Ergebnis mit Ihrem EQ (Akzentfarbe). Darunter steht die mittlere Abweichung vorher und nachher: Je niedriger, desto
näher an der Zielkurve.

## 5. Klangmodi

<img src="media/en/cards/Mode-dark.png" alt="Klangmodi" width="900">

| Modus | Wofür |
|---|---|
| **Neutral** | Ihre Kopfhörer so, wie die Korrektur sie lässt: ohne Bassanhebung, ohne 3D, ohne Färbung. |
| **Musik** | Etwas mehr Bass und Luft und eine sanfte, lautsprecherähnliche Bühne. |
| **Film** | Virtuelles 7.1 in einem Raum, Dialoge vorne verankert und klarer, Kino-Bass. |
| **Spiel** | Breites, fast trockenes virtuelles 7.1 zum Orten von Geräuschen, mehr Präsenz für Schritte und Signale. |
| **Sprache** | Podcasts, Anrufe und Videos: kein Dröhnen, Stimmen vorne, entschärfte Zischlaute. |
| **Mein Klang** | Ihre eigene Balance aus Bass, Stimmen und Höhen, von Hand oder mit dem Klangfinder des Labors. |
| **Eigene** | Ohne Modus-Ebene: nur Ihre eigenen Einstellungen. |

Die Wahl eines Modus stellt auch Bass und 3D ein, die Sie danach frei anpassen können.

<img src="media/en/gif/modes.gif" alt="Modi wechseln" width="600">

### Was nehme ich? Ähnliche Funktionen

| Ich möchte… | Nehmen Sie | Nicht dasselbe wie |
|---|---|---|
| neutral klingende Kopfhörer | **Ihre Kopfhörer** (Zielkurve) | Modus **Neutral**, der nichts korrigiert: Er fügt nur nichts hinzu. |
| dass sie wie andere klingen | **Ihre Kopfhörer** (anderes Modell) | Eine Zielkurve: Sie ist eine Referenz, kein bestimmtes Modell. |
| ausgleichen, was ich schlechter höre | **An Ihre Ohren anpassen** | **Klangfinder**: Er sucht, was gefällt, nicht, was Sie hören. |
| meinen Klang finden | **Klangfinder** und Modus **Mein Klang** | **Parametrischer Equalizer**, für Feinarbeit von Hand. |
| zwischen zwei Profilen entscheiden | **Blindvergleich** | **Klangfinder**: Er schafft einen neuen Klang. |
| mehr Bass | **Bass › Verstärkung** | **Vibration**, um ihn in vibrierenden Kopfhörern zu spüren. |
| Bass aus kleinen Kopfhörern | **Bass › Psychoakustisch** | **Verstärkung**: Sie verlangt mehr und kann verzerren. |
| mehr Lautstärke | **Pegel › Lautstärke+** | **Loudness-Ausgleich**, der Bass und Höhen bei geringer Lautstärke erhält. |
| nachts keinen Schreck | **Pegel › Nachtmodus** | **Gehörschutz**, der misst und warnt. |
| Dialoge verstehen | **Dialogklarheit** | Modus **Sprache**, für Podcasts und Anrufe: Er ändert den ganzen Klang. |
| Klang außerhalb des Kopfes | **Raumklang › 3D** | **Crossfeed**, das nur die Trennung zwischen den Ohren mildert. |

**Was sich stören würde, lässt sich nicht gleichzeitig einschalten.** Es gibt einen Modus, einen Basseffekt, eine
Pegeleinstellung, einen Raumklang und ein Ziel für die Korrektur. Was sich addieren darf, aber wissenswert ist (etwa
Bassverstärkung und Vibration), sagt die Karte selbst. Ein älteres Profil mit zwei eingeschalteten Effekten klingt wie
bisher und zeigt eine Schaltfläche, um nur einen zu behalten.

## 6. Parametrischer Equalizer

<img src="media/en/cards/ParametricEq-dark.png" alt="Parametrischer Equalizer" width="450">

Ihre eigenen Bänder, zusätzlich zur Korrektur: **+ Band hinzufügen**, dann Typ (Glocke, Tiefen-Shelf oder Höhen-Shelf),
Frequenz, Verstärkung und Q wählen (Breite: höher ist schmaler). Jedes Band hat seinen eigenen Schalter. Der
Vorverstärker passt sich selbst an, damit nie etwas übersteuert.

## 7. Bass

<table>
<tr>
<td><img src="media/en/cards/Bass-dark.png" alt="Bassverstärkung"></td>
<td><img src="media/en/cards/VirtualBass-dark.png" alt="Psychoakustischer Bass"></td>
</tr>
</table>

Die Karte **Bass** hat drei Stellungen: **Aus**, **Verstärkung** und **Psychoakustisch**. Beide Effekte erfüllen dieselbe
Aufgabe auf verschiedene Weise, daher wählen Sie einen.

- **Verstärkung**: hebt den Bass selbst an. Stärke (bis +15 dB) und Eckfrequenz (40–200 Hz). Mit **Dynamisch** hebt sie weniger an, wenn der
  Titel schon viel Bass hat: Dünne Songs gewinnen an Druck, basslastige dröhnen oder verzerren nicht.
- **Psychoakustisch**: fügt Obertöne des Tiefbasses hinzu. Das Ohr hört sie als den Bass selbst, daher klingt er
  tiefer, ohne dem Treiber mehr abzuverlangen. Nützlich bei geringer Lautstärke. Beginnen Sie mit 30 bis 60 %.

<img src="media/en/gif/bass.gif" alt="Das Diagramm folgt dem Bassregler" width="600">

<img src="media/en/cards/Exciter-dark.png" alt="Höhenbrillanz" width="450">

- **Höhenbrillanz**: dieselbe Idee für die Höhen. Sie fügt Obertöne oberhalb von **Höhen über** (2–8 kHz) hinzu: mehr
  Luft und Detail, ohne das Rauschen anzuheben, wie es ein EQ täte. Am deutlichsten bei dunkel klingenden Kopfhörern
  oder geringer Lautstärke; beginnen Sie mit 30–40 %.

### Psychoakustischer Bass im Detail

**Was er macht.** Er nimmt den Bass unterhalb von **Bass unter** (standardmäßig 80 Hz) und fügt seine **Obertöne**
hinzu: die doppelte und die dreifache Frequenz. Eine Bassdrum bei 40 Hz bekommt etwas 80 und 120 Hz dazu.

**Warum es funktioniert.** Das Ohr muss den Grundton nicht hören, um ihn wahrzunehmen: Wenn es die Obertöne hört,
„rekonstruiert“ es ihn (der Effekt des *fehlenden Grundtons*). So kann ein Lautsprecher, der 40 Hz nicht erreicht,
trotzdem den Eindruck dieser 40 Hz vermitteln.

**Wann Sie es merken.**

- Stark bei Laptop-Lautsprechern, kleinen Ohrhörern oder Kopfhörern ohne Tiefbass: Der Bass, den sie nicht wiedergeben
  konnten, wird hörbar.
- Wenig bei Kopfhörern, die schon guten Tiefbass haben (viele In-Ears und geschlossene Kopfhörer): Der echte Bass ist
  bereits da, und die Obertöne fügen nur etwas Präsenz und Knurren hinzu. Das ist bewusst dezent.
- Mehr bei geringer Lautstärke, weil das Ohr den Tiefbass zuerst verliert.

**Zum Anhören:** Stellen Sie die Stärke auf 100 % und die Frequenz auf etwa 100–120 Hz, wählen Sie einen Song mit
Tiefbass (Elektronik, Hip-Hop) bei geringer Lautstärke und schalten Sie die Karte ein und aus. Regeln Sie dann nach
Geschmack herunter: 30 bis 60 % reichen meist.

**Was er nicht macht:** Er hebt den Basspegel nicht an wie die Bassverstärkung, daher übersteuert er nicht und bringt
den Treiber nicht zum Verzerren. Es gilt entweder oder: Auf der Karte **Bass** wählen
Sie nur eines.

### Vibration (haptische Kopfhörer)

<table>
<tr>
<td><img src="media/en/cards/Haptic-dark.png" alt="Vibration"></td>
<td><img src="media/en/haptic-test-dark.png" alt="Vibrationstest"></td>
</tr>
</table>

Manche Kopfhörer, etwa der Skullcandy Crusher, haben haptische Treiber, die **mit dem Tiefbass vibrieren**. Ihr eigener
Regler wirkt weiterhin; Lamek EQ steuert das Signal, das sie bekommen.

- **Stärke**: wie stark es vibriert. Nur das Bassband, das die Vibration antreibt, wird angehoben (bis etwa +14 dB); der
  übrige Klang bleibt gleich.
- **Vibrationsbereich** (15–150 Hz): Im Diagramm ziehen Sie Anfang, **Spitze** und Ende. Am stärksten vibriert es an
  der Spitze und zu den Rändern hin immer weniger; außerhalb des Bereichs ändert sich kaum etwas. Die Kurve zeigt, was
  Lamek EQ tatsächlich macht. Mit der Tastatur: Die Pfeiltasten bewegen den gewählten Griffpunkt (Umschalt für große
  Schritte), Tab wählt einen anderen.
- **Zusätzliche Vibration**: für Musik mit wenig Tiefbass. Sie erzeugt ihn eine Oktave unter dem vorhandenen Bass,
  sodass die Kopfhörer auch damit vibrieren.
- **Nur Schläge**: Bei 0 % vibriert jeder Basston. Je höher, desto mehr beschränkt es sich auf Schläge (Kicks, Schüsse,
  Explosionen) und desto weniger auf lange Basstöne. Praktisch für Spiele und Actionfilme.
- **Dem Klangmodus folgen**: voll bei Film, Spiel und Eigene, 70 % bei Musik und Mein Klang, keine bei Sprache und Neutral. Schalten
  Sie es aus, um überall dieselbe Stärke zu behalten.

**Vibrationstest**: Drücken Sie auf der Karte **Vibrationstest…**.

1. Stellen Sie eine normale Lautstärke ein und drücken Sie **Ton abspielen**. Während er spielt, ist Lamek EQ auf
   diesem Kopfhörer pausiert, damit der EQ den Test nicht färbt.
2. Verschieben Sie die Frequenz von Hand oder drücken Sie **Sweep 15–150 Hz** (30 s).
3. Immer wenn es am stärksten vibriert, drücken Sie **Hier vibriert es!** oder die Leertaste.
4. Das Ergebnis zeigt den Bereich, in dem es vibriert, und wo am stärksten: von der tiefsten bis zur höchsten
   Markierung, mit der Spitze beim Median (mindestens eine Dritteloktave zu jeder Seite). **…–… Hz verwenden** überträgt
   ihn auf die Karte und schaltet die Vibration ein.

## 8. Raumklang: 3D und Crossfeed

<img src="media/en/cards/Surround-dark.png" alt="Raumklang" width="450">

Alles, was mit Kopfhörern verändert, **wo die Musik sitzt**, finden Sie auf der Karte **Raumklang**. Die Zeile **Jetzt
mit Effekt: …** zeigt, welche Programme in diesem Moment über diesen Ausgang spielen. Alles, was darüber spielt,
bekommt den Effekt, außer Programmen im exklusiven Modus oder mit ASIO.

Oben wählen Sie eine einzige Option, denn sie schließen sich gegenseitig aus:

- **Aus**: normales Stereo, links im linken Ohr und rechts im rechten. Mit Kopfhörern hört man den Klang „im Kopf“.
- **Crossfeed**: Jedes Ohr hört ein wenig vom anderen Kanal, leicht verzögert und ohne Höhen, wie bei Lautsprechern. Es
  fügt keinen Raum hinzu und lässt die Mitte unverändert. Weniger ermüdend bei sehr breiten Aufnahmen (alter Jazz und
  Rock). **Stärke** legt fest, wie viel auf die andere Seite gelangt.
- **3D**: virtuelle Lautsprecher vor Ihnen, in einem Raum. Das holt den Klang aus Ihrem Kopf. Die Optionen gliedern sich
  in drei Gruppen, in dieser Reihenfolge:

### Kopf

Das 3D muss wissen, wie Schall aus jeder Richtung Ihre Ohren erreicht (die **HRTF**: wie Kopf und Ohren einen Klang je
nach Herkunftsrichtung filtern).

Der Kopf wird in einer einzigen Auswahl gewählt: **Modell · KU 100 · SOFA · HeSuVi**. Es wird immer nur eine Quelle
verwendet: Eine andere zu wählen ersetzt die vorherige. Darunter zeigt die Karte, welche gerade verwendet wird, und
nur das Feld der gewählten.

- **Modell**: ein berechneter Kugelkopf. Neutral und ressourcenschonend.
- **KU 100**: ein **gemessener** Kunstkopf, der mit der App geliefert wird (SADIE II, University of York). Er klingt
  meist natürlicher und platziert den Klang besser vorne. Ohren sind verschieden: Probieren Sie beide aus und behalten
  Sie den, der die Lautsprecher am deutlichsten vor Sie und außerhalb Ihres Kopfes stellt.
- **SOFA**: ein anderer gemessener Kopf, aus öffentlichen Sammlungen (SADIE II, HUTUBS, ARI…) oder aus Ihrer eigenen
  Messung. Sein Feld enthält eine Liste der bereits importierten SOFA-Dateien und **SOFA importieren…**, um eine weitere
  hinzuzufügen. Eine große Datei kann beim ersten Mal eine Minute dauern; Lamek EQ behält eine kompakte Kopie, die
  danach sofort lädt.
- **HeSuVi**: eine **HeSuVi**-HRIR-Datei (eine WAV mit 7 oder 14 Kanälen). Sie ist nicht nur ein Kopf: Sie bringt ein
  komplettes 7.1-Lautsprecherset **mit seinem Raum** mit, aufgenommen von einem anderen Virtualisierer, in einem echten
  Raum gemessen oder an Ihrem eigenen Kopf gemessen (zum Beispiel mit Impulcifer). Sein Feld listet die importierten
  HeSuVi-Dateien und die eines installierten HeSuVi auf, mit **HeSuVi importieren…**, um eine weitere hinzuzufügen, und
  ein Hinweis erinnert daran, dass die Datei ihre eigenen Lautsprecher und ihren Raum mitbringt: Deshalb sind die
  Bühnenbreite und der Raum von Lamek EQ ausgeblendet. Lamek EQ liefert keine HeSuVi-Dateien mit (viele sind Aufnahmen
  kommerzieller Produkte): Verwenden Sie Ihre eigenen. Sie werden in den Einstellungsordner kopiert, sodass Sie das
  Original löschen können.

Wenn Sie **SOFA** oder **HeSuVi** wählen, wird die zuletzt importierte Datei verwendet (bei HeSuVi, wenn Sie noch keine
importiert haben, die erste des installierten HeSuVi). Gibt es keine, öffnet **SOFA** den Dateidialog, und bei
**HeSuVi** erklärt die Karte, wie Sie Dateien bekommen; bis dahin ändert sich nichts.

**HeSuVi-Dateien besorgen, Schritt für Schritt:**

1. Laden Sie **HeSuVi** (kostenlos) von [sourceforge.net/projects/hesuvi](https://sourceforge.net/projects/hesuvi/)
   herunter und installieren Sie es, oder haken Sie es im Installationsprogramm von Lamek EQ an. Sein Installer entpackt
   nur Dateien im Ordner von Equalizer APO (`config\HeSuVi`).
2. **Sie müssen HeSuVi nicht öffnen.** Wenn Sie es doch tun, schalten Sie seine Virtualisierung nicht ein: Sie käme zu
   der von Lamek EQ hinzu, und Sie würden das 3D doppelt hören. Ist sie eingeschaltet, weist Lamek EQ oben auf der
   Oberfläche darauf hin: Drücken Sie **HeSuVi ausschalten**. Seine Dateien bleiben hier verfügbar.
3. Drücken Sie unter **Kopf** auf **HeSuVi** (oder auf **Erneut prüfen**, wenn die Karte gerade die Installation
   erklärt): Die Liste enthält die Dateien des installierten HeSuVi. Wählen Sie eine aus, und sie ist sofort zu hören.
   (Wenn Ihre Dateien woanders liegen, verwenden Sie **HeSuVi importieren…**.)
4. Probieren Sie einige aus: Jede Datei ist ein anderer Virtualisierer oder Raum. Mit **5.1** oder **7.1** hören Sie ihr
   gesamtes Lautsprecherset. Um zurückzukehren, drücken Sie **Modell** oder **KU 100**.

Um zu einem eingebauten Kopf zurückzukehren, wählen Sie **Modell** oder **KU 100**. Ihre importierten SOFA- und
HeSuVi-Dateien bleiben für das nächste Mal in ihren Listen.

Sie wissen nicht, welchen Sie wählen sollen? Der Link **Probieren Sie es aus: Bewegen Sie einen Klang um sich herum
→** öffnet die 3D-Bühne aus dem [Labor](#labor), mit einem Rätsel, das Ihnen zeigt, mit welchem Kopf Sie Klänge am
besten orten.

### Virtuelle Lautsprecher

- **Stereo** verwendet nur die beiden vorderen Lautsprecher.
- **5.1** ergänzt einen **Center** (Stimmen) und zwei **hintere** Lautsprecher (Ambiente), gewonnen aus dem Stereosignal
  selbst.
- **7.1** teilt die hinteren in ein **seitliches** (±90°) und ein **hinteres** (±145°) Paar für etwas mehr Umhüllung.
- **Center-Kanal** und **Hintere Kanäle** legen fest, wie laut Stimmen und Ambiente sind.

Stereomusik hat nur zwei Kanäle: 5.1 und 7.1 verteilen sie auf mehr Lautsprecher, können aber keine Information
erfinden, deshalb unterscheiden sich 5.1 und 7.1 nur wenig; 7.1 kostet jedoch nichts extra, daher verwenden Film und
Spiel es standardmäßig (und ein 7.1, das Sie anderswo wählen, bleibt ebenfalls erhalten).

### Bühne und Raum

- **Bühnenbreite** öffnet oder verengt die vorderen Lautsprecher (von ±20° bis ±45°).
- **Raumtyp**: **Studio** (klein und trocken, Lautsprecher in 1,4 m), **Wohnzimmer** (Lautsprecher in 1,8 m) oder
  **Kino** (groß, Lautsprecher in 4 m, langer Nachhall).
- **Raum** legt fest, wie viel Reflexion und Hall Sie hören. Die Reflexionen enthalten keinen Bass, daher dröhnt der
  Tiefton weder, noch wird er dünn.

In jedem Fall gleicht Lamek EQ die Klangfarbe aus (das 3D fügt Raum hinzu, ohne die Balance von Bässen und Höhen zu
verändern) und passt den Pegel an, sodass es mit dem Effekt genauso laut klingt wie ohne.

### Echtes 7.1

Bei Stereomusik verteilen virtuelles 5.1 und 7.1 zwei Kanäle auf mehr Lautsprecher. Viele **Spiele und Filme** haben
aber **echten 5.1- oder 7.1-Ton**, jeder Effekt auf seinem eigenen Kanal. So nutzen Sie das:

Die Karte führt Sie: Sie hakt erledigte Schritte ab und erklärt den aktuellen im Detail.

1. Installieren Sie **VB-CABLE** (kostenlos, [vb-audio.com/Cable](https://vb-audio.com/Cable/)). Es erstellt einen virtuellen
   Lautsprecher namens **CABLE Input**. Haken Sie es im Installationsprogramm von Lamek EQ an oder gehen Sie von Hand
   vor: das ZIP für Windows herunterladen, vollständig entpacken, Rechtsklick auf `VBCABLE_Setup_x64` →
   **Als Administrator ausführen** → **Install Driver**, dann neu starten. Hat Windows danach keinen Ton, hat es CABLE
   Input als Ausgang gewählt: Wählen Sie wieder Ihren Kopfhörer.
2. Stellen Sie ihn auf 7.1: in der Windows-Soundsteuerung (**Soundeinstellungen öffnen** auf der Karte), Registerkarte
   **Wiedergabe**, **CABLE Input** → **Konfigurieren** → **7.1-Surround** → **Weiter** bis **Fertig stellen**. Klicken
   Sie auf der Karte auf **Erneut prüfen**.
3. Schalten Sie auf der Karte **Raumklang** Ihres Kopfhörers unter 3D **Echtes 7.1 mit diesem Kopfhörer** ein.

Lamek EQ macht **CABLE Input** zur Windows-Ausgabe, sodass Spiele ein 7.1-System sehen und ihre 8 Kanäle senden.
Lamek EQ setzt jeden Kanal auf seinen virtuellen Lautsprecher, mit dem gewählten Kopf und Raum (auch einer
HeSuVi-Datei), und spielt ihn auf Ihrem Kopfhörer ab, wo EQ, Bass, Vibration… weiterhin wirken.

- Kommt Stereo an (Musik), hören Sie das gewohnte 3D mit Ihrem virtuellen 5.1 oder 7.1; kommt echter Surround-Ton an,
  wechselt es von selbst. Der Status der Karte zeigt, was ankommt.
- Die Windows-Lautstärke (Tasten, Infobereich) funktioniert weiter: Lamek EQ gibt sie an Ihren Kopfhörer weiter, so
  klingt es so laut wie ohne echtes 7.1, und Loudness wirkt weiter.
- Es kommen etwa 80 ms Verzögerung hinzu: bei Filmen unmerklich, für die meisten Spiele in Ordnung.
- **Lamek EQ muss laufen.** Beim Ausschalten oder Schließen der App geht die Windows-Ausgabe zurück an den
  Kopfhörer; wurde die App abrupt beendet, behebt ein Neustart das. Wählen Sie von Hand eine andere Ausgabe, schaltet
  sich echtes 7.1 aus.

Solange echtes 7.1 auf dem Kopfhörer läuft, den Sie gerade einstellen, blendet die Karte aus, was nicht zählt: Die
Auswahl **Aus / Crossfeed / 3D** und das Crossfeed verschwinden, und ein Hinweis erklärt, dass die Brücke das 3D immer
mit dem Kopf, der Breite und dem Raum darunter macht. **Virtuelle Lautsprecher** bleibt sichtbar, mit einem Hinweis:
Mit echtem 7.1 gilt es nur für Stereo, das über das Kabel kommt (Musik); Spiele und Filme in 7.1 nutzen ihre echten
Kanäle.

## 9. Lautstärke: Loudness, Lautstärke+ und Nachtmodus

<table>
<tr>
<td><img src="media/en/cards/Loudness-dark.png" alt="Loudness-Ausgleich"></td>
<td><img src="media/en/cards/Boost-dark.png" alt="Lautstärke+"></td>
<td><img src="media/en/cards/Night-dark.png" alt="Nachtmodus"></td>
</tr>
</table>

- **Loudness-Ausgleich**: Bei geringer Lautstärke hört das Ohr weniger Bässe und Höhen. Lamek EQ folgt der
  Windows-Lautstärke und erhält sie. **Neutral bei Windows-Lautstärke** ist die Lautstärke, bei der sich nichts ändert
  (Ihre übliche Lautstärke); **Aktuelle Lautstärke verwenden** übernimmt dafür die Lautstärke, die gerade eingestellt ist.

Die Karte **Pegel** hat drei Stellungen, und Sie wählen eine, weil Lautstärke+ und Nachtmodus in verschiedene Richtungen
wirken:

- **Normal**: Der Pegel bleibt unverändert.
- **Lautstärke+**: bis zu +12 dB über den 100 % von Windows, mit einem Limiter, damit nichts verzerrt.
- **Nachtmodus**: gleicht die Lautstärke an. Explosionen leiser, Dialoge lauter: für Filme spät am Abend.

## 10. Balance

<img src="media/en/cards/Balance-dark.png" alt="Balance" width="450">

Für Kopfhörer, bei denen eine Seite lauter ist als die andere, oder wenn Ihre Ohren unterschiedlich hören. Die Balance
senkt die andere Seite ab und hebt nie etwas an, daher kann nichts übersteuern.

## 11. Stimme: Dialoge und Mikrofon

<table>
<tr>
<td><img src="media/en/cards/Dialogue-dark.png" alt="Dialogklarheit"></td>
<td><img src="media/en/cards/Microphone-dark.png" alt="Mikrofon"></td>
</tr>
</table>

- **Dialogklarheit**: In Filmen und Serien liegen die Dialoge in der Mitte. Diese Karte hebt das Sprachband in der Mitte
  an und senkt es im Umgebungsklang etwas ab. Das Anheben der Mitte verengt in diesem Band auch etwas das Stereobild,
  daher ist das Maximum moderat. Passt gut zum **Nachtmodus**. Im Modus **Sprache** pausiert sie, weil dieser Modus
  Stimmen schon nach vorne holt.
- **Mikrofon**: bearbeitet Ihr Mikrofon für jedes Programm, das davon aufnimmt (Discord, Teams, OBS…).
  1. Wählen Sie das Mikrofon und schalten Sie die Karte ein.
  2. Wenn sie warnt, dass Equalizer APO auf diesem Mikrofon nicht aktiviert ist, klicken Sie auf **Geräteauswahl öffnen**,
     haken Sie das Mikrofon im Reiter Aufnahmegeräte an und starten Sie neu.
  3. Passen Sie an:
     - **Trittschallfilter**: entfernt Rumpeln, Stöße gegen den Tisch und Plopplaute.
     - **Sprachverständlichkeit**: weniger dumpf, mehr Präsenz.
     - **Noise-Gate**: macht zwischen den Wörtern den Hintergrund still; erhöhen, wenn Lüfter oder Tastatur zu hören sind.
     - **Verstärkung**: für leise Mikrofone. Ein Limiter verhindert Übersteuern.

## 12. Analysator und Gehörschutz

<img src="media/en/cards/Analyzer-dark.png" alt="Spektrumanalysator" width="900">

**Spektrumanalysator**: zeigt, was der Standardausgang gerade wiedergibt, in Bändern von 1/6 Oktave, mit einer
Markierung der jüngsten Spitze. Er hört nur zu, solange das Fenster offen ist, und fügt dem Klang nichts hinzu.

<img src="media/en/cards/Hearing-dark.png" alt="Gehörschutz" width="450">

**Gehörschutz**: schätzt, wie laut Sie hören, und summiert es über die Woche, nach der WHO-Empfehlung für sicheres
Hören: 80 dB(A) für 40 Stunden pro Woche sind 100 %; je 3 dB mehr halbieren die Zeit.

- **Ihre Kopfhörer bei 100 % Lautstärke**: der Pegel, den sie mit einem Vollaussteuerungssignal erreichen. Wenn Sie ihn
  nicht kennen, lassen Sie 100 dB; Testberichte mit Messungen nennen ihn oft (oder die Empfindlichkeit in dB/mW). Je
  genauer er ist, desto besser die Schätzung.
- **Bei 100 % warnen** zeigt eine Benachrichtigung neben der Uhr, höchstens einmal am Tag.
- Der Gehörschutz läuft im Hintergrund, auch bei geschlossenem Fenster. Wenn Sie ihn nicht möchten, schalten Sie ihn
  aus. Es werden nur Tageswerte gespeichert, nie Audio; **Verlauf löschen** entfernt sie.

Es ist eine **Schätzung**, keine medizinische Messung: eine Hilfe, um zu bemerken, wann Sie zu laut oder zu lange hören.

## 13. Automatisierung

- **Profile pro Gerät**: Jeder Ausgang merkt sich sein Profil. Wechseln Sie von Kopfhörern zu Lautsprechern, und jeder
  klingt mit seinen eigenen Einstellungen, **auch bei geschlossenem Lamek EQ**.

<table>
<tr>
<td><img src="media/en/cards/AutoSwitch-dark.png" alt="Automatischer Modus pro App"></td>
<td><img src="media/en/cards/Hotkeys-dark.png" alt="Tastenkürzel"></td>
</tr>
</table>

- **Automatischer Modus pro App**: Fügen Sie Regeln Programm → Modus hinzu, z. B. `cs2` → Spiel oder `spotify` → Musik.
  - Das Programm im Vordergrund hat Vorrang, sonst das, das gerade abspielt.
  - Wird es geschlossen, kehrt Ihr vorheriger Modus zurück.
  - Wenn Sie den Modus von Hand ändern, wird Ihre Wahl respektiert.
- **Tastenkürzel**: funktionieren überall, auch bei geschlossenem Fenster.
  - Standard: Ctrl+Alt+E (Effekte), M (Modus), P (Profil) und O (Ausgang).
  - Um eines zu ändern, klicken Sie in sein Feld und drücken Sie die Kombination.
- **Infobereich** (neben der Uhr), per Rechtsklick können Sie:
  - den Standardausgang von Windows wechseln;
  - das Profil wechseln;
  - den Hörmodus wechseln;
  - die Effekte ein- oder ausschalten;
  - eine App stummschalten, die gerade abspielt.

  Unter **Einstellungen → Menü im Infobereich** wählen Sie, welche Abschnitte erscheinen (Öffnen, Einstellungen und
  Beenden sind immer da); mit **Kompakt** wird jede Liste zu einem Untermenü, das die aktuelle Wahl schon zeigt
  („Profil · Spiele ›“).
- **Mixer** (Karte): Lautstärke und Stummschaltung für jedes Programm, das über den Standardausgang spielt, mit seinem
  Symbol. Es ist dieselbe Lautstärke pro App wie im Mixer von Windows, griffbereit in Lamek EQ.

## 14. Die Oberfläche anpassen

<img src="media/en/gif/customize.gif" alt="Die Oberfläche anpassen" width="700">

Klicken Sie auf **Oberfläche anpassen**. Jede Karte zeigt Pfeile zum Verschieben, eine Schaltfläche zum Wechseln
zwischen voller Breite und halber Spalte und eine zum Ausblenden. **Layout zurücksetzen** stellt die ursprüngliche
Reihenfolge wieder her, und **Fertig** beendet die Anpassung.

Das **Auswahlmenü** neben **Oberfläche anpassen** wechselt die Ansicht. Alle zeigen dasselbe; wählen Sie die, die Ihnen am
besten liegt:

| Ansicht | Für wen sie passt |
|---|---|
| **Cockpit** | Jede Funktion mit Grafik, fast alles auf einem Bildschirm. |
| **Karten** | Alles im Blick, in der Reihenfolge, die Sie möchten. |
| **Nach Zonen** | Geordnete Karten; was ausgeschaltet ist, wird zugeklappt. |
| **Liste** | Vier zugeklappte Gruppen; Sie öffnen, was Sie brauchen. |
| **Kette** | Der Weg des Klangs, Schritt für Schritt. |
| **Verzeichnis** | Alles beim Namen, mit Suche. |

<img src="media/en/views-dark.png" alt="Die sechs Ansichten der Oberfläche" width="900">

Unter **Einstellungen → Ansichten der Oberfläche** legen Sie fest, mit welcher Ansicht Lamek EQ startet (**Standard**) und
welche das Auswahlmenü anbietet. Was Sie im Auswahlmenü wählen, gilt, bis Sie die App schließen; beim nächsten Mal startet
sie wieder mit der Standardansicht. Lassen Sie nur eine Ansicht übrig, verschwindet das Auswahlmenü. Bei einer Neuinstallation ist es das Cockpit; ein Update behält die bisherige Ansicht bei.

Die Liste zeigt die vier Gruppen, eine pro Zeile, mit den Namen der Karten, die sie enthalten: **Anpassung** (Modus,
Equalizer, Bass, Höhen, Loudness…), **Extras** (Spektrum, Gehörschutz, Mikrofon, Mixer, Automatisierung),
**Klangtreue** (Ihr Kopfhörer, seine Messung und das Labor) und **Effekte** (Vibration und 3D-Raum). Klicken Sie auf
eine Gruppe,
um sie zu öffnen: Sie sehen nur ihre Karten, in voller Breite und in Ihrer Reihenfolge; **← Gruppen** führt zurück zur
Liste. Wenn Sie zur Liste wechseln oder die App starten, sind die Gruppen immer zugeklappt.
Eine Gruppe, deren Karten alle ausgeblendet sind, erscheint nicht.

Die **Kette** ordnet die Oberfläche nach dem Weg des Klangs: **1 Kopfhörer → 2 Klang → 3 Raumklang → 4 Pegel**. Jeder Schritt
zeigt seinen aktuellen Stand und öffnet darunter seine Karten; ein Dreieck weist auf etwas hin, das Sie ansehen sollten, etwa
zwei Einstellungen, die sich addieren. Seltener Benötigtes bleibt unter **Weitere Einstellungen** zugeklappt, und die Werkzeuge
(Labor, Analysator, Mixer, Mikrofon und Automatik) stehen getrennt. Die Kette hat ihre eigene Reihenfolge: Dort können Sie
Karten nur ausblenden, nicht verschieben.

Das **Verzeichnis** führt alle Funktionen in einer Spalte auf, beim Namen und in der Reihenfolge der Kette. Der farbige Punkt
zeigt, welche gerade etwas tun, und rechts steht, was. Wählen Sie eine aus, öffnen sich daneben ihre Einstellungen, darunter das
Diagramm, das sie verändern. Die **Suche** findet auch, was in den Karten steckt: Bei „Crossfeed“ erscheint Raumklang. **Enter**
öffnet den ersten Treffer, **Esc** leert die Suche. Wie in der Kette lassen sich Karten hier ausblenden, aber nicht verschieben.

Das **Cockpit** und die Karten **Nach Zonen** folgen der Reihenfolge der Kette (Kopfhörer, Klang, Raumklang, Pegel) und
zeigen oben immer **Läuft gerade**: den Gesamtfrequenzgang Ihrer Einstellungen über der Musik, die in diesem Moment spielt.
**Musik in Echtzeit** schaltet die Balken ein oder aus.

Im **Cockpit** ist jede Funktion eine Kachel mit einer Grafik, die zeigt, was sie mit den aktuellen Werten bewirkt: farbig,
wenn sie eingeschaltet ist, sonst grau. Klicken Sie auf eine Kachel, erscheint darunter ihre wichtigste Einstellung mit dem
Schalter; sobald Sie den Regler bewegen, schaltet sie sich ein. **Weitere Einstellungen** öffnet die ganze Karte. Die
Klangmodi stehen über den Kacheln, die Werkzeuge darunter, die aktiven mit einem farbigen Punkt.

**Nach Zonen** zeigt die Karten von allem, was eingeschaltet ist, vollständig und mit ihrer Grafik am unteren Rand;
Ausgeschaltetes bleibt in einer Zeile mit seinem Schalter. Klicken Sie auf einen Namen, um die Einstellungen zu sehen, ohne
die Funktion einzuschalten, und noch einmal, um sie zuzuklappen. In beiden Ansichten lassen sich Karten ausblenden, aber
nicht verschieben.

## 15. Designs und Einstellungen

<img src="media/en/settings-dark.png" alt="Einstellungen" width="420">

Das Zahnrad neben dem App-Namen öffnet die **Einstellungen**:

- **Sprache**: Englisch, Spanisch, Französisch, Deutsch, Italienisch oder Portugiesisch (Brasilien).
- **Design**:
  - **Wie Windows** (Standard): hell, wenn Windows im hellen Modus ist, und reines Schwarz (OLED), wenn es dunkel ist,
    auch wenn sich das ändert, während die App offen ist.
  - **Dunkel** oder **Hell**.
  - **Reines Schwarz (OLED)**: spart Strom und vermeidet Leuchten auf OLED-Bildschirmen.
- **Akzentfarbe**: sieben Farben oder die **Windows-Akzentfarbe** (der Kreis mit dem Bildschirmsymbol).
- **Ansichten der Oberfläche**: mit welcher Lamek EQ startet und welche das Auswahlmenü oben im Fenster anbietet (siehe
  Abschnitt 14).
- Mit Windows starten und Lamek EQ beim Schließen des Fensters neben der Uhr behalten.

<img src="media/en/themes.png" alt="Designs" width="900">

**Updates.** Lamek EQ fragt beim Start und alle 12 Stunden bei GitHub nach, ob es eine neue Version gibt (von Ihnen
wird nichts gesendet; abschaltbar unter **Einstellungen → Updates**, wo es auch **Jetzt suchen** gibt). Wenn ja, erscheint
oben im Bereich ein Hinweis: **Jetzt aktualisieren** lädt das Installationsprogramm, prüft, dass es genau das
veröffentlichte ist, fragt Windows um Erlaubnis, installiert es mit Ihren bisherigen Optionen und Lamek EQ startet neu.
Profile und Einstellungen bleiben unberührt. **Später** meldet diese Version nicht mehr. Mit der ZIP-Version (nicht
installiert) heißt der Knopf **Herunterladen** und öffnet die Seite der Version.

### Startassistent und Tour

Wenn Sie Lamek EQ nach der Installation zum ersten Mal öffnen (noch ohne gespeicherte Einstellungen), öffnet sich der
**Startassistent**. Wenn Sie von einer älteren Version aktualisieren, erscheint er nicht von selbst, Sie können ihn aber
jederzeit öffnen.

1. **Hallo, ich bin Lamek.** Lamek stellt sich vor; drücken Sie **Starten**.
2. **Ihr Setup**: Er prüft, was nötig ist, damit etwas zu hören ist, jeder Punkt mit seiner Schaltfläche zur Behebung:
   - **Equalizer APO** installiert (**Equalizer APO herunterladen**).
   - **Verbindung mit Lamek EQ** (**Mit Equalizer APO verbinden**; einmalig, Windows fragt um Erlaubnis).
   - **Ausgabe, die gerade spielt**: Equalizer APO muss darauf aktiviert sein (**Geräteauswahl öffnen**, anhaken und neu
     starten).
   - **Stereoformat**: Crossfeed und 3D funktionieren nur in Stereo (**Soundeinstellungen öffnen**).
   - **Lamek EQ DSP-Plugin**: Ohne es bleiben dynamischer Bass, Lautstärke+, Nachtmodus und Vibration wirkungslos.
   - **VB-CABLE** und **HeSuVi**, als optional gekennzeichnet: wozu sie dienen, jeweils mit Download-Schaltfläche.

   **Erneut prüfen** wiederholt die Prüfung. Sie können auch dann **Weiter** drücken, wenn etwas fehlt.
3. **Was für ein Nutzer sind Sie?**
   - **Ich weiß, was ich tue**: Sie haken an, **was Sie verwenden** (Kopfhörer, IEMs, vibrierende Kopfhörer,
     Lautsprecher) und **was Sie suchen** (Kopfhörerkorrektur, Equalizer und Klang, Raumklang, Mikrofon, Gehörschutz,
     Werkzeuge). **Übernehmen** lässt nur die passenden Karten sichtbar. Danach wählen Sie, wie Sie die Oberfläche sehen
     möchten (siehe unten), und erhalten eine Übersicht dessen, was Sie haben werden, Gruppe für Gruppe, und wo Sie es
     ändern. Von dort aus **Fertig** oder **Tour starten**.
   - **Führen Sie mich**: Sie wählen, wofür Sie es hauptsächlich nutzen (**Musik**, **Spiele**, **Filme und Serien**,
     **Sprache und Anrufe** oder **Von allem etwas**), was angeschlossen ist und, wenn Sie möchten, das Modell Ihres
     Kopfhörers. Lamek EQ setzt den passenden Klangmodus (Musik, Spiel, Film, Sprache oder Neutral) auf die Ausgabe,
     die gerade spielt, lässt eine kurze Oberfläche mit dem Wesentlichen und sucht Ihr Modell in AutoEQ: Wählen Sie
     das Ergebnis auf der Karte **Ihre Kopfhörer**. Danach wählen Sie, wie Sie die Oberfläche sehen möchten, und der
     Assistent bietet die Tour an (**Tour starten** oder **Jetzt nicht**).

**Wie möchten Sie die Oberfläche sehen?** Diese Seite kommt auf beiden Wegen. Jede Ansicht hat ihre Skizze: Klicken Sie auf
die, die Ihnen am besten gefällt, damit Lamek EQ mit ihr startet, und schalten Sie die aus, die Sie nicht im Auswahlmenü
haben möchten. Ändern können Sie das später unter **Einstellungen → Ansichten der Oberfläche** (Abschnitt 14).

Die **Tour** dunkelt das Fenster bis auf den erklärten Teil ab und geht es Schritt für Schritt durch: den Kopf der
Seitenleiste (Name, Hilfe, Einstellungen), Ihre Ausgaben, die Engine (Equalizer APO), die Profile, **Effekte an**, die
Karten, **Oberfläche anpassen** und das Symbol im Infobereich. Verwenden Sie **Weiter**, **Zurück** oder **Tour
überspringen**; Esc beendet sie, und die Pfeiltasten gehen vor oder zurück.
Währenddessen füllt Lamek EQ den ganzen Bildschirm; danach hat das Fenster wieder seine Größe.

Ihre Auswahl legt nur den Ausgangspunkt fest: Ausgeblendete Karten bleiben unter **Oberfläche anpassen** verfügbar,
und alles lässt sich später ändern. Den Assistenten zu schließen oder **Assistent überspringen** zu drücken zählt als
erledigt, und er erscheint nicht mehr von selbst. Zum Wiederholen: **Einstellungen → Startassistent → Assistent
öffnen**.

## 16. Fehlerbehebung

**Ich höre keine Veränderung.**
- Prüfen Sie, ob der Ausgang das Kennzeichen **Kein APO** trägt. Falls ja, klicken Sie auf **Geräteauswahl**, haken Sie
  diesen Ausgang an und starten Sie neu.
- Prüfen Sie, ob **Effekte an** eingeschaltet und das Profil nicht leer ist. Der Modus **Neutral** ohne Korrektur ändert
  absichtlich nichts.

**Meine Bluetooth-Kopfhörer haben keine Effekte.**
Haken Sie im Configurator von Equalizer APO beide Einträge des Geräts an (Stereo und Freisprechen) und starten Sie neu.

**„Das Plugin Lamek EQ DSP liegt nicht neben der App“.**
Lautstärke+, Nachtmodus, dynamischer und psychoakustischer Bass, die Höhenbrillanz und das Mikrofon nutzen ein kleines
Plugin, das mit der App geliefert wird (`LamekEQDsp.dll`).
Wenn es fehlt, kopieren Sie den gesamten App-Ordner erneut.

**Das Fenster ist leer.**
Lamek EQ zeichnet bereits per Software, um das zu vermeiden. Wenn es trotzdem passiert, melden Sie es mit dem Modell
Ihrer Grafikkarte.

**Alles deinstallieren.**
Wenn Sie das Installationsprogramm verwendet haben, deinstallieren Sie Lamek EQ unter **Windows-Einstellungen → Apps**:
Dabei wird es auch von Equalizer APO gelöst. Bei der portablen Version löschen Sie ihren Ordner, den Ordner
`config\LamekEQ` im Ordner von Equalizer APO und die Zeile `Include:`, die Lamek EQ am Ende von `config\config.txt`
hinzugefügt hat. Ihre Einstellungen bleiben in `%APPDATA%\LamekEQ`. Equalizer APO, VB-CABLE und HeSuVi werden
getrennt deinstalliert.

**Raumklang (Crossfeed oder 3D) ändert nichts.**
Achten Sie auf den orangefarbenen Hinweis auf der Karte Raumklang: Er sagt, ob der Ausgang auf 5.1/7.1 steht (Raumklang wirkt nur
in Stereo), kein Equalizer APO hat, die Effekte des Profils aus sind oder Sie einen Ausgang einstellen, der gerade nicht
spielt. Gibt es keinen Hinweis und ist trotzdem nichts zu hören, erstellen Sie unter **Einstellungen → Diagnosebericht**
einen Bericht und senden ihn mit Ihrer Frage: Er wird auf dem Desktop gespeichert und in die Zwischenablage kopiert,
Ihr Benutzerordner ausgeblendet. Details stehen in der [technischen Referenz](technical.de.md).
