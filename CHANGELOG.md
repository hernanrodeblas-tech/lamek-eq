# Changelog

What changed in each version of Lamek EQ. Installed copies update themselves from Settings → Updates.
Each release on GitHub takes its notes from the matching section below.

## 1.2.0

- **The installer always gives Lamek EQ its own folder.** Choose the Desktop, or any folder with files in it, and it creates a
  "Lamek EQ" folder there. Earlier installations are updated where they are.
- **The installer explains its extras:** a new page says what Equalizer APO, VB-CABLE and HeSuVi are for, and what you miss
  without each one. **HeSuVi** can now be installed from there too, and one button ticks everything.
- **Real 7.1, step by step:** the Space card lists the three steps (install VB-CABLE, set it to 7.1, switch it on), ticks the ones
  done and explains the current one in detail.
- **HeSuVi, explained:** picking HeSuVi with none of its files on the PC now says what it is and how to get it. Files installed
  with Lamek EQ open are found without restarting it.
- The start assistant also lists VB-CABLE and HeSuVi, as optional, with what each one is for.

## 1.1.1

- **Fix:** a long text next to a switch was cut at the edge of its card, as in the low cut of the Microphone card. It now goes on
  to a second line.
- The website has new pictures and a new tour video, and its guides show the Lab and the six views.

## 1.1.0

- **The Lab**, a new card with four tools that listen to you:
  - **Fit to your ears:** a four-minute hearing test, one ear at a time, that makes a gentle EQ for each ear. You choose its
    strength. It stays private: it is never exported with a profile nor written in the diagnostic report. It is not a
    medical test.
  - **Tone tuner:** twelve rounds of "which one do you prefer?" with your own music find how much bass, voice and treble you
    like. The result is a new sound mode, **Your taste**, that you can also set by hand.
  - **Blind comparison:** two profiles (or no effects) hidden behind "1" and "2", at the same loudness and in random order,
    with your own music. In the end it tells you which one you prefer, and whether it could have been chance.
  - **3D stage:** drag a sound around your head and hear it move, with any head, with or without the room. The "where does
    it come from?" challenge measures which head suits your ears best.
- **Sound like another model:** with squig.link, your headphones can take the tonal balance of another model instead of a target
  curve. Each result says how comparable its measurement is.
- **Undo and redo** (Ctrl+Z, Ctrl+Y) for any change to a profile, and **earlier versions** of every profile, deleted ones
  included, to listen to and bring back.
- **Features that do the same job are now one choice:** Bass (boost or psychoacoustic) and Level (Volume+ or night mode) are one
  card each. Dialogue clarity rests in Voice mode, which already does it, and cards say when two effects add up. Existing profiles
  sound the same: if one has both on, its card offers to keep one.
- **Four more views** beside cards and list. **The cockpit**: a tile for every function with a drawing of what it does, the total
  response over the live music on top, and the main setting of the chosen one below. **By zone**: full cards for what is on,
  one line for what is off. **The chain**: the sound's path in four steps (headphones, tone, space, level), each saying how
  it stands and opening its settings; the tools go apart. **The index**: every feature by name in one column, with a search that also
  finds what is inside each card; the chosen one opens beside it, with its graph.
- **You choose the views:** in the start assistant or in Settings, which ones the selector above the panel offers and which one
  Lamek EQ opens with. New installs start with the cockpit; an update keeps the view you had.
- **A tidier window at every size:** switches, buttons and cards share the same edges, small windows no longer cut names or buttons,
  and very wide ones keep the panel centred instead of stretching it.
- **Easier to read:** larger, sharper text all over the window, and sliders with the same value now stand at exactly the same point.
- **The guided tour fills the screen** while it lasts, and gives the window its size back afterwards.
- The guide has a new table, "Which one do I use?", for features that look alike.
- Switching between profiles with different 3D is much faster: their rooms are kept ready.
- **Fix:** two quick changes in a row could reach Equalizer APO in the wrong order.
- **Fix:** if Lamek EQ was closed abruptly during a test, the output kept the test's sound until the next change.
- **Fix:** when the automatic mode by app ended, the game's 3D and bass could stay on in the Custom mode.
- **Fix:** in the light theme, selectors did not show which option was chosen.
- **Fix:** the main buttons were hard to read: light text on a light accent, or dark on dark.
- Guides and technical reference brought up to date in six languages.

