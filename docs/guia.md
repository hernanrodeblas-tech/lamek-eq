# Guía de uso de Lamek EQ

*Desde el primer lamento*

[← Volver al README](../README.md) · [English guide](guide.md) · [Français](guide.fr.md) · [Deutsch](guide.de.md) · [Italiano](guide.it.md) · [Português](guide.pt.md)

Esta guía recorre la app tarjeta a tarjeta. Las capturas se generan con la propia app
(`tools\capture-media.ps1`), así que siempre coinciden con la versión actual.

**Contenido**

1. [Antes de empezar: Equalizer APO](#1-antes-de-empezar-equalizer-apo)
2. [La ventana](#2-la-ventana)
3. [Corregir tus auriculares](#3-corregir-tus-auriculares)
4. [Leer las gráficas](#4-leer-las-gráficas)
5. [Modos de sonido](#5-modos-de-sonido)
6. [Ecualizador paramétrico](#6-ecualizador-paramétrico)
7. [Graves](#7-graves)
8. [Espacio: 3D y crossfeed](#8-espacio-3d-y-crossfeed)
9. [Volumen: sonoridad, Volumen+ y modo noche](#9-volumen-sonoridad-volumen-y-modo-noche)
10. [Balance](#10-balance)
11. [Voz: diálogos y micrófono](#11-voz-diálogos-y-micrófono)
12. [Analizador y protección auditiva](#12-analizador-y-protección-auditiva)
13. [Automatizar: perfiles, modo por app, atajos y bandeja](#13-automatizar)
14. [Personalizar el panel](#14-personalizar-el-panel)
15. [Temas y ajustes](#15-temas-y-ajustes)
16. [Problemas frecuentes](#16-problemas-frecuentes)

---

## 1. Antes de empezar: Equalizer APO

Lamek EQ no procesa el audio por sí mismo: prepara la configuración de **Equalizer APO**, un motor gratuito que trabaja
dentro del sonido de Windows. Gracias a eso no hay latencia ni dispositivo virtual, y tu sonido sigue configurado aunque
cierres la app.

1. Descarga e instala [Equalizer APO](https://sourceforge.net/projects/equalizerapo/).
2. Al terminar se abre su **Configurator**. Marca las salidas en las que quieras Lamek EQ (tus auriculares, tus
   altavoces…) y reinicia el equipo.
   - Con auriculares **Bluetooth**, marca las dos entradas si aparecen (estéreo y manos libres).
   - Si más adelante conectas otra salida, puedes volver a abrirlo desde Lamek EQ con **Selector de dispositivos**.
3. Abre Lamek EQ. En el recuadro **Motor de audio** (abajo a la izquierda) pulsa **Conectar con Equalizer APO** y acepta
   el permiso de administrador. Solo se pide una vez.

Cuando todo está listo, el recuadro dice **Conectado a Equalizer APO**.

## 2. La ventana

<img src="media/es/main-dark.png" alt="Ventana principal" width="900">

- **Izquierda, salidas de audio**: cada salida de Windows con un resumen de su perfil. **En uso** marca la salida
  predeterminada de Windows; **Sin APO** avisa de que Equalizer APO no está activado en ella (ver
  [problemas frecuentes](#16-problemas-frecuentes)).
  **Arrastra** las salidas para ordenarlas a tu gusto (la bandeja sigue el mismo orden), **doble clic** en una la
  convierte en la salida de Windows y el **clic derecho** ofrece lo mismo en un menú. Con **Ordenar** puedes moverlas
  con flechas (⤒ la sube del todo) y **ocultar** con el ojo las que no uses: desaparecen de la lista, de la bandeja y
  del atajo de siguiente salida. Pulsa **Listo** al terminar; «Ocultas: N» te devuelve a ese modo.
- **Arriba**: la salida que estás editando, el interruptor **Efectos activados** (todo el procesado de esa salida, de
  golpe) y **Personalizar panel**.
- **Perfil**: cada salida puede tener varios perfiles con nombre. **+ Nuevo** crea uno vacío, **Duplicar** copia el
  actual para probar variaciones y **Eliminar** lo borra. El perfil elegido es el que suena. **Exportar…** lo guarda en un archivo
  `.lamekeq` (copia de seguridad, otro PC o para compartirlo) e **Importar…** lo añade a la salida elegida.
- **Tarjetas**: cada función es una tarjeta. Todo se aplica al momento, sin botón de guardar.
- **Ayuda**: el botón **?** de arriba abre esta guía dentro de la app, con índice y buscador. Cada tarjeta tiene además un
  **?** pequeño en su esquina que abre directamente la explicación de esa función.

## 3. Corregir tus auriculares

<img src="media/es/cards/Headphones-search-dark.png" alt="Búsqueda de auriculares" width="450">

Escribe la marca y el modelo en **Tus auriculares** y elige un resultado. Hay dos fuentes:

- **AutoEQ**: correcciones ya calculadas a partir de mediciones de laboratorio, para unos 8.800 modelos. Es lo más
  rápido. La búsqueda no distingue mayúsculas ni espacios: «hd600» encuentra «HD 600».
- **squig.link**: más de 40.000 mediciones de reseñadores, sobre todo de IEM. Lamek EQ calcula la corrección hacia la
  **curva objetivo** que elijas (Harman IE 2019, Super 22, campo difuso 5128, Harman 2015). Además permite:
  - **Promediar** con las mediciones de otros reseñadores del mismo modelo, para depender menos de una sola unidad.
  - **Corregir cada oído por separado**, con los filtros y el nivel de cada lado.

El interruptor de la corrección la activa o desactiva sin perderla; **Quitar** la elimina del perfil.

## 4. Leer las gráficas

<img src="media/es/cards/EqGraph-dark.png" alt="Respuesta del ecualizador" width="900">

**Respuesta del ecualizador** muestra lo que hace tu EQ: la línea continua es el total (corrección, modo, graves y
bandas) y la discontinua solo la corrección de los auriculares.

<img src="media/es/cards/Measurement-dark.png" alt="Medición frente a la curva objetivo" width="900">

**Medición frente a la curva objetivo** muestra cómo suenan tus auriculares sin nada (gris), a dónde se quiere llegar
(discontinua) y cómo quedan con tu EQ (color de acento). Debajo aparece la desviación media antes y después: cuanto más
baja, más cerca del objetivo.

## 5. Modos de sonido

<img src="media/es/cards/Mode-dark.png" alt="Modos de sonido" width="900">

| Modo | Para qué |
|---|---|
| **Fidelidad** | Tus auriculares tal como los deja la corrección: sin refuerzo de graves, sin 3D, sin colorear. |
| **Música** | Algo más de graves y de aire, y un escenario suave tipo altavoces. |
| **Cine** | 7.1 virtual en una sala, diálogos al frente y más claros, graves de cine. |
| **Juego** | 7.1 virtual amplio y casi seco para ubicar sonidos, más presencia para pasos y avisos. |
| **Voz** | Pódcast, llamadas y vídeos: fuera el retumbe, voces al frente, sibilancia suavizada. |
| **Personalizado** | Sin capa de modo: solo tus ajustes. |

Elegir un modo cambia también los graves y el 3D, que después puedes retocar libremente.

<img src="media/es/gif/modes.gif" alt="Cambio entre modos" width="600">

## 6. Ecualizador paramétrico

<img src="media/es/cards/ParametricEq-dark.png" alt="Ecualizador paramétrico" width="450">

Tus propias bandas, por encima de la corrección: **+ Añadir banda**, elige el tipo (campana, estante de graves o de
agudos), la frecuencia, la ganancia y la Q (anchura: más alta, más estrecha). Cada banda tiene su interruptor.
El preamplificador se ajusta solo para que nunca sature.

## 7. Graves

<table>
<tr>
<td><img src="media/es/cards/Bass-dark.png" alt="Potenciador de graves"></td>
<td><img src="media/es/cards/VirtualBass-dark.png" alt="Graves psicoacústicos"></td>
</tr>
</table>

- **Potenciador de graves**: **Intensidad** (hasta +15 dB) y **Hasta qué frecuencia** (40–200 Hz).
  Con **Dinámico** refuerza menos cuando la canción ya trae mucho grave: los temas flojos ganan pegada y los cargados no
  retumban ni saturan.
- **Graves psicoacústicos**: añade armónicos de los graves profundos. El oído los interpreta como el grave original, así
  que suena más hondo sin pedirle más al auricular. Útil a volumen bajo. Empieza con una intensidad entre el 30 y el 60 %.

<img src="media/es/gif/bass.gif" alt="La gráfica sigue al control de graves" width="600">

<img src="media/es/cards/Exciter-dark.png" alt="Realce de agudos" width="450">

- **Realce de agudos**: la misma idea en los agudos. Añade armónicos por encima de **Agudos por encima de** (2–8 kHz):
  más aire y detalle sin subir el siseo, como sí haría un ecualizador. Con auriculares oscuros o a volumen bajo se nota
  más; empieza por un 30–40 %.

### Graves psicoacústicos, en detalle

**Qué hacen.** Toman los graves por debajo de **Graves por debajo de** (80 Hz por defecto) y les añaden sus
**armónicos**: el doble y el triple de su frecuencia. Un bombo a 40 Hz gana un poco de 80 y 120 Hz.

**Por qué funciona.** El oído no necesita oír la nota fundamental para percibirla: si oye sus armónicos, la «reconstruye»
(es el efecto de la *fundamental ausente*). Así, un altavoz que no llega a 40 Hz puede dar la sensación de esos 40 Hz.

**Cuándo se nota.**

- Mucho con altavoces de portátil, auriculares pequeños o cascos sin subgraves: el grave que no podían dar aparece.
- Poco con auriculares que ya tienen buenos subgraves (muchos IEM y cascos cerrados): el grave real ya se oye, y los
  armónicos solo añaden algo de presencia y «gruñido». Es sutil a propósito.
- Más a volumen bajo, porque el oído pierde antes los graves profundos.

**Para oírlo:** pon la intensidad al 100 % y la frecuencia en unos 100–120 Hz, elige una canción con subgrave
(electrónica, hip-hop) a volumen bajo y activa y desactiva la tarjeta. Luego bájala hasta donde te guste: entre el 30 y el
60 % suele bastar.

**Qué no hace:** no sube el volumen de los graves como el potenciador, así que no satura ni hace que el auricular
distorsione. Se pueden usar los dos a la vez.

### Vibración (cascos hápticos)

<table>
<tr>
<td><img src="media/es/cards/Haptic-dark.png" alt="Vibración"></td>
<td><img src="media/es/haptic-test-dark.png" alt="Test de vibración"></td>
</tr>
</table>

Algunos cascos, como los Skullcandy Crusher, llevan drivers hápticos que **vibran con los graves profundos**. Su
regulador físico sigue mandando; Lamek EQ controla qué señal les llega.

- **Fuerza**: cuánto vibra. Refuerza solo la banda de graves que mueve la vibración (hasta unos +14 dB); el resto del
  sonido no cambia.
- **Rango de vibración** (15–150 Hz): en la gráfica arrastras dónde empieza, el **pico** y dónde acaba. Vibra al máximo
  en el pico y cada vez menos hacia los bordes; fuera del rango apenas cambia nada. La curva es lo que de verdad hace
  Lamek EQ. Con el teclado: flechas para mover el asa elegida (Mayús para pasos grandes) y Tab para cambiar de asa.
- **Vibración extra**: para música con pocos graves profundos. Los crea una octava por debajo de los graves que sí hay,
  así el casco vibra también con ella.
- **Solo golpes**: a 0 % vibran todos los graves. Cuanto más alto, más se queda en los golpes (bombo, disparos,
  explosiones) y menos en las notas graves largas. Útil en juegos y películas de acción.
- **Seguir el modo de sonido**: completa en Cine, Juego y Personalizado, al 70 % en Música y nada en Voz y Fidelidad.
  Desactívalo para que la fuerza sea siempre la misma.

**Test de vibración**: pulsa **Test de vibración…** en la tarjeta.

1. Pon un volumen normal y pulsa **Reproducir tono**. Mientras suena, Lamek EQ se pausa en ese casco, para que la
   ecualización no influya en la prueba.
2. Mueve la frecuencia a mano, o pulsa **Barrido 15–150 Hz** (30 s).
3. Cada vez que notes que vibra más fuerte, pulsa **¡Aquí vibra!** o la barra espaciadora.
4. Abajo verás entre qué frecuencias vibra y hacia dónde más: de la marca más baja a la más alta, con el pico en
   la mediana (como mínimo un tercio de octava a cada lado). **Usar …–… Hz** lo pone en la tarjeta y activa la vibración.

## 8. Espacio: 3D y crossfeed

<img src="media/es/cards/Surround-dark.png" alt="Espacio" width="450">

Todo lo que cambia **dónde suena** la música con auriculares está en la tarjeta **Espacio**. Arriba eliges una sola
opción, porque se excluyen entre sí:

- **Apagado**: estéreo normal, la izquierda en el oído izquierdo y la derecha en el derecho. Con auriculares el sonido
  se oye «dentro de la cabeza».
- **Crossfeed**: cada oído oye un poco del otro canal, con un leve retraso y sin agudos, como pasa con unos altavoces.
  No añade sala ni cambia lo que suena en el centro. Cansa menos con grabaciones muy abiertas (jazz y rock antiguos).
  **Intensidad** dice cuánto pasa de un lado al otro.
- **3D**: altavoces virtuales delante de ti, dentro de una sala. Saca el sonido de la cabeza. Sus opciones van en tres
  apartados, en este orden:

### Cabeza

El 3D necesita saber cómo llega el sonido de cada dirección a tus oídos (la **HRTF**: cómo filtran la cabeza y las
orejas un sonido según de dónde viene).

La cabeza se elige en un solo selector: **Modelo · KU 100 · SOFA · HeSuVi**. Solo se usa una fuente a la vez: elegir
otra sustituye a la anterior. Debajo se indica cuál está en uso y aparece solo el panel de la elegida.

- **Modelo**: una cabeza esférica calculada. Neutra y ligera.
- **KU 100**: una cabeza artificial **medida** que viene incluida (SADIE II, Universidad de York). Suele sonar más
  natural y situar mejor el sonido delante. Cada oído es distinto: prueba las dos y quédate con la que te ponga los
  altavoces más claramente delante y fuera de la cabeza.
- **SOFA**: otra cabeza medida, de bases públicas (SADIE II, HUTUBS, ARI…) o la tuya si te has medido. Su panel tiene
  una lista con los archivos SOFA que ya importaste y **Importar SOFA…** para añadir otro. La primera vez un archivo
  grande puede tardar un minuto; Lamek EQ guarda una copia compacta y luego carga al instante.
- **HeSuVi**: un archivo HRIR de **HeSuVi** (un WAV de 7 o 14 canales). No es solo una cabeza: trae un juego completo
  de altavoces 7.1 **con su sala**, grabado de otro virtualizador, medido en una sala real o medido en tu propia cabeza
  (por ejemplo con Impulcifer). Su panel lista los archivos HeSuVi que importaste y los de un HeSuVi instalado, con
  **Importar HeSuVi…** para añadir otro, y una nota recuerda que el archivo trae sus propios altavoces y sala: por eso
  la amplitud y la sala de Lamek EQ se ocultan. Lamek EQ no incluye archivos HeSuVi (muchos son capturas de productos
  comerciales): tráete los tuyos. Se copian a la carpeta de ajustes, así que puedes borrar el original.

Al pulsar **SOFA** o **HeSuVi** se usa el último archivo que importaste (en HeSuVi, si no has importado ninguno, el
primero del HeSuVi instalado); si no hay ninguno, se abre el diálogo para elegirlo, y si lo cancelas no cambia nada.

**Cómo conseguir archivos HeSuVi, paso a paso:**

1. Descarga **HeSuVi** (gratis) desde [sourceforge.net/projects/hesuvi](https://sourceforge.net/projects/hesuvi/) e
   instálalo. Su instalador solo desempaqueta archivos dentro de la carpeta de Equalizer APO (`config\HeSuVi`).
2. **No hace falta abrir HeSuVi.** Si lo abres, no actives su virtualización: se sumaría a la de Lamek EQ y oirías el
   3D dos veces. Si Equalizer APO tiene ajustes de otro programa, Lamek EQ lo avisa en el panel de Equalizer APO.
3. Cierra y abre Lamek EQ. En **Cabeza**, pulsa **HeSuVi**: la lista incluye los archivos del HeSuVi instalado; elige
   uno y suena al momento. (Si tus archivos están en otro sitio, usa **Importar HeSuVi…**.)
4. Ve probando: cada archivo es un virtualizador o una sala distinta. Con **5.1** o **7.1** se oye todo su juego de
   altavoces. Para volver, pulsa **Modelo** o **KU 100**.

Para volver a una cabeza incluida, elige **Modelo** o **KU 100**. Los archivos SOFA y HeSuVi importados siguen en sus
listas para la próxima vez.

### Altavoces virtuales

- **Estéreo** usa solo los dos altavoces de delante.
- **5.1** añade un **centro** (voces) y dos **traseros** (ambiente), sacados del propio estéreo.
- **7.1** separa los traseros en **laterales** (±90°) y **posteriores** (±145°) para envolver un poco más.
- **Canal central** y **Traseros** ajustan cuánto suenan voces y ambiente.

La música en estéreo solo tiene dos canales: 5.1 y 7.1 los reparten entre más altavoces, pero no inventan información.
Por eso la diferencia entre 5.1 y 7.1 es pequeña, pero 7.1 no cuesta nada más, así que Cine y Juego lo usan de serie
(si eliges 7.1 en otro modo, también se respeta).

### Escenario y sala

- **Amplitud del escenario** abre o cierra los altavoces de delante (de ±20° a ±45°).
- **Tipo de sala**: **Estudio** (pequeña y seca, altavoces a 1,4 m), **Salón** (altavoces a 1,8 m) o **Cine** (grande,
  altavoces a 4 m y reverberación larga).
- **Sala** controla cuánta reflexión y reverberación se oye. Las reflexiones no llevan graves: así los graves no
  retumban ni se vacían.

En todos los casos, Lamek EQ compensa el timbre (el 3D añade espacio sin cambiar el equilibrio de graves y agudos) y
ajusta el volumen para que suene igual de fuerte con el efecto que sin él.

### 7.1 real

Con música en estéreo, el 5.1 y el 7.1 virtuales reparten dos canales entre más altavoces. Pero muchos **juegos y
películas** traen sonido **5.1 o 7.1 de verdad**, con cada efecto en su canal. Para aprovecharlo:

1. Instala **VB-CABLE** (gratuito, [vb-audio.com/Cable](https://vb-audio.com/Cable/)) y reinicia. Crea un altavoz
   virtual llamado **CABLE Input**.
2. Ponlo en 7.1: en el panel de sonido de Windows (**Abrir configuración de sonido** en la tarjeta), elige
   **CABLE Input** → **Configurar** → **7.1 Surround** → **Siguiente** hasta **Finalizar**.
3. En la tarjeta **Espacio** de tus auriculares, en 3D, activa **7.1 real con estos auriculares**.

Lamek EQ pone **CABLE Input** como salida de Windows, así que los juegos ven un equipo 7.1 y mandan sus 8 canales.
Lamek EQ coloca cada canal en su altavoz virtual, con la cabeza y la sala que tengas elegidas (también un archivo
HeSuVi), y lo envía a tus auriculares, donde siguen tu ecualización, tus graves, la vibración…

- Si llega estéreo (música), suena el 3D de siempre, con tu 5.1 o 7.1 virtual; cuando llega sonido envolvente real,
  cambia solo. El estado de la tarjeta indica qué está llegando.
- El volumen de Windows (teclas, bandeja) sigue funcionando: Lamek EQ lo pasa a tus auriculares, así que suena igual
  de fuerte que sin el 7.1 real y la sonoridad sigue actuando.
- Añade unos 80 ms de retraso: no se nota en películas y es aceptable en la mayoría de juegos.
- **Necesita Lamek EQ abierto.** Al desactivarlo o cerrar la app, la salida de Windows vuelve a tus auriculares; si la
  app se cerrara de golpe, al abrirla de nuevo lo arregla. Si eliges otra salida a mano, el 7.1 real se apaga.

Mientras el 7.1 real suena en los auriculares que estás ajustando, la tarjeta oculta lo que no cuenta: desaparecen la
elección **Apagado / Crossfeed / 3D** y el crossfeed, y un aviso explica que el puente hace siempre el 3D con la
cabeza, la amplitud y la sala que tienes debajo. **Altavoces virtuales** sigue visible, con una nota: con el 7.1 real
solo se aplica al sonido estéreo que llega por el cable (música); los juegos y películas en 7.1 usan sus canales
reales.

## 9. Volumen: sonoridad, Volumen+ y modo noche

<table>
<tr>
<td><img src="media/es/cards/Loudness-dark.png" alt="Compensación de sonoridad"></td>
<td><img src="media/es/cards/Boost-dark.png" alt="Volumen+"></td>
<td><img src="media/es/cards/Night-dark.png" alt="Modo noche"></td>
</tr>
</table>

- **Compensación de sonoridad**: a volumen bajo el oído percibe menos graves y agudos. Lamek EQ sigue el volumen de
  Windows y los mantiene. **Plano con el volumen de Windows en** es el volumen al que suena sin cambios (tu volumen
  habitual); **Usar el volumen actual** lo toma del volumen que tienes ahora.
- **Volumen+**: hasta +12 dB por encima del 100 % de Windows, con un limitador que impide que distorsione.
- **Modo noche**: iguala el volumen. Baja las explosiones y sube los diálogos, ideal para películas a horas tardías.

## 10. Balance

<img src="media/es/cards/Balance-dark.png" alt="Balance" width="450">

Para auriculares con un lado más alto que el otro, o si oyes distinto por cada oído. Baja el lado contrario, nunca
sube ninguno, así que no satura.

## 11. Voz: diálogos y micrófono

<table>
<tr>
<td><img src="media/es/cards/Dialogue-dark.png" alt="Claridad de diálogo"></td>
<td><img src="media/es/cards/Microphone-dark.png" alt="Micrófono"></td>
</tr>
</table>

- **Claridad de diálogo**: en pelis y series los diálogos van en el centro. Esta tarjeta realza la banda de la voz en el
  centro y la baja un poco en el ambiente. Al realzar el centro la imagen estéreo se estrecha algo en esa banda, por eso el
  máximo es moderado. Combina bien con el **Modo noche**.
- **Micrófono**: procesa tu micro para cualquier programa que grabe de él (Discord, Teams, OBS…).
  1. Elige el micrófono en la lista y activa la tarjeta.
  2. Si aparece el aviso de que Equalizer APO no está activado en ese micro, pulsa **Abrir selector**, marca el micro en la
     pestaña de dispositivos de captura y reinicia.
  3. Ajusta:
     - **Corte de graves**: quita retumbe, golpes en la mesa y popeos.
     - **Claridad de voz**: menos voz «de caja» y más presencia.
     - **Puerta de ruido**: silencia el fondo entre palabras; súbela si se oye el ventilador o el teclado.
     - **Ganancia**: para micros bajos. Un limitador impide que sature.

## 12. Analizador y protección auditiva

<img src="media/es/cards/Analyzer-dark.png" alt="Analizador de espectro" width="900">

**Analizador de espectro**: muestra lo que suena ahora mismo por la salida predeterminada, en bandas de 1/6 de octava, con
la marca del pico reciente. Solo escucha mientras la ventana está abierta y no añade nada al sonido.

<img src="media/es/cards/Hearing-dark.png" alt="Protección auditiva" width="450">

**Protección auditiva**: estima a qué nivel escuchas y lo va sumando a lo largo de la semana, según la recomendación de la
OMS para una escucha segura: 80 dB(A) durante 40 horas a la semana equivalen al 100 %; cada 3 dB más, la mitad de tiempo.

- **Tus auriculares al 100 % de volumen**: el nivel que alcanzan con una señal a tope. Si no lo sabes, deja 100 dB; las
  reseñas con medidas suelen darlo (o su sensibilidad en dB/mW). Cuanto más preciso, mejor la estimación.
- **Avisarme al llegar al 100 %** muestra un aviso junto al reloj, como mucho una vez al día.
- Funciona en segundo plano aunque cierres la ventana. Si no lo quieres, apágalo con su interruptor. Solo guarda niveles
  por día, nunca audio; **Borrar historial** los elimina.

Es una **estimación**, no una medida médica. Sirve para saber si escuchas muy alto o durante mucho tiempo.

## 13. Automatizar

- **Perfiles por dispositivo**: cada salida recuerda su perfil. Cambia de auriculares a altavoces y suena cada uno con
  su ajuste, **incluso con Lamek EQ cerrado**.

<table>
<tr>
<td><img src="media/es/cards/AutoSwitch-dark.png" alt="Modo automático por app"></td>
<td><img src="media/es/cards/Hotkeys-dark.png" alt="Atajos de teclado"></td>
</tr>
</table>

- **Modo automático por app**: añade reglas programa → modo, por ejemplo `cs2` → Juego o `spotify` → Música.
  - Gana el programa que está delante y, si no, el que está sonando.
  - Al cerrarlo vuelve tu modo anterior.
  - Si cambias de modo a mano, se respeta tu elección.
- **Atajos de teclado**: funcionan en cualquier sitio, incluso con la ventana cerrada.
  - Por defecto: Ctrl+Alt+E (efectos), M (modo), P (perfil) y O (salida).
  - Para cambiar uno, pulsa en su casilla y teclea la combinación.
- **Bandeja del sistema** (junto al reloj), con clic derecho:
  - cambiar la salida predeterminada de Windows;
  - cambiar el perfil;
  - cambiar el modo de escucha;
  - activar o desactivar los efectos;
  - silenciar una app que esté sonando.

  En **Ajustes → Menú de la bandeja** eliges qué secciones aparecen (Abrir, Ajustes y Salir están siempre) y, con
  **Compacto**, cada lista pasa a un submenú que ya dice lo elegido («Perfil · Juegos ›»).
- **Mezclador** (tarjeta): volumen y silencio de cada programa que suena por la salida predeterminada, con su icono.
  Es el mismo volumen por app del mezclador de Windows, a mano en Lamek EQ.

## 14. Personalizar el panel

<img src="media/es/gif/customize.gif" alt="Personalizar el panel" width="700">

Pulsa **Personalizar panel**. Cada tarjeta muestra unas flechas para moverla, un botón para alternar entre ancho
completo y media columna, y otro para ocultarla. **Restablecer diseño** vuelve al orden original y **Listo** termina.

Los dos iconos junto a **Personalizar panel** cambian la vista: **tarjetas** (libres, una al lado de otra) o **lista**.
La lista muestra los cuatro grupos, uno por fila y con los nombres de las tarjetas que contienen: **Personalización**
(modo, ecualizador, graves, agudos, sonoridad…), **Extras** (espectro, protección auditiva, micrófono, mezclador,
automatización), **Fidelidad** (tus auriculares y su medición) y **Efectos** (vibración y espacio 3D). Haz clic en un
grupo para entrar en él: verás solo sus tarjetas, a todo el ancho y en tu orden; **← Grupos** vuelve a la lista. Al
cambiar a la lista o al abrir la app, los grupos siempre empiezan plegados: Lamek EQ solo recuerda qué vista elegiste.
Un grupo con todas sus tarjetas ocultas no aparece.

## 15. Temas y ajustes

<img src="media/es/settings-dark.png" alt="Ajustes" width="420">

El engranaje junto al nombre de la app abre los **Ajustes**:

- **Idioma**: español, inglés, francés, alemán, italiano o portugués (Brasil).
- **Tema**:
  - **Como Windows** (de serie): claro si Windows está en modo claro y negro puro (OLED) si está en oscuro, también si
    cambia mientras la app está abierta.
  - **Oscuro** o **Claro**.
  - **Negro puro (OLED)**: ahorra energía y evita brillos en pantallas OLED.
- **Color de acento**: siete colores o el **color de acento de Windows** (el círculo con el icono de pantalla).
- **Iniciar con Windows** y **Al cerrar la ventana, Lamek EQ sigue junto al reloj**.

<img src="media/es/themes.png" alt="Temas" width="900">

**Actualizaciones.** Lamek EQ pregunta a GitHub al iniciarse y cada 12 horas si hay una versión nueva (no envía nada
tuyo; se puede apagar en **Ajustes → Actualizaciones**, donde también está **Buscar ahora**). Si la hay, sale un aviso
arriba del panel: **Actualizar ahora** descarga el instalador, comprueba que es exactamente el publicado, pide permiso a
Windows, lo instala con tus mismas opciones y Lamek EQ se vuelve a abrir. Tus perfiles y ajustes no se tocan.
**Ahora no** deja de avisar de esa versión. Si usas la versión ZIP (sin instalar), el botón es **Descargar** y abre la
página de la versión.

### Asistente de inicio y tour

La primera vez que abres Lamek EQ tras instalarlo (todavía sin ajustes guardados) se abre el **asistente de inicio**.
Si actualizas desde una versión anterior no aparece solo, pero puedes abrirlo cuando quieras.

1. **Hola, soy Lamek.** Lamek se presenta; pulsa **Empezar**.
2. **Tu equipo**: revisa lo que hace falta para que se oiga, cada punto con su botón para arreglarlo:
   - **Equalizer APO** instalado (**Descargar Equalizer APO**).
   - **Conexión con Lamek EQ** (**Conectar con Equalizer APO**; una sola vez, Windows pide permiso).
   - **Salida que suena**: que tenga Equalizer APO activado (**Abrir selector**, márcala y reinicia).
   - **Formato estéreo**: el crossfeed y el 3D solo funcionan en estéreo (**Abrir configuración de sonido**).
   - **Plugin Lamek EQ DSP**: sin él, los graves dinámicos, Volumen+, el modo noche y la vibración no hacen efecto.

   **Volver a comprobar** repite la revisión. Puedes **Continuar** aunque falte algo.
3. **¿Qué tipo de usuario eres?**
   - **Sé lo que hago**: marcas **qué usas** (auriculares, IEMs, cascos con vibración, altavoces), **qué te interesa**
     (corrección de auriculares, ecualizador y tono, espacio, micrófono, protección auditiva, utilidades) y la **vista**
     (tarjetas o lista por grupos). **Aplicar** deja visibles solo las tarjetas que encajan y te enseña un resumen de lo
     que tendrás, grupo a grupo, y dónde cambiarlo. Desde ahí, **Terminar** o **Hacer el tour**.
   - **Guíame**: eliges para qué lo vas a usar sobre todo (**Música**, **Juegos**, **Películas y series**, **Voz y
     llamadas** o **Un poco de todo**), qué tienes conectado y, si quieres, el modelo de tus auriculares. Lamek EQ pone
     el modo de sonido que corresponde (Música, Juego, Cine, Voz o Fidelidad) en la salida que está sonando, deja un
     panel corto con lo esencial y busca tu modelo en AutoEQ: elige el resultado en la tarjeta **Tus auriculares**.
     Luego te ofrece el tour (**Hacer el tour** o **Ahora no**).

El **tour** oscurece la ventana salvo la parte que explica y la recorre paso a paso: la cabecera de la barra lateral
(nombre, ayuda, ajustes), tus salidas, el motor (Equalizer APO), los perfiles, **Efectos activados**, las tarjetas,
**Personalizar panel** y el icono de la bandeja. Usa **Siguiente**, **Atrás** o **Saltar el tour**; Esc lo cierra y
las flechas avanzan o retroceden.

Lo que eliges solo fija cómo empiezas: las tarjetas ocultas siguen en **Personalizar panel** y todo se puede cambiar
después. Cerrar el asistente o pulsar **Saltar el asistente** cuenta como hecho, y ya no vuelve a salir solo. Para
repetirlo: **Ajustes → Asistente de inicio → Abrir el asistente**.

## 16. Problemas frecuentes

**No noto ningún cambio.**
- Comprueba que la salida no tiene la etiqueta **Sin APO**. Si la tiene, pulsa **Selector de dispositivos**, marca esa
  salida y reinicia el equipo.
- Comprueba que **Efectos activados** está encendido y que el perfil no está vacío. El modo **Fidelidad** sin corrección
  no cambia nada, a propósito.

**Mis auriculares Bluetooth no suenan con efectos.**
En el Configurator de Equalizer APO marca las dos entradas del dispositivo (estéreo y manos libres) y reinicia.

**Aparece «Falta el plugin Lamek EQ DSP».**
Volumen+, el modo noche, los graves dinámicos y psicoacústicos, el realce de agudos y el micrófono usan un pequeño plugin que va junto a la app
(`LamekEQDsp.dll`). Si falta, vuelve a copiar la carpeta completa de la app.

**La ventana sale en blanco.**
Lamek EQ ya se dibuja por software para evitarlo. Si aun así pasa, comunícalo e indica tu tarjeta gráfica.

**Quiero desinstalarlo todo.**
Borra la carpeta `config\LamekEQ` dentro de la carpeta de Equalizer APO y la línea `Include:` que Lamek EQ añadió al
final de `config\config.txt`. Tus ajustes están en `%APPDATA%\LamekEQ`.

**Espacio (crossfeed o 3D) no cambia nada.**
Mira el aviso naranja de la tarjeta Espacio: dice si la salida está en 5.1/7.1 (Espacio solo actúa en estéreo), si no
tiene Equalizer APO, si el perfil tiene los efectos apagados o si estás ajustando una salida que no es la que suena.
Si no hay aviso y sigue sin notarse, crea un informe en **Ajustes → Informe de diagnóstico** y mándalo con tu consulta:
se guarda en el escritorio y se copia al portapapeles, con tu carpeta de usuario oculta. Los detalles están en la
[referencia técnica](tecnico.md).
