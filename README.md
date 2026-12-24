<div align="center">

# Lamek EQ

*Desde el primer lamento*

**Ecualización, graves y sonido 3D para todo Windows. Libre y de código abierto.**

Corrección automática de tus auriculares por marca y modelo · modos de sonido · envolvente 3D · perfiles por dispositivo

**[Descargar](https://github.com/hernanrodeblas-tech/lamek-eq/releases/latest)** · [Web](https://hernanrodeblas-tech.github.io/lamek-eq/es/) · [Primeros pasos](https://hernanrodeblas-tech.github.io/lamek-eq/es/quickstart.html) · [Guía de uso](docs/guia.md) · [Referencia técnica](docs/tecnico.md) · [Instalación](#instalación) · [Funciones](#funciones) · [English](README.en.md)

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/media/es/main-dark.png">
  <img alt="Ventana principal de Lamek EQ en la vista Cabina: salidas a la izquierda, la música en vivo con la curva del ecualizador y un recuadro con gráfica para cada función" src="docs/media/es/main-light.png" width="900">
</picture>

</div>

## Qué es

Lamek EQ es una alternativa libre a los «potenciadores de sonido» de pago. Busca tus auriculares, elige un modo y listo:
todo lo que suena en Windows (Spotify, juegos, navegador, Discord…) pasa por tu ecualización, sin dispositivo virtual,
sin latencia y **sin suscripciones ni funciones bloqueadas**.

El nombre viene de una leyenda: Lamek, desconsolado por la muerte de su hijo, colgó su cuerpo de un árbol; al ver la
forma de los huesos secos construyó el primer laúd, y lo primero que tocó fue un lamento. De ahí el lema: *desde el
primer lamento*.

<table>
<tr>
<td width="50%"><img src="docs/media/es/gif/modes.gif" alt="Cambio entre los modos Fidelidad, Música, Cine, Juego y Voz, con la gráfica del ecualizador cambiando en cada uno"><br><sub><b>Modos de sonido</b>: cada uno ajusta EQ, graves y 3D.</sub></td>
<td width="50%"><img src="docs/media/es/gif/bass.gif" alt="El control de graves sube de 0 a 12 dB y la gráfica del ecualizador se actualiza en directo"><br><sub><b>Todo en directo</b>: la gráfica sigue cada ajuste.</sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/media/es/gif/customize.gif" alt="Modo personalizar: la tarjeta de graves sube dos posiciones y pasa a ancho completo"><br><sub><b>Panel a tu gusto</b>: reordena, amplía u oculta tarjetas.</sub></td>
<td width="50%"><img src="docs/media/es/gif/themes.gif" alt="La ventana pasa por los temas oscuro, claro y negro OLED con distintos colores de acento"><br><sub><b>Temas</b>: oscuro, claro, negro OLED o como Windows, con 8 acentos.</sub></td>
</tr>
</table>

## Funciones

### Tus auriculares, corregidos

Escribe la marca y el modelo y Lamek EQ descarga la corrección medida en laboratorio de la base de datos
[AutoEQ](https://github.com/jaakkopasanen/AutoEq) (unos 8.800 modelos) o calcula la suya a partir de las más de 40.000
mediciones de la red [squig.link](https://squig.link), hacia la curva objetivo que elijas.

<table>
<tr>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/es/cards/Headphones-search-dark.png"><img src="docs/media/es/cards/Headphones-search-light.png" alt="Tarjeta Tus auriculares con resultados de búsqueda"></picture></td>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/es/cards/Measurement-dark.png"><img src="docs/media/es/cards/Measurement-light.png" alt="Gráfica de medición: respuesta medida, curva objetivo y resultado con tu EQ"></picture></td>
</tr>
</table>

| | |
|---|---|
| **AutoEQ** | La búsqueda tolera mayúsculas, acentos y espacios («hd600» encuentra «HD 600»). Funciona sin conexión con la caché. |
| **squig.link** | Unas 130 bases de datos de IEM, earbuds, auriculares y 5128. 15 curvas objetivo (Harman, Super 22, campo difuso 5128, KEMAR…), con optimizador propio. Las mediciones se descargan al usarlas y no se redistribuyen; se excluye a los reseñadores que han pedido no aparecer en búsquedas entre sitios. |
| **Suena como…** | Con squig.link, da a tus auriculares el equilibrio tonal de otro modelo, e indica cuánto fiarse de esa comparación. |
| **Gráfica de medición** | Respuesta medida, curva objetivo y el resultado con toda tu EQ, en vivo mientras ajustas. |
| **Promedio de mediciones** | Si varios reseñadores midieron el mismo modelo, un clic corrige hacia la media de todos. |
| **Corrección por oído y balance** | Con squig.link se puede corregir cada oído por separado; además hay balance izquierda/derecha. |

### Modos y ecualizador

<table>
<tr>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/es/cards/Mode-dark.png"><img src="docs/media/es/cards/Mode-light.png" alt="Tarjeta de modos de sonido"></picture></td>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/es/cards/ParametricEq-dark.png"><img src="docs/media/es/cards/ParametricEq-light.png" alt="Ecualizador paramétrico con dos bandas"></picture></td>
</tr>
</table>

- **Modos de sonido**: Fidelidad (solo la corrección), Música, Cine (7.1 virtual con diálogos reforzados), Juego (7.1 amplio
  y seco para localizar sonidos), Voz, A tu gusto (tu propio equilibrio) y Personalizado. Se cambian desde la ventana, la bandeja o un atajo.
- **Ecualizador paramétrico**: bandas de campana o estante con frecuencia, ganancia y Q libres, encima de la corrección.
- **Sin saturación**: el preamplificador se calcula solo a partir de la respuesta de toda la cadena.

### Graves

<table>
<tr>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/es/cards/Bass-dark.png"><img src="docs/media/es/cards/Bass-light.png" alt="Potenciador de graves con modo dinámico"></picture></td>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/es/cards/VirtualBass-dark.png"><img src="docs/media/es/cards/VirtualBass-light.png" alt="Graves psicoacústicos"></picture></td>
</tr>
</table>

Una sola tarjeta con dos maneras de reforzarlos; se elige una:

- **Refuerzo**: 0–15 dB, de 40 a 200 Hz. En modo **dinámico** refuerza menos cuando la canción ya trae mucho
  grave: pegada en los temas flojos, sin retumbar ni saturar en los cargados.
- **Psicoacústicos**: añade armónicos de los graves profundos, que el oído interpreta como el grave original.
  Suenan más hondos, también a volumen bajo.
- **Realce de agudos**: lo mismo arriba: armónicos de los agudos para más aire y detalle, sin subir el siseo como haría
  un ecualizador.

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/es/cards/Exciter-dark.png"><img src="docs/media/es/cards/Exciter-light.png" alt="Realce de agudos" width="440"></picture>

- **Vibración** (cascos hápticos como los Skullcandy Crusher): refuerza solo los graves con los que vibran sus drivers,
  en el **rango** que elijas (desde, hasta y dónde está el pico), arrastrando sobre una gráfica. Con **vibración extra**
  crea subgraves una octava por debajo cuando la música apenas los trae, y con **solo golpes** vibra con los golpes y
  explosiones, no con las notas graves largas. Sigue al modo de sonido: completa en Cine y Juego, menos en Música, nada
  en Voz. El **test de vibración** encuentra el rango de tu casco: un tono que mueves o barres de 15 a 150 Hz marcando
  dónde vibra más.

<table>
<tr>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/es/cards/Haptic-dark.png"><img src="docs/media/es/cards/Haptic-light.png" alt="Vibración para cascos hápticos"></picture></td>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/es/haptic-test-dark.png"><img src="docs/media/es/haptic-test-light.png" alt="Test de vibración"></picture></td>
</tr>
</table>

### Espacio

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/es/cards/Surround-dark.png"><img src="docs/media/es/cards/Surround-light.png" alt="Espacio: crossfeed o 3D" width="440"></picture>

Todo el sonido espacial en una sola tarjeta, **Espacio**, con una única opción activa a la vez:

- **Crossfeed**: cada oído oye un poco del otro canal, como con altavoces. Estéreo menos cansado, sin sala; lo centrado no
  cambia.
- **3D / 5.1 y 7.1 virtual**: altavoces virtuales delante, centro y traseros (o laterales y traseros en 7.1) en una sala
  virtual: **Estudio**, **Salón** o **Cine**, cada una con su tamaño y su reverberación (las reflexiones no llevan graves,
  así no retumba). Con compensación tímbrica: añade espacio sin cambiar el equilibrio tonal. La cabeza puede ser un
  modelo esférico, la **KU 100 medida** que viene incluida (SADIE II), **tu propia HRTF** en SOFA (SADIE II, HUTUBS,
  ARI…) o un archivo **HeSuVi** (WAV de 7 o 14 canales), que trae sus altavoces y su sala.
- **7.1 real**: para juegos y películas con sonido 5.1 o 7.1 de verdad. Con [VB-CABLE](https://vb-audio.com/Cable/)
  (gratuito) como altavoz virtual 7.1, Lamek EQ recibe los 8 canales y coloca cada uno en 3D en tus auriculares, con
  unos 80 ms de retraso. Con música estéreo sigue sonando el 3D de siempre.

### Volumen

<table>
<tr>
<td width="33%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/es/cards/Loudness-dark.png"><img src="docs/media/es/cards/Loudness-light.png" alt="Compensación de sonoridad"></picture></td>
<td width="33%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/es/cards/Boost-dark.png"><img src="docs/media/es/cards/Boost-light.png" alt="Volumen+"></picture></td>
<td width="33%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/es/cards/Night-dark.png"><img src="docs/media/es/cards/Night-light.png" alt="Modo noche"></picture></td>
</tr>
</table>

- **Compensación de sonoridad**: a volumen bajo el oído pierde graves y agudos; sigue el volumen de Windows y los mantiene.
- **Volumen+** (o modo noche, uno de los dos): hasta +12 dB por encima del 100 % de Windows, con limitador para que nunca distorsione.
- **Modo noche**: baja lo fuerte (explosiones) y sube lo flojo (diálogos).

### Voz: diálogos y micrófono

<table>
<tr>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/es/cards/Dialogue-dark.png"><img src="docs/media/es/cards/Dialogue-light.png" alt="Claridad de diálogo"></picture></td>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/es/cards/Microphone-dark.png"><img src="docs/media/es/cards/Microphone-light.png" alt="Micrófono"></picture></td>
</tr>
</table>

- **Claridad de diálogo**: realza la banda de la voz en el canal central, donde están los diálogos de pelis y series, y la
  baja un poco en el ambiente.
- **Micrófono**: corte de graves, EQ de voz, puerta de ruido y ganancia con limitador para tu micro. Se aplica en
  Discord, Teams, OBS y cualquier programa que grabe de él.

### Analizador y protección auditiva

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/es/cards/Analyzer-dark.png"><img src="docs/media/es/cards/Analyzer-light.png" alt="Analizador de espectro" width="900"></picture>

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/es/cards/Hearing-dark.png"><img src="docs/media/es/cards/Hearing-light.png" alt="Protección auditiva" width="440"></picture>

- **Analizador de espectro**: lo que suena ahora mismo, banda a banda, con retención de picos. Solo escucha con la ventana
  abierta.
- **Protección auditiva** (desactivable): estima el nivel al que escuchas a partir de la señal, el volumen de Windows y
  la sensibilidad de tus auriculares, y lo suma a lo largo de la semana según la recomendación de la OMS: 80 dB(A)
  durante 40 h equivalen al 100 %. Te avisa al llegar al 100 %. Solo guarda niveles, nunca audio.

### Laboratorio

Ajuste a tu oído (prueba de audición de cuatro minutos que crea una EQ suave para cada oído, privada), comparación a ciegas de perfiles con el volumen igualado y su estadística, afinador a tu gusto (doce rondas con tu música para encontrar tu equilibrio de graves, voces y agudos) y escenario 3D: mueve un sonido a tu alrededor y averigua con qué cabeza te orientas mejor.

### Hecha para el día a día

<table>
<tr>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/es/cards/AutoSwitch-dark.png"><img src="docs/media/es/cards/AutoSwitch-light.png" alt="Modo automático por app"></picture></td>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/es/cards/Hotkeys-dark.png"><img src="docs/media/es/cards/Hotkeys-light.png" alt="Atajos de teclado"></picture></td>
</tr>
</table>

- **Perfiles por dispositivo**: cada salida tiene uno o varios perfiles (p. ej. uno por cada par de IEM en el mismo
  adaptador). Se aplican solos al cambiar de dispositivo, **incluso con la app cerrada**.
- **Deshacer y versiones anteriores**: Ctrl+Z para cualquier ajuste, y las versiones anteriores de cada perfil para
  escucharlas y recuperarlas.
- **Seis vistas**: tarjetas libres, una cabina con un dibujo por función, tarjetas por zonas, lista por grupos, la cadena, que sigue el camino del sonido, o un índice con buscador. Eliges cuáles ves y con cuál se abre.
- **Sin funciones que se pisen**: las que hacen lo mismo son una sola elección, y las que se suman avisan.
- **Modo automático por app**: un juego → Juego, Spotify → Música… Al cerrarlo vuelve tu modo.
- **Atajos globales**: efectos, modo, perfil y salida (Ctrl+Alt+E, M, P y O), configurables.
- **Bandeja del sistema**: cambia la salida predeterminada de Windows, el perfil y los efectos sin abrir la ventana.
- **Mezclador por app**: volumen y silencio de cada programa que suena (Discord bajo, música alta…), en una tarjeta y en la
  bandeja.
- **Ayuda integrada**: un botón **?** abre la guía dentro de la app (con buscador), y cada tarjeta tiene su propio **?**.

### Temas

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/media/es/themes.png">
  <img alt="La misma ventana en tema oscuro, claro, negro OLED y oscuro con acento violeta" src="docs/media/es/themes.png" width="900">
</picture>

Oscuro, claro, **negro puro para pantallas OLED** o **como Windows**, con ocho colores de acento (incluido el de Windows).
La barra de título y el menú de la bandeja siguen el tema, y cambia al momento.

**Seis idiomas**: español, inglés, francés, alemán, italiano y portugués (Brasil). Cada idioma es un archivo
(`src/LamekEQ.App/Localization/Loc.xx.cs`), así que añadir otro es sencillo.

<img src="docs/media/es/accents.png" alt="La tarjeta de graves con los colores de acento turquesa, azul, violeta, verde, ámbar, rosa y rojo" width="900">

## Instalación

1. Instala [Equalizer APO](https://sourceforge.net/projects/equalizerapo/). En su *Configurator*, marca los dispositivos
   donde quieras usarlo (p. ej. tus auriculares) y reinicia. Con Bluetooth puede hacer falta marcar las dos entradas
   (estéreo y manos libres).
   No hace falta nada más: la descarga de Lamek EQ lleva dentro todo lo que necesita.
2. Descarga el instalador (`LamekEQ-Setup.exe`) de la [última versión](https://github.com/hernanrodeblas-tech/lamek-eq/releases/latest)
   y ábrelo: se instala en su propia carpeta y puede descargar e instalar por ti Equalizer APO (así
   el paso 1 sobra), VB-CABLE (para el 7.1 real) y HeSuVi (más cabezas para el 3D), explicando para qué sirve cada uno. También hay un
   ZIP portátil: descomprímelo en una carpeta tuya y abre `LamekEQ.exe`. Si Windows avisa con SmartScreen es porque aún no está firmado: **Más
   información** → **Ejecutar de todas formas**.
3. Pulsa **Conectar con Equalizer APO** (tarjeta *Motor de audio*). Pedirá permiso de administrador **una sola vez** para:
   - añadir una línea `Include:` al final de `config.txt`;
   - dar permiso de escritura **a tu usuario** sobre `config\LamekEQ\`. No se toca ningún otro archivo ni permiso.
4. Elige tu dispositivo, busca tus auriculares y ajusta. Los cambios se aplican al momento.

¿Primera vez? Los [primeros pasos](https://hernanrodeblas-tech.github.io/lamek-eq/es/quickstart.html) te llevan de la descarga a
oír la diferencia. La [guía de uso](docs/guia.md) explica cada tarjeta paso a paso, con capturas. La [referencia técnica](docs/tecnico.md) cuenta cómo funciona por dentro: requisitos, cadena de procesado, cada ajuste y cómo diagnosticar problemas.

> **Nota de seguridad**: el permiso del paso 3 deja a tu usuario escribir la configuración que carga el servicio de
> audio, que es lo mismo que permite el editor de Equalizer APO. Para revertirlo, borra esa carpeta y la línea
> `Include:` de `config.txt`.

## Cómo funciona

```
Aplicaciones ─► Windows audio engine ─► Equalizer APO (dentro de audiodg) ─► auriculares
                                             ▲
                     config.txt ─ Include ─► LamekEQ\lamekeq.txt + IR .wav + plugin Lamek EQ DSP
                                             ▲
                                Lamek EQ (esta app, .NET 8 WPF)
```

Lamek EQ **no procesa audio en tiempo real**: genera la configuración de [Equalizer APO](https://sourceforge.net/projects/equalizerapo/)
(GPL), que es quien la aplica dentro del motor de audio de Windows. Ventajas: latencia cero, sin dispositivo virtual,
sin cortes si la app se cierra o se cuelga.

Lo que la configuración de APO no puede expresar (graves dinámicos y psicoacústicos, realce de agudos, modo noche, Volumen+ y la
puerta de ruido del micrófono) lo hace
**Lamek EQ DSP**, un pequeño plugin en C (`native/`) que Equalizer APO carga con su comando `VSTPlugin`. Implementa solo
la interfaz binaria de un efecto VST 2.4, escrita desde cero (sin código del SDK de Steinberg), y recibe sus ajustes por
`ChunkData`. La DLL compilada está en `native/prebuilt/` y se copia junto a la app; al usarla, Lamek EQ la instala en
`config\LamekEQ\` con el hash en el nombre, para no sobrescribir nunca una copia que el motor de audio tenga cargada.

El 3D se implementa con **solo dos convoluciones** en el dominio mid/side. Como la disposición de los altavoces
virtuales es simétrica, `oído_izq = H_mid·(L+R) + H_side·(L−R)` y `oído_der = H_mid·(L+R) − H_side·(L−R)` equivale
exactamente a convolucionar cada altavoz virtual con su par de HRIR. Las respuestas se generan con el modelo
de cabeza esférica de Brown y Duda (1998), o con la cabeza medida que elijas (la KU 100 de SADIE II viene incluida), y
una sala por fuentes imagen.

```
src/LamekEQ.Core     DSP (biquads, FFT, generador HRIR, lector SOFA), AutoEQ, squig.link, perfiles, config APO
src/LamekEQ.App      Interfaz WPF, temas, 6 idiomas, bandeja, dispositivos y analizador (NAudio)
native/                Plugin Lamek EQ DSP en C (graves, agudos, modo noche, volumen+, puerta de ruido, limitador)
tests/                 Pruebas xUnit (filtros, AutoEQ, neutralidad tímbrica del 3D, config generada)
installer/             Instalador (Inno Setup)
site/                  Textos y estilo de la web, en 6 idiomas
tools/                 Capturas automáticas para la documentación y generador de la web
docs/                  Guía de uso, referencia técnica y capturas
```

## Compilar

Requiere el SDK de .NET 8.

```powershell
dotnet test
dotnet run --project src/LamekEQ.App
```

El plugin solo hay que recompilarlo si cambias `native/LamekEQDsp/lamekeq_dsp.c`. Hace falta un compilador
MinGW-w64 ([llvm-mingw](https://github.com/mstorsjo/llvm-mingw) o el de MSYS2), en el PATH o en `LAMEKEQ_CC`:

```powershell
.\native\build.ps1
```

Ajustes: `%APPDATA%\LamekEQ\settings.json`. Caché de AutoEQ: `%APPDATA%\LamekEQ\`.

## Hoja de ruta

- Edición de bandas arrastrando sobre la gráfica.

## Créditos

- [AutoEQ](https://github.com/jaakkopasanen/AutoEq), de Jaakko Pasanen y su comunidad de medidores (MIT). Las correcciones
  se descargan en tiempo de ejecución.
- [Equalizer APO](https://sourceforge.net/projects/equalizerapo/), de Jonas Thedering (GPL-2.0). Se usa como programa
  externo y no se redistribuye.
- La red [squig.link](https://squig.link) y cada uno de sus reseñadores, autores de las mediciones. La app muestra quién midió
  cada modelo y enlaza a su página.
- C. P. Brown y R. O. Duda, «A structural model for binaural sound synthesis», *IEEE Trans. Speech and Audio Processing*, 1998.
- A. Simper, «Linear trapezoidal integrated SVF» (Cytomic, 2013): los filtros de estado variable del plugin.
- [NAudio](https://github.com/naudio/NAudio) (MIT), [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) (MIT) y
  [PureHDF](https://github.com/Apollo3zehn/PureHDF) (MIT, lectura de archivos SOFA).
- Organización Mundial de la Salud / UIT-T H.870, «Safe listening devices and systems» (2019): criterio de la protección auditiva.
- [SADIE II](https://www.york.ac.uk/sadie-project/database.html), de C. Armstrong, L. Thresh, D. Murphy y G. Kearney
  (Universidad de York, Apache 2.0): la cabeza KU 100 incluida (`assets/hrtf`, con su licencia).
- [Spatial Linux](https://github.com/Nothingman333/Spatial-Linux), de Sali (GPL-3.0): ideas, no código. De sus notas técnicas
  salen las salas predefinidas, quitar los graves de las reflexiones y traer una cabeza medida de serie.
- El formato HRIR de [HeSuVi](https://sourceforge.net/projects/hesuvi/): lectura propia del formato (no se incluye ningún archivo);
  orden de canales comprobado con el ejemplo `sink-virtual-surround-7.1-hesuvi.conf` de [PipeWire](https://pipewire.org).

## Desarrollo

- `LAMEKEQ_DATA_DIR`: carpeta de ajustes alternativa. Permite ejecutar una copia aislada junto a la normal.
- `LAMEKEQ_APO_CONFIG`: carpeta de configuración de Equalizer APO falsa, para probar sin tocar el sonido real.
- `LAMEKEQ_DEMO=1`: salidas de audio ficticias (para capturas y vídeos limpios); no toca los dispositivos reales.
- `tools\capture-media.ps1`: regenera todas las capturas y GIF de `docs/media` (en español e inglés, temas claro y
  oscuro) con la propia app, en una instancia aislada con datos de demo. Conviene ejecutarlo tras cambiar la interfaz.
- Los errores no controlados se guardan en `crash.log` dentro de la carpeta de ajustes.
- La interfaz se dibuja por software, porque con algunos drivers de GPU las ventanas WPF aceleradas salen en blanco.
  `LAMEKEQ_GPU_RENDER=1` vuelve a usar la GPU.

## Licencia

MIT. Lamek EQ no está afiliado a Equalizer APO, AutoEQ, squig.link ni a ninguna marca de auriculares mencionada.
