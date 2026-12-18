# Guida di Lamek EQ

*Dal primo lamento*

[← Torna al README](../README.en.md) · [Guía en español](guia.md) · [English guide](guide.md)

Un giro dell'app scheda per scheda. Le schermate sono generate dall'app stessa (`tools\capture-media.ps1`), quindi
corrispondono sempre alla versione attuale.

**Indice**

1. [Prima di iniziare: Equalizer APO](#1-prima-di-iniziare-equalizer-apo)
2. [La finestra](#2-la-finestra)
3. [Correggere le tue cuffie](#3-correggere-le-tue-cuffie)
4. [Leggere i grafici](#4-leggere-i-grafici)
5. [Modalità audio](#5-modalità-audio)
6. [Equalizzatore parametrico](#6-equalizzatore-parametrico)
7. [Bassi](#7-bassi)
8. [Spazio: 3D e crossfeed](#8-spazio-3d-e-crossfeed)
9. [Volume: loudness, Volume+ e modalità notte](#9-volume-loudness-volume-e-modalità-notte)
10. [Bilanciamento](#10-bilanciamento)
11. [Voce: dialoghi e microfono](#11-voce-dialoghi-e-microfono)
12. [Analizzatore e protezione dell'udito](#12-analizzatore-e-protezione-delludito)
13. [Automazione: profili, modalità per app, scorciatoie e area di notifica](#13-automazione)
14. [Personalizzare il pannello](#14-personalizzare-il-pannello)
15. [Temi e impostazioni](#15-temi-e-impostazioni)
16. [Risoluzione dei problemi](#16-risoluzione-dei-problemi)

---

## 1. Prima di iniziare: Equalizer APO

Lamek EQ non elabora l'audio da solo: prepara la configurazione di **Equalizer APO**, un motore gratuito che lavora
dentro il sistema audio di Windows. Per questo non c'è latenza né un dispositivo virtuale, e il tuo suono resta
configurato anche ad app chiusa.

1. Scarica e installa [Equalizer APO](https://sourceforge.net/projects/equalizerapo/).
2. Alla fine si apre il suo **Configurator**. Spunta le uscite su cui vuoi Lamek EQ (cuffie, diffusori…) e riavvia.
   - Con cuffie **Bluetooth**, spunta entrambe le voci se ce ne sono due (stereo e vivavoce).
   - Se in seguito aggiungi un'altra uscita, riaprilo da Lamek EQ con **Selettore dispositivi**.
3. Apri Lamek EQ. Nel riquadro **Motore audio** (in basso a sinistra) clicca **Collega a Equalizer APO** e accetta la
   richiesta di amministratore. Viene chiesta una sola volta.

Quando è tutto pronto, il riquadro dice **Collegato a Equalizer APO**.

## 2. La finestra

<img src="media/en/main-dark.png" alt="Finestra principale" width="900">

- **A sinistra, le uscite audio**: tutte le uscite di Windows con un riepilogo del loro profilo. **Predefinita** indica
  l'uscita predefinita di Windows; **Senza APO** avvisa che Equalizer APO non è attivo su quell'uscita (vedi
  [risoluzione dei problemi](#16-risoluzione-dei-problemi)).
  **Trascina** le uscite per metterle nell'ordine che preferisci (l'area di notifica lo segue), fai **doppio clic** su
  una per renderla l'uscita di Windows, e il **clic destro** offre le stesse cose in un menu.
  Con **Ordina** le sposti con le frecce (⤒ ne porta una in cima) e **nascondi** con l'occhio quelle che non usi:
  spariscono dall'elenco, dall'area di notifica e dalla scorciatoia per l'uscita successiva. Premi **Fatto** alla fine;
  «Nascoste: N» ti riporta a quella modalità.
- **In alto**: l'uscita che stai modificando, l'interruttore **Effetti attivi** (tutta l'elaborazione di quell'uscita
  in un colpo solo) e **Personalizza pannello**.
- **Profilo**: ogni uscita può avere più profili con un nome. **+ Nuovo** ne crea uno vuoto, **Duplica** copia quello
  attuale per provare delle varianti ed **Elimina** lo rimuove. Il profilo selezionato è quello che senti. **Esporta…** lo salva in un
  file `.lamekeq` (copia, altro PC o da condividere) e **Importa…** lo aggiunge all'uscita scelta.
- **Schede**: ogni funzione è una scheda. Tutto si applica all'istante; non c'è un pulsante per salvare.
- **Aiuto**: il pulsante **?** in alto apre questa guida dentro l'app, con indice e ricerca. Ogni scheda ha anche un
  piccolo **?** nell'angolo che apre direttamente la spiegazione di quella funzione.

## 3. Correggere le tue cuffie

<img src="media/en/cards/Headphones-search-dark.png" alt="Ricerca delle cuffie" width="450">

Scrivi marca e modello in **Le tue cuffie** e scegli un risultato. Ci sono due fonti:

- **AutoEQ**: correzioni già pronte da misure di laboratorio, circa 8.800 modelli. L'opzione più rapida. La ricerca
  ignora maiuscole e spazi: "hd600" trova "HD 600".
- **squig.link**: oltre 40.000 misure di recensori, soprattutto IEM. Lamek EQ calcola una correzione verso la **Curva
  target** che scegli (Harman IE 2019, Super 22, 5128 diffuse field, Harman 2015). Offre anche:
  - **Fai la media** con le misure dello stesso modello fatte da altri recensori, così dipendi meno da un singolo
    esemplare.
  - **Correggi ogni orecchio separatamente**, con i filtri e il livello propri di ciascun lato.

L'interruttore della correzione la attiva o la disattiva senza perderla; **Rimuovi** la toglie dal profilo.

## 4. Leggere i grafici

<img src="media/en/cards/EqGraph-dark.png" alt="Risposta dell'equalizzatore" width="900">

**Risposta dell'equalizzatore** mostra cosa fa il tuo EQ: la linea continua è il totale (correzione, modalità, bassi e
bande), quella tratteggiata la sola correzione delle cuffie.

<img src="media/en/cards/Measurement-dark.png" alt="Misura e curva target" width="900">

**Misura e curva target** mostra le tue cuffie senza modifiche (grigio), dove dovrebbero arrivare (tratteggiato) e il
risultato con il tuo EQ (colore principale). Sotto c'è lo scarto medio prima e dopo: più è basso, più sei vicino al
target.

## 5. Modalità audio

<img src="media/en/cards/Mode-dark.png" alt="Modalità audio" width="900">

| Modalità | A cosa serve |
|---|---|
| **Fedeltà** | Le tue cuffie come le lascia la correzione: senza rinforzo dei bassi, senza 3D, senza colorazione. |
| **Musica** | Un po' più di bassi e di aria, e una scena morbida tipo diffusori. |
| **Cinema** | 7.1 virtuale in una sala, dialoghi ancorati davanti e più chiari, bassi da cinema. |
| **Gioco** | 7.1 virtuale ampio e quasi asciutto per localizzare i suoni, più presenza per passi e segnali. |
| **Voce** | Podcast, chiamate e video: niente rimbombo, voci in primo piano, sibilanti addolcite. |
| **Personalizzata** | Senza livello di modalità: solo le tue impostazioni. |

Scegliere una modalità imposta anche i bassi e il 3D, che poi puoi regolare liberamente.

<img src="media/en/gif/modes.gif" alt="Cambio di modalità" width="600">

## 6. Equalizzatore parametrico

<img src="media/en/cards/ParametricEq-dark.png" alt="Equalizzatore parametrico" width="450">

Le tue bande, sopra la correzione: **+ Aggiungi banda**, scegli il tipo (campana, shelf bassi o shelf acuti), frequenza,
guadagno e Q (larghezza: più è alto, più è stretta). Ogni banda ha il suo interruttore. Il preamplificatore si regola da
solo perché non saturi mai.

## 7. Bassi

<table>
<tr>
<td><img src="media/en/cards/Bass-dark.png" alt="Rinforzo bassi"></td>
<td><img src="media/en/cards/VirtualBass-dark.png" alt="Bassi psicoacustici"></td>
</tr>
</table>

- **Rinforzo bassi**: intensità (fino a +15 dB) e frequenza di taglio (40–200 Hz). Con **Dinamico** rinforza meno quando
  il brano ha già molti bassi: i brani magri guadagnano spinta e quelli carichi non rimbombano né distorcono.
- **Bassi psicoacustici**: aggiunge armoniche dei bassi profondi. L'orecchio le interpreta come il basso stesso, quindi
  suona più profondo senza chiedere di più al driver. Utile a basso volume. Inizia tra il 30 e il 60 %.

<img src="media/en/gif/bass.gif" alt="Il grafico segue il controllo dei bassi" width="600">

<img src="media/en/cards/Exciter-dark.png" alt="Brillantezza degli acuti" width="450">

- **Brillantezza degli acuti**: la stessa idea per gli acuti. Aggiunge armoniche sopra **Acuti sopra** (2–8 kHz): più
  aria e dettaglio senza alzare il fruscio, come farebbe un EQ. Si nota di più con cuffie dal suono scuro o a basso
  volume; inizia al 30–40 %.

### Bassi psicoacustici, nel dettaglio

**Cosa fa.** Prende i bassi sotto **Bassi sotto** (80 Hz di default) e aggiunge le loro **armoniche**: il doppio e il
triplo della loro frequenza. Una cassa a 40 Hz guadagna un po' di 80 e 120 Hz.

**Perché funziona.** L'orecchio non ha bisogno di sentire la fondamentale per percepirla: quando sente le armoniche la
"ricostruisce" (l'effetto della *fondamentale mancante*). Così un altoparlante che non arriva a 40 Hz può comunque dare
l'impressione di quei 40 Hz.

**Quando lo noti.**

- Molto con gli altoparlanti del portatile, auricolari piccoli o cuffie senza sub-bassi: compaiono i bassi che non
  riuscivano a riprodurre.
- Poco con cuffie che hanno già buoni sub-bassi (molti IEM e cuffie chiuse): il basso vero c'è già, e le armoniche
  aggiungono solo un po' di presenza e grinta. È volutamente sottile.
- Di più a basso volume, perché l'orecchio perde per primi i bassi profondi.

**Per sentirlo:** porta l'intensità al 100 % e la frequenza a circa 100–120 Hz, scegli un brano con sub-bassi
(elettronica, hip-hop) a basso volume e attiva e disattiva la scheda. Poi abbassala a piacere: di solito basta dal 30
al 60 %.

**Cosa non fa:** non alza il livello dei bassi come il rinforzo bassi, quindi non satura e non fa distorcere il driver.
Si possono usare entrambi insieme.

### Vibrazione (cuffie aptiche)

<table>
<tr>
<td><img src="media/en/cards/Haptic-dark.png" alt="Vibrazione"></td>
<td><img src="media/en/haptic-test-dark.png" alt="Test di vibrazione"></td>
</tr>
</table>

Alcune cuffie, come le Skullcandy Crusher, hanno driver aptici che **vibrano con i bassi profondi**. Il loro cursore
continua a funzionare; Lamek EQ controlla il segnale che ricevono.

- **Forza**: quanto vibra. Viene rinforzata solo la banda di bassi che muove la vibrazione (fino a circa +14 dB); il
  resto del suono non cambia.
- **Intervallo di vibrazione** (15–150 Hz): sul grafico trascini dove inizia, il **picco** e dove finisce. Vibra di più
  sul picco e sempre meno verso i bordi; fuori dall'intervallo non cambia quasi nulla. La curva è ciò che Lamek EQ fa
  davvero. Con la tastiera: le frecce spostano la maniglia scelta (Maiusc per passi grandi) e Tab ne sceglie un'altra.
- **Vibrazione extra**: per musica con pochi bassi profondi. Li crea un'ottava sotto i bassi presenti, così le cuffie
  vibrano anche con quella.
- **Solo colpi**: a 0 % vibrano tutte le note basse. Più è alto, più si limita ai colpi (casse, spari, esplosioni) e
  meno alle note basse lunghe. Comodo per giochi e film d'azione.
- **Segui la modalità audio**: piena per Cinema, Gioco e Personalizzata, 70 % per Musica, nessuna per Voce e Fedeltà.
  Disattivalo per mantenere la stessa forza ovunque.

**Test di vibrazione**: premi **Test di vibrazione…** sulla scheda.

1. Imposta un volume normale e premi **Avvia tono**. Mentre suona, Lamek EQ è in pausa su quelle cuffie perché l'EQ
   non influisca sul test.
2. Sposta la frequenza a mano, oppure premi **Sweep 15–150 Hz** (30 s).
3. Ogni volta che vibra più forte, premi **Vibra qui!** o la barra spaziatrice.
4. Il risultato mostra l'intervallo in cui vibra e dove vibra di più: dal segno più basso al più alto, con il picco
   sulla mediana (almeno un terzo d'ottava per lato). **Usa …–… Hz** lo porta sulla scheda e attiva la
   vibrazione.

## 8. Spazio: 3D e crossfeed

<img src="media/en/cards/Surround-dark.png" alt="Spazio" width="450">

Tutto ciò che cambia **dove si colloca la musica** in cuffia è nella scheda **Spazio**. In alto scegli una sola
opzione, perché si escludono a vicenda:

- **Spento**: stereo normale, sinistra nell'orecchio sinistro e destra nel destro. In cuffia il suono si sente "dentro
  la testa".
- **Crossfeed**: ogni orecchio sente un po' dell'altro canale, leggermente ritardato e senza acuti, come succede con i
  diffusori. Non aggiunge una sala e lascia il centro invariato. Meno stancante con registrazioni molto larghe (jazz e
  rock d'epoca). **Intensità** regola quanto passa da un lato all'altro.
- **3D**: altoparlanti virtuali davanti a te, dentro una sala. Porta il suono fuori dalla testa. Le sue opzioni sono in
  tre gruppi, in quest'ordine:

### Testa

Il 3D ha bisogno di sapere come il suono di ogni direzione arriva alle tue orecchie (la **HRTF**: come la testa e le
orecchie filtrano un suono a seconda di dove proviene).

La testa si sceglie in un solo selettore: **Modello · KU 100 · SOFA · HeSuVi**. Si usa una sola sorgente alla volta:
sceglierne un'altra sostituisce la precedente. Sotto, la scheda indica quale è in uso e mostra solo il riquadro di
quella scelta.

- **Modello**: una testa sferica calcolata. Neutra e leggera.
- **KU 100**: una testa artificiale **misurata** inclusa nell'app (SADIE II, Università di York). Di solito suona più
  naturale e colloca meglio il suono davanti. Le orecchie sono diverse: prova entrambe e tieni quella che mette gli
  altoparlanti più chiaramente davanti a te e fuori dalla testa.
- **SOFA**: un'altra testa misurata, da raccolte pubbliche (SADIE II, HUTUBS, ARI…) o dalla tua misura. Il suo
  riquadro ha un elenco dei file SOFA già importati e **Importa SOFA…** per aggiungerne un altro. Un file grande può
  richiedere un minuto la prima volta; Lamek EQ ne tiene una copia compatta che poi si carica all'istante.
- **HeSuVi**: un file HRIR di **HeSuVi** (un WAV a 7 o 14 canali). Non è solo una testa: porta un intero set di
  altoparlanti 7.1 **con la sua sala**, catturato da un altro virtualizzatore, misurato in una sala vera o misurato
  sulla tua testa (per esempio con Impulcifer). Il suo riquadro elenca i file HeSuVi importati e quelli di un HeSuVi
  installato, con **Importa HeSuVi…** per aggiungerne un altro, e una nota ricorda che il file porta i propri
  altoparlanti e la propria sala: per questo l'ampiezza della scena e la sala di Lamek EQ sono nascoste. Lamek EQ non
  include file HeSuVi (molti sono catture di prodotti commerciali): usa i tuoi. Vengono copiati nella cartella delle
  impostazioni, quindi puoi eliminare l'originale.

Scegliendo **SOFA** o **HeSuVi** si usa l'ultimo file che hai importato (per HeSuVi, se non ne hai importato nessuno, il
primo dell'HeSuVi installato); se non ce n'è nessuno, si apre la finestra per scegliere il file, e se la annulli non
cambia nulla.

**Come ottenere file HeSuVi, passo per passo:**

1. Scarica **HeSuVi** (gratuito) da [sourceforge.net/projects/hesuvi](https://sourceforge.net/projects/hesuvi/) e
   installalo. Il suo programma di installazione si limita a estrarre file nella cartella di Equalizer APO
   (`config\HeSuVi`).
2. **Non serve aprire HeSuVi.** Se lo fai, non attivare la sua virtualizzazione: si sommerebbe a quella di Lamek EQ e
   sentiresti il 3D due volte. Se Equalizer APO ha impostazioni di un altro programma, Lamek EQ te lo dice nel suo
   riquadro di Equalizer APO.
3. Chiudi e riapri Lamek EQ. In **Testa**, premi **HeSuVi**: l'elenco include i file dell'HeSuVi installato;
   scegline uno e suona subito. (Se i tuoi file sono altrove, usa **Importa HeSuVi…**.)
4. Provane alcuni: ogni file è un virtualizzatore o una sala diversa. Con **5.1** o **7.1** senti l'intero set di
   altoparlanti. Per tornare indietro, premi **Modello** o **KU 100**.

Per tornare a una testa integrata, scegli **Modello** o **KU 100**. I file SOFA e HeSuVi importati restano nei loro
elenchi per la prossima volta.

### Altoparlanti virtuali

- **Stereo** usa solo i due altoparlanti frontali.
- **5.1** aggiunge un **centrale** (voci) e due **posteriori** (ambiente), ricavati dallo stereo stesso.
- **7.1** divide i posteriori in una coppia **laterale** (±90°) e una **retro** (±145°) per avvolgere un po' di più.
- **Canale centrale** e **Canali posteriori** regolano quanto sono forti le voci e l'ambiente.

La musica stereo ha solo due canali: 5.1 e 7.1 li distribuiscono su più altoparlanti ma non possono inventare
informazioni, ed è per questo che 5.1 e 7.1 cambiano di poco; però il 7.1 non costa nulla in più, quindi Cinema e
Gioco lo usano di default (e anche un 7.1 che scegli altrove viene mantenuto).

### Scena e sala

- **Ampiezza della scena** apre o stringe gli altoparlanti frontali (da ±20° a ±45°).
- **Tipo di sala**: **Studio** (piccola e asciutta, altoparlanti a 1,4 m), **Salotto** (altoparlanti a 1,8 m) o
  **Cinema** (grande, altoparlanti a 4 m, riverbero lungo).
- **Sala** regola quante riflessioni e quanto riverbero senti. Le riflessioni non portano bassi, quindi la parte bassa
  non rimbomba e non si assottiglia.

In ogni caso Lamek EQ compensa il timbro (il 3D aggiunge spazio senza cambiare l'equilibrio tra bassi e acuti) e
allinea il livello, così con l'effetto suona forte quanto senza.

### 7.1 reale

Con musica stereo, il 5.1 e il 7.1 virtuali distribuiscono due canali su più altoparlanti. Ma molti **giochi e film**
hanno audio **5.1 o 7.1 reale**, ogni effetto sul suo canale. Per sfruttarlo:

1. Installa **VB-CABLE** (gratuito, [vb-audio.com/Cable](https://vb-audio.com/Cable/)) e riavvia. Crea un altoparlante
   virtuale chiamato **CABLE Input**.
2. Impostalo su 7.1: nel pannello Audio di Windows (**Apri le impostazioni audio** nella scheda), scegli
   **CABLE Input** → **Configura** → **7.1 Surround** → **Avanti** fino a **Fine**.
3. Nella scheda **Spazio** delle tue cuffie, in 3D, attiva **7.1 reale con queste cuffie**.

Lamek EQ rende **CABLE Input** l'uscita di Windows, così i giochi vedono un impianto 7.1 e inviano i loro 8 canali.
Lamek EQ colloca ogni canale sul suo altoparlante virtuale, con la testa e la sala scelte (anche un file HeSuVi), e lo
invia alle tue cuffie, dove equalizzatore, bassi, vibrazione… continuano ad agire.

- Se arriva stereo (musica), senti il solito 3D con il tuo 5.1 o 7.1 virtuale; quando arriva vero surround, passa da
  solo. Lo stato della scheda indica cosa sta arrivando.
- Il volume di Windows (tasti, area di notifica) continua a funzionare: Lamek EQ lo passa alle tue cuffie, quindi
  suona forte come senza il 7.1 reale e la loudness continua ad agire.
- Aggiunge circa 80 ms di ritardo: impercettibile nei film e accettabile nella maggior parte dei giochi.
- **Serve Lamek EQ aperto.** Spegnendolo o chiudendo l'app, l'uscita di Windows torna alle cuffie; se l'app si
  chiudesse di colpo, riaprirla sistema tutto. Se scegli a mano un'altra uscita, il 7.1 reale si spegne.

Mentre il 7.1 reale suona sulle cuffie che stai regolando, la scheda nasconde ciò che non conta: spariscono la scelta
**Spento / Crossfeed / 3D** e il crossfeed, e una nota spiega che il ponte fa sempre il 3D con la testa, l'ampiezza e
la sala qui sotto. **Altoparlanti virtuali** resta visibile, con una nota: con il 7.1 reale si applica solo al suono
stereo che arriva dal cavo (musica); giochi e film in 7.1 usano i loro canali reali.

## 9. Volume: loudness, Volume+ e modalità notte

<table>
<tr>
<td><img src="media/en/cards/Loudness-dark.png" alt="Compensazione loudness"></td>
<td><img src="media/en/cards/Boost-dark.png" alt="Volume+"></td>
<td><img src="media/en/cards/Night-dark.png" alt="Modalità notte"></td>
</tr>
</table>

- **Compensazione loudness**: a basso volume l'orecchio sente meno bassi e acuti. Lamek EQ segue il volume di Windows
  e li mantiene. **Neutro con il volume di Windows a** è il volume a cui non cambia nulla (il tuo volume abituale);
  **Usa il volume attuale** lo prende dal volume che hai adesso.
- **Volume+**: fino a +12 dB oltre il 100 % di Windows, con un limitatore perché non distorca mai.
- **Modalità notte**: livella il volume. Esplosioni più basse, dialoghi più alti: per i film a tarda notte.

## 10. Bilanciamento

<img src="media/en/cards/Balance-dark.png" alt="Bilanciamento" width="450">

Per cuffie con un lato più forte dell'altro, o se le tue orecchie sentono in modo diverso. Abbassa l'altro lato e non
alza mai nulla, quindi non può saturare.

## 11. Voce: dialoghi e microfono

<table>
<tr>
<td><img src="media/en/cards/Dialogue-dark.png" alt="Chiarezza dei dialoghi"></td>
<td><img src="media/en/cards/Microphone-dark.png" alt="Microfono"></td>
</tr>
</table>

- **Chiarezza dei dialoghi**: in film e serie i dialoghi stanno al centro. Questa scheda alza la banda della voce al
  centro e la abbassa un po' nell'ambiente. Alzare il centro restringe anche un po' l'immagine stereo in quella banda,
  per questo il massimo è moderato. Si abbina bene a **Modalità notte**.
- **Microfono**: elabora il tuo microfono per tutti i programmi che registrano da lì (Discord, Teams, OBS…).
  1. Scegli il microfono e attiva la scheda.
  2. Se avvisa che Equalizer APO non è attivo su quel microfono, clicca **Apri selettore**, spunta il microfono nella
     scheda dei dispositivi di acquisizione e riavvia.
  3. Regola:
     - **Taglio dei bassi**: elimina rimbombo, colpi sulla scrivania e pop.
     - **Chiarezza della voce**: meno effetto scatola, più presenza.
     - **Noise gate**: silenzia lo sfondo tra le parole; alzalo se si sentono la ventola o la tastiera.
     - **Guadagno**: per microfoni deboli. Un limitatore evita che saturi.

## 12. Analizzatore e protezione dell'udito

<img src="media/en/cards/Analyzer-dark.png" alt="Analizzatore di spettro" width="900">

**Analizzatore di spettro**: mostra cosa sta suonando adesso sull'uscita predefinita, in bande da 1/6 d'ottava, con un
segno dei picchi recenti. Ascolta solo mentre la finestra è aperta e non aggiunge nulla al suono.

<img src="media/en/cards/Hearing-dark.png" alt="Protezione dell'udito" width="450">

**Protezione dell'udito**: stima a che volume ascolti e lo somma nella settimana, seguendo le indicazioni dell'OMS per
un ascolto sicuro: 80 dB(A) per 40 ore a settimana corrispondono al 100 %; ogni 3 dB in più il tempo si dimezza.

- **Le tue cuffie al 100 % del volume**: il livello che raggiungono con un segnale al massimo. Se non lo sai, lascia
  100 dB; le recensioni con misure spesso lo riportano (o la sensibilità in dB/mW). Più è preciso, migliore è la stima.
- **Avvisami al 100 %** mostra una notifica vicino all'orologio, al massimo una volta al giorno.
- Funziona in background anche a finestra chiusa. Se non lo vuoi, disattivalo. Vengono salvati solo i livelli
  giornalieri, mai l'audio; **Cancella cronologia** li elimina.

È una **stima**, non una misura medica: un modo per accorgerti quando ascolti troppo forte o troppo a lungo.

## 13. Automazione

- **Profili per dispositivo**: ogni uscita ricorda il suo profilo. Passa dalle cuffie ai diffusori e ognuno suona con
  le sue impostazioni, **anche con Lamek EQ chiuso**.

<table>
<tr>
<td><img src="media/en/cards/AutoSwitch-dark.png" alt="Modalità automatica per app"></td>
<td><img src="media/en/cards/Hotkeys-dark.png" alt="Scorciatoie da tastiera"></td>
</tr>
</table>

- **Modalità automatica per app**: aggiungi regole programma → modalità, p. es. `cs2` → Gioco o `spotify` → Musica.
  - Vince il programma in primo piano, altrimenti quello che sta riproducendo.
  - Quando si chiude, torna la modalità precedente.
  - Se cambi modalità a mano, la tua scelta viene rispettata.
- **Scorciatoie da tastiera**: funzionano ovunque, anche a finestra chiusa.
  - Predefinite: Ctrl+Alt+E (effetti), M (modalità), P (profilo) e O (uscita).
  - Per cambiarne una, clicca nella sua casella e digita la combinazione.
- **Area di notifica** (vicino all'orologio), con il clic destro puoi:
  - cambiare l'uscita predefinita di Windows;
  - cambiare profilo;
  - cambiare modalità di ascolto;
  - attivare o disattivare gli effetti;
  - silenziare un'app che sta riproducendo.

  In **Impostazioni → Menu dell'area di notifica** scegli quali sezioni compaiono (Apri, Impostazioni ed Esci ci sono
  sempre) e, con **Compatto**, ogni elenco diventa un sottomenu che mostra già la scelta attuale («Profilo · Giochi ›»).
- **Mixer** (scheda): volume e muto per ogni programma che suona sull'uscita predefinita, con la sua icona. È lo stesso
  volume per app del mixer di Windows, a portata di mano in Lamek EQ.

## 14. Personalizzare il pannello

<img src="media/en/gif/customize.gif" alt="Personalizzazione del pannello" width="700">

Clicca **Personalizza pannello**. Ogni scheda mostra delle frecce per spostarla, un pulsante per alternare tra larghezza
piena e mezza colonna e uno per nasconderla. **Ripristina layout** ripristina l'ordine originale e **Fatto** termina.

Le due icone accanto a **Personalizza pannello** cambiano la vista: **schede** (libere, affiancate) o **elenco**.
L'elenco mostra i quattro gruppi, uno per riga, con i nomi delle schede che contengono: **Personalizzazione**
(modalità, equalizzatore, bassi, alti, loudness…), **Extra** (spettro, protezione dell'udito, microfono, mixer,
automazione), **Fedeltà** (le tue cuffie e la loro misura) ed **Effetti** (vibrazione e spazio 3D). Clicca un gruppo
per aprirlo: vedi solo le sue schede, a larghezza piena e nel tuo ordine; **← Gruppi** torna all'elenco. Quando passi
all'elenco o avvii l'app, i gruppi partono sempre chiusi: Lamek EQ ricorda solo la vista scelta. Un gruppo con tutte le
schede nascoste non compare.

## 15. Temi e impostazioni

<img src="media/en/settings-dark.png" alt="Impostazioni" width="420">

L'ingranaggio accanto al nome dell'app apre **Impostazioni**:

- **Lingua**: inglese, spagnolo, francese, tedesco, italiano o portoghese (Brasile).
- **Tema**:
  - **Come Windows** (predefinito): chiaro se Windows è in modalità chiara e nero puro (OLED) se è scuro, anche quando
    cambia mentre l'app è aperta.
  - **Scuro** o **Chiaro**.
  - **Nero puro (OLED)**: risparmia energia ed evita l'alone sugli schermi OLED.
- **Colore principale**: sette colori o il **Colore principale di Windows** (il cerchio con l'icona dello schermo).
- Avvio con Windows, e Lamek EQ che resta vicino all'orologio quando chiudi la finestra.

<img src="media/en/themes.png" alt="Temi" width="900">

**Aggiornamenti.** Lamek EQ chiede a GitHub all'avvio e ogni 12 ore se c'è una nuova versione (non invia nulla di tuo;
si disattiva in **Impostazioni → Aggiornamenti**, dove c'è anche **Cerca ora**). Se c'è, compare un avviso in cima al
pannello: **Aggiorna ora** scarica il programma di installazione, verifica che sia esattamente quello pubblicato, chiede
il permesso a Windows, lo installa con le tue stesse opzioni e Lamek EQ si riapre. Profili e impostazioni restano
intatti. **Non ora** smette di avvisare per quella versione. Con la versione ZIP (non installata) il pulsante è
**Scarica** e apre la pagina della versione.

### Assistente iniziale e tour

La prima volta che apri Lamek EQ dopo averlo installato (ancora senza impostazioni salvate) si apre l'**assistente
iniziale**. Se aggiorni da una versione precedente non compare da solo, ma puoi aprirlo quando vuoi.

1. **Ciao, sono Lamek.** Lamek si presenta; premi **Inizia**.
2. **La tua configurazione**: controlla ciò che serve perché si senta, ogni punto con il suo pulsante per sistemarlo:
   - **Equalizer APO** installato (**Scarica Equalizer APO**).
   - **Collegamento con Lamek EQ** (**Collega a Equalizer APO**; una volta sola, Windows chiede il permesso).
   - **Uscita in riproduzione**: deve avere Equalizer APO attivato (**Apri selettore**, spuntala e riavvia).
   - **Formato stereo**: crossfeed e 3D funzionano solo in stereo (**Apri le impostazioni audio**).
   - **Plugin Lamek EQ DSP**: senza, bassi dinamici, Volume+, modalità notte e vibrazione non hanno effetto.

   **Controlla di nuovo** ripete il controllo. Puoi premere **Continua** anche se manca qualcosa.
3. **Che tipo di utente sei?**
   - **So quello che faccio**: spunti **cosa usi** (cuffie, IEM, cuffie con vibrazione, altoparlanti), **cosa ti interessa**
     (correzione delle cuffie, equalizzatore e tono, spazio, microfono, protezione dell'udito, strumenti) e la **vista**
     (schede o elenco per gruppi). **Applica** lascia visibili solo le schede adatte e mostra un riepilogo di ciò che
     avrai, gruppo per gruppo, e di dove cambiarlo. Da lì, **Fine** o **Fai il tour**.
   - **Guidami**: scegli per cosa lo userai soprattutto (**Musica**, **Giochi**, **Film e serie**, **Voce e chiamate**
     o **Un po' di tutto**), cosa è collegato e, se vuoi, il modello delle tue cuffie. Lamek EQ imposta la modalità
     audio corrispondente (Musica, Gioco, Cinema, Voce o Fedeltà) sull'uscita in riproduzione, lascia un pannello breve
     con l'essenziale e cerca il tuo modello in AutoEQ: scegli il risultato nella scheda **Le tue cuffie**. Poi ti
     propone il tour (**Fai il tour** o **Non ora**).

Il **tour** oscura la finestra tranne la parte che spiega e la percorre passo per passo: l'intestazione della barra
laterale (nome, aiuto, impostazioni), le tue uscite, il motore (Equalizer APO), i profili, **Effetti attivi**, le
schede, **Personalizza pannello** e l'icona nell'area di notifica. Usa **Avanti**, **Indietro** o **Salta il tour**;
Esc lo chiude e le frecce vanno avanti o indietro.

Le tue scelte fissano solo il punto di partenza: le schede nascoste restano in **Personalizza pannello** e tutto si può
cambiare dopo. Chiudere l'assistente o premere **Salta l'assistente** conta come fatto, e non ricompare da solo. Per
ripeterlo: **Impostazioni → Assistente iniziale → Apri l'assistente**.

## 16. Risoluzione dei problemi

**Non sento nessuna differenza.**
- Controlla che l'uscita non abbia l'etichetta **Senza APO**. Se ce l'ha, clicca **Selettore dispositivi**, spunta
  quell'uscita e riavvia.
- Controlla che **Effetti attivi** sia acceso e che il profilo non sia vuoto. La modalità **Fedeltà** senza una
  correzione non cambia nulla, di proposito.

**Le mie cuffie Bluetooth non hanno effetti.**
Nel Configurator di Equalizer APO spunta entrambe le voci del dispositivo (stereo e vivavoce) e riavvia.

**"Il plugin Lamek EQ DSP non è accanto all'app".**
Volume+, la modalità notte, i bassi dinamici e psicoacustici, la brillantezza degli acuti e il microfono usano un
piccolo plugin incluso nell'app (`LamekEQDsp.dll`).
Se manca, copia di nuovo l'intera cartella dell'app.

**La finestra è vuota.**
Lamek EQ disegna già via software per evitarlo. Se succede comunque, segnalalo indicando il modello della tua scheda
grafica.

**Disinstallare tutto.**
Elimina la cartella `config\LamekEQ` dentro la cartella di Equalizer APO e la riga `Include:` che Lamek EQ ha
aggiunto alla fine di `config\config.txt`. Le tue impostazioni sono in `%APPDATA%\LamekEQ`.

**Spazio (crossfeed o 3D) non cambia nulla.**
Guarda l'avviso arancione nella scheda Spazio: dice se l'uscita è in 5.1/7.1 (Spazio agisce solo in stereo), se non ha
Equalizer APO, se gli effetti del profilo sono spenti o se stai regolando un'uscita che non è quella che suona. Se non
c'è nessun avviso e continui a non sentire nulla, crea un rapporto in **Impostazioni → Rapporto di diagnostica** e
invialo con la tua domanda: viene salvato sul desktop e copiato negli appunti, con la tua cartella utente nascosta. I
dettagli sono nel [riferimento tecnico](technical.it.md).
