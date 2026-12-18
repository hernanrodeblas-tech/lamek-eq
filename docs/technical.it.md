# Riferimento tecnico di Lamek EQ

[Guida per l'utente](guide.it.md) · [English version](technical.md) · [Versión en español](tecnico.md)

Questo riferimento spiega cosa fa Lamek EQ al suo interno, cosa richiede dal tuo PC e come funziona ogni controllo. È
più tecnico della [guida per l'utente](guide.it.md): se vuoi un giro passo per passo con le schermate, inizia dalla
guida. Tutto ciò che trovi qui viene dal codice sorgente della versione attuale; i nomi dei controlli sono le etichette
italiane dell'app.

**Indice**

1. [Cos'è Lamek EQ e come funziona](#1-cosè-lamek-eq-e-come-funziona)
2. [Cosa ti serve](#2-cosa-ti-serve)
3. [La catena di elaborazione](#3-la-catena-di-elaborazione)
4. [Funzioni, scheda per scheda](#4-funzioni-scheda-per-scheda)
5. [Profili e dispositivi](#5-profili-e-dispositivi)
6. [File, impostazioni e dati](#6-file-impostazioni-e-dati)
7. [Area di notifica, avvio con Windows, aspetto e aggiornamenti](#7-area-di-notifica-avvio-con-windows-aspetto-e-aggiornamenti)
8. [Diagnosi e risoluzione dei problemi](#8-diagnosi-e-risoluzione-dei-problemi)
9. [Disinstallazione](#9-disinstallazione)

---

## 1. Cos'è Lamek EQ e come funziona

Lamek EQ è un'interfaccia e un generatore di configurazione per **Equalizer APO**, un motore audio gratuito che si
installa come effetto audio (APO) dentro il motore audio di Windows, uscita per uscita. Lamek EQ non sta nel percorso
dell'audio: trasforma le tue impostazioni in un file di testo nella sintassi di Equalizer APO, ed Equalizer APO lo
applica a tutto ciò che suona attraverso ciascuna uscita.

### Architettura

| Parte | Cosa fa |
|---|---|
| `LamekEQ.exe` (app WPF, .NET 8) | Mostra le impostazioni, le salva e scrive la configurazione di Equalizer APO. |
| Equalizer APO | Applica filtri, convoluzioni e il plugin dentro il motore audio di Windows, per ogni uscita. |
| `lamekeq.txt` | Il file che Lamek EQ genera, incluso dal `config.txt` di Equalizer APO. Una sezione `Device:` per uscita. |
| Risposte all'impulso `dev-*` | File WAV usati dal 3D, generati da Lamek EQ per ogni uscita e ogni frequenza di campionamento supportata. |
| `LamekEQDsp.dll` | Il plugin VST 2 di Lamek EQ, scritto in C, che Equalizer APO carica per gli effetti dinamici e il limitatore. |

Ogni volta che cambi qualcosa, l'app attende 450 ms senza altre modifiche, salva `settings.json` e riscrive
`lamekeq.txt` in modo atomico (file temporaneo, poi rinomina). Lo stato dell'app mostra «Applicato» con l'ora. Le
risposte all'impulso del 3D vengono rigenerate solo quando cambiano le impostazioni 3D di quell'uscita; le modifiche
all'EQ sono immediate.

### Cosa elabora l'app da sola

Lamek EQ tratta l'audio direttamente solo in tre casi, e nessuno di essi cambia ciò che senti tranne l'ultimo:

- **Analizzatore di spettro e protezione dell'udito**: ascoltano una copia del mix dell'uscita predefinita tramite
  l'acquisizione WASAPI *loopback*. Al suono non viene aggiunto nulla.
- **Test di vibrazione**: riproduce un tono sinusoidale sulle cuffie scelte.
- **7.1 reale**: acquisisce ciò che Windows invia a VB-CABLE, lo elabora in 3D e lo riproduce sulle tue cuffie. È
  l'unico caso in cui l'app si trova nel percorso dell'audio.

### Cosa continua a funzionare ad app chiusa

Tutto ciò che è scritto in `lamekeq.txt` viene applicato da Equalizer APO anche quando Lamek EQ non è in esecuzione:
correzione delle cuffie, bande, modalità, bassi, effetti del plugin, loudness, dialoghi, crossfeed, 3D, bilanciamento e
microfono.

Queste funzioni richiedono l'app in esecuzione (basta che sia nell'area di notifica): 7.1 reale, analizzatore,
protezione dell'udito, modalità automatica per app, scorciatoie da tastiera, menu dell'area di notifica, mixer e
controllo degli aggiornamenti. All'uscita, se il 7.1 reale era attivo, l'uscita di Windows torna alle tue cuffie e le
loro impostazioni 3D vengono riscritte in `lamekeq.txt`.

---

## 2. Cosa ti serve

### Equalizer APO installato e attivo su ogni uscita

Lamek EQ trova Equalizer APO nel Registro di sistema, in `HKLM\SOFTWARE\EqualizerAPO` (valori `InstallPath` e
`ConfigPath`). Se mancano, prova `C:\Program Files\EqualizerAPO` e la sua cartella `config`.

Installare Equalizer APO non basta: va attivato su ogni uscita con il suo **Selettore dispositivi**
(`DeviceSelector.exe` da Equalizer APO 1.4, `Configurator.exe` nelle versioni precedenti) e poi va riavviato il PC. Il
pulsante **Selettore dispositivi** dell'app lo apre con diritti di amministratore; quando si chiude, l'app si ricollega
all'elenco dei dispositivi di Windows e rilegge tutto.

Per sapere se un'uscita ha Equalizer APO, l'app legge gli effetti registrati del dispositivo in
`HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render\{GUID}\FxProperties` e controlla se uno di essi
è una classe COM servita da `EqualizerAPO.dll`. Se no, l'uscita riceve l'etichetta **Senza APO** e compare un avviso
con il pulsante **Apri selettore**. Per i microfoni viene controllato il ramo `Capture`.

La guida lo spiega passo per passo in [Prima di iniziare: Equalizer APO](guide.it.md#1-prima-di-iniziare-equalizer-apo).

### Il collegamento una tantum a Equalizer APO

La prima volta, il pulsante **Collega a Equalizer APO** fa due cose:

1. Aggiunge a `config\config.txt` una riga di commento e la riga `Include: <config folder>\LamekEQ\lamekeq.txt`. Se
   `config.txt` è ancora la configurazione dimostrativa che installa Equalizer APO (preamplificatore a −6 dB,
   `Include: example.txt` e un `GraphicEQ` piatto), viene salvato come `config.txt.antes-de-lamekeq` e sostituito. Se
   contiene impostazioni tue, vengono mantenute e si aggiunge solo l'include.
2. Concede all'utente attuale i diritti di modifica sulla cartella `config\LamekEQ`, e solo su quella. Poiché si trova
   dentro `Program Files`, di solito serve una richiesta UAC: l'app si riavvia da sola con privilegi elevati con
   `--setup-apo <config folder> <user SID>`.

Il collegamento è considerato pronto quando `config.txt` include il file, non resta nessun include del vecchio nome
dell'app (OpenAural) e la cartella è scrivibile. Se `config.txt` ha altre righe attive, lo stato avvisa che quelle
impostazioni si sommano a Lamek EQ su tutti i dispositivi.

### Formato dell'uscita

- **Spazio (crossfeed e 3D) e Chiarezza dei dialoghi** agiscono solo quando l'uscita trasporta **2 canali**: tutte le
  loro righe sono dentro `If: ... inputChannelCount == 2`. Un'uscita impostata su 5.1 o 7.1 in Windows non riceve
  questi effetti.
- **Frequenze di campionamento**: il 3D ha risposte all'impulso per 44.1, 48, 88.2, 96, 176.4 e 192 kHz. A qualsiasi
  altra frequenza il blocco 3D non viene applicato. Il crossfeed ha coefficienti esatti per 32, 44.1, 48, 88.2, 96,
  176.4, 192, 352.8 e 384 kHz; alle altre frequenze usa quelli di 48 kHz. Tutti gli altri filtri e il plugin funzionano
  a qualsiasi frequenza.
- **Modalità condivisa**: Equalizer APO lavora dentro il motore audio condiviso di Windows. I programmi che aprono
  l'uscita in modalità esclusiva o tramite ASIO lo scavalcano, e quindi scavalcano anche Lamek EQ.

### Il plugin DSP

Volume+, Modalità notte, bassi dinamici, bassi psicoacustici, Brillantezza degli acuti, Vibrazione e il gate e il
guadagno del microfono richiedono `LamekEQDsp.dll` accanto a `LamekEQ.exe`. Se manca, quelle schede mostrano «Il plugin
Lamek EQ DSP (LamekEQDsp.dll) non è accanto all'app, quindi questo non ha effetto», la riga `VSTPlugin` non viene
scritta e i bassi dinamici ripiegano sullo shelf fisso.

### VB-CABLE, solo per il 7.1 reale

Il 7.1 reale richiede VB-CABLE (gratuito, di VB-Audio). L'app cerca un'uscita il cui nome inizia con «CABLE Input» e
contiene «VB-Audio», e richiede che Windows la mixi con 6 canali o più: va impostata su 7.1 nelle impostazioni audio.
Il programma di installazione di Lamek EQ può scaricarlo e installarlo dal sito ufficiale se spunti l'opzione.

### Volume di Windows e sensibilità delle cuffie

La protezione dell'udito stima il livello all'orecchio a partire dal segnale digitale, dal volume di Windows
dell'uscita e da quanto forte suonano le tue cuffie con un segnale a fondo scala al 100 % del volume. Se quest'ultimo
valore è sbagliato, lo è anche la stima; il valore predefinito è 100 dB SPL.

### Internet

Si usa solo per cercare e scaricare correzioni (AutoEQ e squig.link) e per controllare gli aggiornamenti su GitHub.
Tutto il resto funziona offline. Dettagli in [Privacy](#privacy).

---

## 3. La catena di elaborazione

Per ogni uscita con un profilo attivo e i suoi effetti accesi, `lamekeq.txt` ha una sezione che inizia con `Device:` e
il GUID del dispositivo (in minuscolo e in maiuscolo). Equalizer APO esegue le righe in ordine, quindi questo è l'ordine
reale di elaborazione:

| Passo | Cosa | Dove |
|---|---|---|
| 1 | `Preamp`: preamplificatore automatico anti-saturazione | Equalizer APO |
| 2 | Correzione delle cuffie (AutoEQ o squig.link), per orecchio quando è per orecchio, con il guadagno di ciascun canale (bilanciamento) | Equalizer APO |
| 3 | Le tue bande parametriche | Equalizer APO |
| 4 | EQ della modalità audio | Equalizer APO |
| 5 | Shelf fisso dei bassi (quando i bassi non sono dinamici) | Equalizer APO |
| 6 | `LoudnessCorrection`: compensazione loudness | Equalizer APO |
| 7 | Chiarezza dei dialoghi (mid/side, solo stereo) | Equalizer APO |
| 8 | Crossfeed (mid/side, solo stereo) o 3D (convoluzione mid/side, solo stereo e frequenze supportate) | Equalizer APO |
| 9 | Plugin: gate, bassi psicoacustici, bassi dinamici, vibrazione, brillantezza degli acuti, modalità notte e Volume+, limitatore | `LamekEQDsp.dll` |

Dopo tutte le uscite viene la sezione del microfono, se è attivo, e alla fine `Device: all`, così tutto ciò che segue
in `config.txt` torna ad applicarsi a tutti i dispositivi.

### Esempio semplificato

Un'uscita con una correzione AutoEQ, modalità Musica, 3D e il plugin. I valori del preamplificatore e dei filtri di
correzione sono esempi; le righe della modalità Musica e dei bassi sono quelle che genera quella modalità.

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

I commenti che l'app scrive nel file sono in spagnolo. Come leggerlo:

1. `Preamp` è il preamplificatore automatico (vedi sotto).
2. Le righe `Filter:` sono biquad del secondo ordine: `PK` campana, `LSC` shelf bassi, `HSC` shelf acuti, con
   frequenza, guadagno e Q. Prima la correzione, poi le tue bande, poi la modalità (qui l'`HSC` a 9 kHz di Musica) e
   per ultimo lo shelf dei bassi.
3. Il blocco 3D trasforma L/R in mid/side con `Copy` (L diventa L+R e R diventa L−R), applica a ciascun segnale la
   convoluzione con la sua risposta all'impulso e torna a L/R. C'è un `If`/`ElseIf` per ogni frequenza di
   campionamento; senza `Else`, qualsiasi altra frequenza o numero di canali non riceve nulla.
4. `VSTPlugin` carica la copia del plugin e gli passa le impostazioni in `ChunkData`: un testo come
   `Boost=0.500;Night=0.000;Bass=...` codificato in base64, con ogni valore tra 0 e 1.

### Il preamplificatore automatico

Lamek EQ calcola `Preamp` in modo che la catena non saturi mai, qualunque cosa aggiungi. Su una griglia di 48 punti per
ottava da 20 Hz a 20 kHz trova il guadagno massimo di:

- l'EQ completo di ciascun orecchio (correzione, bande, modalità, shelf dei bassi e guadagno del canale), calcolato a
  48 kHz;
- più il guadagno del 3D, preso come 2·max(|Mid|, |Side|) e mediato in potenza su ±1/12 di ottava perché non segua i
  picchi stretti delle riflessioni;
- più il rinforzo di Chiarezza dei dialoghi nella banda della voce.

Il risultato è `Preamp = −(max(0, peak) + 0.3 dB + harmonics)`, dove «harmonics» riserva 3 dB × intensità dei bassi
psicoacustici più 2 dB × intensità della brillantezza degli acuti. Viene arrotondato a 0.1 dB. Un profilo può anche
portare un guadagno extra (`extraPreampDb`, contano solo i valori negativi) che non ha un controllo nella finestra. La
riga `Preamp:` del file AutoEQ non viene usata: Lamek EQ ne prende solo i filtri.

Il preamplificatore viene passato anche al plugin (parametro `Pre`, fino a 30 dB), così i suoi rilevatori di livello
giudicano il livello originale del brano e non quello attenuato.

---

## 4. Funzioni, scheda per scheda

Nella vista a elenco, l'app raggruppa le schede in **Personalizzazione**, **Extra**, **Fedeltà** ed **Effetti**. Qui
sono descritte in quest'ordine: Personalizzazione, Fedeltà, Effetti ed Extra.

**Gruppo Personalizzazione**

### Modalità audio

Una modalità è un livello di EQ (la timbrica della modalità) applicato finché è attiva, più valori di bassi e 3D che
vengono copiati nel profilo quando la scegli e che puoi comunque regolare.

| Modalità | EQ della modalità | Bassi alla scelta | 3D alla scelta |
|---|---|---|---|
| Fedeltà | nessuno | spenti | spento |
| Musica | HSC 9 kHz +1 dB Q 0.7 | +3 dB, 100 Hz | stereo, ampiezza 35 %, sala 15 % |
| Cinema | PK 300 Hz −1 dB Q 0.8; PK 2.5 kHz +2 dB Q 1 | +6 dB, 80 Hz | 7.1, ampiezza 65 %, sala 45 %, centrale 75 %, posteriori 65 % |
| Gioco | LSC 120 Hz −2.5 dB Q 0.7; PK 3.2 kHz +3 dB Q 0.9; HSC 8 kHz +1.5 dB Q 0.7 | spenti | 7.1, ampiezza 80 %, sala 12 %, centrale 40 %, posteriori 80 % |
| Voce | LSC 160 Hz −6 dB Q 0.7; PK 3 kHz +3 dB Q 1; PK 6.5 kHz −1.5 dB Q 2 | spenti | spento |
| Personalizzata | nessuno | invariati | invariato |

Cambiare modalità mantiene le tue scelte personali: bassi fissi o dinamici, la testa (HRTF), il tipo di sala e il 7.1
se l'avevi scelto. Una modalità con 3D, e anche Fedeltà, disattiva il crossfeed. La timbrica della modalità non è
modificabile; la vedi sommata nel grafico.

### Risposta dell'equalizzatore

Disegna la somma in dB della correzione, delle tue bande, dell'EQ della modalità e dello shelf dei bassi (curva
**Totale**), e la sola correzione (**Solo correzione cuffie**). Si calcola dai coefficienti dei biquad a 48 kHz, 12
punti per ottava. Non include 3D, crossfeed, dialoghi, loudness né gli effetti del plugin. Con una correzione per
orecchio mostra l'orecchio sinistro.

### Equalizzatore parametrico

Le tue bande, applicate dopo la correzione delle cuffie. Ogni banda è un biquad dell'«Audio EQ Cookbook» di RBJ, la
forma che Equalizer APO usa per `PK`, `LSC` e `HSC` con Q.

| Parametro | Intervallo |
|---|---|
| Tipo | Campana (`PK`), Shelf bassi (`LSC`), Shelf acuti (`HSC`) |
| Frequenza | 20 Hz – 20 kHz |
| Guadagno | da −24 a +24 dB |
| Q | 0.1 – 20 |

Una nuova banda parte come campana a 1 kHz, 0 dB, Q 1. Ogni banda si può disattivare senza eliminarla. **Svuota** le
rimuove tutte. Il preamplificatore si ricalcola automaticamente.

### Rinforzo bassi

Uno shelf bassi con Q 0.707.

| Parametro | Intervallo | Predefinito |
|---|---|---|
| Intensità | 0 – 15 dB | 6 dB |
| Fino a | 40 – 200 Hz | 90 Hz |
| Dinamico | sì / no | no |

- **Fisso**: un `Filter: ON LSC` in Equalizer APO.
- **Dinamico**: lo shelf passa nel plugin e il suo guadagno segue la musica. Un rilevatore prende il segnale centrale
  ((L+R)/2), lo filtra passa-basso (Q 0.707) alla stessa frequenza e ne misura il valore quadratico medio con una
  costante di tempo di 50 ms. Se i bassi rinforzati superassero −12 dBFS, il guadagno viene riportato verso quel tetto
  con un ginocchio morbido di 6 dB e un rapporto 4:1, mai sotto 0 dB (lo shelf non taglia mai). Attacco 30 ms, rilascio
  400 ms. Lo shelf è un filtro a variabili di stato (SVF trapezoidale) che accetta i cambi di coefficienti senza clic.

Senza il plugin, i bassi dinamici funzionano come lo shelf fisso.

### Bassi psicoacustici

Aggiunge armoniche dei bassi profondi perché l'orecchio percepisca la fondamentale anche quando il driver non la
riproduce. Richiede il plugin.

| Parametro | Intervallo | Predefinito |
|---|---|---|
| Intensità | 0 – 100 % | 50 % |
| Bassi sotto | 40 – 160 Hz | 100 Hz |

Elaborazione: segnale centrale (L+R)/2 → passa-basso Butterworth del 4º ordine alla frequenza scelta → raddrizzatore a
onda intera (|x|, che produce l'ottava e altre armoniche pari) → passa-alto Butterworth del 4º ordine alla stessa
frequenza → passa-basso del 2º ordine a 4 volte quella frequenza → guadagno 2 × intensità → sommato a entrambi i canali.

### Brillantezza degli acuti

Un exciter: genera armoniche degli acuti invece di alzare il livello degli acuti. Richiede il plugin.

| Parametro | Intervallo | Predefinito |
|---|---|---|
| Intensità | 0 – 100 % | 40 % |
| Acuti sopra | 2 – 8 kHz (passi di 100 Hz) | 4 kHz |

Elaborazione, per canale per mantenere l'immagine stereo: passa-alto Butterworth del 4º ordine alla frequenza scelta →
raddrizzatore a onda intera → passa-alto del 4º ordine a 1.4 volte quella frequenza (tiene fuori i prodotti bassi del
raddrizzatore) → passa-basso del 2º ordine a 18 kHz → guadagno 1.5 × intensità → sommato al segnale.

### Compensazione loudness

Usa il comando `LoudnessCorrection` di Equalizer APO stesso, che segue il volume di Windows di quell'uscita: sotto il
volume di riferimento mantiene bassi e acuti mentre i medi scendono, seguendo le curve isofoniche.

| Parametro | Intervallo | Predefinito |
|---|---|---|
| Neutro con il volume di Windows a | da −40 a 0 dB (passi di 1 dB) | il volume attuale la prima volta che si attiva |
| Intensità | 0 – 100 % | 50 % |

Riga generata:
`LoudnessCorrection: State 1 ReferenceLevel <reference> ReferenceOffset 0 Attenuation <strength>`.
**Usa il volume attuale** copia come riferimento il volume di Windows di quell'uscita, in dB.

### Volume+

Da 0 a 12 dB di guadagno (6 dB di default) dentro il plugin, prima del suo limitatore. Può suonare più forte del 100 %
di Windows senza superare −1 dBFS. Richiede il plugin.

### Modalità notte

Un livellatore dentro il plugin. Richiede il plugin.

- Rilevatore: valore quadratico medio a un polo con costante di tempo di 30 ms, con il preamplificatore risommato per
  misurare il livello originale.
- Compressione sopra −24 dBFS con un ginocchio morbido di 12 dB e un rapporto di 1 + 4 × intensità (da 1:1 a 5:1).
- Guadagno di compensazione di 10 × intensità dB che alza i passaggi deboli; si attenua tra −50 e −60 dBFS perché il
  rumore di fondo non venga alzato.
- Attacco 10 ms, rilascio 250 ms. L'uscita passa per il limitatore.

### Chiarezza dei dialoghi

Elaborata in Equalizer APO, solo con 2 canali. Converte in mid/side, applica una campana a 2.5 kHz con Q 0.6 di
+6 × intensità dB al centro (mid) e di −2 × intensità dB ai lati (side), e torna a L/R. Intensità da 0 a 100 %,
predefinita 50 %. Alzare il centro restringe anche l'immagine in quella banda: un suono tutto da un lato filtra verso
l'altro lato a circa −12 dB al 50 %. Il rinforzo del centro è incluso nel calcolo del preamplificatore.

### Bilanciamento

Da −6 a +6 dB. Un valore positivo abbassa il canale sinistro e uno negativo il destro; nessun canale viene mai alzato.
Con il bilanciamento o una correzione per orecchio, la sezione del dispositivo usa `Channel: L` e `Channel: R` con un
proprio `Preamp` (in Equalizer APO i preamplificatori di un canale si sommano a quello globale) e poi `Channel: all` per
i filtri comuni.

**Gruppo Fedeltà**

### Le tue cuffie (AutoEQ e squig.link)

Due fonti, scelte con il selettore **AutoEQ | squig.link**:

- **AutoEQ**: l'app scarica l'indice `results/INDEX.md` del repository pubblico di AutoEQ (GitHub) e lo conserva per 7
  giorni. La ricerca ignora maiuscole e accenti, richiede tutte le parole e, tra risultati simili, preferisce le fonti
  in quest'ordine: oratory1990, crinacle, Rtings, Innerfidelity, Headphone.com Legacy. Scegliere un modello scarica il
  suo file `ParametricEQ.txt` e ne usa i filtri.
- **squig.link**: l'app legge l'elenco dei siti di squig.link e il `phone_book.json` di ogni database (timeout di 15 s
  per database), esclude i recensori che hanno rinunciato alla ricerca tra siti e conserva l'indice per 7 giorni.
  Scegliere una misura la scarica insieme alla **Curva target** e calcola una correzione propria.

Curve target disponibili per squig.link: Harman IE 2019 e Super 22 (IEM e auricolari), Diffuse Field (B&K 5128) e
Harman 2015 (circumaurali).

L'adattamento di squig.link (`EqOptimizer`):

- Campiona misura e target su una griglia di 1/24 d'ottava, smussa la misura (di più negli acuti) e allinea i livelli
  tra 300 Hz e 3 kHz.
- Pesa l'errore: peso pieno da 30 Hz a 6 kHz, decrescente fino a 16 kHz e nullo sopra.
- Limita ciò che la correzione chiede a +8 dB di rinforzo e −15 dB di taglio.
- Colloca uno shelf bassi (105 Hz) e uno shelf acuti (10 kHz), poi fino a 8 campane sullo scarto residuo maggiore, con
  Q tra 0.4 e 6, affinando tutto per discesa coordinata. Si ferma quando l'errore pesato scende sotto 0.4 dB e scarta i
  filtri sotto 0.4 dB.

Altre opzioni con squig.link:

- **Fai la media con altre N misura/e**: usa la media normalizzata delle misure dello stesso modello fatte da altri
  recensori.
- **Correggi ogni orecchio separatamente** (solo con una misura singola): adatta separatamente i canali sinistro e
  destro e pareggia la loro differenza di livello nei medi abbassando il lato più forte.
- **Vedi misura** apre il grafico del recensore.

L'interruttore della scheda disattiva la correzione senza eliminarla; **Rimuovi** la elimina. Se il profilo ha ancora un
nome automatico («Profilo 1»), prende il nome delle cuffie.

### Misura e curva target

Compare solo quando la correzione ha una misura disponibile. Disegna la misura (**Misurata**), il **Target** e la misura
più l'intero EQ del profilo (**Con il tuo EQ**), allineati tra 300 Hz e 3 kHz. Sotto, indica lo scarto RMS pesato dal
target senza EQ e con il tuo EQ, con la stessa pesatura dell'adattamento. Con una correzione per orecchio disegna ogni
orecchio; il destro in un colore più chiaro.

**Gruppo Effetti**

### Vibrazione

Per cuffie con driver aptici, che vibrano con i bassi profondi. Rinforza la banda a cui reagiscono. Richiede il plugin.

| Parametro | Intervallo | Predefinito |
|---|---|---|
| Forza | 0 – 100 % (fino a circa +14 dB nella banda) | 50 % |
| Intervallo di vibrazione: inizio, picco, fine | 15 – 150 Hz (scala logaritmica) | 15 – 80 Hz, picco 48 Hz |
| Vibrazione extra | 0 – 100 % | 30 % |
| Solo colpi | 0 – 100 % | 0 % |
| Segui la modalità audio | sì / no | sì |

Elaborazione nel plugin, sul segnale centrale (L+R)/2:

- **Banda**: fino a 9 filtri passa-banda del 2º ordine distribuiti su scala logaritmica tra inizio e picco e tra picco e
  fine (circa due per ottava), con peso 1 sul picco e 0.2 ai bordi, con Q tra 1.4 e 4 a seconda della spaziatura. La
  loro somma è normalizzata a guadagno unitario sul picco e **sommata** al segnale, quindi nessuna frequenza viene mai
  tagliata. Un intervallo più stretto del 5 % è una sola campana con Q 2.
- **Vibrazione extra**: prende l'ottava sopra il picco (passa-banda a 2× picco, Q 1), usa un flip-flop con isteresi per
  generare un'onda a metà della sua frequenza, la smussa con un passa-basso del 4º ordine a 1.3× picco e la somma.
- **Solo colpi**: confronta la potenza a breve termine (30 ms) e a lungo termine (400 ms) e lascia passare la vibrazione
  sugli attacchi; una nota bassa tenuta smette di vibrare.
- **Limitatore proprio**: il segnale di vibrazione aggiunto non supera mai 0.35 del fondo scala (circa −9 dBFS), con
  attacco di 1 ms e rilascio di 150 ms. Poi passa per il limitatore principale.
- **Segui la modalità audio**: moltiplica la forza per 1 in Cinema, Gioco e Personalizzata, per 0.7 in Musica e per 0 in
  Voce e Fedeltà.

Il **Test di vibrazione…** riproduce un tono sinusoidale da 15 a 150 Hz su quelle cuffie, a mano o come sweep di 30 s,
mentre segni dove vibrano di più. Mentre il tono suona, l'app scrive quel dispositivo con gli effetti disattivati perché
l'EQ non modelli il test; le tue impostazioni salvate non cambiano e, se chiudi l'app con il test aperto, la
configurazione normale viene riscritta all'uscita.

### Spazio

Una sola scelta: **Spento**, **Crossfeed** o **3D**. Entrambi modellano l'immagine stereo e non si combinano mai:
attivarne uno disattiva l'altro, e se un profilo li aveva entrambi viene scritto solo il 3D. Entrambi richiedono
un'uscita a 2 canali. Mentre il 7.1 reale suona sulle cuffie in modifica, questa scelta è nascosta (vedi «7.1 reale»
più sotto). La guida ne parla in [Spazio: 3D e crossfeed](guide.it.md#8-spazio-3d-e-crossfeed).

#### Crossfeed

Ogni orecchio riceve parte del canale opposto, filtrato passa-basso e leggermente in ritardo, come con i diffusori. È
costruito in mid/side perché i suoni centrati mantengano il loro timbro esatto:

- Percorso incrociato X = g / (1 + s/ωc), un passa-basso del 1º ordine con frequenza di taglio a 700 Hz. Il suo ritardo
  di gruppo di circa 0.2 ms fa da ritardo interaurale.
- Con L' = L + X·R e R' = R + X·L normalizzati dal guadagno del centro (1 + X), il mid resta intatto e il side passa
  per (1 − X)/(1 + X): uno shelf bassi del 1º ordine che restringe l'immagine solo nei bassi.
- Il filtro è scritto come `Filter: ON IIR Order 1 Coefficients b0 b1 1 a1`, tramite la trasformata bilineare con
  prewarping alla frequenza di taglio, per ogni frequenza di campionamento dell'elenco (vedi la sezione 2).

**Intensità** da 0 a 100 % (predefinita 50 %) porta il livello del percorso incrociato alle basse frequenze da −12 dB a
−4.5 dB (formula: −12 + 7.5 × intensità). La scheda mostra quel valore come «Miscela … dB».

#### 3D

Un virtualizzatore binaurale: altoparlanti virtuali in una sala, resi per ogni orecchio e applicati per convoluzione.

**Come si applica.** Poiché la disposizione degli altoparlanti è simmetrica, tutto si riduce a due risposte
all'impulso, *Mid* e *Side*: con M = L + R e S = L − R, orecchio sinistro = Mid∗M + Side∗S e orecchio destro =
Mid∗M − Side∗S. Questo equivale esattamente a convolvere ogni altoparlante virtuale con la propria coppia di risposte
della testa. Lamek EQ genera `mid_<fs>.wav` e `side_<fs>.wav` (WAV mono, float a 32 bit) per le sei frequenze
supportate, nella cartella `dev-<last 12 hex digits of the GUID>` di ogni uscita.

**Testa (HRTF).** Un selettore a segmenti **Modello · KU 100 · SOFA · HeSuVi**: una sola sorgente alla volta,
salvata nel profilo come un unico file di testa (sceglierne un'altra sostituisce la precedente). Sotto, la scheda mostra
la sorgente in uso e solo il riquadro di quella scelta; Modello e KU 100 non hanno riquadro.

- **Modello**: il modello di testa sferica di Brown e Duda (1998), raggio di 8.75 cm, velocità del suono 343 m/s.
  Ritardo interaurale alla Woodworth e un filtro di ombra della testa a un polo e uno zero, trasformato con la
  bilineare. Ritardi frazionari con una sinc finestrata.
- **KU 100**: la testa artificiale Neumann KU 100 misurata nel set SADIE II (soggetto D1, Università di York, licenza
  Apache 2.0). È distribuita accanto all'app come `Hrtf\sadie-ii-d1.oahrtf`.
- **SOFA**: file AES69 «SimpleFreeFieldHRIR» (SADIE II, HUTUBS, ARI, conversioni di CIPIC…), letti con PureHDF.
  **Importa SOFA…** tiene solo le direzioni entro ±15° dal piano orizzontale e salva una copia compatta (`.oahrtf`) in
  `%APPDATA%\LamekEQ\hrtf`; un file senza misure entro ±30° di elevazione viene rifiutato. Per ogni direzione si usa la
  misura più vicina (distanza sul cerchio massimo), ricampionata se serve (sinc con finestra di Hann, 32 passaggi per
  lo zero per lato). Il riquadro elenca le copie `.oahrtf` di quella cartella, dalla più recente (per data di modifica);
  sceglierne una la carica senza rileggere il SOFA originale.
- **HeSuVi**: un WAV HRIR di HeSuVi con 7 o 14 canali (interi a 16/24/32 bit o float a 32/64 bit), che contiene la
  risposta di ogni altoparlante di una disposizione 7.1 verso ciascun orecchio. Si legge al massimo 1 s. Ogni coppia
  viene resa simmetrica (media dell'altoparlante sinistro e del destro specchiato) e il centrale si prende con un
  guadagno di 2, perché HeSuVi lo divide. Quando lo si usa, il file viene copiato in `%APPDATA%\LamekEQ\hrir`. Il
  riquadro elenca prima queste copie (dalla più recente per data di modifica), poi i file di un HeSuVi installato
  (`config\HeSuVi\hrir`) non ancora copiati (stesso nome di file); **Importa HeSuVi…** apre la finestra in quella
  cartella, se esiste. Un file HeSuVi porta le sue posizioni e la sua sala, quindi **Ampiezza della scena** e la sala
  non si applicano e vengono nascoste, e il riquadro lo indica. Lamek EQ non include file HeSuVi.
- Premere **SOFA** o **HeSuVi** carica il primo file del suo elenco (il più recente; per HeSuVi, senza copie, il primo
  dell'HeSuVi installato). Con l'elenco vuoto si apre la finestra di importazione; se viene annullata, la testa non
  cambia. Caricare un file SOFA o HeSuVi mette Spazio su 3D. **Modello** e **KU 100** tornano alle teste integrate; le
  copie importate restano.

**Altoparlanti virtuali.**

| Disposizione | Altoparlanti |
|---|---|
| Stereo | coppia frontale a ±(20° + 25° × ampiezza), da 20° a 45° |
| 5.1 | frontali + centrale a 0° alimentato dal mid + posteriori a ±110° alimentati dal side, 12 ms in ritardo |
| 7.1 | frontali + centrale + laterali a ±90° (10 ms) + retro a ±145° (19 ms), ogni coppia −3 dB rispetto ai posteriori del 5.1 |

**Canale centrale (voci)** dà al centrale un guadagno di 0.6 × livello e **Canali posteriori (ambiente)** 0.8 × livello,
entrambi da 0 a 100 % (predefinito 50 %). I ritardi tengono separati gli altoparlanti derivati da quelli frontali.

**Scena e sala.** La sala è una scatola rettangolare con riflessioni precoci calcolate con il metodo delle sorgenti
immagine fino al 3º ordine (pareti più riflettenti di pavimento e soffitto) e una coda diffusa di rumore filtrato
passa-basso a 6 kHz con decadimento esponenziale, indipendente per ciascun orecchio. Riflessioni e coda passano per un
passa-alto Butterworth del 4º ordine a 150 Hz: la sala non porta bassi.

| Tipo di sala | Dimensioni | Altoparlanti a | Riverbero (RT60, sala 0 → 100 %) | Durata della risposta |
|---|---|---|---|---|
| Studio | 5 × 4.2 × 2.8 m | 1.4 m | 0.12 → 0.28 s | 0.30 s |
| Salotto | 5.5 × 6.5 × 2.8 m | 1.8 m | 0.18 → 0.50 s | 0.30 s |
| Cinema | 14 × 10 × 6 m | 4 m | 0.35 → 0.95 s | 0.70 s |

**Sala (riflessioni e riverbero)** da 0 a 100 % (predefinita 40 %) regola il livello di riflessioni e coda e l'RT60.
Con la sala a 0 le risposte durano 0.10 s e resta solo il suono diretto. **Ampiezza della scena** (predefinita 50 %)
sposta la coppia frontale.

**Compensazione di timbro e livello.** Dopo aver generato le risposte, un filtro a fase minima inverte la loro
colorazione smussata a frazioni d'ottava (limitata a −12…+9 dB e mantenuta costante fuori da 30 Hz – 16 kHz), così il
3D aggiunge spazio senza cambiare l'equilibrio tonale; le increspature strette vengono lasciate di proposito. Poi il
livello viene pareggiato per energia tra 200 Hz e 4 kHz per sorgenti centrate e panoramicate, così attivare il 3D non
suona più forte che averlo spento.

#### 7.1 reale

Per giochi e film con vero 5.1 o 7.1. Windows invia l'audio a «CABLE Input» di VB-CABLE, impostato su 7.1; Lamek EQ lo
acquisisce, colloca ogni canale in 3D e lo riproduce sulle cuffie di quella scheda. Richiede l'app in esecuzione.

- **Acquisizione**: loopback WASAPI sul cavo con un buffer di 30 ms, a polling, con la risoluzione del timer di Windows
  a 1 ms mentre è attivo.
- **Elaborazione**: blocchi di 256 campioni e convoluzione FFT a partizioni uniformi (overlap-save, FFT a 512 punti).
  Due rami lavorano in parallelo: il normale 3D stereo sulla coppia frontale e un ramo discreto in cui ogni canale suona
  dal proprio altoparlante virtuale (frontali all'ampiezza scelta, laterali a ±90°, retro a ±145°, i surround di una
  sorgente 5.1 a ±110° e il centrale). Finché i canali extra portano suono (sopra circa −100 dBFS) suona il ramo
  discreto; dopo 2 s di silenzio su di essi si torna a quello stereo, con una dissolvenza incrociata di 0.2 s. L'LFE
  passa per un passa-basso del 4º ordine a 120 Hz, a −6 dB, allineato con il centrale, verso entrambe le orecchie.
- **Uscita**: WASAPI in modalità condivisa verso le cuffie con 30 ms di latenza. Poiché ogni dispositivo va con il
  proprio clock, il lettore ricampiona con interpolazione cubica (Catmull-Rom) a un rapporto che corregge la deriva, al
  massimo ±0.3 %. Il ritardo totale che mostra la scheda è una stima, circa 80 ms.
- **Volume**: VB-CABLE non applica un proprio volume, quindi il cavo parte dal volume delle cuffie e ogni cambio di
  volume o di muto sul cavo viene copiato sulle cuffie.
- **Impostazioni**: usa le impostazioni 3D (testa, sala, ampiezza…) del profilo attivo di quelle cuffie, qualunque sia
  la loro scelta in Spazio. Mentre è attivo, il 3D e il crossfeed di quelle cuffie restano fuori da `lamekeq.txt` (il
  3D lo fa il ponte); il loro EQ, i bassi, la vibrazione e il resto restano in Equalizer APO. L'analizzatore e la
  protezione dell'udito ascoltano le cuffie, non il cavo.
- **La scheda mentre è attivo**: quando il ponte suona sulle cuffie in modifica, la scheda Spazio nasconde la scelta
  Spento / Crossfeed / 3D, la sua descrizione e il riquadro del crossfeed, perché non contano, e mostra sempre le
  opzioni 3D (testa, altoparlanti, scena e sala) con una nota che il ponte fa il 3D con queste. **Altoparlanti
  virtuali** resta visibile con una nota: con il 7.1 reale agisce solo sul ramo stereo (ciò che arriva al cavo su 2
  canali, come la musica); il ramo discreto usa i canali reali della sorgente. Quando il ponte si spegne, o si modifica
  un'altra uscita, la scheda torna normale.
- **Protezioni**: quando lo spegni, quando l'app si chiude o quando si verifica un errore, l'uscita di Windows torna
  alle cuffie. Dopo un errore riprova una volta. Se era attivo, riparte al prossimo avvio; se le cuffie non ci sono più,
  l'uscita di Windows viene spostata dal cavo. Scegliere a mano un'altra uscita lo ferma.

**Gruppo Extra**

### Analizzatore di spettro

Acquisizione loopback dell'uscita predefinita (o delle cuffie del 7.1 reale) solo mentre la scheda è attiva e la
finestra è sullo schermo. Le uscite con più di 2 canali vengono ridotte a due come in un downmix (centrale e surround a
−3 dB, LFE escluso). FFT di 4096 campioni con finestra di Hann, bande da 1/6 d'ottava da 20 Hz a 20 kHz, aggiornate
ogni 33 ms, scala da −84 a −6 dBFS. Le barre salgono rapidamente e scendono di circa 36 dB/s; i picchi restano per
circa 1 s. Un watchdog controlla l'acquisizione ogni 2 s e la riavvia se Windows l'ha chiusa, se l'uscita predefinita
è cambiata o se non sono arrivati dati per 10 s.

### Protezione dell'udito

Attiva di default. Funziona in background finché l'app è in esecuzione, anche a finestra chiusa. Ogni 0.25 s:

1. Prende lo spettro dall'acquisizione loopback e ne calcola il livello ponderato A (IEC 61672) in dBFS.
2. Stima il livello all'orecchio: **dB(A) ≈ le tue cuffie al 100 % + livello ponderato A in dBFS + volume di Windows in
   dB**. Il volume si legge ogni 2 s; con l'uscita in muto o senza lettura del volume, non si somma nulla.
3. Somma la dose seguendo le indicazioni per l'ascolto sicuro dell'OMS / ITU-T H.870: 80 dB(A) per 40 ore a settimana
   corrispondono al 100 %, con un tasso di scambio di 3 dB (ogni +3 dB dimezza il tempo).

La settimana è la somma degli ultimi 7 giorni. Con **Avvisami al 100 %**, l'avviso compare al massimo una volta al
giorno. **Le tue cuffie al 100 % del volume** va da 85 a 125 dB (predefinito 100). La cronologia (dose e secondi al
giorno, ultime cinque settimane) è conservata in `hearing.json`; l'audio non viene mai salvato. **Cancella cronologia**
la svuota.

### Microfono

Elabora un ingresso di acquisizione con una propria sezione `Device:` in `lamekeq.txt`. Equalizer APO deve essere attivo
su quel microfono (scheda dei dispositivi di acquisizione del selettore); altrimenti la scheda lo segnala. Si applica a
tutti i programmi che registrano da lì.

| Controllo | Cosa scrive | Intervallo / predefinito |
|---|---|---|
| Taglio dei bassi | `Filter: ON HPQ Fc 80 Hz Q 0.707` | sì / no, predefinito sì |
| Chiarezza della voce | campana a 250 Hz a −3 × valore dB e campana a 3.5 kHz a +5 × valore dB, entrambe Q 1 | 0 – 100 %, predefinito 50 % |
| Noise gate | plugin: soglia da −65 a −35 dBFS, espansione 1:4, al massimo −40 dB | 0 – 100 % (0 = spento), predefinito 40 % |
| Guadagno | plugin: da 0 a +12 dB verso il limitatore a −1 dBFS | 0 dB |

Il gate misura il picco con attacco di 1 ms e rilascio di 50 ms, resta aperto per 80 ms dopo l'ultimo segnale, si apre
in 2 ms e si chiude in 120 ms. Il limitatore del plugin è sempre attivo per il microfono. Senza il plugin si applicano
il taglio dei bassi e l'EQ della voce, ma non il gate né il guadagno.

### Mixer

Elenca le sessioni audio sull'uscita predefinita (suoni di sistema inclusi) e scrive il loro volume (da 0 a 100) e il
muto direttamente in Windows. Si aggiorna ogni 1.5 s mentre la finestra è sullo schermo.

### Modalità automatica per app

Ogni 1.5 s guarda il programma in primo piano e i programmi con una sessione audio attiva sull'uscita predefinita. Vince
la regola del programma in primo piano; in mancanza, la prima regola il cui programma sta riproducendo. La sua modalità
si applica al profilo attivo dell'uscita predefinita e, quando la regola smette di valere, torna la modalità precedente.
Se cambi modalità a mano mentre una regola è attiva, vince la tua scelta. I nomi si confrontano senza «.exe» e senza
distinguere tra maiuscole e minuscole.

### Scorciatoie da tastiera

Scorciatoie globali registrate con `RegisterHotKey` su una finestra nascosta, quindi funzionano a finestra chiusa.
Ognuna richiede almeno un modificatore (Ctrl, Alt, Maiusc o Win). Se un altro programma usa già la combinazione, viene
segnata come non valida.

| Azione | Predefinita |
|---|---|
| Attiva / disattiva effetti | Ctrl+Alt+E |
| Modalità audio successiva | Ctrl+Alt+M |
| Profilo successivo | Ctrl+Alt+P |
| Uscita audio successiva | Ctrl+Alt+O |

Agiscono sull'uscita predefinita. Il ciclo delle modalità segue l'ordine Fedeltà, Musica, Cinema, Gioco, Voce,
Personalizzata. «Uscita audio successiva» salta le uscite nascoste.

---

## 5. Profili e dispositivi

- **Per uscita**: ogni uscita di Windows è identificata dal GUID del suo endpoint e ha il proprio elenco di profili.
  Solo uno, il **profilo attivo**, viene scritto in `lamekeq.txt`. Il cambio di profilo si applica all'istante.
- **Uscite senza profilo salvato**: finché non cambi qualcosa su un'uscita, questa non ha una sezione in `lamekeq.txt`
  ed Equalizer APO non riceve nulla da Lamek EQ per essa.
- **Effetti attivi** spento: il profilo viene conservato, ma la sua sezione non viene scritta.
- **+ Nuovo**, **Duplica** ed **Elimina** (solo quando resta almeno un altro profilo) gestiscono l'elenco. Un nuovo
  profilo parte neutro, in modalità Personalizzata.

### Esportazione e importazione

**Esporta…** salva il profilo come `.lamekeq`: JSON indentato, con nomi di proprietà in camelCase e valori enumerati
come testo, dentro un involucro:

```
{
  "format": "lamekeq-profile",
  "version": 1,
  "profile": { "name": "...", "mode": "Music", "bass": { ... }, "surround": { ... }, ... }
}
```

**Importa…** accetta `.lamekeq` e il vecchio `.oaprofile` (formato `openaural-profile`), prende più file insieme, li
aggiunge all'uscita selezionata con un nuovo id e rende attivo l'ultimo. Se il profilo punta a una testa SOFA o HeSuVi
che non esiste su questo PC, quel riferimento viene scartato e il 3D usa il modello sferico.

### Ordine e visibilità delle uscite

L'ordine dell'elenco laterale si cambia trascinando o in modalità **Ordina**; le uscite mai posizionate vanno dopo, per
nome. **Nascondi dall'elenco** toglie un'uscita dall'elenco, dal menu dell'area di notifica e dalla scorciatoia per
l'uscita successiva; i suoi profili continuano ad applicarsi. Il doppio clic o **Usa come uscita di Windows** la rende
predefinita (ruoli console e multimedia, come «Imposta come dispositivo predefinito» nel pannello di controllo Audio).

---

## 6. File, impostazioni e dati

### Nella tua cartella utente: `%APPDATA%\LamekEQ`

| File o cartella | Contenuto |
|---|---|
| `settings.json` | Tutte le impostazioni e i profili. Se è danneggiato, viene copiato in `settings.json.broken` e l'app parte con i valori predefiniti. |
| `hearing.json` | Cronologia della protezione dell'udito: dose e secondi al giorno, cinque settimane. |
| `autoeq-index.md`, `eq\` | Indice di AutoEQ (valido 7 giorni) e file `ParametricEQ.txt` scaricati. |
| `squig-index.json` | Indice di squig.link (valido 7 giorni). |
| `downloads\` | Misure e curve target scaricate; riutilizzate e disponibili offline. |
| `hrtf\`, `hrir\` | Copie delle teste SOFA importate (formato compatto) e dei file HeSuVi. |
| `crash.log` | Errori non gestiti, con data e ora. |

### Nella cartella di Equalizer APO: `<config>`

| Percorso | Contenuto |
|---|---|
| `config.txt` | Il file principale di Equalizer APO. Lamek EQ aggiunge solo il suo commento e la sua riga `Include:`. |
| `config.txt.antes-de-lamekeq` | Copia della configurazione dimostrativa, solo se era quello il contenuto al momento del collegamento. |
| `LamekEQ\lamekeq.txt` | Ciò che genera Lamek EQ. Non modificarlo: viene sovrascritto a ogni salvataggio. |
| `LamekEQ\dev-xxxxxxxxxxxx\` | I file `mid_<fs>.wav` e `side_<fs>.wav` del 3D di ogni uscita. Vengono eliminati quando quell'uscita smette di usare il 3D. |
| `LamekEQ\LamekEQDsp-<hash>.dll` | Copia del plugin con il nome formato dalle prime 12 cifre del suo SHA-256, così una DLL caricata dal motore audio non va mai sovrascritta. Le copie vecchie vengono eliminate appena sono libere. |

### Nel Registro di sistema

| Chiave | Uso |
|---|---|
| `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, valore `LamekEQ` | Avvio con Windows: `"<path>\LamekEQ.exe" --minimized`. |
| `HKLM\SOFTWARE\EqualizerAPO` | Solo lettura: dove si trova Equalizer APO. |
| `HKLM\...\MMDevices\Audio\Render` e `Capture` | Solo lettura: se Equalizer APO è attivo su ogni dispositivo. |
| `HKLM\...\Uninstall\{7E3A2C5B-4F1D-4C8E-9B2A-6D5E4F3C2B1A}_is1` | Solo lettura: se questa copia è quella installata (per gli aggiornamenti). |

### Privacy

Cosa va online:

- Ricerche AutoEQ: download da `raw.githubusercontent.com` (il repository pubblico di AutoEQ).
- Ricerche squig.link: l'elenco dei siti, l'indice di ogni database, le misure e le curve target.
- Controllo degli aggiornamenti: una richiesta all'API pubblica di GitHub e, se aggiorni, il download del programma di
  installazione.
- Ogni richiesta porta il nome e la versione dell'app come user agent (`LamekEQ/<version>`).

Cosa non lascia mai il tuo PC: l'audio, i livelli della protezione dell'udito, le tue impostazioni e i tuoi profili, e
il rapporto di diagnostica, che viene solo salvato sul tuo desktop. I pulsanti che aprono pagine web (Equalizer APO,
VB-CABLE, il sito di Lamek EQ, le note di rilascio) usano il tuo browser.

---

## 7. Area di notifica, avvio con Windows, aspetto e aggiornamenti

### Area di notifica

L'icona vicino all'orologio ha un menu che viene ricostruito ogni volta che si apre. In **Impostazioni → Menu dell'area
di notifica** scegli le sue sezioni: **Dispositivi di uscita** (clic per rendere predefinito uno di essi), **Profili** e
**Modalità di ascolto** dell'uscita predefinita, **Effetti attivi** e **Silenzia un’app**. **Compatto** mette ogni
elenco in un sottomenu il cui titolo mostra la scelta attuale. **Apri Lamek EQ**, **Impostazioni…** ed **Esci** ci sono
sempre.

Con **Chiudendo la finestra, Lamek EQ resta vicino all'orologio** (attivo di default), chiudere la finestra la
nasconde; se lo disattivi, chiudere la finestra esce dall'app. In entrambi i casi il tuo suono resta configurato. Può
essere in esecuzione una sola istanza: avviarla di nuovo porta la finestra in primo piano.

### Avvio con Windows

Scrive il valore `LamekEQ` nella chiave `Run` dell'utente attuale, con l'argomento `--minimized`: l'app parte
nell'area di notifica senza mostrare la finestra. Non servono diritti di amministratore. Il programma di installazione
scrive lo stesso valore se spunti quell'opzione, quindi l'uno o l'altro possono rimuoverlo.

### Aspetto

- **Tema**: Come Windows, Scuro, Chiaro o Nero puro (OLED). **Colore principale**: otto opzioni, incluso quello di
  Windows.
- **Layout**: **Schede** (disposizione libera, affiancate) o **Elenco**. L'elenco mostra i quattro gruppi
  (Personalizzazione, Extra, Fedeltà, Effetti) come righe con i nomi delle loro schede visibili; un gruppo senza schede
  visibili non compare. Un clic su un gruppo lo apre e mostra solo le sue schede, a larghezza piena e nell'ordine
  dell'utente; **← Gruppi** torna all'elenco. I gruppi non si aprono e chiudono uno per uno: passando all'elenco e
  all'avvio dell'app si parte sempre dall'elenco dei gruppi, e aprire un gruppo o tornare indietro riporta il pannello
  in cima. Si salva solo il layout (`ui.layout` in `settings.json`); il gruppo aperto non viene ricordato e
  `collapsedGroups` viene sempre scritto vuoto. Con **Personalizza pannello** sposti, allarghi o nascondi le schede;
  **Ripristina layout** torna all'ordine predefinito.
- **Lingua**: inglese, spagnolo, francese, tedesco, italiano e portoghese (Brasile).
- La finestra viene disegnata via software per evitare finestre bianche vuote con alcuni driver grafici. La variabile
  d'ambiente `LAMEKEQ_GPU_RENDER=1` riattiva la GPU.
- Il nome dell'app è un collegamento al suo sito, nella tua lingua.

### Aggiornamenti

In **Impostazioni → Aggiornamenti**:

1. Con **Cerca aggiornamenti automaticamente** attivo, l'app chiede all'API pubblica di GitHub l'ultima release del
   repository del progetto 20 s dopo l'avvio e poi ogni 12 ore. Bozze e pre-release vengono ignorate. **Cerca ora** lo
   chiede a mano.
2. Se c'è una versione più recente, compare un banner sul pannello. **Non ora** smette di annunciare quella versione
   (una successiva viene annunciata).
3. **Aggiorna ora** scarica il programma di installazione solo se il suo indirizzo è tra i download delle release del
   progetto stesso, in `%TEMP%\LamekEQ-update`. Controlla che la dimensione corrisponda a quella pubblicata da GitHub
   e, se GitHub fornisce il suo SHA-256, che l'hash corrisponda; altrimenti lo elimina e non installa nulla.
4. Lo esegue con diritti di amministratore e gli argomenti `/SILENT /SUPPRESSMSGBOXES /NORESTART /NOCANCEL /UPDATE=1`.
   Lamek EQ si chiude (il 7.1 reale prima restituisce il suono alle tue cuffie) e il programma di installazione lo
   riapre alla fine, come tuo utente.

Con `/UPDATE=1` il programma di installazione non scarica né installa Equalizer APO o VB-CABLE e mantiene le opzioni
scelte all'installazione. Non tocca le tue impostazioni in `%APPDATA%\LamekEQ`. Una copia non installata (quella ZIP)
apre solo la pagina di download.

### Assistente iniziale e tour

**Quando compare.** All'avvio l'app controlla se `settings.json` esiste prima di caricarlo, e salva lo stato in
`ui.welcomeDone`:

| Valore | Significato |
|---|---|
| `false` | Nuova installazione (non c'era `settings.json`). L'assistente si apre all'avvio sopra la finestra principale, che viene mostrata anche se l'app è stata avviata ridotta a icona. Resta in sospeso finché non viene completato o saltato. |
| `true` | Completato o saltato. Non si riapre più da solo. |
| assente | Impostazioni di una versione precedente all'assistente (un aggiornamento). Non si apre da solo. |

Chiudere la finestra dell'assistente in qualunque modo (**Salta l'assistente**, Esc, la X, **Fine**, **Non ora**, **Fai
il tour**) scrive `true`. **Impostazioni → Assistente iniziale → Apri l'assistente** lo riapre in qualsiasi momento (se
è già aperto, lo porta in primo piano). Non si apre nell'istanza demo né durante la generazione delle schermate della
documentazione.

**Pagine.** Ciao → La tua configurazione → Che tipo di utente sei? → uno dei due rami. **Indietro** è presente in ogni pagina
dopo il controllo, e **Salta l'assistente** in tutte.

**La tua configurazione.** Rilegge lo stato di Equalizer APO e il formato delle uscite e mostra una riga per controllo con il
suo pulsante di correzione. I controlli bloccanti cambiano solo il messaggio («Senza questo non si sentirà nulla…»):
**Continua** non viene mai disattivato, e **Controlla di nuovo** rilegge tutto.

| Controllo | Superato se | Pulsante | Bloccante |
|---|---|---|---|
| Equalizer APO | È installato. | Scarica Equalizer APO | sì |
| Collegamento con Lamek EQ (se Equalizer APO è installato) | `config.txt` include `lamekeq.txt` (vedi la sezione 2). | Collega a Equalizer APO | sì |
| Uscita in riproduzione: *nome* (se Equalizer APO è installato) | Equalizer APO è attivato sull'uscita predefinita. | Apri selettore | sì |
| Formato stereo | L'uscita predefinita ha 2 canali (o il suo formato non è noto). | Apri le impostazioni audio | no |
| Nessuna uscita audio (al posto delle due precedenti) | Windows non ha uscite attive. | — | sì |
| Plugin Lamek EQ DSP | `LamekEQDsp.dll` è accanto all'app. | — | no |

**Ramo «So quello che faccio».** Interruttori per **Cosa usi** (Cuffie, IEM, Cuffie con vibrazione, Altoparlanti; di
default solo Cuffie), **Cosa ti interessa** (di default i primi tre) e la **Vista** (quella attuale). **Applica**
lascia visibili esattamente queste schede, nasconde le altre, imposta la vista e salva; non cambia nessuna impostazione
audio.

| Risposta | Schede visibili |
|---|---|
| Sempre | Modalità audio, Risposta dell'equalizzatore |
| Correzione delle cuffie, con Cuffie o IEM | Le tue cuffie, Misura e curva target |
| Equalizzatore, bassi, acuti e volume | Equalizzatore parametrico, Rinforzo bassi, Bassi psicoacustici, Brillantezza degli acuti, Compensazione loudness, Volume+, Modalità notte, Chiarezza dei dialoghi, Bilanciamento |
| Spazio, con Cuffie, IEM o Cuffie con vibrazione | Spazio |
| Cuffie con vibrazione | Vibrazione |
| Elaborazione del microfono | Microfono |
| Protezione dell'udito | Protezione dell'udito |
| Strumenti | Analizzatore di spettro, Mixer, Modalità automatica per app, Scorciatoie da tastiera |

Poi **Ecco cosa avrai** elenca per gruppo le schede visibili e spiega dove cambiarle; da lì, **Fine** o **Fai il
tour**. **Indietro** torna alle domande, e applicare di nuovo sostituisce la scelta precedente.

**Ramo «Guidami».** Una sola scelta d'uso e una di dispositivo (Cuffie di default), e un campo facoltativo con il
modello delle cuffie. Ogni uso corrisponde a una modalità audio:

| Uso | Modalità |
|---|---|
| Musica | Musica |
| Giochi | Gioco |
| Film e serie | Cinema |
| Voce e chiamate | Voce |
| Un po' di tutto | Fedeltà |

**Continua**:

1. Seleziona nell'elenco laterale l'uscita predefinita di Windows e le imposta quella modalità come se fosse scelta
   nella sua scheda (con i valori di bassi e 3D che la modalità copia).
2. Lascia visibili solo Modalità audio, Rinforzo bassi, Compensazione loudness e Protezione dell'udito; in più Le tue
   cuffie e Spazio tranne con Altoparlanti, Vibrazione con Cuffie con vibrazione, Chiarezza dei dialoghi e Microfono con
   Voce e chiamate, e Chiarezza dei dialoghi con Film e serie. La vista passa a Schede.
3. Se è stato scritto un modello (e il dispositivo non è Altoparlanti), lo mette nella ricerca AutoEQ della scheda Le
   tue cuffie. Non applica nessuna correzione: il risultato si sceglie nella scheda.

L'ultima pagina propone **Fai il tour** o **Non ora**.

**Tour.** Un livello sopra la finestra principale la oscura tranne un ritaglio con un anello attorno alla parte
spiegata, e un fumetto accanto (a destra o a sinistra se c'è spazio, altrimenti sotto o sopra, sempre dentro la
finestra; si riposiziona quando la finestra cambia dimensione). Prima di iniziare apre la barra laterale, esce da
**Personalizza pannello** e, se la finestra era nell'area di notifica, la mostra. Passi: l'intestazione della barra
laterale (nome, aiuto, impostazioni), l'elenco delle uscite, lo stato del motore, la barra dei profili, **Effetti
attivi**, il pannello delle schede, **Personalizza pannello** e, centrato e senza ritaglio, l'icona nell'area di
notifica. Pulsanti **Avanti** (**Fine** nell'ultimo passo), **Indietro** (dal secondo) e **Salta il tour** (tranne
nell'ultimo); tastiera: Esc lo chiude, → o Invio va avanti, ← torna indietro. Il tour non cambia nessuna impostazione.

Tutto ciò che sceglie l'assistente è un valore di partenza: le schede nascoste restano in **Personalizza pannello** e
la modalità si cambia nella sua scheda.

---

## 8. Diagnosi e risoluzione dei problemi

### Gli avvisi della scheda Spazio

Quando Spazio non è su Spento, la scheda controlla l'uscita che stai modificando e mostra il primo problema che trova,
in quest'ordine:

| Avviso | Condizione | Cosa fare |
|---|---|---|
| «Gli effetti di questo profilo sono spenti…» | Il profilo ha **Effetti attivi** spento. | Attivalo in alto. |
| «Su questa uscita Equalizer APO non è attivo…» | Equalizer APO è installato ma non è tra gli effetti di quell'uscita. | **Selettore dispositivi**, spunta l'uscita e riavvia. |
| «Windows ha questa uscita in 5.1 / 7.1 / mono…» | Il formato di mix dell'uscita non ha 2 canali. | Impostazioni audio → l'uscita → Configura → Stereo. Per i giochi in 7.1, usa il 7.1 reale. |
| «Questa uscita funziona a … kHz…» | È scelto il 3D e la frequenza dell'uscita non è una delle sei supportate. | Impostazioni audio → l'uscita → Proprietà → Avanzate. |
| «Stai regolando un'uscita da cui Windows ora non suona…» | L'uscita modificata non è quella predefinita (a meno che non vi sia attivo il 7.1 reale). | Fai doppio clic sull'uscita, o regola quella indicata **Predefinita**. |

Gli avvisi sul formato hanno il pulsante **Apri le impostazioni audio**. Il formato viene chiesto a Windows una volta
per ogni cambio di dispositivo.

### Il rapporto di diagnostica

**Impostazioni → Rapporto di diagnostica → Crea rapporto** compone un testo con:

- la versione di Lamek EQ, se è la copia installata o una portatile, l'architettura, la versione di Windows, la lingua,
  il tema e il layout;
- Equalizer APO: se è installato, i suoi percorsi, se `config.txt` include Lamek EQ, se resta la vecchia riga di
  OpenAural, se `config.txt` ha altre impostazioni, se manca il collegamento, dimensione e data di `lamekeq.txt`, quali
  copie del plugin sono distribuite e se il plugin è accanto all'app;
- l'uscita predefinita, lo stato del 7.1 reale (cavo trovato e i suoi canali) e l'avviso attuale di Spazio;
- ogni uscita (anche le nascoste): i segni `[PLAYING]`, `[EDITING]` e `[hidden]`, gli ultimi caratteri del suo GUID, il
  formato (canali e Hz), se ha Equalizer APO e, per il profilo attivo: effetti, modalità, bassi, bande, AutoEQ, Spazio
  con i suoi valori, vibrazione, dialoghi, loudness e se richiede il plugin;
- lo stato del microfono;
- il contenuto di `lamekeq.txt` e `config.txt` (fino a 400 righe ciascuno, righe oltre 300 caratteri tagliate).

Prima di salvare, il percorso della tua cartella utente viene sostituito con `%USERPROFILE%` e il tuo nome utente con
`<user>`. Viene salvato sul desktop come `LamekEQ-diagnostico-YYYYMMDD-HHMM.txt` (o nella cartella dei dati se non c'è
un desktop), copiato negli appunti, ed Esplora file lo mostra selezionato. L'app non lo invia da nessuna parte: decidi
tu se inviarlo.

### «Non sento nessuna differenza»: lista di controllo

1. **Equalizer APO attivo su quell'uscita.** Nessuna etichetta **Senza APO** nell'elenco. Nel rapporto:
   `Equalizer APO: yes` sull'uscita.
2. **Collegamento fatto.** Lo stato del motore dice «Collegato a Equalizer APO.». Nel rapporto:
   `config.txt includes Lamek EQ: yes` e `Needs setup (button in the app): False`.
3. **Stai modificando l'uscita che suona.** Nel rapporto, la stessa uscita porta `[PLAYING]` e `[EDITING]`.
4. **Effetti attivi.** Nel rapporto: `effects on`. Se il profilo è spento, la sua sezione non esiste in `lamekeq.txt`.
5. **La sezione è scritta.** Il `lamekeq.txt` del rapporto deve avere una riga `Device:` il cui GUID finisce come
   l'`id …` di quell'uscita, e lo stato dell'app deve dire «Applicato» con un'ora recente.
6. **Formato stereo per Spazio e dialoghi.** Nel rapporto: `format: 2 ch`. Con 6 o 8 canali, crossfeed, 3D e chiarezza
   dei dialoghi non vengono applicati.
7. **Frequenza supportata per il 3D.** `format: … 44100 / 48000 / 88200 / 96000 / 176400 / 192000 Hz`. A qualsiasi
   altra frequenza il 3D non viene applicato (il crossfeed sì, con i coefficienti di 48 kHz).
8. **Il 3D è nel file.** Cerca le righe `Convolution: dev-…/mid_….wav`. Se il 7.1 reale è attivo su quelle cuffie,
   mancano di proposito: il 3D lo fa il ponte.
9. **Plugin presente.** Per Volume+, modalità notte, bassi dinamici e psicoacustici, brillantezza degli acuti,
   vibrazione e gate del microfono: `next to the app: True` e una riga `VSTPlugin:` in `lamekeq.txt`.
10. **Niente scavalca Equalizer APO.** Un programma in modalità esclusiva o che usa ASIO non passa per il motore
    condiviso di Windows.
11. **Altre impostazioni in `config.txt`.** Se lo stato dice che `config.txt` ha altre impostazioni, queste si sommano
    a Lamek EQ su ogni uscita e possono mascherare o raddoppiare l'effetto.
12. **Differenze sottili per scelta.** Cambiare modalità cambia solo l'EQ della modalità e i valori di bassi e 3D. Il
    3D compensa la propria colorazione tonale e allinea il proprio volume percepito al suono senza 3D, e il
    preamplificatore abbassa il livello quando aggiungi rinforzi. Quindi tra una modalità e l'altra, con l'uscita in
    5.1/7.1 o a una frequenza non supportata, la differenza si riduce a pochi dB di EQ.

La guida ha altri casi in [Risoluzione dei problemi](guide.it.md#16-risoluzione-dei-problemi). Se niente di tutto
questo lo spiega, crea il rapporto e invialo con la tua domanda.

---

## 9. Disinstallazione

Il programma di disinstallazione esegue `LamekEQ.exe --uninstall-apo` (nascosto, aspettando che finisca), che:

- rimuove da `config.txt` la riga `Include:` di Lamek EQ, il suo commento e qualsiasi riga del vecchio nome
  (OpenAural), lasciando il resto delle tue righe com'era;
- elimina la cartella `config\LamekEQ` (e la vecchia `config\OpenAural`, se presente). Se il motore audio ha ancora
  caricata una copia del plugin, potrebbe non venire eliminata fino a un riavvio; senza la riga `Include:` non viene
  più applicata;
- elimina il valore `LamekEQ` dalla chiave `Run` (avvio con Windows).

Cosa resta sul PC:

- `%APPDATA%\LamekEQ`: impostazioni, profili, cache, cronologia dell'udito e teste importate. Eliminala a mano se vuoi.
- `config.txt.antes-de-lamekeq`, se è stato creato: la configurazione dimostrativa originale di Equalizer APO.
- Equalizer APO e VB-CABLE, che hanno i propri programmi di disinstallazione.
- Profili esportati, rapporti di diagnostica sul desktop e programmi di installazione scaricati in
  `%TEMP%\LamekEQ-update`.
