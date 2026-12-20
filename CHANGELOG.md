# Changelog

What changed in each version of Lamek EQ. Installed copies update themselves from Settings → Updates.
Each release on GitHub takes its notes from the matching section below.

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
