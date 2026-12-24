<div align="center">

# Lamek EQ

*From the first lament*

**Equalizer, bass and 3D sound for all of Windows. Free and open source.**

Automatic headphone correction by brand and model · sound modes · 3D surround · per-device profiles

**[Download](https://github.com/hernanrodeblas-tech/lamek-eq/releases/latest)** · [Website](https://hernanrodeblas-tech.github.io/lamek-eq/en/) · [Quick start](https://hernanrodeblas-tech.github.io/lamek-eq/en/quickstart.html) · [User guide](docs/guide.md) · [Technical reference](docs/technical.md) · [Install](#install) · [Features](#features) · [Español](README.md)

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/media/en/main-dark.png">
  <img alt="Lamek EQ main window in the Cockpit view: outputs on the left, the live music with the equalizer curve, and a tile with a graph for every feature" src="docs/media/en/main-light.png" width="900">
</picture>

</div>

## What it is

Lamek EQ is a free alternative to paid "sound enhancers". Look up your headphones, pick a mode, done: everything Windows
plays (Spotify, games, browser, Discord…) goes through your EQ, with no virtual device, no latency and **no subscriptions
or locked features**.

The name comes from a legend: Lamek, grieving for his son, hung his body from a tree; the shape of the dried bones
gave him the first oud, and the first thing he played on it was a lament. Hence the motto: *from the first lament*.

<table>
<tr>
<td width="50%"><img src="docs/media/en/gif/modes.gif" alt="Switching between the Fidelity, Music, Movie, Game and Voice modes while the EQ graph changes"><br><sub><b>Sound modes</b>: each one sets EQ, bass and 3D.</sub></td>
<td width="50%"><img src="docs/media/en/gif/bass.gif" alt="The bass control goes from 0 to 12 dB and the EQ graph follows live"><br><sub><b>Everything live</b>: the graph follows every change.</sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/media/en/gif/customize.gif" alt="Customize mode: the bass card moves up two places and becomes full width"><br><sub><b>Your own panel</b>: reorder, widen or hide cards.</sub></td>
<td width="50%"><img src="docs/media/en/gif/themes.gif" alt="The window cycles through the dark, light and pure black themes with different accent colours"><br><sub><b>Themes</b>: dark, light, OLED black or like Windows, with 8 accents.</sub></td>
</tr>
</table>

## Features

### Your headphones, corrected

Type the brand and model and Lamek EQ downloads the lab-measured correction from the [AutoEQ](https://github.com/jaakkopasanen/AutoEq)
database (about 8,800 models), or fits its own from the 40,000+ measurements of the [squig.link](https://squig.link) network,
towards the target curve you choose.

<table>
<tr>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/en/cards/Headphones-search-dark.png"><img src="docs/media/en/cards/Headphones-search-light.png" alt="Your headphones card with search results"></picture></td>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/en/cards/Measurement-dark.png"><img src="docs/media/en/cards/Measurement-light.png" alt="Measurement graph: measured response, target curve and result with your EQ"></picture></td>
</tr>
</table>

| | |
|---|---|
| **AutoEQ** | Search ignores case, accents and spaces ("hd600" finds "HD 600"). Works offline from the cache. |
| **squig.link** | About 130 databases of IEMs, earbuds, headphones and 5128. 15 target curves (Harman, Super 22, 5128 diffuse field, KEMAR…), with its own optimizer. Measurements are downloaded on use and never redistributed; reviewers who asked not to appear in cross-site searches are excluded. |
| **Sounds like…** | With squig.link, gives your headphones the tonal balance of another model, and says how far to trust that comparison. |
| **Measurement graph** | Measured response, target and the result with all your EQ, live while you adjust. |
| **Averaged measurements** | When several reviewers measured the same model, one click corrects towards their average. |
| **Per-ear correction and balance** | With squig.link each ear can be corrected on its own; there is also a left/right balance. |

### Modes and equalizer

<table>
<tr>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/en/cards/Mode-dark.png"><img src="docs/media/en/cards/Mode-light.png" alt="Sound mode card"></picture></td>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/en/cards/ParametricEq-dark.png"><img src="docs/media/en/cards/ParametricEq-light.png" alt="Parametric equalizer with two bands"></picture></td>
</tr>
</table>

- **Sound modes**: Fidelity (correction only), Music, Movie (virtual 7.1 with clearer dialogue), Game (wide, dry 7.1 to
  locate sounds), Voice, Your taste (your own balance) and Custom. Switch from the window, the tray or a shortcut.
- **Parametric equalizer**: peak and shelf bands with free frequency, gain and Q, on top of the correction.
- **No clipping**: the preamp is computed from the response of the whole chain.

### Bass

<table>
<tr>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/en/cards/Bass-dark.png"><img src="docs/media/en/cards/Bass-light.png" alt="Bass boost with dynamic mode"></picture></td>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/en/cards/VirtualBass-dark.png"><img src="docs/media/en/cards/VirtualBass-light.png" alt="Psychoacoustic bass"></picture></td>
</tr>
</table>

One card with two ways of getting more of it; you pick one:

- **Boost**: 0–15 dB, 40 to 200 Hz. In **dynamic** mode it boosts less when the track already has plenty of bass:
  punch on thin songs, no booming or distortion on heavy ones.
- **Psychoacoustic**: adds harmonics of the deep bass, which the ear reads as the bass itself. Deeper bass, also at low
  volume.
- **Treble enhancer**: the same idea up top: harmonics of the treble for more air and detail, without boosting hiss like
  an EQ would.

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/en/cards/Exciter-dark.png"><img src="docs/media/en/cards/Exciter-light.png" alt="Treble enhancer" width="440"></picture>

- **Vibration** (haptic headphones such as the Skullcandy Crusher): reinforces only the bass their drivers shake with,
  in the **range** you choose (from, to, and where the peak is), dragged on a graph. **Extra vibration** creates sub-bass
  an octave lower when the music has little, and **hits only** keeps it to kicks and explosions instead of long bass
  notes. It follows the sound mode: full for Movie and Game, less for Music, none for Voice. The **vibration test**
  finds your headphones' range: a tone you move or sweep from 15 to 150 Hz, marking where it shakes most.

<table>
<tr>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/en/cards/Haptic-dark.png"><img src="docs/media/en/cards/Haptic-light.png" alt="Vibration for haptic headphones"></picture></td>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/en/haptic-test-dark.png"><img src="docs/media/en/haptic-test-light.png" alt="Vibration test"></picture></td>
</tr>
</table>

### Space

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/en/cards/Surround-dark.png"><img src="docs/media/en/cards/Surround-light.png" alt="Space: crossfeed or 3D" width="440"></picture>

All the spatial sound on one card, **Space**, with a single option on at a time:

- **Crossfeed**: each ear hears a little of the other channel, like speakers. Less tiring stereo, no room; centred sounds
  stay the same.
- **3D / virtual 5.1 and 7.1**: virtual front, centre and rear speakers (side and back pairs in 7.1) in a virtual room:
  **Studio**, **Living room** or **Cinema**, each with its own size and reverb (reflections carry no bass, so nothing
  booms). Timbre compensation adds space without changing the tonal balance. The head can be a spherical model, the
  **measured KU 100** that ships with the app (SADIE II), **your own HRTF** in SOFA (SADIE II, HUTUBS, ARI…) or a
  **HeSuVi** file (7 or 14-channel WAV), which brings its own speakers and room.
- **Real 7.1**: for games and films with real 5.1 or 7.1 sound. With [VB-CABLE](https://vb-audio.com/Cable/) (free) as a
  7.1 virtual speaker, Lamek EQ gets all 8 channels and places each one in 3D on your headphones, with about 80 ms of
  delay. Stereo music still gets the usual 3D.

### Volume

<table>
<tr>
<td width="33%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/en/cards/Loudness-dark.png"><img src="docs/media/en/cards/Loudness-light.png" alt="Loudness compensation"></picture></td>
<td width="33%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/en/cards/Boost-dark.png"><img src="docs/media/en/cards/Boost-light.png" alt="Volume+"></picture></td>
<td width="33%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/en/cards/Night-dark.png"><img src="docs/media/en/cards/Night-light.png" alt="Night mode"></picture></td>
</tr>
</table>

- **Loudness compensation**: at low volume the ear loses bass and treble; it follows the Windows volume and keeps them.
- **Volume+** (or night mode, one of the two): up to +12 dB above Windows' 100 %, with a limiter so it never distorts.
- **Night mode**: turns loud parts (explosions) down and quiet ones (dialogue) up.

### Voice: dialogue and microphone

<table>
<tr>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/en/cards/Dialogue-dark.png"><img src="docs/media/en/cards/Dialogue-light.png" alt="Dialogue clarity"></picture></td>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/en/cards/Microphone-dark.png"><img src="docs/media/en/cards/Microphone-light.png" alt="Microphone"></picture></td>
</tr>
</table>

- **Dialogue clarity**: lifts the voice band in the centre channel, where film and series dialogue sits, and lowers it a
  little in the surroundings.
- **Microphone**: low cut, voice EQ, noise gate and gain with a limiter for your mic, in Discord, Teams, OBS and any
  program that records from it.

### Analyser and hearing protection

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/en/cards/Analyzer-dark.png"><img src="docs/media/en/cards/Analyzer-light.png" alt="Spectrum analyser" width="900"></picture>

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/en/cards/Hearing-dark.png"><img src="docs/media/en/cards/Hearing-light.png" alt="Hearing protection" width="440"></picture>

- **Spectrum analyser**: what is playing right now, band by band, with peak hold. It only listens while the window is open.
- **Hearing protection** (can be switched off): estimates how loud you listen from the signal, the Windows volume and your
  headphones' sensitivity, and adds it up over the week following the WHO guidance: 80 dB(A) for 40 h is 100 %. It warns
  you at 100 %. Only levels are kept, never audio.

### Lab

Fit to your ears (a four-minute hearing test that makes a gentle EQ for each ear, private), blind comparison of profiles at matched loudness with its statistics, a tone tuner (twelve rounds with your own music to find your balance of bass, voices and treble), and a 3D stage: move a sound around you and find out which head you locate sounds best with.

### Made for every day

<table>
<tr>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/en/cards/AutoSwitch-dark.png"><img src="docs/media/en/cards/AutoSwitch-light.png" alt="Automatic mode by app"></picture></td>
<td width="50%"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/media/en/cards/Hotkeys-dark.png"><img src="docs/media/en/cards/Hotkeys-light.png" alt="Keyboard shortcuts"></picture></td>
</tr>
</table>

- **Per-device profiles**: every output has one or more profiles (e.g. one per pair of IEMs on the same adapter). They apply
  by themselves when you switch devices, **even with the app closed**.
- **Undo and earlier versions**: Ctrl+Z for any adjustment, and the earlier versions of every profile to listen to and bring back.
- **Six views**: free cards, a cockpit with a drawing per function, cards by zone, a list by groups, the chain, which follows the sound's path, or an index with a search. You choose which ones you see and which one it opens with.
- **No features stepping on each other**: the ones that do the same job are a single choice, and the ones that add up say so.
- **Automatic mode by app**: a game → Game, Spotify → Music… Your mode comes back when it closes.
- **Global shortcuts**: effects, mode, profile and output (Ctrl+Alt+E, M, P and O), configurable.
- **Notification area**: switch the Windows default output, the profile and the effects without opening the window.
- **Per-app mixer**: volume and mute for each program that is playing (Discord low, music loud…), in a card and in the
  notification area.
- **Built-in help**: a **?** button opens the guide inside the app (with search), and every card has its own **?**.

### Themes

<img alt="The same window in dark, light, OLED black and dark with a violet accent" src="docs/media/en/themes.png" width="900">

Dark, light, **pure black for OLED screens** or **like Windows**, with eight accent colours (including the Windows one).
The title bar and the tray menu follow the theme, and it changes instantly.

**Six languages**: English, Spanish, French, German, Italian and Portuguese (Brazil). Each language is one file
(`src/LamekEQ.App/Localization/Loc.xx.cs`), so adding another is easy.

<img src="docs/media/en/accents.png" alt="The bass card in teal, blue, violet, green, amber, pink and red accents" width="900">

## Install

1. Install [Equalizer APO](https://sourceforge.net/projects/equalizerapo/). In its *Configurator*, tick the devices to use it
   on (e.g. your headphones) and restart. Bluetooth may need both entries ticked (stereo and hands-free).
   Nothing else is needed: the Lamek EQ download carries everything it requires.
2. Download the installer (`LamekEQ-Setup.exe`) from the [latest release](https://github.com/hernanrodeblas-tech/lamek-eq/releases/latest)
   and open it: it installs into its own folder and can download and install for you Equalizer APO (then step 1 is not needed),
   VB-CABLE (for real 7.1) and HeSuVi (more heads for the 3D), explaining what each one is for. There is also a portable ZIP: extract it to a folder of yours and open `LamekEQ.exe`. If Windows shows a SmartScreen warning, it is because it is not signed yet:
   **More info** → **Run anyway**.
3. Click **Connect to Equalizer APO** (*Audio engine* card). It asks for administrator rights **once**, to:
   - add an `Include:` line at the end of `config.txt`;
   - give **your user** write access to `config\LamekEQ\`. No other file or permission is touched.
4. Pick your device, look up your headphones and adjust. Changes apply instantly.

First time? The [quick start](https://hernanrodeblas-tech.github.io/lamek-eq/en/quickstart.html) takes you from the download to hearing the
difference. The [user guide](docs/guide.md) walks through every card, with screenshots. The [technical reference](docs/technical.md) explains how it works inside: requirements, processing chain, every setting and how to diagnose problems.

> **Security note**: the permission in step 3 lets your user write the configuration the audio service loads, which is
> what Equalizer APO's editor allows too. To undo it, delete that folder and the `Include:` line in `config.txt`.

## How it works

Lamek EQ **does not process audio itself**: it writes the configuration of [Equalizer APO](https://sourceforge.net/projects/equalizerapo/)
(GPL), which applies it inside the Windows audio engine. Zero latency, no virtual device, nothing breaks if the app closes.

What APO's configuration cannot express (dynamic and psychoacoustic bass, treble enhancer, night mode, Volume+ and the
microphone noise gate) runs in **Lamek EQ DSP**, a
small C plugin (`native/`) loaded through APO's `VSTPlugin` command. It implements only the binary interface of a VST 2.4
effect, written from scratch (no Steinberg SDK code).

The 3D virtualizer uses **just two convolutions** in mid/side: the virtual speaker layout is symmetric, so
`left = H_mid·(L+R) + H_side·(L−R)`, `right = H_mid·(L+R) − H_side·(L−R)` is exactly each virtual speaker convolved with
its HRIR pair. The responses come from Brown & Duda's spherical head model (1998), or from the measured head you
choose (SADIE II's KU 100 is included), and an image-source room.

See the [Spanish README](README.md) for build instructions, credits and development notes (they are the same commands:
`dotnet test`, `dotnet run --project src/LamekEQ.App`, `native\build.ps1`, `tools\capture-media.ps1`).

## Licence

MIT. Lamek EQ is not affiliated with Equalizer APO, AutoEQ, squig.link or any headphone brand mentioned.
