# Referencia técnica de Lamek EQ

[Guía de uso](guia.md) · [English version](technical.md)

Esta referencia explica qué hace Lamek EQ por dentro, qué necesita de tu equipo y cómo funciona cada control. Es más
técnica que la [guía de uso](guia.md): si buscas un recorrido paso a paso con capturas, empieza por la guía. Todo lo que
aparece aquí sale del código fuente de la versión actual; los nombres de los controles son los de la app en español.

**Contenido**

1. [Qué es Lamek EQ y cómo funciona](#1-qué-es-lamek-eq-y-cómo-funciona)
2. [Qué necesita de ti](#2-qué-necesita-de-ti)
3. [La cadena de procesado](#3-la-cadena-de-procesado)
4. [Funciones, tarjeta a tarjeta](#4-funciones-tarjeta-a-tarjeta)
5. [Perfiles y dispositivos](#5-perfiles-y-dispositivos)
6. [Archivos, ajustes y datos](#6-archivos-ajustes-y-datos)
7. [Bandeja, inicio con Windows, apariencia y actualizaciones](#7-bandeja-inicio-con-windows-apariencia-y-actualizaciones)
8. [Diagnóstico y solución de problemas](#8-diagnóstico-y-solución-de-problemas)
9. [Desinstalación](#9-desinstalación)

---

## 1. Qué es Lamek EQ y cómo funciona

Lamek EQ es una interfaz y un generador de configuración para **Equalizer APO**, un motor de audio gratuito que se
instala como efecto de audio (APO) dentro del motor de sonido de Windows, salida por salida. Lamek EQ no se interpone
en el camino del audio: traduce tus ajustes a un archivo de texto con la sintaxis de Equalizer APO y Equalizer APO lo
aplica a todo lo que suena por cada salida.

### Arquitectura

| Pieza | Qué hace |
|---|---|
| `LamekEQ.exe` (app WPF, .NET 8) | Muestra los ajustes, los guarda y escribe la configuración de Equalizer APO. |
| Equalizer APO | Aplica filtros, convoluciones y el plugin dentro del motor de audio de Windows, por salida. |
| `lamekeq.txt` | El archivo que genera Lamek EQ, incluido desde `config.txt` de Equalizer APO. Una sección `Device:` por salida. |
| Respuestas al impulso `dev-*` | WAV que usa el 3D, generados por Lamek EQ para cada salida y cada frecuencia de muestreo admitida. |
| `LamekEQDsp.dll` | Plugin VST 2 propio, escrito en C, que Equalizer APO carga para los efectos dinámicos y el limitador. |

Cada vez que cambias algo, la app espera 450 ms sin más cambios, guarda `settings.json` y reescribe `lamekeq.txt` de
forma atómica (archivo temporal y renombrado). El estado de la app muestra «Aplicado» con la hora. Las respuestas al
impulso del 3D solo se regeneran cuando cambian los ajustes 3D de esa salida; los cambios de ecualización son
inmediatos.

### Lo que la app procesa por sí misma

Lamek EQ solo toca audio en cuatro casos, y ninguno procesa lo que oyes de otros programas salvo el último:

- **Analizador de espectro y protección auditiva**: escuchan una copia de la mezcla de la salida predeterminada mediante
  captura *loopback* de WASAPI. No añaden nada al sonido.
- **Test de vibración**: reproduce un tono senoidal en los auriculares elegidos.
- **Laboratorio**: reproduce los tonos del ajuste a tu oído y el sonido del escenario 3D. La comparación a ciegas no
  reproduce nada: solo cambia la configuración.
- **7.1 real**: captura lo que Windows envía a VB-CABLE, lo procesa en 3D y lo reproduce en tus auriculares. Este es el
  único caso en que la app está en el camino del audio.

### Qué sigue funcionando con la app cerrada

Todo lo que está escrito en `lamekeq.txt` lo aplica Equalizer APO aunque Lamek EQ no esté abierto: corrección de
auriculares, bandas, modos, graves, efectos del plugin, sonoridad, diálogo, crossfeed, 3D, balance y micrófono.

Necesitan la app abierta (aunque sea en la bandeja): el 7.1 real, el analizador, la protección auditiva, el modo
automático por app, los atajos de teclado, el menú de la bandeja, el mezclador y la búsqueda de actualizaciones. Al
salir, si el 7.1 real estaba activo, la salida de Windows vuelve a tus auriculares y sus ajustes 3D se escriben de nuevo
en `lamekeq.txt`.

---

## 2. Qué necesita de ti

### Equalizer APO instalado y activado en cada salida

Lamek EQ localiza Equalizer APO en el registro, en `HKLM\SOFTWARE\EqualizerAPO` (valores `InstallPath` y `ConfigPath`).
Si no están, prueba `C:\Program Files\EqualizerAPO` y su carpeta `config`.

Instalar Equalizer APO no basta: hay que activarlo en cada salida con su **Selector de dispositivos** (`DeviceSelector.exe`
desde Equalizer APO 1.4, `Configurator.exe` en versiones anteriores) y reiniciar. El botón **Selector de dispositivos**
de la app lo abre con permisos de administrador; al cerrarlo, la app vuelve a conectar con la lista de dispositivos de
Windows y relee todo.

Para saber si una salida tiene Equalizer APO, la app mira los efectos registrados del dispositivo en
`HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render\{GUID}\FxProperties` y comprueba si alguno es una
clase COM servida por `EqualizerAPO.dll`. Si no lo es, la salida lleva la etiqueta **Sin APO** y aparece un aviso con
el botón **Abrir selector**. Para micrófonos se mira la rama `Capture`.

La guía lo explica paso a paso en [Antes de empezar: Equalizer APO](guia.md#1-antes-de-empezar-equalizer-apo).

### La conexión única con Equalizer APO

La primera vez, el botón **Conectar con Equalizer APO** hace dos cosas:

1. Añade al final de `config\config.txt` una línea de comentario y la línea
   `Include: <carpeta config>\LamekEQ\lamekeq.txt`. Si `config.txt` es todavía la configuración de demostración que
   instala Equalizer APO (preamplificador de −6 dB, `Include: example.txt` y un `GraphicEQ` plano), la guarda como
   `config.txt.antes-de-lamekeq` y la sustituye. Si tiene ajustes tuyos, los deja y solo añade la inclusión.
2. Da al usuario actual permiso de modificación sobre la carpeta `config\LamekEQ`, y solo sobre ella. Como está dentro
   de `Program Files`, normalmente hace falta un aviso de UAC: la app se relanza elevada con
   `--setup-apo <carpeta config> <SID del usuario>`.

La conexión se considera lista cuando `config.txt` incluye el archivo, no queda la inclusión del nombre antiguo de la
app (OpenAural) y la carpeta es escribible. Si `config.txt` tiene otras líneas activas, el estado dice que esos ajustes
se suman a Lamek EQ en todos los dispositivos.

**HeSuVi activado.** Si `config.txt` tiene una línea `Include:` activa que apunta a HeSuVi, su virtualización se suma
al 3D de Lamek EQ en todas las salidas. Un aviso en el panel (y en el asistente de inicio) ofrece **Desactivar
HeSuVi**, que convierte esa línea en un comentario anteponiendo `# Lamek EQ (HeSuVi desactivado):`. Para recuperarla,
borra ese prefijo. Los archivos de HeSuVi siguen disponibles como cabeza en la tarjeta Espacio.

### Formato de la salida

- **Espacio (crossfeed y 3D) y Claridad de diálogo** solo actúan cuando la salida entrega **2 canales**: todas sus
  líneas van dentro de `If: ... inputChannelCount == 2`. Una salida configurada en Windows como 5.1 o 7.1 no recibe
  estos efectos.
- **Frecuencias de muestreo**: el 3D tiene respuestas al impulso para 44,1, 48, 88,2, 96, 176,4 y 192 kHz. A cualquier
  otra frecuencia el bloque 3D no se aplica. El crossfeed tiene coeficientes exactos para 32, 44,1, 48, 88,2, 96, 176,4,
  192, 352,8 y 384 kHz; a otras frecuencias usa los de 48 kHz. El resto de filtros y el plugin funcionan a cualquier
  frecuencia.
- **Modo compartido**: Equalizer APO trabaja dentro del motor de audio compartido de Windows. Los programas que abren
  la salida en modo exclusivo o por ASIO no pasan por él, así que tampoco por Lamek EQ.

### El plugin DSP

Volumen+, Modo noche, graves dinámicos, graves psicoacústicos, Realce de agudos, Vibración y la puerta y ganancia del
micrófono necesitan `LamekEQDsp.dll` junto a `LamekEQ.exe`. Si falta, esas tarjetas muestran «Falta el plugin Lamek EQ
DSP (LamekEQDsp.dll) junto a la app, así que esto no tiene efecto», la línea `VSTPlugin` no se escribe y los graves
dinámicos pasan a ser el estante fijo.

### VB-CABLE, solo para el 7.1 real

El 7.1 real necesita VB-CABLE (gratuito, de VB-Audio). La app busca una salida cuyo nombre empiece por «CABLE Input» y
contenga «VB-Audio», y exige que Windows la mezcle con 6 canales o más: hay que configurarla como 7.1 en la
configuración de sonido. Mientras falta algo, la
tarjeta muestra los tres pasos (instalar, poner en 7.1, activar) y solo detalla el que toca. El instalador de Lamek EQ
puede descargarlo e instalarlo desde la web oficial si marcas la opción.

### Volumen de Windows y sensibilidad de los auriculares

La protección auditiva estima el nivel en el oído a partir de la señal digital, del volumen de Windows de la salida y de
cuánto suenan tus auriculares con una señal a escala completa al 100 % de volumen. Sin ese último dato bien ajustado la
estimación puede desviarse; el valor por defecto es 100 dB SPL.

### Internet

Solo se usa para buscar y descargar correcciones (AutoEQ y squig.link) y para comprobar actualizaciones en GitHub. El
resto funciona sin conexión. Detalles en [Privacidad](#privacidad).

---

## 3. La cadena de procesado

Para cada salida con un perfil activo y los efectos encendidos, `lamekeq.txt` contiene una sección que empieza por
`Device:` con el GUID del dispositivo (en minúsculas y en mayúsculas). Equalizer APO ejecuta las líneas en orden, así
que este es el orden real del procesado:

| Paso | Qué es | Dónde se procesa |
|---|---|---|
| 1 | `Preamp`: preamplificador automático contra la saturación | Equalizer APO |
| 2 | Corrección de auriculares (AutoEQ o squig.link), por oído si es por separado, con la ganancia de cada canal (balance), y justo después el ajuste a tu oído, propio de cada oído | Equalizer APO |
| 3 | Tus bandas paramétricas | Equalizer APO |
| 4 | Ecualización del modo de sonido | Equalizer APO |
| 5 | Estante de graves fijo (si los graves no son dinámicos) | Equalizer APO |
| 6 | `LoudnessCorrection`: compensación de sonoridad | Equalizer APO |
| 7 | Claridad de diálogo (mid/side, solo estéreo) | Equalizer APO |
| 8 | Crossfeed (mid/side, solo estéreo) o 3D (convolución mid/side, solo estéreo y frecuencias admitidas) | Equalizer APO |
| 9 | Plugin: puerta, graves psicoacústicos, graves dinámicos, vibración, realce de agudos, modo noche y Volumen+, limitador | `LamekEQDsp.dll` |

Detrás de todas las salidas va la sección del micrófono, si está activado, y al final `Device: all`, para que lo que
venga después en `config.txt` vuelva a aplicarse a todos los dispositivos.

### Ejemplo simplificado

Una salida con corrección AutoEQ, modo Música, 3D y el plugin activo. Los valores del preamplificador y de los filtros
de corrección son de ejemplo; las líneas del modo Música y de los graves son las que genera ese modo.

```
# Generado por Lamek EQ. No lo edites a mano: se sobrescribe al guardar.

# Auriculares — Perfil 1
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
# ... el mismo bloque con mid_48000.wav y side_48000.wav, y así hasta 192000 ...
EndIf:
# Plugin Lamek EQ DSP (...) con limitador (techo −1 dBFS)
VSTPlugin: Library "C:\Program Files\EqualizerAPO\config\LamekEQ\LamekEQDsp-0123456789ab.dll" ChunkData "Qm9vc3Q9..."

# Restaurar: lo que venga después en config.txt vuelve a aplicarse a todos los dispositivos
Device: all
```

Cómo leerlo:

1. `Preamp` es el preamplificador automático (ver más abajo).
2. Las líneas `Filter:` son biquads de segundo orden: `PK` campana, `LSC` estante de graves, `HSC` estante de agudos,
   con frecuencia, ganancia y Q. Primero la corrección, después tus bandas, después el modo (aquí el `HSC` de 9 kHz
   de Música) y por último el estante de graves.
3. El bloque 3D convierte L/R en mid/side con `Copy` (L pasa a ser L+R y R pasa a ser L−R), convoluciona cada señal con
   su respuesta al impulso y vuelve a L/R. Hay un `If`/`ElseIf` por frecuencia de muestreo; sin `Else`, a otra
   frecuencia o con otro número de canales no se aplica nada.
4. `VSTPlugin` carga la copia del plugin y le pasa los ajustes en `ChunkData`: un texto como
   `Boost=0.500;Night=0.000;Bass=...` codificado en base64, con todos los valores entre 0 y 1.

### El preamplificador automático

Lamek EQ calcula el `Preamp` para que la cadena no sature, sumes lo que sumes. Sobre una rejilla de 48 puntos por octava
entre 20 Hz y 20 kHz busca la ganancia máxima de:

- la ecualización completa de cada oído (corrección, ajuste a tu oído, bandas, modo, estante de graves y ganancia del
  canal), calculada a 48 kHz;
- más la ganancia del 3D, tomada como 2·max(|Mid|, |Side|) y promediada en potencia en ±1/12 de octava para no seguir
  los picos estrechos de las reflexiones;
- más el realce de Claridad de diálogo en la banda de la voz.

El resultado es `Preamp = −(max(0, pico) + 0,3 dB + armónicos)`, donde «armónicos» reserva 3 dB × intensidad de los
graves psicoacústicos más 2 dB × intensidad del realce de agudos. Se redondea a 0,1 dB. El perfil admite además una
ganancia extra (`extraPreampDb`, solo valores negativos cuentan) que no tiene control en la ventana. La línea `Preamp:`
del archivo de AutoEQ no se usa: Lamek EQ solo toma sus filtros.

El preamplificador también se comunica al plugin (parámetro `Pre`, hasta 30 dB), para que sus detectores de nivel
juzguen el nivel original de la pista y no el ya atenuado.

---

## 4. Funciones, tarjeta a tarjeta

En la vista de lista, la app agrupa las tarjetas en **Personalización**, **Extras**, **Fidelidad** y **Efectos**. Aquí
se describen en este orden: Personalización, Fidelidad, Efectos y Extras.

**Grupo Personalización**

### Modo de sonido

Un modo es una capa de ecualización (la «voz» del modo) que se aplica mientras está activo, más unos valores de graves y
3D que se copian al perfil al elegirlo y que puedes seguir ajustando.

| Modo | Ecualización del modo | Graves al elegirlo | 3D al elegirlo |
|---|---|---|---|
| Fidelidad | ninguna | apagados | apagado |
| Música | HSC 9 kHz +1 dB Q 0,7 | +3 dB, 100 Hz | estéreo, amplitud 35 %, sala 15 % |
| Cine | PK 300 Hz −1 dB Q 0,8; PK 2,5 kHz +2 dB Q 1 | +6 dB, 80 Hz | 7.1, amplitud 65 %, sala 45 %, centro 75 %, traseros 65 % |
| Juego | LSC 120 Hz −2,5 dB Q 0,7; PK 3,2 kHz +3 dB Q 0,9; HSC 8 kHz +1,5 dB Q 0,7 | apagados | 7.1, amplitud 80 %, sala 12 %, centro 40 %, traseros 80 % |
| Voz | LSC 160 Hz −6 dB Q 0,7; PK 3 kHz +3 dB Q 1; PK 6,5 kHz −1,5 dB Q 2 | apagados | apagado |
| A tu gusto | LSC 110 Hz (−6 a +12 dB) Q 0,7; PK 2,2 kHz (±6 dB) Q 0,7; HSC 7 kHz (±8 dB) Q 0,7: lo que diga cada perfil | apagados | sin cambios |
| Personalizado | ninguna | sin cambios | sin cambios |

Al cambiar de modo se conservan tus elecciones personales: graves fijos o dinámicos, la cabeza (HRTF), el tipo de sala
y el 7.1 si lo habías elegido. Un modo con 3D, y también Fidelidad, apaga el crossfeed.
La «voz» del modo no es editable (salvo en A tu gusto); la ves sumada en la gráfica.

### Respuesta del ecualizador

Dibuja la suma en dB de la corrección, el ajuste a tu oído, tus bandas, la ecualización del modo y el estante de
graves (curva **Total**), y
aparte la corrección sola (**Solo corrección de auriculares**). Se calcula con los coeficientes de los biquads a 48 kHz,
12 puntos por octava. No incluye el 3D, el crossfeed, el diálogo, la sonoridad ni los efectos del plugin. Si los filtros
de cada oído son distintos, **Total** es la media de los dos en dB; la curva de la corrección sola es la del izquierdo.

### Ecualizador paramétrico

Tus propias bandas, aplicadas después de la corrección de auriculares. Cada banda es un biquad del «Audio EQ Cookbook»
de RBJ, que es la forma que usa Equalizer APO para `PK`, `LSC` y `HSC` con Q.

| Parámetro | Rango |
|---|---|
| Tipo | Campana (`PK`), Estante graves (`LSC`), Estante agudos (`HSC`) |
| Frecuencia | 20 Hz – 20 kHz |
| Ganancia | −24 a +24 dB |
| Q | 0,1 – 20 |

Una banda nueva empieza como campana de 1 kHz, 0 dB, Q 1. Cada banda puede desactivarse sin borrarla. **Vaciar** quita
todas. El preamplificador se recalcula solo.

### Potenciador de graves

Un estante de graves con Q 0,707.

| Parámetro | Rango | Por defecto |
|---|---|---|
| Intensidad | 0 – 15 dB | 6 dB |
| Hasta qué frecuencia | 40 – 200 Hz | 90 Hz |
| Dinámico | sí / no | no |

- **Fijo**: un `Filter: ON LSC` en Equalizer APO.
- **Dinámico**: el estante se mueve al plugin y su ganancia cambia con la música. Un detector toma la señal central
  ((L+R)/2), la filtra con un paso bajo (Q 0,707) en la misma frecuencia y mide su nivel cuadrático medio con una
  constante de 50 ms. Si el grave reforzado superaría −12 dBFS, la ganancia se reduce hacia ese techo con rodilla suave
  de 6 dB y relación 4:1, sin bajar nunca de 0 dB (el estante nunca recorta). Ataque 30 ms, liberación 400 ms. El
  estante es un filtro de variable de estado (SVF trapezoidal) que admite cambios de coeficientes sin clics.

Sin el plugin, los graves dinámicos funcionan como estante fijo.

### Graves psicoacústicos

Añade armónicos de los graves profundos para que el oído perciba la fundamental aunque el transductor no la reproduzca.
Requiere el plugin.

| Parámetro | Rango | Por defecto |
|---|---|---|
| Intensidad | 0 – 100 % | 50 % |
| Graves por debajo de | 40 – 160 Hz | 100 Hz |

Procesado: señal central (L+R)/2 → paso bajo Butterworth de 4.º orden en la frecuencia elegida → rectificador de onda
completa (|x|, que genera la octava y otros armónicos pares) → paso alto Butterworth de 4.º orden en la misma
frecuencia → paso bajo de 2.º orden a 4 veces esa frecuencia → ganancia 2 × intensidad → sumado a los dos canales.

### Realce de agudos

Un excitador: genera armónicos de los agudos en lugar de subir su nivel. Requiere el plugin.

| Parámetro | Rango | Por defecto |
|---|---|---|
| Intensidad | 0 – 100 % | 40 % |
| Agudos por encima de | 2 – 8 kHz (pasos de 100 Hz) | 4 kHz |

Procesado, por canal para conservar la imagen estéreo: paso alto Butterworth de 4.º orden en la frecuencia elegida →
rectificador de onda completa → paso alto de 4.º orden a 1,4 veces esa frecuencia (deja fuera los productos graves del
rectificador) → paso bajo de 2.º orden a 18 kHz → ganancia 1,5 × intensidad → sumado a la señal.

### Compensación de sonoridad

Usa el comando `LoudnessCorrection` del propio Equalizer APO, que sigue el volumen de Windows de esa salida: por debajo
del volumen de referencia mantiene graves y agudos mientras baja el medio, según las curvas de igual sonoridad.

| Parámetro | Rango | Por defecto |
|---|---|---|
| Plano con el volumen de Windows en | −40 a 0 dB (pasos de 1 dB) | el volumen actual al activarlo por primera vez |
| Intensidad | 0 – 100 % | 50 % |

Línea generada:
`LoudnessCorrection: State 1 ReferenceLevel <referencia> ReferenceOffset 0 Attenuation <intensidad>`.
**Usar el volumen actual** copia el volumen de Windows de esa salida, en dB, como referencia.

### Volumen+

Ganancia de 0 a 12 dB (por defecto 6 dB) dentro del plugin, antes de su limitador. Así puede sonar más fuerte que el
100 % de Windows sin superar −1 dBFS. Requiere el plugin.

### Modo noche

Un nivelador dentro del plugin. Requiere el plugin.

- Detector: media cuadrática de un polo con constante de 30 ms, sumando el preamplificador para medir el nivel original.
- Compresión por encima de −24 dBFS con rodilla suave de 12 dB y relación 1 + 4 × intensidad (de 1:1 a 5:1).
- Ganancia de compensación de 10 × intensidad dB que sube los pasajes bajos; se desvanece entre −50 y −60 dBFS para no
  levantar el ruido de fondo.
- Ataque 10 ms, liberación 250 ms. La salida pasa por el limitador.

### Claridad de diálogo

Se procesa en Equalizer APO, solo con 2 canales. Convierte a mid/side, aplica una campana de 2,5 kHz con Q 0,6 de
+6 × intensidad dB al centro (mid) y de −2 × intensidad dB a los lados (side), y vuelve a L/R. Intensidad de 0 a 100 %,
por defecto 50 %. Subir el centro también estrecha la imagen en esa banda: un sonido panoramizado a un lado se filtra
al otro a unos −12 dB con intensidad del 50 %. El realce del centro se incluye en el cálculo del preamplificador.

### Balance

De −6 a +6 dB. Un valor positivo baja el canal izquierdo y uno negativo el derecho; nunca se sube ningún canal. Con
balance, con corrección por oído o con un ajuste a tu oído distinto en cada lado, la sección del dispositivo usa
`Channel: L` y `Channel: R` con un `Preamp` propio
para cada canal (en Equalizer APO los preamplificadores de un canal se suman al general) y después `Channel: all` para
los filtros comunes.

**Grupo Fidelidad**

### Tus auriculares (AutoEQ y squig.link)

Dos fuentes, elegidas con el selector **AutoEQ | squig.link**:

- **AutoEQ**: la app descarga el índice `results/INDEX.md` del repositorio público de AutoEQ (GitHub) y lo guarda 7
  días. La búsqueda ignora mayúsculas y acentos, exige todas las palabras y, entre resultados parecidos, prefiere las
  fuentes en este orden: oratory1990, crinacle, Rtings, Innerfidelity, Headphone.com Legacy. Al elegir un modelo descarga su archivo `ParametricEQ.txt` y usa sus
  filtros.
- **squig.link**: la app lee la lista de sitios de squig.link y el `phone_book.json` de cada base de datos (15 s de
  tiempo máximo por base), deja fuera a los reseñadores que no permiten búsquedas entre sitios y guarda el índice 7
  días. Al elegir una medición, descarga la medición y la **Curva objetivo** y calcula una corrección propia.

Para squig.link hay 15 curvas objetivo, siempre todas en la lista. Si la elegida no corresponde al tipo de medición,
se usa la primera de su tipo.

- **IEM y earbuds**: Harman IE 2019, Super 22, Super 21, Crinacle Neutral 2023, Precogvision, RikudouGoku y Banbeucmas.
- **B&K 5128**: Diffuse Field, Diffuse Field −10 dB tilt, Harman MoA 2025 y JM-1 −10 dB tilt.
- **Diadema**: Harman 2015, KEMAR DF 10 dB tilt, Super OE y Sennheiser HD 600.

El ajuste de squig.link (`EqOptimizer`):

- Muestrea medición y objetivo en una rejilla de 1/24 de octava, suaviza la medición (más en agudos) y alinea niveles
  entre 300 Hz y 3 kHz.
- Pondera el error: peso completo entre 30 Hz y 6 kHz, decreciente hasta 16 kHz y nulo por encima.
- Limita lo que pide la corrección a +8 dB de realce y −15 dB de recorte.
- Coloca un estante de graves (105 Hz) y uno de agudos (10 kHz), y después hasta 8 campanas en la mayor desviación
  restante, con Q entre 0,4 y 6, refinando todo por descenso por coordenadas. Para cuando el error ponderado baja de
  0,4 dB y descarta filtros de menos de 0,4 dB.

Opciones adicionales con squig.link:

- **Promediar con N medición(es) más**: usa la media normalizada de las mediciones del mismo modelo de otros
  reseñadores.
- **Corregir cada oído por separado** (solo con una medición): ajusta los canales izquierdo y derecho por separado y
  compensa su diferencia de nivel en el medio bajando el lado más fuerte. El interruptor se oculta mientras la
  corrección está desactivada.
- **Ver medición** abre la gráfica del reseñador.

El interruptor de la tarjeta desactiva la corrección sin borrarla; **Quitar** la elimina. Si el perfil aún tiene un
nombre automático («Perfil 1»), toma el nombre de los auriculares.

**Otro modelo como objetivo.** Con squig.link, la corrección puede ajustarse a la medición de otros auriculares en lugar de a
una curva objetivo; el cálculo es el mismo. Los resultados se ordenan por lo comparables que son: la misma base de datos que
tu medición, otra del mismo tipo y otra de otro tipo (el equipo de medida cambia la curva tanto como un auricular). El perfil
guarda solo la referencia del modelo imitado.

### Medición frente a la curva objetivo

Solo aparece cuando la corrección tiene una medición disponible. Dibuja la medición (**Medida**), el **Objetivo** y la
medición más toda la ecualización del perfil (**Con tu EQ**), alineadas entre 300 Hz y 3 kHz. Debajo da la desviación
RMS ponderada respecto al objetivo sin EQ y con tu EQ, con la misma ponderación del ajuste. Con corrección por oído
dibuja cada oído; el derecho en tono más claro.

El ajuste a tu oído queda fuera de esta gráfica: compensa tus oídos, no los auriculares.

### Laboratorio

Cuatro herramientas, cada una en su ventana, para la salida que se edita al abrirlas. Solo hay una abierta a la vez,
contando el test de vibración. No se abren si el 7.1 real suena en esos auriculares, y las que reproducen sonido
(ajuste y escenario) necesitan una salida de 2 canales o más.

**Qué recibe Equalizer APO mientras tanto.** La sección de esa salida en `lamekeq.txt` se escribe con una versión
temporal del perfil:

| Herramienta | Qué se escribe | Cuándo |
|---|---|---|
| Ajuste a tu oído | Solo la corrección de auriculares del perfil. | Durante la prueba |
| Afinador a tu gusto | La versión que suena, con el volumen igualado. Al final, tu tono o el perfil como estaba. | De **Empezar** hasta cerrar la ventana |
| Comparación a ciegas | La opción que suena («1» o «2»), con el volumen igualado. | De **Empezar** a la última ronda |
| Escenario 3D | El perfil sin 3D ni crossfeed (se aplicarían dos veces). | Mientras suena |

Lo que nunca cambia: los ajustes guardados, las demás salidas y el micrófono. Cambiar de perfil a mano o por una regla
no interrumpe la versión temporal. Al terminar, al cerrar la ventana o al salir de la app se vuelve a escribir el
perfil guardado; si la app se cerró de golpe, lo hace el siguiente inicio (ver `test-running` en la sección 6).

#### Ajuste a tu oído

**La prueba** (`HearingTest`) sigue el procedimiento Hughson–Westlake modificado, primero con el oído izquierdo y
después con el derecho, a 1, 2, 3, 4, 6 y 8 kHz y por último a 500 Hz. Cada presentación son tres pulsos suaves (0,94
s en total).

- **Pasos**: baja 10 dB tras cada tono oído y sube 5 dB tras cada uno no oído (10 dB mientras no se haya oído ninguno
  en esa frecuencia). El umbral es el primer nivel que se oye dos veces al subir.
- **Nivel inicial**: −50 dBFS en el primer tono; en los demás, 20 dB por encima del umbral anterior, con un máximo de
  −30 dBFS.
- **Límites**: entre −110 y −20 dBFS. Dos tonos oídos en el mínimo o dos perdidos en el máximo cierran esa frecuencia
  con ese nivel y un aviso para repetir con otro volumen. A las 24 presentaciones se toma el nivel más bajo oído al
  subir.
- **Ventana de respuesta**: cuenta lo que se pulse hasta 1,9 s después de empezar el tono. Antes de 0,13 s no puede
  ser una respuesta y la presentación se repite. Entre tonos hay una pausa al azar de 0,55 a 1,5 s, que vuelve a
  empezar si se pulsa durante ella.
- **Controles en silencio**: pasados al menos tres tonos desde el anterior, cada presentación tiene un 22 % de
  probabilidad de no sonar. Con cuatro controles o más y más del 34 % respondidos, el resultado se marca como no
  fiable.
- **Volumen**: si el volumen de Windows se aleja más de 1 dB del inicial, la prueba espera a que vuelva.

**De los umbrales a la ecualización** (`HearingFit`):

1. A cada umbral se le resta la curva de referencia ISO 389-7 (oyentes jóvenes, campo libre): 4,4 dB a 500 Hz; 2,4 a 1
   kHz; −1,3 a 2 kHz; −5,8 a 3 kHz; −5,4 a 4 kHz; 4,3 a 6 kHz y 12,6 a 8 kHz. Es la adecuada para auriculares
   corregidos hacia una curva que incluye la ganancia del oído.
2. El cero, común a los dos oídos, es la mediana de 500 Hz, 1 kHz y 2 kHz del oído que mejor oye esa zona. Así
   desaparecen el volumen y la sensibilidad de los auriculares, que no se conocen, y se conserva la diferencia entre
   oídos. Lo que queda es el exceso de cada tono.
3. Ganancia = min(9 dB, ½ × (exceso − 5 dB)) × intensidad, nunca menos de 0. Los 5 dB de margen cubren la
   incertidumbre de la prueba. Se devuelve solo la mitad porque los sonidos fuertes se oyen casi normales aunque el
   umbral haya subido. La **Intensidad** va de 0 a 100 % (70 % por defecto, es decir, 6,3 dB como mucho).
4. Una campana (`PK`) por frecuencia, con Q 1,4 por debajo de 2,5 kHz y 2,4 por encima. Las ganancias se ajustan de
   forma iterativa para que la curva conjunta pase por los valores buscados, y se descartan las de menos de 0,2 dB.

**El resultado** nombra la frecuencia con más diferencia entre oídos si llega a 10 dB, y los agudos si el exceso medio
a 6 y 8 kHz llega a 12 dB. Si algún exceso alcanza 35 dB, recomienda una revisión. No es una prueba médica ni da
niveles absolutos.

**En el perfil** se guardan los umbrales, la fecha, la intensidad, los filtros y la corrección que estaba activa. Si
después cambian el modelo, la fuente o la curva objetivo, o se desactiva la corrección, la tarjeta avisa de que hay
que repetir la prueba.

#### Afinador a tu gusto

Doce rondas, cuatro por control (graves, agudos y voces, alternados). En cada una suenan dos versiones que solo difieren en
un control, con los otros dos en su mejor estimación y el volumen igualado como en la comparación a ciegas. El modo pasa a
ser A tu gusto y los efectos de graves se apagan mientras dura.

Cada control guarda una distribución de probabilidad sobre su rango, en pasos de 0,5 dB. Cada respuesta la actualiza con un
modelo sencillo: se prefiere la versión más cercana al gusto propio, con más seguridad cuanto mayor es la diferencia, y un 5 %
de respuestas son despistes. Los dos valores de cada ronda se separan de la estimación entre 2 y 5 dB, según lo segura que
sea. El resultado es la media, redondeada a 0,5 dB; por debajo de 1 dB cuenta como «igual». Quien no nota diferencias acaba
cerca de cero.

#### Comparación a ciegas

Compara dos opciones en 10 rondas, con la música que ya esté sonando: los perfiles de la salida, **Sin efectos** (un
perfil vacío) y, si hay corrección, **Solo corrección de auriculares** (incluye el ajuste a tu oído).

**Volumen igualado** (`LoudnessMatch`). La sonoridad de cada opción se estima como la media en potencia de la
ecualización de los dos oídos sobre un espectro musical típico (plano hasta 500 Hz y −4 dB por octava por encima, de
31,5 Hz a 16 kHz), con la ponderación K de ITU-R BS.1770, más el preamplificador automático y la ganancia de Volumen+.
La más fuerte se baja hasta la otra; nunca se sube nada, así que no puede saturar.

Es una estimación, no una medida de tu música. Da por hecho que el 3D y el crossfeed no cambian el nivel y cuenta los
graves dinámicos como el estante fijo. No calcula lo que aportan el modo noche (la ventana lo avisa), la compensación
de sonoridad, la claridad de diálogo, los graves psicoacústicos, el realce de agudos, la vibración ni el limitador.

**Orden.** Cada ronda sortea de nuevo qué opción es «1». Se cambia con los botones, las teclas 1 y 2 o las flechas, y
solo se puede elegir tras oír las dos. Antes de empezar se escriben ambas una vez: las respuestas al impulso de los
tres últimos ajustes 3D quedan en memoria, y así cambiar cuesta lo mismo hacia los dos lados.

**Resultado.** Prueba binomial bilateral sobre las rondas con preferencia (las de **No noto diferencia** no cuentan):
p = 2 × P(X ≥ k), con X ~ B(n, ½). Hay ganador claro si p < 0,05, es decir, si el azar solo lo daría menos de una vez
de cada veinte: 9 de 10, 8 de 9 o, sin ningún voto en contra, a partir de 6 de 6. Si el ganador es un perfil, un botón
lo activa.

#### Escenario 3D

**Cálculo** (`OrbitScene`). La app sintetiza un bucle de unos 3 s (**Ritmo**, **Melodía** o **Pasos**; no hay
grabaciones) y lo calcula de antemano cada 5°, de 0 a 180°, por convolución circular; el lado izquierdo es el reflejo
del derecho. Al sonar solo mezcla los dos ángulos vecinos. Lo reproduce la propia app por WASAPI compartido, con el
frente a −20 dBFS RMS como máximo y picos por debajo de −3 dBFS.

**Cabeza y sala.** Se puede elegir **Modelo**, **KU 100** y el archivo SOFA o HeSuVi del perfil. **Con sala** usa el
tipo de sala del perfil y su cantidad, con un mínimo del 25 %; sin ella solo queda el sonido directo. Un archivo
HeSuVi trae su propia sala, y la fuente se reparte entre sus dos altavoces más cercanos. A diferencia del 3D de la
tarjeta Espacio, aquí no se aplica la compensación de timbre.

**Dar vueltas a mi alrededor** gira a 40° por segundo. **Sin 3D (comparar)** cambia a un reparto simple entre
izquierda y derecha.

**Reto.** Ocho rondas, una por cada sector de 45°, en orden aleatorio y hasta unos 16° fuera del centro del sector.

- El error es el ángulo entre la respuesta y la dirección real, de 0 a 180°.
- Hay cambio delante/detrás si la respuesta cae en la mitad equivocada y su reflejo queda más de 20° más cerca y a 60°
  o menos de la dirección real. Se cuenta aparte, y en la media entra el error del reflejo.
- **Tu mejor cabeza** es la de menor error medio + 60° × proporción de cambios, cuando se ha jugado con dos o más. Las
  puntuaciones se pierden al cerrar la ventana.

**Usar «…» en mi perfil** pone esa cabeza en el perfil, enciende el 3D y apaga el crossfeed.

**Grupo Efectos**

### Vibración

Para cascos con transductores hápticos, que vibran con los graves profundos. Refuerza la banda a la que reaccionan.
Requiere el plugin.

| Parámetro | Rango | Por defecto |
|---|---|---|
| Fuerza | 0 – 100 % (hasta unos +14 dB en la banda) | 50 % |
| Rango de vibración: inicio, pico, fin | 15 – 150 Hz (escala logarítmica) | 15 – 80 Hz, pico 48 Hz |
| Vibración extra | 0 – 100 % | 30 % |
| Solo golpes | 0 – 100 % | 0 % |
| Seguir el modo de sonido | sí / no | sí |

Procesado en el plugin, sobre la señal central (L+R)/2:

- **Banda**: hasta 9 filtros paso banda de 2.º orden repartidos en escala logarítmica entre el inicio y el pico y entre
  el pico y el fin (unos dos por octava), con peso 1 en el pico y 0,2 en los bordes y Q entre 1,4 y 4 según la
  separación. Su suma se normaliza a ganancia unidad en el pico y se **añade** a la señal, de modo que ninguna
  frecuencia se recorta. Un rango de menos del 5 % es una sola campana con Q 2.
- **Vibración extra**: toma la octava superior al pico (paso banda en 2× pico, Q 1), genera con un biestable con
  histéresis una onda a la mitad de su frecuencia, la suaviza con un paso bajo de 4.º orden a 1,3× pico y la suma.
- **Solo golpes**: compara la potencia a corto plazo (30 ms) con la de largo plazo (400 ms) y deja pasar la vibración en
  los ataques; una nota grave sostenida deja de vibrar.
- **Limitador propio**: la señal de vibración añadida nunca supera 0,35 de escala completa (unos −9 dBFS), con ataque de
  1 ms y liberación de 150 ms. Después pasa por el limitador general.
- **Seguir el modo de sonido**: multiplica la fuerza por 1 en Cine, Juego y Personalizado, por 0,7 en Música y A tu gusto y por 0 en
  Voz y Fidelidad.

El **Test de vibración…** reproduce en esos auriculares un tono senoidal de 15 a 150 Hz, a mano o con un barrido de 30
s, mientras marcas dónde vibra más. Mientras suena el tono, la app escribe ese dispositivo con los efectos apagados para
que la ecualización no altere la prueba; tus ajustes guardados no cambian y, si cierras la app con el test abierto, la
configuración normal se vuelve a escribir al salir.

### Espacio

Una sola elección: **Apagado**, **Crossfeed** o **3D**. Los dos efectos dan forma a la imagen estéreo y nunca se
combinan: activar uno apaga el otro, y si un perfil los tuviera los dos, solo se escribe el 3D. Ambos requieren una
salida de 2 canales. Con el 7.1 real sonando en los auriculares que se editan, esta elección se oculta (ver «7.1 real»
más abajo). La guía lo cuenta en [Espacio: 3D y crossfeed](guia.md#8-espacio-3d-y-crossfeed).

La línea **Con efecto ahora: …** lista los programas con una sesión de audio activa en esa salida, sin los sonidos del
sistema; con el 7.1 real, los que suenan por el cable. Se actualiza cada 2 s con la ventana a la vista y no aparece
con Espacio apagado. Un programa en modo exclusivo o ASIO se salta Equalizer APO. Bajo **Cabeza**, un enlace abre el
[Escenario 3D](#escenario-3d).

#### Crossfeed

Cada oído recibe una parte del canal contrario, filtrada en paso bajo y algo retrasada, como con altavoces. Se construye
en mid/side para que los sonidos centrados no cambien de timbre:

- Camino cruzado X = g / (1 + s/ωc), un paso bajo de primer orden con esquina en 700 Hz. Su retardo de grupo, de unos
  0,2 ms, hace de retardo interaural.
- Con L' = L + X·R y R' = R + X·L normalizados por la ganancia del centro (1 + X), el mid queda intacto y el side pasa
  por (1 − X)/(1 + X): un estante de graves de primer orden que estrecha la imagen solo en graves.
- El filtro se escribe como `Filter: ON IIR Order 1 Coefficients b0 b1 1 a1`, por transformada bilineal con
  predistorsión en la esquina, para cada frecuencia de muestreo de la lista (ver sección 2).

**Intensidad** de 0 a 100 % (por defecto 50 %) lleva el nivel del camino cruzado en graves de −12 dB a −4,5 dB
(fórmula: −12 + 7,5 × intensidad). La tarjeta muestra ese valor como «Mezcla … dB».

#### 3D

Un virtualizador binaural: altavoces virtuales en una sala, renderizados para cada oído y aplicados por convolución.

**Cómo se aplica.** Como la disposición de altavoces es simétrica, todo se reduce a dos respuestas al impulso, *Mid* y
*Side*: con M = L + R y S = L − R, oído izquierdo = Mid∗M + Side∗S y oído derecho = Mid∗M − Side∗S. Esto equivale
exactamente a convolucionar cada altavoz virtual con su par de respuestas de cabeza. Lamek EQ genera `mid_<fs>.wav` y
`side_<fs>.wav` (WAV mono, coma flotante de 32 bits) para las seis frecuencias admitidas, en la carpeta `dev-<últimos 12
dígitos hex del GUID>` de cada salida.

**Cabeza (HRTF).** Un selector segmentado **Modelo · KU 100 · SOFA · HeSuVi**: una sola fuente a la vez, guardada en el
perfil como un único archivo de cabeza (elegir otra sustituye a la anterior). Debajo se muestra la fuente en uso y solo
el panel de la elegida; Modelo y KU 100 no tienen panel.

- **Modelo**: modelo de cabeza esférica de Brown y Duda (1998), radio 8,75 cm, velocidad del sonido 343 m/s. Retardo
  interaural tipo Woodworth y filtro de sombra de la cabeza de un polo y un cero, transformado por bilineal. Retardos
  fraccionarios con sinc enventanada.
- **KU 100**: la cabeza artificial Neumann KU 100 medida del conjunto SADIE II (sujeto D1, Universidad de York, licencia
  Apache 2.0). Va incluida junto a la app en `Hrtf\sadie-ii-d1.oahrtf`.
- **SOFA**: archivos AES69 «SimpleFreeFieldHRIR» (SADIE II, HUTUBS, ARI, conversiones de CIPIC…), leídos con PureHDF.
  **Importar SOFA…** conserva solo las direcciones a ±15° del plano horizontal y guarda una copia compacta (`.oahrtf`)
  en `%APPDATA%\LamekEQ\hrtf`; un archivo sin mediciones a menos de ±30° de elevación se rechaza. Para cada dirección se
  usa la medición más cercana (distancia de círculo máximo) y se remuestrea si hace falta (sinc con ventana de Hann, 32
  cruces por cero a cada lado). El panel lista las copias `.oahrtf` de esa carpeta, de la más reciente a la más
  antigua (fecha de modificación); elegir una la carga sin volver a leer el SOFA original.
- **HeSuVi**: un WAV HRIR de HeSuVi de 7 o 14 canales (enteros de 16/24/32 bits o coma flotante de 32/64 bits), con la
  respuesta de cada altavoz de un 7.1 a cada oído. Se leen como mucho 1 s. Cada par se hace simétrico (media del
  altavoz izquierdo y del derecho reflejado) y el centro se toma con ganancia 2, como reparte HeSuVi. Al usarlo, el
  archivo se copia en `%APPDATA%\LamekEQ\hrir`. El panel lista primero esas copias (de la más reciente a la más antigua
  por fecha de modificación) y después los archivos de un HeSuVi instalado (`config\HeSuVi\hrir`) que aún no se han
  copiado (mismo nombre de archivo); **Importar HeSuVi…** abre el diálogo en esa carpeta si existe. Un archivo HeSuVi
  trae sus propias posiciones y sala, así que **Amplitud del escenario** y la sala no se aplican y se ocultan, y el
  panel lo indica. Lamek EQ no incluye archivos HeSuVi.
- Pulsar **SOFA** o **HeSuVi** carga el primer archivo de su lista (el más reciente; en HeSuVi, si no hay copias, el
  primero del HeSuVi instalado). Si la lista está vacía abre el diálogo de importación; si se cancela, la cabeza no
  cambia. Cargar un archivo SOFA o HeSuVi pone Espacio en 3D. **Modelo** y **KU 100** vuelven a las cabezas incluidas;
  las copias importadas se conservan.

**Altavoces virtuales.**

| Disposición | Altavoces |
|---|---|
| Estéreo | par frontal a ±(20° + 25° × amplitud), de 20° a 45° |
| 5.1 | frontal + centro a 0° alimentado por el mid + traseros a ±110° alimentados por el side, con 12 ms de retardo |
| 7.1 | frontal + centro + laterales a ±90° (10 ms) + posteriores a ±145° (19 ms), cada par a −3 dB respecto al trasero del 5.1 |

**Canal central (voces)** da al centro una ganancia de 0,6 × nivel y **Traseros (ambiente)** de 0,8 × nivel, ambos de 0
a 100 % (por defecto 50 %). Los retardos separan los altavoces derivados de los frontales.

**Escenario y sala.** La sala es una caja rectangular con reflexiones tempranas por el método de las imágenes hasta 3.er
orden (paredes más reflectantes que suelo y techo) y una cola difusa de ruido filtrado a 6 kHz con caída exponencial,
independiente para cada oído. Reflexiones y cola pasan por un paso alto Butterworth de 4.º orden a 150 Hz: la sala no
lleva graves.

| Tipo de sala | Dimensiones | Altavoces a | Reverberación (RT60, sala 0 → 100 %) | Longitud de la respuesta |
|---|---|---|---|---|
| Estudio | 5 × 4,2 × 2,8 m | 1,4 m | 0,12 → 0,28 s | 0,30 s |
| Salón | 5,5 × 6,5 × 2,8 m | 1,8 m | 0,18 → 0,50 s | 0,30 s |
| Cine | 14 × 10 × 6 m | 4 m | 0,35 → 0,95 s | 0,70 s |

**Sala (reflexiones y reverberación)** de 0 a 100 % (por defecto 40 %) controla el nivel de reflexiones y cola y el
RT60. Con la sala a 0 las respuestas duran 0,10 s y solo hay sonido directo. **Amplitud del escenario** (por defecto
50 %) mueve el par frontal.

**Compensación de timbre y nivel.** Tras generar las respuestas se aplica un filtro de fase mínima que invierte la
coloración suavizada en fracciones de octava (limitada a −12…+9 dB y constante fuera de 30 Hz – 16 kHz), para que el 3D
añada espacio sin cambiar el equilibrio tonal; el rizado estrecho se deja a propósito. Después se iguala el nivel por
energía entre 200 Hz y 4 kHz para fuentes centradas y panoramizadas, de modo que activar el 3D no suene más fuerte que
apagarlo.

#### 7.1 real

Para juegos y películas con 5.1 o 7.1 de verdad. Windows envía el audio a «CABLE Input» de VB-CABLE, configurado como
7.1; Lamek EQ lo captura, coloca cada canal en 3D y lo reproduce en los auriculares de esa tarjeta. Necesita la app
abierta.

- **Captura**: loopback de WASAPI sobre el cable con un búfer de 30 ms, sondeado, con la resolución del temporizador de
  Windows a 1 ms mientras funciona.
- **Procesado**: bloques de 256 muestras y convolución FFT particionada uniforme (overlap-save, FFT de 512). Dos ramas
  en paralelo: el 3D estéreo normal sobre el par frontal y una rama discreta en la que cada canal suena desde su propio
  altavoz virtual (frontales a la amplitud elegida, laterales a ±90°, posteriores a ±145°, los traseros de una fuente
  5.1 a ±110° y el centro). Cuando los canales extra traen sonido (por encima de unos −100 dBFS) suena la rama
  discreta; tras 2 s de silencio en ellos vuelve a la estéreo, con un fundido de 0,2 s. El LFE pasa por un paso bajo de
  4.º orden a 120 Hz, a −6 dB, alineado con el centro, y va a los dos oídos.
- **Salida**: WASAPI compartido hacia los auriculares con 30 ms de latencia. Como cada dispositivo tiene su reloj, la
  lectura se remuestrea con interpolación cúbica (Catmull-Rom) a una relación que corrige la deriva, como mucho
  ±0,3 %. El retardo total que muestra la tarjeta es una estimación, de unos 80 ms.
- **Volumen**: VB-CABLE no aplica su propio volumen, así que el cable empieza con el volumen de los auriculares y cada
  cambio de volumen o silencio del cable se copia a los auriculares.
- **Ajustes**: usa los ajustes 3D (cabeza, sala, amplitud…) del perfil activo de esos auriculares, sea cual sea su
  elección en Espacio. Mientras funciona, el 3D y el crossfeed de esos auriculares se quitan de `lamekeq.txt` (el 3D lo
  hace el puente); su EQ, graves, vibración y demás siguen en Equalizer APO. El analizador y la protección auditiva
  escuchan los auriculares, no el cable.
- **La tarjeta mientras funciona**: si el puente suena en los auriculares que se están editando, la tarjeta Espacio
  oculta la elección Apagado / Crossfeed / 3D, su descripción y el panel del crossfeed, porque no cuentan, y muestra
  siempre las opciones 3D (cabeza, altavoces, escenario y sala) con un aviso de que el puente hace el 3D con ellas.
  **Altavoces virtuales** sigue visible con una nota: con el 7.1 real solo afecta a la rama estéreo (lo que llega al
  cable en 2 canales, como la música); la rama discreta usa los canales reales de la fuente. Al apagar el puente, o al
  editar otra salida, la tarjeta vuelve a ser la normal.
- **Salvaguardas**: al apagarlo, al cerrar la app o si falla, la salida de Windows vuelve a los auriculares. Ante un
  fallo lo reintenta una vez. Si estaba activo, se reactiva en el siguiente inicio; si los auriculares ya no están, la
  salida de Windows se saca del cable. Elegir a mano otra salida lo detiene.

**Grupo Extras**

### Analizador de espectro

Captura loopback de la salida predeterminada (o de los auriculares del 7.1 real) solo mientras la tarjeta está activada
y la ventana está a la vista. Las salidas de más de 2 canales se mezclan a dos como un downmix (centro y traseros a
−3 dB, LFE fuera). FFT de 4096 muestras con ventana de Hann, bandas de 1/6 de octava entre 20 Hz y 20 kHz, refresco cada
33 ms, escala de −84 a −6 dBFS. Las barras suben rápido y caen unos 36 dB/s; los picos se mantienen alrededor de 1 s.
Un vigilante revisa la captura cada 2 s y la reinicia si Windows la cortó, si cambió la salida predeterminada o si no
llegan datos en 10 s.

### Protección auditiva

Activada por defecto. Funciona en segundo plano mientras la app esté abierta, aunque la ventana esté cerrada. Cada
0,25 s:

1. Toma el espectro de la captura loopback y calcula su nivel ponderado A (IEC 61672) en dBFS.
2. Estima el nivel en el oído: **dB(A) ≈ nivel de tus auriculares al 100 % + nivel ponderado A en dBFS + volumen de
   Windows en dB**. El volumen se lee cada 2 s; con la salida silenciada o sin dato de volumen no se acumula nada.
3. Suma la dosis según la guía de escucha segura de la OMS / UIT-T H.870: 80 dB(A) durante 40 horas a la semana es el
   100 %, con un factor de intercambio de 3 dB (cada +3 dB reduce el tiempo a la mitad).

La semana es la suma de los últimos 7 días. Con **Avisarme al llegar al 100 %**, el aviso sale como mucho una vez al
día. **Tus auriculares al 100 % de volumen** va de 85 a 125 dB (por defecto 100). El historial (dosis y segundos por día,
últimas cinco semanas) se guarda en `hearing.json`; nunca se guarda audio. **Borrar historial** lo vacía.

### Micrófono

Procesa una entrada de captura con su propia sección `Device:` en `lamekeq.txt`. Equalizer APO tiene que estar activado
en ese micrófono (pestaña de dispositivos de captura del selector); si no, la tarjeta lo avisa. Se aplica a cualquier
programa que grabe desde él.

| Control | Qué escribe | Rango / por defecto |
|---|---|---|
| Corte de graves | `Filter: ON HPQ Fc 80 Hz Q 0.707` | sí / no, por defecto sí |
| Claridad de voz | campana de 250 Hz a −3 × valor dB y campana de 3,5 kHz a +5 × valor dB, ambas Q 1 | 0 – 100 %, por defecto 50 % |
| Puerta de ruido | plugin: umbral de −65 a −35 dBFS, expansión 1:4, como mucho −40 dB | 0 – 100 % (0 = apagada), por defecto 40 % |
| Ganancia | plugin: 0 a +12 dB hacia el limitador de −1 dBFS | 0 dB |

La puerta mide el pico con ataque de 1 ms y liberación de 50 ms, mantiene abierta 80 ms tras la última señal, abre en
2 ms y cierra en 120 ms. El limitador del plugin siempre está activo en el micrófono. Sin el plugin, se aplican el corte
y la EQ de voz, pero no la puerta ni la ganancia.

### Mezclador

Lista las sesiones de audio de la salida predeterminada (incluidos los sonidos del sistema) y escribe su volumen (0 a
100) y su silencio directamente en Windows. Se refresca cada 1,5 s mientras la ventana está a la vista.

### Modo automático por app

Cada 1,5 s mira el programa en primer plano y los programas con una sesión de audio activa en la salida predeterminada.
Gana la regla del programa en primer plano; si no hay, la primera regla cuyo programa está sonando. Su modo se aplica al
perfil activo de la salida predeterminada y, cuando la regla deja de aplicar, vuelve el modo anterior. Si cambias el modo
a mano mientras una regla está activa, manda el tuyo. Los nombres se comparan sin «.exe» y sin distinguir mayúsculas.

### Atajos de teclado

Atajos globales registrados con `RegisterHotKey` en una ventana oculta, así que funcionan con la ventana cerrada. Cada
uno necesita al menos un modificador (Ctrl, Alt, Mayús o Win). Si otro programa ya usa la combinación, se marca como no
válida.

| Acción | Por defecto |
|---|---|
| Activar / desactivar efectos | Ctrl+Alt+E |
| Siguiente modo de sonido | Ctrl+Alt+M |
| Siguiente perfil | Ctrl+Alt+P |
| Siguiente salida de audio | Ctrl+Alt+O |

Actúan sobre la salida predeterminada. El ciclo de modos sigue el orden Fidelidad, Música, Cine, Juego, Voz, A tu gusto (solo si tiene algún ajuste), Personalizado. «Siguiente salida» salta las salidas ocultas.

### Reglas entre funciones

Las funciones que hacen el mismo trabajo son una sola elección:

| Elección | Opciones |
|---|---|
| Modo de sonido | Fidelidad, Música, Cine, Juego, Voz, A tu gusto o Personalizado |
| Tarjeta Graves | Apagado, Refuerzo (fijo o dinámico) o Psicoacústicos |
| Tarjeta Nivel | Normal, Volumen+ o Modo noche |
| Tarjeta Espacio | Apagado, Crossfeed o 3D |
| Objetivo de la corrección | Una curva objetivo u otro modelo |

- Un modo no enciende su refuerzo de graves si el perfil usa los psicoacústicos.
- En el modo Voz, la claridad de diálogo no se aplica (su ajuste se conserva para los demás modos).
- Lo que puede sumarse se avisa en la tarjeta: refuerzo de graves con vibración, refuerzo encima de los graves de A tu gusto,
  color encima de una imitación, y efectos encendidos en Fidelidad. **Dejar solo la corrección** pone Fidelidad y apaga
  graves, realce de agudos, claridad de diálogo, crossfeed y 3D; no toca tus bandas, el balance ni el nivel.
- Un perfil guardado por una versión anterior con los dos efectos de graves, o con Volumen+ y modo noche, se sigue aplicando
  tal cual hasta que elijas uno.

---

## 5. Perfiles y dispositivos

- **Por salida**: cada salida de Windows se identifica por el GUID de su endpoint y tiene su lista de perfiles. Solo
  uno, el **perfil activo**, se escribe en `lamekeq.txt`. Cambiar de perfil se aplica al momento.
- **Salidas sin perfil guardado**: hasta que cambias algo en una salida, no tiene sección en `lamekeq.txt` y Equalizer
  APO no recibe nada de Lamek EQ para ella.
- **Efectos activados** apagado: el perfil se conserva, pero su sección no se escribe.
- **+ Nuevo**, **Duplicar** y **Eliminar** (solo si queda al menos otro perfil) gestionan la lista. Un perfil nuevo
  empieza plano, en modo Personalizado.

### Exportar e importar

**Exportar…** guarda el perfil como `.lamekeq`: JSON indentado, con nombres de propiedad en camelCase y los valores
enumerados como texto, dentro de un sobre:

```
{
  "format": "lamekeq-profile",
  "version": 1,
  "profile": { "name": "...", "mode": "Music", "bass": { ... }, "surround": { ... }, ... }
}
```

**Importar…** acepta `.lamekeq` y los antiguos `.oaprofile` (formato `openaural-profile`), admite varios archivos a la
vez, los añade a la salida seleccionada con un identificador nuevo y activa el último. Si el perfil apunta a una cabeza
SOFA o HeSuVi que no existe en este equipo, esa referencia se quita y el 3D usa el modelo esférico.

El ajuste a tu oído es personal: no se escribe al exportar y, si un archivo lo trajera, se descarta al importar.

### Orden y visibilidad de las salidas

El orden de la lista lateral se cambia arrastrando o con el modo **Ordenar**; las salidas nunca ordenadas van detrás,
por nombre. **Ocultar de la lista** saca una salida de la lista, del menú de la bandeja y del atajo de siguiente salida;
sus perfiles siguen aplicándose. El doble clic o **Usar como salida de Windows** la hace predeterminada (roles de
consola y multimedia, como «Establecer como predeterminado» en el panel de sonido).

### Deshacer y versiones anteriores

- **Deshacer y rehacer**: hasta 100 pasos por salida, en memoria, hasta cerrar la app. Los cambios en la misma parte del perfil
  con menos de 1,2 s entre ellos son un solo paso. Un paso solo toca los perfiles que cambió.
- **Versiones anteriores**: se guardan en `history.json`. Se toma una antes del primer cambio de cada tanda (una tanda termina
  con 10 minutos sin cambios) y otra de cada perfil eliminado. Se conservan todas las de las últimas 24 horas y la última de
  cada día anterior, hasta 30 por perfil y 200 en total. No incluyen el ajuste a tu oído: al recuperar una se mantiene el que
  haya. No van en el informe de diagnóstico.
- **Modo automático por app**: no cuenta como paso. Al terminar la regla vuelven el modo, los graves y el espacio que había.

---

## 6. Archivos, ajustes y datos

### En tu carpeta de usuario: `%APPDATA%\LamekEQ`

| Archivo o carpeta | Contenido |
|---|---|
| `settings.json` | Todos los ajustes y perfiles, incluido el ajuste a tu oído (umbrales y filtros). Si está dañado, se copia a `settings.json.broken` y la app arranca con valores por defecto. |
| `test-running` | Solo existe mientras `lamekeq.txt` tiene el sonido de una prueba (laboratorio o test de vibración). Si la app se cerró de golpe, el siguiente inicio lo ve, vuelve a escribir tu perfil y lo borra. |
| `hearing.json` | Historial de la protección auditiva: dosis y segundos por día, cinco semanas. |
| `history.json` | Versiones anteriores de los perfiles y perfiles eliminados, sin el ajuste a tu oído. |
| `autoeq-index.md`, `eq\` | Índice de AutoEQ (válido 7 días) y archivos `ParametricEQ.txt` descargados. |
| `squig-index.json` | Índice de squig.link (válido 7 días). |
| `downloads\` | Mediciones y curvas objetivo descargadas; se reutilizan y funcionan sin conexión. |
| `hrtf\`, `hrir\` | Copias de las cabezas SOFA (formato compacto) y de los archivos HeSuVi importados. |
| `crash.log` | Errores no controlados, con fecha. |

### En la carpeta de Equalizer APO: `<config>`

| Ruta | Contenido |
|---|---|
| `config.txt` | Archivo principal de Equalizer APO. Lamek EQ solo añade su comentario y su línea `Include:` y, si lo pides, convierte en comentario la de HeSuVi. |
| `config.txt.antes-de-lamekeq` | Copia de la configuración de demostración, solo si era la que había al conectar. |
| `LamekEQ\lamekeq.txt` | Lo que genera Lamek EQ. No lo edites: se sobrescribe al guardar. |
| `LamekEQ\dev-xxxxxxxxxxxx\` | `mid_<fs>.wav` y `side_<fs>.wav` del 3D de cada salida. Se borran cuando esa salida deja de usar el 3D. |
| `LamekEQ\LamekEQDsp-<hash>.dll` | Copia del plugin con los 12 primeros dígitos de su SHA-256 en el nombre, para no tener que sobrescribir un DLL que el motor de audio tiene cargado. Las copias antiguas se borran cuando quedan libres. |

### En el registro

| Clave | Uso |
|---|---|
| `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, valor `LamekEQ` | Iniciar con Windows: `"<ruta>\LamekEQ.exe" --minimized`. |
| `HKLM\SOFTWARE\EqualizerAPO` | Solo lectura: dónde está Equalizer APO. |
| `HKLM\...\MMDevices\Audio\Render` y `Capture` | Solo lectura: si Equalizer APO está activado en cada dispositivo. |
| `HKLM\...\Uninstall\{7E3A2C5B-4F1D-4C8E-9B2A-6D5E4F3C2B1A}_is1` | Solo lectura: si esta copia es la instalada (para actualizar). |

### Privacidad

Lo que sale a internet:

- Búsquedas de AutoEQ: descargas desde `raw.githubusercontent.com` (repositorio público de AutoEQ).
- Búsquedas de squig.link: la lista de sitios, los índices de cada base de datos, las mediciones y las curvas objetivo.
- Comprobación de actualizaciones: una petición a la API pública de GitHub y, si actualizas, la descarga del instalador.
- Todas las peticiones llevan como agente de usuario el nombre y la versión de la app (`LamekEQ/<versión>`).

Lo que nunca sale de tu equipo: el audio, los niveles de la protección auditiva, tus ajustes y perfiles y el informe de
diagnóstico, que solo se guarda en tu escritorio. Los botones que abren webs (Equalizer APO, VB-CABLE, la web de Lamek
EQ, novedades) usan tu navegador.

El ajuste a tu oído solo se guarda en `settings.json`. No va en los perfiles exportados ni en el informe de
diagnóstico. Mientras está activo, sus filtros están también en `lamekeq.txt`, como el resto de la ecualización,
porque es lo que aplica Equalizer APO.

---

## 7. Bandeja, inicio con Windows, apariencia y actualizaciones

### Bandeja

El icono junto al reloj tiene un menú que se reconstruye cada vez que se abre. En **Ajustes → Menú de la bandeja** eliges
qué secciones muestra: **Dispositivos de salida** (clic para hacerla predeterminada), **Perfiles** y **Modos de
escucha** de la salida predeterminada, **Efectos activados** y **Silenciar una app**. **Compacto** pone cada lista en un
submenú con la elección actual en el título. **Abrir Lamek EQ**, **Ajustes…** y **Salir** están siempre.

Con **Al cerrar la ventana, Lamek EQ sigue junto al reloj** (activado por defecto), cerrar la ventana la oculta; si lo
desactivas, cerrar sale de la app. En ambos casos tu sonido sigue configurado. Solo puede haber una instancia: abrirla
otra vez trae la ventana al frente.

### Iniciar con Windows

Escribe el valor `LamekEQ` en la clave `Run` del usuario actual, con el argumento `--minimized`: la app arranca en la
bandeja sin mostrar la ventana. No necesita permisos de administrador. El instalador escribe el mismo valor si marcas esa
opción, así que cualquiera de los dos puede quitarlo.

### Apariencia

- **Tema**: Como Windows, Oscuro, Claro o Negro puro (OLED). **Color de acento**: ocho opciones, incluida la de Windows.
- **Disposición**: **Tarjetas** (libre, una al lado de otra) o **Lista**. La lista muestra los cuatro grupos
  (Personalización, Extras, Fidelidad, Efectos) como filas con los nombres de sus tarjetas visibles; un grupo sin
  tarjetas visibles no aparece. Un clic en un grupo lo abre y muestra solo sus tarjetas, a todo el ancho y en el orden
  del usuario; **← Grupos** vuelve a la lista. Los grupos no se pliegan ni despliegan uno a uno: al cambiar a la lista
  y al arrancar la app se empieza siempre en la lista de grupos, y abrir uno o volver lleva el panel arriba del todo.
  El grupo abierto no se recuerda y `collapsedGroups` se
  escribe siempre vacío. Con **Personalizar panel** mueves, ensanchas u ocultas tarjetas; **Restablecer diseño** vuelve
  al orden por defecto.
- **Cadena** (`view` = `Chain`): los pasos son Auriculares (tus auriculares, medición), Tono (modo, respuesta, graves y, plegados,
  ecualizador, agudos, diálogo y vibración), Espacio, y Nivel (nivel, sonoridad, balance). El estado de cada paso sale del
  perfil que se edita, y el triángulo aparece con los mismos avisos que muestran sus tarjetas. El paso abierto no se recuerda.
- **Índice** (`view` = `Index`): los mismos pasos y las herramientas, en una columna. Junto a Modo, Graves, Ecualizador y Diálogo se
  abre la respuesta; junto a los auriculares, su medición. La búsqueda no distingue mayúsculas ni acentos y mira también los nombres
  de lo que hay dentro de cada tarjeta. La función abierta no se recuerda.
- **Cabina** (`view` = `Cockpit`) y **Por zonas** (`view` = `Zones`): las tarjetas de los pasos 1 a 4 de la cadena y las
  herramientas. Modo, Respuesta, Analizador y Medición no tienen recuadro: van arriba o junto a los auriculares. Los dibujos de
  auriculares, graves y ecualizador salen de la respuesta real de sus filtros con los valores del perfil; los demás
  representan el efecto. El interruptor vuelve a encender el último tipo usado (refuerzo o psicoacústicos, Volumen+ o
  noche, 3D o crossfeed); mover el control principal de algo apagado lo enciende en un solo paso de deshacer. Con el 7.1 real,
  Espacio no tiene interruptor. Por zonas, el ecualizador y el balance, que tampoco lo tienen, siguen abiertos aunque
  vuelvan a cero. Lo abierto y lo elegido no se recuerdan.
- **Vista predeterminada y selector**: `ui.layout` y `view` guardan la vista con la que se abre la app, y `hiddenViews`, los
  nombres de las que no ofrece el selector. La predeterminada siempre se ofrece. Una instalación nueva empieza con `Cockpit`; unos ajustes que ya existen conservan la suya, y sin ninguna guardada, `Cards`. Cambiar de vista en el selector no se guarda.
- **Compatibilidad hacia atrás**: el modo A tu gusto y las vistas posteriores a Tarjetas y Lista se guardan
 en campos aparte (`tasteMode`,
  `view`), con «Custom» y «Cards» en los de siempre, para que una versión anterior a la 1.1.0 pueda leer el archivo.
- **Idioma**: inglés, español, francés, alemán, italiano y portugués de Brasil.
- La ventana se dibuja por software para evitar ventanas en blanco con algunos controladores gráficos. La variable de
  entorno `LAMEKEQ_GPU_RENDER=1` vuelve a usar la GPU.
- El nombre de la app enlaza con su web, en tu idioma.

### Actualizaciones

En **Ajustes → Actualizaciones**:

1. Con **Buscar actualizaciones automáticamente** activado, la app consulta 20 s después de arrancar y luego cada 12
   horas la última versión publicada del repositorio del proyecto, en la API pública de GitHub. Ignora borradores y
   versiones previas. **Buscar ahora** hace la consulta a mano.
2. Si hay una versión más nueva, aparece un aviso en el panel. **Ahora no** deja de anunciar esa versión (una posterior
   sí se anuncia).
3. **Actualizar ahora** descarga el instalador solo si su dirección está en las descargas de las versiones del propio
   proyecto, en `%TEMP%\LamekEQ-update`. Comprueba que su tamaño coincide con el que publica GitHub y, si GitHub da su
   SHA-256, que el hash coincide; si no, lo borra y no instala nada.
4. Lo ejecuta con permisos de administrador y los argumentos `/SILENT /SUPPRESSMSGBOXES /NORESTART /NOCANCEL /UPDATE=1`.
   Lamek EQ se cierra (el 7.1 real devuelve antes el sonido a tus auriculares) y el instalador lo vuelve a abrir al
   terminar, como tu usuario.

Con `/UPDATE=1` el instalador no descarga ni instala Equalizer APO, VB-CABLE ni HeSuVi y mantiene las opciones elegidas al
instalar. No toca tus ajustes de `%APPDATA%\LamekEQ`. Una copia que no está instalada (la del ZIP) solo abre la página de
descarga.

### Instalador

**Carpeta.** Lamek EQ siempre tiene una carpeta propia. Si la elegida no existe, está vacía, se llama «Lamek EQ» o ya
contiene `LamekEQ.exe`, se usa tal cual; si no (el Escritorio, Descargas, la raíz de un disco…), se le añade `\Lamek EQ`.
Una instalación anterior se actualiza donde está.

**Extras.** La página «Completa la experiencia» explica para qué sirve cada programa y descarga los marcados de su web
oficial: Equalizer APO (marcado de serie), HeSuVi y VB-CABLE, que se instalan en ese orden, cada uno con su propio
instalador. De Equalizer APO y HeSuVi se comprueba además el SHA-256. Los que ya están instalados aparecen desactivados,
y HeSuVi necesita Equalizer APO, porque sus archivos van dentro de la carpeta de este.

### Asistente de inicio y tour

**Cuándo aparece.** Al arrancar, la app mira si existe `settings.json` antes de cargarlo, y guarda el estado en
`ui.welcomeDone`:

| Valor | Significado |
|---|---|
| `false` | Instalación nueva (no había `settings.json`). El asistente se abre al arrancar sobre la ventana principal, que se muestra aunque la app se haya iniciado minimizada. Sigue pendiente hasta que se termina o se salta. |
| `true` | Terminado o saltado. No vuelve a abrirse solo. |
| ausente | Ajustes de una versión anterior al asistente (una actualización). No se abre solo. |

Cerrar la ventana del asistente de cualquier forma (**Saltar el asistente**, Esc, la X, **Terminar**, **Ahora no**,
**Hacer el tour**) escribe `true`. **Ajustes → Asistente de inicio → Abrir el asistente** lo abre de nuevo en cualquier
momento (si ya está abierto, lo trae al frente). No se abre en la instancia de demostración ni al generar las capturas
de la documentación.

**Páginas.** Hola → Tu equipo → ¿Qué tipo de usuario eres? → una de las dos ramas. **Atrás** está en todas las páginas
posteriores a la comprobación, y **Saltar el asistente** en todas.

**Tu equipo.** Relee el estado de Equalizer APO y el formato de las salidas, y muestra una línea por comprobación con
su botón de arreglo. Las marcadas como bloqueantes solo cambian el mensaje («Sin esto no se oirá nada…»): **Continuar**
nunca se desactiva, y **Volver a comprobar** repite la lectura. VB-CABLE y HeSuVi salen como opcionales: si faltan se dice para qué sirven, pero no
cuentan como un aviso.

| Comprobación | Correcta si | Botón | Bloqueante |
|---|---|---|---|
| Equalizer APO | Está instalado. | Descargar Equalizer APO | sí |
| Conexión con Lamek EQ (si Equalizer APO está instalado) | `config.txt` incluye `lamekeq.txt` (ver sección 2). | Conectar con Equalizer APO | sí |
| Salida que suena: *nombre* (si Equalizer APO está instalado) | Equalizer APO está activado en la salida predeterminada. | Abrir selector | sí |
| Formato estéreo | La salida predeterminada tiene 2 canales (o no se conoce su formato). | Abrir configuración de sonido | no |
| Ninguna salida de audio (en lugar de las dos anteriores) | Windows no tiene salida activa. | — | sí |
| HeSuVi activado (solo aparece si lo está) | HeSuVi no está activo en `config.txt`. | Desactivar HeSuVi | no |
| Plugin Lamek EQ DSP | `LamekEQDsp.dll` está junto a la app. | — | no |

**Rama «Sé lo que hago».** Interruptores de **Qué usas** (Auriculares, IEMs, Cascos con vibración, Altavoces; de serie
solo Auriculares), **Qué te interesa** (de serie los tres primeros). **Aplicar** deja
visibles exactamente estas tarjetas, oculta las demás y guarda; no cambia ningún ajuste de sonido. Sigue la página de vistas
y, después, el resumen.

| Respuesta | Tarjetas visibles |
|---|---|
| Siempre | Modo de sonido, Respuesta del ecualizador |
| Corrección de auriculares, con Auriculares o IEMs | Tus auriculares, Medición frente a la curva objetivo, Laboratorio |
| Ecualizador, graves, agudos y volumen | Ecualizador paramétrico, Graves, Realce de agudos, Compensación de sonoridad, Nivel, Claridad de diálogo, Balance |
| Espacio, con Auriculares, IEMs o Cascos con vibración | Espacio |
| Cascos con vibración | Vibración |
| Procesado del micrófono | Micrófono |
| Protección auditiva | Protección auditiva |
| Utilidades | Analizador de espectro, Mezclador, Modo automático por app, Atajos de teclado |

Después, **Esto es lo que tendrás** lista por grupo las tarjetas visibles y explica dónde cambiarlo; desde ahí,
**Terminar** o **Hacer el tour**. **Atrás** vuelve a las preguntas, y aplicar otra vez sustituye la elección anterior.

**Rama «Guíame».** Una sola elección de uso y una de equipo (Auriculares de serie), y un campo opcional con el modelo de
los auriculares. Cada uso corresponde a un modo de sonido:

| Uso | Modo |
|---|---|
| Música | Música |
| Juegos | Juego |
| Películas y series | Cine |
| Voz y llamadas | Voz |
| Un poco de todo | Fidelidad |

**Continuar**:

1. Selecciona en la lista lateral la salida predeterminada de Windows y le pone ese modo como si se eligiera en su
   tarjeta (con los valores de graves y 3D que copia el modo).
2. Deja visibles solo Modo de sonido, Graves, Compensación de sonoridad y Protección auditiva; además
   Tus auriculares, Espacio y Laboratorio salvo con Altavoces, Vibración con Cascos con vibración, Claridad de diálogo
   y Micrófono con
   Voz y llamadas, y Claridad de diálogo con Películas y series.
3. Si se escribió un modelo (y el equipo no es Altavoces), lo pone en la búsqueda de AutoEQ de la tarjeta Tus
   auriculares. No aplica ninguna corrección: el resultado se elige en la tarjeta.

Sigue la página de vistas, y la última ofrece **Hacer el tour** o **Ahora no**.

**Vistas.** En las dos ramas, las seis vistas con su dibujo: un clic elige la predeterminada y el interruptor, si sale en el
selector. Son los mismos controles que **Ajustes → Vistas del panel**: se aplican y se guardan al momento, así que
**Saltar el asistente** no los deshace.

**Tour.** Una capa sobre la ventana principal la oscurece salvo un hueco con un anillo alrededor de la parte explicada,
y un globo al lado (a la derecha o a la izquierda si cabe, si no debajo o encima, siempre dentro de la ventana; se
recoloca al cambiar el tamaño). Antes de empezar despliega la barra lateral, sale de **Personalizar panel** y, si la
ventana estaba en la bandeja, la muestra. Pasos: la cabecera de la barra lateral (nombre, ayuda, ajustes), la lista de
salidas, el estado del motor, la barra de perfiles, **Efectos activados**, el panel de tarjetas, **Personalizar panel**
y, centrado y sin hueco, el icono de la bandeja. Botones **Siguiente** (**Terminar** en el último), **Atrás** (desde el
segundo) y **Saltar el tour** (salvo en el último); teclado: Esc lo cierra, → o Intro avanza, ← retrocede. El tour no
cambia ningún ajuste.

Todo lo que elige el asistente son valores de partida: las tarjetas ocultas siguen en **Personalizar panel** y el modo
se cambia en su tarjeta.

---

## 8. Diagnóstico y solución de problemas

### Los avisos de la tarjeta Espacio

Cuando Espacio no está en Apagado, la tarjeta comprueba la salida que estás editando y muestra el primer problema que
encuentra, en este orden:

| Aviso | Condición | Qué hacer |
|---|---|---|
| «Los efectos de este perfil están apagados…» | El perfil tiene **Efectos activados** apagado. | Actívalo arriba. |
| «Esta salida no tiene Equalizer APO activado…» | Equalizer APO está instalado pero no aparece en los efectos de esa salida. | **Selector de dispositivos**, marca la salida y reinicia. |
| «Windows tiene esta salida en 5.1 / 7.1 / mono…» | El formato de mezcla de la salida no tiene 2 canales. | Configuración de sonido → la salida → Configurar → Estéreo. Para juegos en 7.1, usa el 7.1 real. |
| «Esta salida funciona a … kHz…» | Has elegido 3D y la frecuencia de la salida no es una de las seis admitidas. | Configuración de sonido → la salida → Propiedades → Opciones avanzadas. |
| «Estás ajustando una salida por la que Windows no suena ahora…» | La salida editada no es la predeterminada (salvo con el 7.1 real en ella). | Doble clic en la salida, o ajusta la que dice **En uso**. |

Los avisos de formato tienen el botón **Abrir configuración de sonido**. El formato se pregunta a Windows una vez por cada
cambio de dispositivos.

### El informe de diagnóstico

**Ajustes → Informe de diagnóstico → Crear informe** genera un texto con:

- versión de Lamek EQ, si es copia instalada o portátil, arquitectura, versión de Windows, idioma, tema, vista actual y vista con la que se abre;
- Equalizer APO: si está instalado, sus rutas, si `config.txt` incluye Lamek EQ, si queda la línea antigua de OpenAural,
  si `config.txt` tiene otros ajustes, si falta la conexión, tamaño y fecha de `lamekeq.txt` y qué copias del plugin
  hay desplegadas, si el plugin está junto a la app y si HeSuVi está activado;
- la salida predeterminada, el estado del 7.1 real (cable encontrado y sus canales) y el aviso de Espacio actual;
- cada salida (también las ocultas): marcas `[PLAYING]`, `[EDITING]` y `[hidden]`, los últimos caracteres de su GUID,
  su formato (canales y Hz), si tiene Equalizer APO, y del perfil activo: efectos, modo, graves, bandas, AutoEQ,
  Espacio con sus valores, vibración, diálogo, sonoridad y si necesita el plugin;
- el estado del micrófono;
- el contenido de `lamekeq.txt` y de `config.txt` (hasta 400 líneas cada uno, líneas de más de 300 caracteres
  recortadas). Cada filtro del ajuste a tu oído se sustituye por `(hearing fit: left out)`.

Antes de guardarlo, la ruta de tu carpeta de usuario se sustituye por `%USERPROFILE%` y tu nombre de usuario por
`<user>`. Se guarda en el escritorio como `LamekEQ-diagnostico-AAAAMMDD-HHMM.txt` (o en la carpeta de datos si no hay
escritorio), se copia al portapapeles y el Explorador lo muestra seleccionado. La app no lo envía a ningún sitio: eres tú
quien decide mandarlo.

### «No noto ninguna diferencia»: lista de comprobación

1. **Equalizer APO activo en esa salida.** Sin la etiqueta **Sin APO** en la lista. En el informe: `Equalizer APO: yes`
   en la salida.
2. **Conexión hecha.** El estado del motor dice «Conectado a Equalizer APO.». En el informe:
   `config.txt includes Lamek EQ: yes` y `Needs setup (button in the app): False`.
3. **Estás editando la salida que suena.** En el informe, la misma salida lleva `[PLAYING]` y `[EDITING]`.
4. **Efectos activados.** En el informe: `effects on`. Si el perfil está apagado, su sección no existe en
   `lamekeq.txt`.
5. **La sección está escrita.** En el `lamekeq.txt` del informe debe haber una línea `Device:` cuyo GUID termina como el
   `id …` de esa salida, y el estado de la app debe decir «Aplicado» con una hora reciente.
6. **Formato estéreo para Espacio y diálogo.** En el informe: `format: 2 ch`. Con 6 u 8 canales, crossfeed, 3D y
   claridad de diálogo no se aplican.
7. **Frecuencia admitida para el 3D.** `format: … 44100 / 48000 / 88200 / 96000 / 176400 / 192000 Hz`. Con otra, el 3D
   no se aplica (el crossfeed sí, con los coeficientes de 48 kHz).
8. **El 3D está en el archivo.** Busca las líneas `Convolution: dev-…/mid_….wav`. Si el 7.1 real está activo en esos
   auriculares, no aparecen a propósito: el 3D lo hace el puente.
9. **Plugin presente.** Para Volumen+, modo noche, graves dinámicos y psicoacústicos, realce de agudos, vibración y la
   puerta del micrófono: `next to the app: True` y una línea `VSTPlugin:` en `lamekeq.txt`.
10. **Nada se salta Equalizer APO.** Un programa en modo exclusivo o con ASIO no pasa por el motor compartido de Windows.
11. **Otros ajustes en `config.txt`.** Si el estado avisa de que `config.txt` tiene otros ajustes, se suman a Lamek EQ en
    todas las salidas y pueden tapar o duplicar el efecto. HeSuVi activado tiene su propio aviso, con **Desactivar
    HeSuVi**.
12. **Diferencias sutiles por diseño.** Al cambiar de modo solo cambian la ecualización del modo y los valores de graves
    y 3D. El 3D compensa su coloración tonal e iguala su volumen con el sonido sin 3D, y el preamplificador baja el
    nivel cuando sumas realces. Por eso, entre modos con la salida en 5.1/7.1 o a una frecuencia no admitida, la
    diferencia se reduce a unos pocos dB de ecualización.

La guía tiene más casos en [Problemas frecuentes](guia.md#16-problemas-frecuentes). Si nada de esto lo explica, crea el
informe y mándalo con tu consulta.

---

## 9. Desinstalación

El desinstalador ejecuta `LamekEQ.exe --uninstall-apo` (oculto, esperando a que termine), que:

- quita de `config.txt` la línea `Include:` de Lamek EQ, su comentario y cualquier línea del nombre antiguo (OpenAural),
  dejando el resto de tus líneas como estaban;
- borra la carpeta `config\LamekEQ` (y la antigua `config\OpenAural` si existe). Si el motor de audio aún tiene cargada
  una copia del plugin, puede que no se borre hasta reiniciar; sin la línea `Include:` ya no se aplica;
- borra el valor `LamekEQ` de la clave `Run` (iniciar con Windows).

Se quedan en el equipo:

- `%APPDATA%\LamekEQ`: ajustes, perfiles, cachés, historial auditivo y cabezas importadas. Bórrala a mano si quieres.
- `config.txt.antes-de-lamekeq`, si se creó: es la configuración de demostración original de Equalizer APO.
- Equalizer APO y VB-CABLE, que tienen sus propios desinstaladores.
- Los perfiles exportados, los informes de diagnóstico del escritorio y los instaladores descargados en
  `%TEMP%\LamekEQ-update`.