## 1.0.7

- **Space card shows which apps get the effect.** "With the effect now: Brave, Spotify…" lists the programs playing through
  that output right now. Everything playing through an output gets the effect, except programs in exclusive or ASIO mode.
- **Fix:** the "Correct each ear separately" switch is hidden while the headphone correction is off (it had no effect,
  but looked active).

## 1.0.6

- **Eleven more target curves** from squig.link, 15 in all:
  - IEMs and earbuds: Super 21, Crinacle Neutral 2023, Precogvision, RikudouGoku, Banbeucmas (plus Harman IE 2019, Super 22);
  - B&K 5128: Diffuse Field −10 dB tilt, Harman MoA 2025, JM-1 −10 dB tilt (plus Diffuse Field);
  - over-ear: KEMAR DF 10 dB tilt, Super OE, Sennheiser HD 600 (plus Harman 2015).
- **Fix:** the "Hidden" icon in the output list showed as an empty box on Windows 10.

## 1.0.5

- **HeSuVi switched on in Equalizer APO is detected.** Its virtualisation would stack on Lamek EQ's 3D on every output.
  A banner offers "Turn off HeSuVi" (the line in `config.txt` is commented out, so it can be restored). Lamek EQ keeps
  using HeSuVi files as head and room profiles from the Space card. Also shown in the start assistant and the
  diagnostic report.
- **Fix:** typed text was clipped in the help search box (and other text boxes).
- **Fix:** the help topics list used Windows' white selection instead of the theme.

## 1.0.4

- **Start assistant** on a new install. Lamek introduces itself and checks the set-up (Equalizer APO installed and
  connected, enabled on the output that is playing, stereo format, DSP plugin), each with its fix. Then:
  - **I know what I'm doing:** pick your equipment, interests and layout; they decide which cards show.
  - **Guide me:** pick what you use it for and what is plugged in; it sets the sound mode, keeps a short panel and looks
    your headphones up in AutoEQ.

  Settings → Start assistant runs it again. Updates do not show it on their own.
- **Guided tour** over the real window, step by step (Next, Back, Skip, Esc and arrow keys).
- **3D head: one selector** — Model, KU 100, SOFA or HeSuVi — with only the chosen source's panel, so they never look
  as if they were combined.
- **Space with real 7.1 on** hides the off/crossfeed/3D choice (the bridge always does the 3D). Virtual speakers notes
  that it only applies to stereo coming through the cable.
- **List layout:** groups start folded; clicking one opens its cards, with "← Groups" to go back.

## 1.0.3

- **Space warnings:** the card says why crossfeed or 3D cannot be heard on that output — profile effects off, no
  Equalizer APO, output not in stereo, unsupported sample rate, or not the output that is playing — with a button to
  Windows' sound settings where it helps.
- **Diagnostic report** (Settings): versions, Equalizer APO state, every output with its format and settings, and the
  configuration files. Saved on the desktop and copied to the clipboard, with your user folder and name hidden.
- The app's name in the sidebar links to the website.
- **Technical reference** on the website, in six languages.

## 1.0.2

- **Fix:** in the folded sidebar, the selected output's box was clipped on the right; the logo at the top is sharper.

## 1.0.1

- **In-app updates:** checks GitHub at start and every 12 hours (can be turned off), verifies the installer and
  installs it silently, keeping your options, then reopens Lamek EQ.
- **List layout** as an alternative to free cards, with the cards grouped (Tuning, Extras, Fidelity, Effects).
- **Fix:** the output list could stay empty after using Equalizer APO's Device Selector.
- **Fix:** hearing protection did not measure while real 7.1 was on; it now listens to the headphones.
- **Fix:** tooltips and right-click menus were unreadable (white Windows style).

## 1.0.0

First public release.
