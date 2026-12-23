# Référence technique de Lamek EQ

[Guide d'utilisation](guide.fr.md) · [Versión en español](tecnico.md)

Cette référence explique ce que fait Lamek EQ en interne, ce dont il a besoin de votre PC et comment fonctionne chaque
commande. Elle est plus technique que le [guide d'utilisation](guide.fr.md) : si vous voulez une visite pas à pas avec
captures d'écran, commencez par le guide. Tout ce qui figure ici provient du code source de la version actuelle ; les
noms des commandes sont les libellés français de l'application.

**Sommaire**

1. [Ce qu'est Lamek EQ et comment il fonctionne](#1-ce-quest-lamek-eq-et-comment-il-fonctionne)
2. [Ce dont il a besoin de votre part](#2-ce-dont-il-a-besoin-de-votre-part)
3. [La chaîne de traitement](#3-la-chaîne-de-traitement)
4. [Les fonctions, carte par carte](#4-les-fonctions-carte-par-carte)
5. [Profils et périphériques](#5-profils-et-périphériques)
6. [Fichiers, paramètres et données](#6-fichiers-paramètres-et-données)
7. [Zone de notification, démarrage avec Windows, apparence et mises à jour](#7-zone-de-notification-démarrage-avec-windows-apparence-et-mises-à-jour)
8. [Diagnostic et dépannage](#8-diagnostic-et-dépannage)
9. [Désinstallation](#9-désinstallation)

---

## 1. Ce qu'est Lamek EQ et comment il fonctionne

Lamek EQ est une interface et un générateur de configuration pour **Equalizer APO**, un moteur audio gratuit qui
s'installe comme effet audio (APO) dans le moteur audio de Windows, sortie par sortie. Lamek EQ ne se trouve pas sur le
chemin du son : il transforme vos réglages en un fichier texte dans la syntaxe d'Equalizer APO, et Equalizer APO
l'applique à tout ce qui est joué sur chaque sortie.

### Architecture

| Élément | Ce qu'il fait |
|---|---|
| `LamekEQ.exe` (application WPF, .NET 8) | Affiche les réglages, les enregistre et écrit la configuration d'Equalizer APO. |
| Equalizer APO | Applique les filtres, les convolutions et le plugin dans le moteur audio de Windows, par sortie. |
| `lamekeq.txt` | Le fichier que génère Lamek EQ, inclus depuis le `config.txt` d'Equalizer APO. Une section `Device:` par sortie. |
| Réponses impulsionnelles `dev-*` | Fichiers WAV utilisés par la 3D, générés par Lamek EQ pour chaque sortie et chaque fréquence d'échantillonnage prise en charge. |
| `LamekEQDsp.dll` | Le plugin VST 2 propre à Lamek EQ, écrit en C, qu'Equalizer APO charge pour les effets dynamiques et le limiteur. |

À chaque modification, l'application attend 450 ms sans nouveau changement, enregistre `settings.json` et réécrit
`lamekeq.txt` de façon atomique (fichier temporaire, puis renommage). L'état de l'application affiche « Appliqué à »
suivi de l'heure. Les réponses impulsionnelles de la 3D ne sont régénérées que lorsque les réglages 3D de cette sortie
changent ; les changements d'EQ sont immédiats.

### Ce que l'application traite elle-même

Lamek EQ ne manipule l'audio que dans quatre cas, et aucun ne traite ce que jouent les autres programmes, sauf le
dernier :

- **Analyseur de spectre et protection auditive** : ils écoutent une copie du mixage de la sortie par défaut via la
  capture *loopback* WASAPI. Rien n'est ajouté au son.
- **Test de vibration** : joue une tonalité sinusoïdale sur le casque choisi.
- **Labo** : joue les sons de l'adaptation à vos oreilles et celui de la scène 3D. La comparaison à l'aveugle ne joue
  rien : elle ne fait que changer la configuration.
- **7.1 réel** : capture ce que Windows envoie à VB-CABLE, le rend en 3D et le joue sur votre casque. C'est le seul cas
  où l'application se trouve sur le chemin du son.

### Ce qui continue de fonctionner application fermée

Tout ce qui est écrit dans `lamekeq.txt` est appliqué par Equalizer APO même lorsque Lamek EQ n'est pas lancé :
correction du casque, bandes, modes, basses, effets du plugin, compensation physiologique, dialogues, crossfeed, 3D,
balance et microphone.

Les fonctions suivantes ont besoin que l'application tourne (dans la zone de notification, cela suffit) : le 7.1 réel,
l'analyseur, la protection auditive, le mode automatique par application, les raccourcis clavier, le menu de la zone de
notification, le mélangeur et la recherche de mises à jour. À la fermeture, si le 7.1 réel était activé, la sortie de
Windows revient à votre casque et ses réglages 3D sont de nouveau écrits dans `lamekeq.txt`.

---

## 2. Ce dont il a besoin de votre part

### Equalizer APO installé et activé sur chaque sortie

Lamek EQ trouve Equalizer APO dans le registre, sous `HKLM\SOFTWARE\EqualizerAPO` (valeurs `InstallPath` et
`ConfigPath`). Si elles sont absentes, il essaie `C:\Program Files\EqualizerAPO` et son dossier `config`.

Installer Equalizer APO ne suffit pas : il faut l'activer sur chaque sortie avec son **Device Selector**
(`DeviceSelector.exe` depuis Equalizer APO 1.4, `Configurator.exe` avant) et redémarrer le PC. Le bouton
**Sélecteur de périphériques** de l'application l'ouvre avec les droits d'administrateur ; quand il se ferme,
l'application se reconnecte à la liste des périphériques de Windows et relit tout.

Pour savoir si une sortie a Equalizer APO, l'application lit les effets enregistrés du périphérique sous
`HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render\{GUID}\FxProperties` et vérifie si l'un d'eux
est une classe COM servie par `EqualizerAPO.dll`. Sinon, la sortie reçoit l'étiquette **Sans APO** et un avis avec le
bouton **Ouvrir le sélecteur** apparaît. Pour les microphones, c'est la branche `Capture` qui est vérifiée.

Le guide l'explique pas à pas dans [Avant de commencer : Equalizer APO](guide.fr.md#1-avant-de-commencer--equalizer-apo).

### La connexion unique à Equalizer APO

La première fois, le bouton **Connecter à Equalizer APO** fait deux choses :

1. Il ajoute à `config\config.txt` une ligne de commentaire et la ligne `Include: <config folder>\LamekEQ\lamekeq.txt`.
   Si `config.txt` est encore la configuration de démonstration qu'installe Equalizer APO (préampli de −6 dB,
   `Include: example.txt` et un `GraphicEQ` plat), il est enregistré sous `config.txt.antes-de-lamekeq` et remplacé.
   S'il contient vos propres réglages, ils sont conservés et seul l'include est ajouté.
2. Il donne à l'utilisateur actuel les droits de modification sur le dossier `config\LamekEQ`, et uniquement sur
   celui-ci. Comme ce dossier se trouve sous `Program Files`, cela demande en général une invite UAC : l'application se
   relance elle-même avec élévation avec `--setup-apo <config folder> <user SID>`.

La connexion est considérée comme prête quand `config.txt` inclut le fichier, qu'il ne reste aucun include de l'ancien
nom de l'application (OpenAural) et que le dossier est accessible en écriture. Si `config.txt` contient d'autres lignes
actives, l'état indique que ces réglages s'appliquent par-dessus Lamek EQ sur tous les périphériques.

**HeSuVi activé.** Si `config.txt` contient une ligne `Include:` active qui pointe vers HeSuVi, sa virtualisation
s'ajoute à la 3D de Lamek EQ sur toutes les sorties. Un avis sur le panneau (et dans l'assistant de démarrage) propose
**Désactiver HeSuVi**, qui transforme cette ligne en commentaire en plaçant `# Lamek EQ (HeSuVi desactivado):` devant.
Pour la rétablir, supprimez ce préfixe. Les fichiers de HeSuVi restent disponibles comme tête sur la carte Espace.

### Format de sortie

- **Espace (crossfeed et 3D) et Clarté des dialogues** n'agissent que lorsque la sortie transporte **2 canaux** : toutes
  leurs lignes sont à l'intérieur de `If: ... inputChannelCount == 2`. Une sortie réglée en 5.1 ou 7.1 dans Windows ne
  reçoit pas ces effets.
- **Fréquences d'échantillonnage** : la 3D a des réponses impulsionnelles pour 44.1, 48, 88.2, 96, 176.4 et 192 kHz. À
  toute autre fréquence, le bloc 3D n'est pas appliqué. Le crossfeed a des coefficients exacts pour 32, 44.1, 48, 88.2,
  96, 176.4, 192, 352.8 et 384 kHz ; aux autres fréquences, il utilise ceux de 48 kHz. Tous les autres filtres et le
  plugin fonctionnent à n'importe quelle fréquence.
- **Mode partagé** : Equalizer APO travaille dans le moteur audio partagé de Windows. Les programmes qui ouvrent la
  sortie en mode exclusif ou via ASIO le contournent, et contournent donc aussi Lamek EQ.

### Le plugin DSP

Volume+, le Mode nuit, les basses dynamiques, les Basses psychoacoustiques, la Brillance des aigus, la Vibration ainsi
que la porte et le gain du microphone ont besoin de `LamekEQDsp.dll` à côté de `LamekEQ.exe`. S'il manque, ces cartes
affichent « Le plugin Lamek EQ DSP (LamekEQDsp.dll) n'est pas à côté de l'application : ceci n'a donc aucun effet », la
ligne `VSTPlugin` n'est pas écrite et les basses dynamiques reviennent au plateau fixe.

### VB-CABLE, uniquement pour le 7.1 réel

Le 7.1 réel a besoin de VB-CABLE (gratuit, de VB-Audio). L'application cherche une sortie dont le nom commence par
« CABLE Input » et contient « VB-Audio », et exige que Windows la mixe avec 6 canaux ou plus : il faut la régler en 7.1
dans les paramètres du son. Tant qu'il manque quelque chose, la carte affiche les trois étapes (installer, passer
en 7.1, activer) et ne détaille que celle en cours. Le programme d'installation de Lamek EQ peut le télécharger et
l'installer depuis le site officiel si vous cochez l'option.

### Volume de Windows et sensibilité du casque

La protection auditive estime le niveau à l'oreille à partir du signal numérique, du volume Windows de la sortie et du
niveau auquel votre casque joue un signal à pleine échelle à 100 % du volume. Si cette dernière valeur est fausse,
l'estimation l'est aussi ; la valeur par défaut est 100 dB SPL.

### Internet

Utilisé uniquement pour chercher et télécharger des corrections (AutoEQ et squig.link) et pour rechercher les mises à
jour sur GitHub. Tout le reste fonctionne hors ligne. Détails dans [Confidentialité](#confidentialité).

---

## 3. La chaîne de traitement

Pour chaque sortie ayant un profil actif et ses effets activés, `lamekeq.txt` contient une section qui commence par
`Device:` et le GUID du périphérique (en minuscules et en majuscules). Equalizer APO exécute les lignes dans l'ordre ;
voici donc l'ordre réel de traitement :

| Étape | Quoi | Où |
|---|---|---|
| 1 | `Preamp` : préampli anti-saturation automatique | Equalizer APO |
| 2 | Correction du casque (AutoEQ ou squig.link), par oreille quand elle est par oreille, avec le gain de chaque canal (balance), et juste après l'adaptation à vos oreilles, propre à chacune | Equalizer APO |
| 3 | Vos bandes paramétriques | Equalizer APO |
| 4 | EQ du mode sonore | Equalizer APO |
| 5 | Plateau de basses fixe (quand les basses ne sont pas dynamiques) | Equalizer APO |
| 6 | `LoudnessCorrection` : compensation physiologique | Equalizer APO |
| 7 | Clarté des dialogues (mid/side, stéréo uniquement) | Equalizer APO |
| 8 | Crossfeed (mid/side, stéréo uniquement) ou 3D (convolution mid/side, stéréo et fréquences prises en charge uniquement) | Equalizer APO |
| 9 | Plugin : porte, basses psychoacoustiques, basses dynamiques, vibration, brillance des aigus, mode nuit et Volume+, limiteur | `LamekEQDsp.dll` |

Après toutes les sorties vient la section du microphone, s'il est activé, et à la fin `Device: all`, pour que ce qui
suit dans `config.txt` s'applique de nouveau à tous les périphériques.

### Exemple simplifié

Une sortie avec une correction AutoEQ, le mode Musique, la 3D et le plugin. Les valeurs du préampli et des filtres de
correction sont des exemples ; les lignes du mode Musique et des basses sont celles que génère ce mode.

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
# ... le même bloc avec mid_48000.wav et side_48000.wav, et ainsi de suite jusqu'à 192000 ...
EndIf:
# Plugin Lamek EQ DSP (...) con limitador (techo −1 dBFS)
VSTPlugin: Library "C:\Program Files\EqualizerAPO\config\LamekEQ\LamekEQDsp-0123456789ab.dll" ChunkData "Qm9vc3Q9..."

# Restaurar: lo que venga después en config.txt vuelve a aplicarse a todos los dispositivos
Device: all
```

Les commentaires que l'application écrit dans le fichier sont en espagnol. Comment le lire :

1. `Preamp` est le préampli automatique (voir plus bas).
2. Les lignes `Filter:` sont des biquads du second ordre : `PK` cloche, `LSC` plateau grave, `HSC` plateau aigu, avec
   fréquence, gain et Q. D'abord la correction, puis vos bandes, puis le mode (ici le `HSC` à 9 kHz de Musique) et enfin
   le plateau de basses.
3. Le bloc 3D convertit L/R en mid/side avec `Copy` (L devient L+R et R devient L−R), convolue chaque signal avec sa
   réponse impulsionnelle et revient en L/R. Il y a un `If`/`ElseIf` par fréquence d'échantillonnage ; comme il n'y a
   pas de `Else`, toute autre fréquence ou tout autre nombre de canaux ne reçoit rien.
4. `VSTPlugin` charge la copie du plugin et lui transmet ses réglages dans `ChunkData` : un texte comme
   `Boost=0.500;Night=0.000;Bass=...` encodé en base64, chaque valeur étant comprise entre 0 et 1.

### Le préampli automatique

Lamek EQ calcule `Preamp` pour que la chaîne ne sature jamais, quoi que vous ajoutiez. Sur une grille de 48 points par
octave de 20 Hz à 20 kHz, il cherche le gain le plus élevé de :

- l'EQ complet de chaque oreille (correction, adaptation à vos oreilles, bandes, mode, plateau de basses et gain du
  canal), calculé à 48 kHz ;
- plus le gain de la 3D, pris égal à 2·max(|Mid|, |Side|) et moyenné en puissance sur ±1/12 d'octave pour ne pas
  suivre les pics étroits des réflexions ;
- plus le renfort de la Clarté des dialogues dans la bande de la voix.

Le résultat est `Preamp = −(max(0, peak) + 0.3 dB + harmonics)`, où « harmonics » réserve 3 dB × l'intensité des basses
psychoacoustiques plus 2 dB × l'intensité de la brillance des aigus. Il est arrondi à 0.1 dB. Un profil peut aussi
porter un gain supplémentaire (`extraPreampDb`, seules les valeurs négatives comptent) qui n'a pas de commande dans la
fenêtre. La ligne `Preamp:` du fichier AutoEQ n'est pas utilisée : Lamek EQ n'en prend que les filtres.

Le préampli est aussi transmis au plugin (paramètre `Pre`, jusqu'à 30 dB), pour que ses détecteurs de niveau jugent le
niveau d'origine du morceau plutôt que le niveau atténué.

---

## 4. Les fonctions, carte par carte

Dans la vue en liste, l'application regroupe les cartes en **Personnalisation**, **Extras**, **Fidélité** et
**Effets**. Elles sont décrites ici dans cet ordre : Personnalisation, Fidélité, Effets et Extras.

**Groupe Personnalisation**

### Mode sonore

Un mode est une couche d'EQ (la signature du mode) appliquée tant qu'il est actif, plus des valeurs de basses et de 3D
qui sont copiées dans le profil quand vous le choisissez et que vous pouvez toujours ajuster.

| Mode | EQ du mode | Basses au choix du mode | 3D au choix du mode |
|---|---|---|---|
| Fidélité | aucun | désactivées | désactivée |
| Musique | HSC 9 kHz +1 dB Q 0.7 | +3 dB, 100 Hz | stéréo, largeur 35 %, salle 15 % |
| Cinéma | PK 300 Hz −1 dB Q 0.8; PK 2.5 kHz +2 dB Q 1 | +6 dB, 80 Hz | 7.1, largeur 65 %, salle 45 %, centre 75 %, arrière 65 % |
| Jeu | LSC 120 Hz −2.5 dB Q 0.7; PK 3.2 kHz +3 dB Q 0.9; HSC 8 kHz +1.5 dB Q 0.7 | désactivées | 7.1, largeur 80 %, salle 12 %, centre 40 %, arrière 80 % |
| Voix | LSC 160 Hz −6 dB Q 0.7; PK 3 kHz +3 dB Q 1; PK 6.5 kHz −1.5 dB Q 2 | désactivées | désactivée |
| À votre goût | LSC 110 Hz (−6 à +12 dB) Q 0.7; PK 2.2 kHz (±6 dB) Q 0.7; HSC 7 kHz (±8 dB) Q 0.7 : selon chaque profil | désactivées | inchangée |
| Personnalisé | aucun | inchangées | inchangée |

Changer de mode conserve vos choix personnels : basses fixes ou dynamiques, la tête (HRTF), le type de salle et le 7.1
si vous l'aviez choisi. Un mode avec 3D, ainsi que Fidélité, désactive le crossfeed. La signature du mode n'est pas
modifiable (sauf dans À votre goût) ; vous la voyez ajoutée dans le graphique.

### Réponse de l'égaliseur

Trace la somme en dB de la correction, de l'adaptation à vos oreilles, de vos bandes, de l'EQ du mode et du plateau de
basses (courbe **Total**), ainsi
que la correction seule (**Correction du casque seule**). Elle est calculée à partir des coefficients des biquads à
48 kHz, 12 points par octave. Elle n'inclut pas la 3D, le crossfeed, les dialogues, la compensation physiologique ni les
effets du plugin. Si les filtres diffèrent d'une oreille à l'autre, **Total** est la moyenne des deux en dB ; la
courbe de la correction seule est celle de l'oreille gauche.

### Égaliseur paramétrique

Vos propres bandes, appliquées après la correction du casque. Chaque bande est un biquad tiré de l'« Audio EQ Cookbook »
de RBJ, la forme qu'Equalizer APO utilise pour `PK`, `LSC` et `HSC` avec Q.

| Paramètre | Plage |
|---|---|
| Type | Cloche (`PK`), Plateau grave (`LSC`), Plateau aigu (`HSC`) |
| Fréquence | 20 Hz – 20 kHz |
| Gain | −24 à +24 dB |
| Q | 0.1 – 20 |

Une nouvelle bande commence en cloche à 1 kHz, 0 dB, Q 1. Chaque bande peut être désactivée sans être supprimée.
**Vider** les supprime toutes. Le préampli est recalculé automatiquement.

### Renfort des basses

Un plateau grave avec Q 0.707.

| Paramètre | Plage | Par défaut |
|---|---|---|
| Intensité | 0 – 15 dB | 6 dB |
| Jusqu'à | 40 – 200 Hz | 90 Hz |
| Dynamique | oui / non | non |

- **Fixe** : un `Filter: ON LSC` dans Equalizer APO.
- **Dynamique** : le plateau passe dans le plugin et son gain suit la musique. Un détecteur prend le signal central
  ((L+R)/2), le filtre en passe-bas (Q 0.707) à la même fréquence et mesure sa moyenne quadratique avec une constante de
  temps de 50 ms. Si les basses renforcées dépassaient −12 dBFS, le gain est ramené vers ce plafond avec un genou doux
  de 6 dB et un ratio de 4:1, jamais sous 0 dB (le plateau ne coupe jamais). Attaque 30 ms, relâchement 400 ms. Le
  plateau est un filtre à variables d'état (SVF trapézoïdal) qui accepte les changements de coefficients sans clics.

Sans le plugin, les basses dynamiques fonctionnent comme le plateau fixe.

### Basses psychoacoustiques

Ajoute des harmoniques des basses profondes pour que l'oreille perçoive la fondamentale même quand le haut-parleur ne
la reproduit pas. Nécessite le plugin.

| Paramètre | Plage | Par défaut |
|---|---|---|
| Intensité | 0 – 100 % | 50 % |
| Basses sous | 40 – 160 Hz | 100 Hz |

Traitement : signal central (L+R)/2 → passe-bas Butterworth du 4e ordre à la fréquence choisie → redresseur double
alternance (|x|, qui produit l'octave et d'autres harmoniques paires) → passe-haut Butterworth du 4e ordre à la même
fréquence → passe-bas du 2e ordre à 4 fois cette fréquence → gain 2 × intensité → ajouté aux deux canaux.

### Brillance des aigus

Un exciter : il génère des harmoniques aiguës au lieu de monter le niveau des aigus. Nécessite le plugin.

| Paramètre | Plage | Par défaut |
|---|---|---|
| Intensité | 0 – 100 % | 40 % |
| Aigus au-dessus de | 2 – 8 kHz (pas de 100 Hz) | 4 kHz |

Traitement, par canal pour préserver l'image stéréo : passe-haut Butterworth du 4e ordre à la fréquence choisie →
redresseur double alternance → passe-haut du 4e ordre à 1.4 fois cette fréquence (écarte les produits graves du
redresseur) → passe-bas du 2e ordre à 18 kHz → gain 1.5 × intensité → ajouté au signal.

### Compensation physiologique

Utilise la commande `LoudnessCorrection` d'Equalizer APO lui-même, qui suit le volume Windows de cette sortie : sous le
volume de référence, elle conserve les basses et les aigus tandis que les médiums baissent, en suivant les courbes
isosoniques.

| Paramètre | Plage | Par défaut |
|---|---|---|
| Neutre au volume Windows de | −40 à 0 dB (pas de 1 dB) | le volume actuel la première fois qu'elle est activée |
| Intensité | 0 – 100 % | 50 % |

Ligne générée :
`LoudnessCorrection: State 1 ReferenceLevel <reference> ReferenceOffset 0 Attenuation <strength>`.
**Utiliser le volume actuel** copie le volume Windows de cette sortie, en dB, comme référence.

### Volume+

De 0 à 12 dB de gain (6 dB par défaut) dans le plugin, avant son limiteur. Il peut jouer plus fort que les 100 % de
Windows sans dépasser −1 dBFS. Nécessite le plugin.

### Mode nuit

Un niveleur dans le plugin. Nécessite le plugin.

- Détecteur : moyenne quadratique à un pôle avec une constante de temps de 30 ms, à laquelle le préampli est rajouté
  pour mesurer le niveau d'origine.
- Compression au-dessus de −24 dBFS avec un genou doux de 12 dB et un ratio de 1 + 4 × intensité (de 1:1 à 5:1).
- Gain de compensation de 10 × intensité dB qui relève les passages calmes ; il s'efface entre −50 et −60 dBFS pour ne
  pas relever le bruit de fond.
- Attaque 10 ms, relâchement 250 ms. La sortie passe par le limiteur.

### Clarté des dialogues

Traitée dans Equalizer APO, 2 canaux uniquement. Elle convertit en mid/side, applique une cloche à 2.5 kHz avec Q 0.6
de +6 × intensité dB au centre (mid) et de −2 × intensité dB aux côtés (side), puis revient en L/R. Intensité de 0 à
100 %, 50 % par défaut. Relever le centre resserre aussi l'image dans cette bande : un son panoramiqué à fond déborde de
l'autre côté à environ −12 dB à 50 %. Le renfort du centre est inclus dans le calcul du préampli.

### Balance

De −6 à +6 dB. Une valeur positive baisse le canal gauche et une valeur négative le droit ; aucun canal n'est jamais
monté. Avec une balance, une correction par oreille ou une adaptation à vos oreilles différente de chaque côté, la
section du périphérique utilise `Channel: L` et `Channel: R`
avec un `Preamp` propre à chacun (dans Equalizer APO, les préamplis d'un canal s'ajoutent au préampli global) puis
`Channel: all` pour les filtres communs.

**Groupe Fidélité**

### Votre casque (AutoEQ et squig.link)

Deux sources, choisies avec le sélecteur **AutoEQ | squig.link** :

- **AutoEQ** : l'application télécharge l'index `results/INDEX.md` du dépôt public AutoEQ (GitHub) et le garde 7 jours.
  La recherche ignore la casse et les accents, exige chaque mot et, entre résultats similaires, préfère les sources dans
  cet ordre : oratory1990, crinacle, Rtings, Innerfidelity, Headphone.com Legacy. Choisir un modèle télécharge son
  fichier `ParametricEQ.txt` et en utilise les filtres.
- **squig.link** : l'application lit la liste des sites de squig.link et le `phone_book.json` de chaque base (délai de
  15 s par base), écarte les testeurs qui ont refusé la recherche inter-sites et garde l'index 7 jours. Choisir une
  mesure la télécharge, ainsi que la **Courbe cible**, et calcule une correction propre.

Il y a 15 courbes cibles pour squig.link, toujours toutes dans la liste. Si celle choisie ne convient pas au type de
mesure, la première de ce type est utilisée.

- **Intras et écouteurs** : Harman IE 2019, Super 22, Super 21, Crinacle Neutral 2023, Precogvision, RikudouGoku et
  Banbeucmas.
- **B&K 5128** : Diffuse Field, Diffuse Field −10 dB tilt, Harman MoA 2025 et JM-1 −10 dB tilt.
- **Circum-auriculaires** : Harman 2015, KEMAR DF 10 dB tilt, Super OE et Sennheiser HD 600.

L'ajustement squig.link (`EqOptimizer`) :

- Échantillonne la mesure et la cible sur une grille au 1/24 d'octave, lisse la mesure (davantage dans les aigus) et
  aligne les niveaux entre 300 Hz et 3 kHz.
- Pondère l'erreur : poids plein de 30 Hz à 6 kHz, décroissant jusqu'à 16 kHz et nul au-delà.
- Plafonne ce que demande la correction à +8 dB de renfort et −15 dB d'atténuation.
- Place un plateau grave (105 Hz) et un plateau aigu (10 kHz), puis jusqu'à 8 cloches sur le plus grand écart restant,
  avec un Q entre 0.4 et 6, en affinant le tout par descente de coordonnées. Il s'arrête quand l'erreur pondérée descend
  sous 0.4 dB et supprime les filtres de moins de 0.4 dB.

Autres options avec squig.link :

- **Moyenne avec N mesure(s) de plus** : utilise la moyenne normalisée des mesures du même modèle réalisées par d'autres
  testeurs.
- **Corriger chaque oreille séparément** (mesure unique seulement) : ajuste séparément les canaux gauche et droit et
  égalise leur différence de niveau dans les médiums en baissant le côté le plus fort. L'interrupteur est masqué tant
  que la correction est désactivée.
- **Voir la mesure** ouvre le graphique du testeur.

L'interrupteur de la carte désactive la correction sans la supprimer ; **Retirer** la supprime. Si le profil a encore un
nom automatique (« Profil 1 »), il prend le nom du casque.

**Un autre modèle comme cible.** Avec squig.link, la correction peut viser la mesure d'un autre casque au lieu d'une courbe cible ;
le calcul est le même. Les résultats sont classés selon leur comparabilité : la même base de données que votre mesure, une autre du
même type, puis une d'un autre type (le banc de mesure change la courbe autant qu'un casque). Le profil n'enregistre que la
référence du modèle imité.

### Mesure et courbe cible

Affichée uniquement quand la correction dispose d'une mesure. Trace la mesure (**Mesurée**), la **Cible** et la mesure
plus tout l'EQ du profil (**Avec votre EQ**), alignées entre 300 Hz et 3 kHz. En dessous, elle donne l'écart RMS pondéré
par rapport à la cible sans EQ et avec votre EQ, avec la même pondération que l'ajustement. Avec une correction par
oreille, elle trace chaque oreille ; la droite dans une couleur plus claire.

L'adaptation à vos oreilles n'entre pas dans ce graphique : elle compense vos oreilles, pas le casque.

### Labo

Quatre outils, chacun dans sa fenêtre, pour la sortie en cours d'édition à leur ouverture. Un seul est ouvert à la
fois, test de vibration compris. Ils ne s'ouvrent pas tant que le 7.1 réel joue sur ce casque, et ceux qui jouent du
son (adaptation et scène) ont besoin d'une sortie à 2 canaux ou plus.

**Ce que reçoit Equalizer APO pendant ce temps.** La section de cette sortie dans `lamekeq.txt` est écrite avec une
version temporaire du profil :

| Outil | Ce qui est écrit | Quand |
|---|---|---|
| Adapter à vos oreilles | Seulement la correction du casque du profil. | Pendant le test |
| Accordeur à votre goût | La version en écoute, au volume égalisé. À la fin, votre tonalité ou le profil tel qu'il était. | De **Commencer** à la fermeture de la fenêtre |
| Comparaison à l'aveugle | L'option en écoute (« 1 » ou « 2 »), au volume égalisé. | De **Commencer** à la dernière manche |
| Scène 3D | Le profil sans 3D ni crossfeed (ils seraient appliqués deux fois). | Pendant la lecture |

Ce qui ne change jamais : les paramètres enregistrés, les autres sorties et le microphone. Changer de profil à la main
ou par une règle ne met pas fin à la version temporaire. Quand l'outil a terminé, que sa fenêtre se ferme ou que
l'application se quitte, le profil enregistré est réécrit ; si l'application a été interrompue brutalement, le
démarrage suivant s'en charge (voir `test-running` dans la section 6).

#### Adapter à vos oreilles

**Le test** (`HearingTest`) suit la procédure Hughson–Westlake modifiée, d'abord l'oreille gauche puis la droite, à 1,
2, 3, 4, 6 et 8 kHz et enfin à 500 Hz. Chaque présentation se compose de trois impulsions douces (0.94 s en tout).

- **Pas** : 10 dB de moins après chaque son entendu et 5 dB de plus après chaque son manqué (10 dB tant qu'aucun n'a
  été entendu à cette fréquence). Le seuil est le premier niveau entendu deux fois en montant.
- **Niveau de départ** : −50 dBFS pour le premier son ; pour les autres, 20 dB au-dessus du seuil précédent, au plus
  −30 dBFS.
- **Limites** : de −110 à −20 dBFS. Deux sons entendus au niveau minimal ou deux manqués au maximal terminent cette
  fréquence à ce niveau, avec un avertissement pour refaire le test à un autre volume. Après 24 présentations, c'est
  le niveau le plus bas entendu en montant qui est retenu.
- **Fenêtre de réponse** : un appui compte jusqu'à 1.9 s après le début du son. Avant 0.13 s, il ne peut pas s'agir
  d'une réponse et la présentation est répétée. Entre les sons, il y a une pause aléatoire de 0.55 à 1.5 s, qui
  recommence si vous appuyez pendant sa durée.
- **Contrôles silencieux** : une fois passés au moins trois sons depuis le précédent, chaque présentation a 22 % de
  chances d'être silencieuse. À partir de quatre contrôles, si plus de 34 % ont reçu une réponse, le résultat est
  signalé comme non fiable.
- **Volume** : si le volume de Windows s'écarte de plus de 1 dB de sa valeur de départ, le test attend qu'il y revienne.

**Des seuils à l'EQ** (`HearingFit`) :

1. La courbe de référence ISO 389-7 (auditeurs jeunes, champ libre) est soustraite de chaque seuil : 4.4 dB à 500 Hz ;
   2.4 à 1 kHz ; −1.3 à 2 kHz ; −5.8 à 3 kHz ; −5.4 à 4 kHz ; 4.3 à 6 kHz et 12.6 à 8 kHz. C'est la bonne pour un
   casque corrigé vers une cible qui inclut le gain propre de l'oreille.
2. Le zéro, commun aux deux oreilles, est la médiane de 500 Hz, 1 kHz et 2 kHz de l'oreille qui entend le mieux cette
   zone. Cela élimine le volume et la sensibilité du casque, inconnus, et conserve la différence entre les oreilles.
   Ce qui reste est l'excès de chaque son.
3. Gain = min(9 dB, ½ × (excès − 5 dB)) × intensité, jamais sous 0. La marge de 5 dB couvre l'incertitude du test.
   Seule la moitié est rendue, car les sons forts s'entendent presque normalement même là où le seuil a monté.
   **Intensité** va de 0 à 100 % (70 % par défaut, soit 6.3 dB au plus).
4. Une cloche (`PK`) par fréquence, avec un Q de 1.4 sous 2.5 kHz et de 2.4 au-dessus. Les gains sont ajustés de façon
   itérative pour que la courbe combinée passe par les valeurs voulues, et ceux de moins de 0.2 dB sont supprimés.

**Le résultat** nomme la fréquence où les oreilles diffèrent le plus si l'écart atteint 10 dB, et les aigus si l'excès
moyen à 6 et 8 kHz atteint 12 dB. Si un excès atteint 35 dB, il suggère un contrôle de l'audition. Ce n'est pas un
test médical et il ne donne aucun niveau absolu.

**Le profil** conserve les seuils, la date, l'intensité, les filtres et la correction qui était active. Si le modèle,
la source ou la courbe cible change ensuite, ou si la correction est désactivée, la carte indique qu'il faut refaire
le test.

#### Accordeur à votre goût

Douze tours, quatre par réglage (basses, aigus et voix en alternance). Chacun joue deux versions qui ne diffèrent que par un
réglage, les deux autres étant à leur meilleure estimation et le volume égalisé comme dans la comparaison à l'aveugle. Pendant ce
temps, le mode est À votre goût et les effets de basses sont désactivés.

Chaque réglage garde une distribution de probabilité sur sa plage, par pas de 0.5 dB. Chaque réponse la met à jour avec un modèle
simple : on préfère la version la plus proche de son goût, d'autant plus sûrement que l'écart est grand, et 5 % des réponses sont
des étourderies. Les deux valeurs d'un tour s'écartent de 2 à 5 dB de l'estimation, selon sa certitude. Le résultat est la moyenne,
arrondie à 0.5 dB ; en dessous de 1 dB, il compte comme « identique ». Qui n'entend pas de différence finit près de zéro.

#### Comparaison à l'aveugle

Compare deux options en 10 manches, avec la musique déjà en cours : les profils de la sortie, **Sans effets** (un
profil vide) et, s'il y a une correction, **Correction du casque seule** (adaptation à vos oreilles comprise).

**Volume égalisé** (`LoudnessMatch`). La sonie de chaque option est estimée comme la moyenne en puissance de l'EQ des
deux oreilles sur un spectre musical typique (plat jusqu'à 500 Hz, puis −4 dB par octave, de 31.5 Hz à 16 kHz), avec
la pondération K de l'ITU-R BS.1770, plus le préampli automatique et le gain de Volume+. La plus forte est baissée au
niveau de l'autre ; rien n'est jamais monté, donc rien ne peut saturer.

C'est une estimation, pas une mesure de votre musique. Elle suppose que la 3D et le crossfeed ne changent pas le
niveau et compte les basses dynamiques comme le plateau fixe. Elle ne calcule pas l'apport du mode nuit (la fenêtre le
signale), de la compensation physiologique, de la clarté des dialogues, des basses psychoacoustiques, de la brillance
des aigus, de la vibration ni du limiteur.

**Ordre.** Chaque manche tire à nouveau au sort l'option « 1 ». On passe de l'une à l'autre avec les boutons, les
touches 1 et 2 ou les flèches, et on ne peut choisir qu'après avoir entendu les deux. Avant de commencer, les deux
sont écrites une fois : les réponses impulsionnelles des trois derniers réglages 3D restent en mémoire, et le passage
prend donc le même temps dans les deux sens.

**Résultat.** Un test binomial bilatéral sur les manches avec une préférence (**Aucune différence** ne compte pas) :
p = 2 × P(X ≥ k), avec X ~ B(n, ½). Il y a un gagnant clair si p < 0.05, c'est-à-dire si le hasard seul le donnerait
moins d'une fois sur vingt : 9 sur 10, 8 sur 9 ou, sans aucun vote contraire, à partir de 6 sur 6. Si le gagnant est
un profil, un bouton l'active.

#### Scène 3D

**Rendu** (`OrbitScene`). L'application synthétise une boucle d'environ 3 s (**Rythme**, **Mélodie** ou **Pas** ;
aucun enregistrement) et la calcule à l'avance tous les 5°, de 0 à 180°, par convolution circulaire ; le côté gauche
est le miroir du droit. Pendant la lecture, elle ne fait que mélanger les deux angles voisins. L'application la joue
elle-même en WASAPI partagé, avec l'avant à −20 dBFS RMS au plus et des crêtes sous −3 dBFS.

**Tête et salle.** Vous pouvez choisir **Modèle**, **KU 100** et le fichier SOFA ou HeSuVi du profil. **Avec salle**
utilise le type de salle du profil et sa quantité, au moins 25 % ; sans elle, il ne reste que le son direct. Un
fichier HeSuVi apporte sa propre salle, et la source est répartie entre ses deux haut-parleurs les plus proches.
Contrairement à la 3D de la carte Espace, aucune compensation de timbre n'est appliquée ici.

**Tourner autour de moi** tourne à 40° par seconde. **Sans 3D (comparer)** passe à un simple panoramique gauche/droite.

**Défi.** Huit manches, une par secteur de 45°, dans un ordre aléatoire et jusqu'à environ 16° du centre du secteur.

- L'erreur est l'angle entre la réponse et la vraie direction, de 0 à 180°.
- Il y a inversion avant/arrière si la réponse tombe dans la mauvaise moitié et que son image miroir est plus proche
  de plus de 20° et à 60° au plus de la vraie direction. Les inversions sont comptées à part, et la moyenne utilise
  l'erreur de l'image miroir.
- **Idéale pour vous** marque la tête avec la plus petite erreur moyenne + 60° × proportion d'inversions, dès que deux
  ou plus ont été jouées. Les scores sont perdus à la fermeture de la fenêtre.

**Utiliser « … » dans mon profil** met cette tête dans le profil, active la 3D et désactive le crossfeed.

**Groupe Effets**

### Vibration

Pour les casques à transducteurs haptiques, qui vibrent avec les basses profondes. Elle renforce la bande à laquelle ils
réagissent. Nécessite le plugin.

| Paramètre | Plage | Par défaut |
|---|---|---|
| Force | 0 – 100 % (jusqu'à environ +14 dB dans la bande) | 50 % |
| Plage de vibration : début, pic, fin | 15 – 150 Hz (échelle logarithmique) | 15 – 80 Hz, pic 48 Hz |
| Vibration en plus | 0 – 100 % | 30 % |
| Coups seulement | 0 – 100 % | 0 % |
| Suivre le mode sonore | oui / non | oui |

Traitement dans le plugin, sur le signal central (L+R)/2 :

- **Bande** : jusqu'à 9 filtres passe-bande du second ordre répartis sur une échelle logarithmique entre le début et le
  pic et entre le pic et la fin (environ deux par octave), pondérés 1 au pic et 0.2 aux bords, avec un Q entre 1.4 et 4
  selon l'espacement. Leur somme est normalisée à un gain unitaire au pic et **ajoutée** au signal : aucune fréquence
  n'est donc jamais coupée. Une plage plus étroite que 5 % donne une cloche unique avec Q 2.
- **Vibration en plus** : prend l'octave au-dessus du pic (passe-bande à 2× le pic, Q 1), utilise une bascule à
  hystérésis pour générer une onde à la moitié de sa fréquence, la lisse avec un passe-bas du 4e ordre à 1.3× le pic et
  l'ajoute.
- **Coups seulement** : compare la puissance à court terme (30 ms) et à long terme (400 ms) et laisse passer la
  vibration sur les attaques ; une note de basse tenue cesse de faire vibrer.
- **Limiteur propre** : le signal de vibration ajouté ne dépasse jamais 0.35 de la pleine échelle (environ −9 dBFS),
  avec 1 ms d'attaque et 150 ms de relâchement. Il passe ensuite par le limiteur principal.
- **Suivre le mode sonore** : multiplie la force par 1 en Cinéma, Jeu et Personnalisé, par 0.7 en Musique et À votre goût et par 0 en
  Voix et Fidélité.

Le **Test de vibration…** joue une tonalité sinusoïdale de 15 à 150 Hz sur ce casque, à la main ou en balayage de 30 s,
pendant que vous repérez où il vibre le plus. Pendant la tonalité, l'application écrit ce périphérique avec ses effets
désactivés pour que l'EQ ne façonne pas le test ; vos réglages enregistrés ne changent pas et, si vous fermez
l'application avec le test ouvert, la configuration normale est de nouveau écrite à la fermeture.

### Espace

Un seul choix : **Désactivé**, **Crossfeed** ou **3D**. Les deux façonnent l'image stéréo et ne se combinent jamais :
activer l'un désactive l'autre, et si un profil avait les deux, seule la 3D est écrite. Les deux ont besoin d'une sortie
à 2 canaux. Tant que le 7.1 réel joue sur le casque en cours d'édition, ce choix est masqué (voir « 7.1 réel »
plus bas). Le guide le traite dans [Espace : 3D et crossfeed](guide.fr.md#8-espace--3d-et-crossfeed).

La ligne **Avec l'effet maintenant : …** liste les programmes ayant une session audio active sur cette sortie, sans
les sons système ; avec le 7.1 réel, ceux qui jouent dans le câble. Elle est actualisée toutes les 2 s tant que la
fenêtre est à l'écran et n'apparaît pas quand Espace est désactivé. Un programme en mode exclusif ou ASIO contourne
Equalizer APO. Sous **Tête**, un lien ouvre la [Scène 3D](#scène-3d).

#### Crossfeed

Chaque oreille reçoit une partie du canal opposé, filtrée en passe-bas et légèrement retardée, comme avec des enceintes.
Il est construit en mid/side pour que les sons centrés gardent exactement leur timbre :

- Chemin croisé X = g / (1 + s/ωc), un passe-bas du premier ordre avec sa fréquence de coupure à 700 Hz. Son retard de
  groupe d'environ 0.2 ms joue le rôle du retard interaural.
- Avec L' = L + X·R et R' = R + X·L normalisés par le gain du centre (1 + X), le mid reste intact et le side passe par
  (1 − X)/(1 + X) : un plateau grave du premier ordre qui ne resserre l'image que dans les basses.
- Le filtre est écrit sous la forme `Filter: ON IIR Order 1 Coefficients b0 b1 1 a1`, par la transformée bilinéaire
  avec prédistorsion à la fréquence de coupure, pour chaque fréquence d'échantillonnage de la liste (voir la section 2).

**Intensité**, de 0 à 100 % (50 % par défaut), porte le niveau du chemin croisé aux basses fréquences de −12 dB à
−4.5 dB (formule : −12 + 7.5 × intensité). La carte affiche cette valeur sous la forme « Mélange … dB ».

#### 3D

Un virtualiseur binaural : des haut-parleurs virtuels dans une salle, rendus pour chaque oreille et appliqués par
convolution.

**Comment elle est appliquée.** Comme la disposition des haut-parleurs est symétrique, tout se réduit à deux réponses
impulsionnelles, *Mid* et *Side* : avec M = L + R et S = L − R, oreille gauche = Mid∗M + Side∗S et oreille droite =
Mid∗M − Side∗S. C'est exactement équivalent à convoluer chaque haut-parleur virtuel avec sa propre paire de réponses de
tête. Lamek EQ génère `mid_<fs>.wav` et `side_<fs>.wav` (WAV mono, flottant 32 bits) pour les six fréquences prises en
charge, dans le dossier `dev-<last 12 hex digits of the GUID>` de chaque sortie.

**Tête (HRTF).** Un sélecteur segmenté **Modèle · KU 100 · SOFA · HeSuVi** : une seule source à la fois, enregistrée
dans le profil comme un unique fichier de tête (en choisir une autre remplace la précédente). En dessous, la carte
affiche la source utilisée et seulement le panneau de celle choisie ; Modèle et KU 100 n'ont pas de panneau.

- **Modèle** : le modèle de tête sphérique de Brown et Duda (1998), rayon de 8.75 cm, vitesse du son de 343 m/s. Retard
  interaural de type Woodworth et filtre d'ombre de la tête à un pôle et un zéro, transformé par la transformée
  bilinéaire. Retards fractionnaires avec un sinc fenêtré.
- **KU 100** : la tête artificielle Neumann KU 100 mesurée dans le jeu SADIE II (sujet D1, Université d'York, licence
  Apache 2.0). Elle est fournie à côté de l'application sous `Hrtf\sadie-ii-d1.oahrtf`.
- **SOFA** : fichiers AES69 « SimpleFreeFieldHRIR » (SADIE II, HUTUBS, ARI, conversions de CIPIC…), lus avec
  PureHDF. **Importer un SOFA…** ne garde que les directions situées à ±15° du plan horizontal et enregistre une copie
  compacte (`.oahrtf`) dans `%APPDATA%\LamekEQ\hrtf` ; un fichier sans aucune mesure à ±30° d'élévation est refusé. Pour
  chaque direction, la mesure la plus proche (distance orthodromique) est utilisée et rééchantillonnée si nécessaire
  (sinc à fenêtre de Hann, 32 passages par zéro de chaque côté). Le panneau liste les copies `.oahrtf` de ce dossier,
  de la plus récente à la plus ancienne (date de modification) ; en choisir une la charge sans relire le SOFA d'origine.
- **HeSuVi** : un WAV HRIR HeSuVi de 7 ou 14 canaux (entier 16/24/32 bits ou flottant 32/64 bits), contenant la
  réponse de chaque haut-parleur d'une disposition 7.1 vers chaque oreille. Au plus 1 s est lue. Chaque paire est
  rendue symétrique (moyenne du haut-parleur gauche et du droit mis en miroir) et le centre est pris avec un gain de 2,
  car HeSuVi le répartit en deux. À l'utilisation, le fichier est copié dans `%APPDATA%\LamekEQ\hrir`. Le panneau liste
  d'abord ces copies (de la plus récente à la plus ancienne par date de modification), puis les fichiers d'un HeSuVi
  installé (`config\HeSuVi\hrir`) pas encore copiés (même nom de fichier) ; **Importer HeSuVi…** ouvre la boîte de
  dialogue dans ce dossier s'il existe. Un fichier HeSuVi apporte ses propres positions et sa propre salle : **Largeur
  de la scène** et la salle ne s'appliquent donc pas et sont masquées, et le panneau l'indique. Lamek EQ ne fournit
  aucun fichier HeSuVi.
- Appuyer sur **SOFA** ou **HeSuVi** charge le premier fichier de sa liste (le plus récent ; pour HeSuVi, sans copie,
  le premier du HeSuVi installé). Avec une liste vide, la boîte de dialogue d'importation s'ouvre ; si elle est
  annulée, la tête ne change pas. Charger un fichier SOFA ou HeSuVi met Espace en 3D. **Modèle** et **KU 100**
  reviennent aux têtes intégrées ; les copies importées sont conservées.

**Haut-parleurs virtuels.**

| Disposition | Haut-parleurs |
|---|---|
| Stéréo | paire avant à ±(20° + 25° × largeur), de 20° à 45° |
| 5.1 | avant + centre à 0° alimenté par le mid + arrière à ±110° alimentés par le side, retardés de 12 ms |
| 7.1 | avant + centre + latéraux à ±90° (10 ms) + arrière à ±145° (19 ms), chaque paire à −3 dB par rapport aux arrière du 5.1 |

**Canal central (voix)** donne au centre un gain de 0.6 × niveau et **Canaux arrière (ambiance)** un gain de
0.8 × niveau, tous deux de 0 à 100 % (50 % par défaut). Les retards séparent les haut-parleurs dérivés de ceux de
l'avant.

**Scène et salle.** La salle est une pièce parallélépipédique avec des réflexions précoces calculées par la méthode des
sources images jusqu'au 3e ordre (murs plus réfléchissants que le sol et le plafond) et une queue diffuse de bruit
filtré en passe-bas à 6 kHz avec une décroissance exponentielle, indépendante pour chaque oreille. Réflexions et queue
passent par un passe-haut Butterworth du 4e ordre à 150 Hz : la salle ne porte pas de basses.

| Type de salle | Dimensions | Haut-parleurs à | Réverbération (RT60, salle 0 → 100 %) | Longueur de la réponse |
|---|---|---|---|---|
| Studio | 5 × 4.2 × 2.8 m | 1.4 m | 0.12 → 0.28 s | 0.30 s |
| Salon | 5.5 × 6.5 × 2.8 m | 1.8 m | 0.18 → 0.50 s | 0.30 s |
| Cinéma | 14 × 10 × 6 m | 4 m | 0.35 → 0.95 s | 0.70 s |

**Salle (réflexions et réverbération)**, de 0 à 100 % (40 % par défaut), règle le niveau des réflexions et de la queue
ainsi que le RT60. Avec la salle à 0, les réponses durent 0.10 s et seul le son direct reste. **Largeur de la scène**
(50 % par défaut) déplace la paire avant.

**Compensation du timbre et du niveau.** Une fois les réponses générées, un filtre à phase minimale inverse leur
coloration lissée par fractions d'octave (bornée à −12…+9 dB et maintenue constante en dehors de 30 Hz – 16 kHz), pour
que la 3D ajoute de l'espace sans changer l'équilibre tonal ; les ondulations étroites sont volontairement laissées
telles quelles. Ensuite, le niveau est égalisé en énergie entre 200 Hz et 4 kHz pour les sources centrées et
panoramiquées, pour qu'activer la 3D ne sonne pas plus fort que la désactiver.

#### 7.1 réel

Pour les jeux et les films en vrai 5.1 ou 7.1. Windows envoie l'audio au « CABLE Input » de VB-CABLE, réglé en 7.1 ;
Lamek EQ le capture, place chaque canal en 3D et le joue sur le casque de cette carte. Nécessite que l'application
tourne.

- **Capture** : loopback WASAPI sur le câble avec un tampon de 30 ms, par interrogation, avec la résolution du minuteur
  de Windows à 1 ms pendant son fonctionnement.
- **Traitement** : blocs de 256 échantillons et convolution FFT à partitionnement uniforme (overlap-save, FFT de 512
  points). Deux branches tournent en parallèle : la 3D stéréo ordinaire sur la paire avant, et une branche discrète où
  chaque canal joue depuis son propre haut-parleur virtuel (avant à la largeur choisie, latéraux à ±90°, arrière à
  ±145°, surround d'une source 5.1 à ±110°, et le centre). Tant que les canaux supplémentaires portent du son (au-dessus
  d'environ −100 dBFS), la branche discrète joue ; après 2 s de silence sur ces canaux, elle revient à la branche
  stéréo, avec un fondu enchaîné de 0.2 s. Le LFE passe par un passe-bas du 4e ordre à 120 Hz, à −6 dB, aligné sur le
  centre, vers les deux oreilles.
- **Sortie** : WASAPI en mode partagé vers le casque avec 30 ms de latence. Comme chaque périphérique tourne sur sa
  propre horloge, le lecteur rééchantillonne par interpolation cubique (Catmull-Rom) à un rapport qui corrige la dérive,
  au plus ±0.3 %. Le délai total qu'affiche la carte est une estimation, environ 80 ms.
- **Volume** : VB-CABLE n'applique pas son propre volume ; le câble démarre donc au volume du casque et chaque
  changement de volume ou de coupure du son sur le câble est recopié sur le casque.
- **Réglages** : il utilise les réglages 3D (tête, salle, largeur…) du profil actif de ce casque, quel que soit son
  choix dans Espace. Pendant son fonctionnement, la 3D et le crossfeed de ce casque sont exclus de `lamekeq.txt` (le
  pont fait la 3D) ; son EQ, ses basses, la vibration et le reste restent dans Equalizer APO. L'analyseur et la
  protection auditive écoutent le casque, pas le câble.
- **La carte pendant le fonctionnement** : quand le pont joue sur le casque en cours d'édition, la carte Espace masque
  le choix Désactivé / Crossfeed / 3D, sa description et le panneau du crossfeed, qui ne comptent pas, et affiche
  toujours les options 3D (tête, haut-parleurs, scène et salle) avec une note indiquant que le pont fait la 3D avec
  elles. **Haut-parleurs virtuels** reste visible avec une note : avec le 7.1 réel, il n'agit que sur la branche stéréo
  (ce qui arrive au câble sur 2 canaux, comme la musique) ; la branche discrète utilise les vrais canaux de la source.
  Quand le pont est désactivé, ou qu'une autre sortie est éditée, la carte redevient normale.
- **Sécurités** : à la désactivation, à la fermeture de l'application ou en cas d'échec, la sortie de Windows revient
  au casque. Après un échec, il réessaie une fois. S'il était activé, il redémarre au lancement suivant ; si le casque a
  disparu, la sortie de Windows est retirée du câble. Choisir une autre sortie à la main l'arrête.

**Groupe Extras**

### Analyseur de spectre

Capture loopback de la sortie par défaut (ou du casque du 7.1 réel) uniquement tant que la carte est activée et que la
fenêtre est à l'écran. Les sorties de plus de 2 canaux sont ramenées à deux comme un downmix (centre et surround à
−3 dB, LFE exclu). FFT de 4096 échantillons avec fenêtre de Hann, bandes de 1/6 d'octave de 20 Hz à 20 kHz, rafraîchies
toutes les 33 ms, échelle de −84 à −6 dBFS. Les barres montent vite et descendent d'environ 36 dB/s ; les crêtes sont
maintenues environ 1 s. Un chien de garde vérifie la capture toutes les 2 s et la relance si Windows l'a terminée, si la
sortie par défaut a changé ou si aucune donnée n'est arrivée depuis 10 s.

### Protection auditive

Activée par défaut. Fonctionne en arrière-plan tant que l'application tourne, même fenêtre fermée. Toutes les 0.25 s :

1. Elle prend le spectre de la capture loopback et calcule son niveau pondéré A (IEC 61672) en dBFS.
2. Elle estime le niveau à l'oreille : **dB(A) ≈ votre casque à 100 % + niveau pondéré A en dBFS + volume Windows en
   dB**. Le volume est lu toutes les 2 s ; avec la sortie coupée ou sans lecture du volume, rien n'est cumulé.
3. Elle cumule la dose selon les recommandations d'écoute sûre de l'OMS / UIT-T H.870 : 80 dB(A) pendant 40 heures par
   semaine correspondent à 100 %, avec un facteur d'échange de 3 dB (chaque +3 dB divise le temps par deux).

La semaine est la somme des 7 derniers jours. Avec **M'avertir à 100 %**, l'avertissement apparaît au plus une fois par
jour. **Votre casque à 100 % du volume** va de 85 à 125 dB (100 par défaut). L'historique (dose et secondes par jour,
cinq dernières semaines) est conservé dans `hearing.json` ; l'audio n'est jamais stocké. **Effacer l'historique** le
vide.

### Microphone

Traite une entrée de capture avec sa propre section `Device:` dans `lamekeq.txt`. Equalizer APO doit être activé sur ce
microphone (onglet des périphériques de capture du sélecteur) ; sinon, la carte le signale. Le traitement s'applique à
tous les programmes qui enregistrent depuis ce microphone.

| Commande | Ce qu'elle écrit | Plage / par défaut |
|---|---|---|
| Coupe-bas | `Filter: ON HPQ Fc 80 Hz Q 0.707` | oui / non, oui par défaut |
| Clarté de la voix | cloche à 250 Hz de −3 × valeur dB et cloche à 3.5 kHz de +5 × valeur dB, toutes deux en Q 1 | 0 – 100 %, 50 % par défaut |
| Porte de bruit | plugin : seuil de −65 à −35 dBFS, expansion 1:4, au plus −40 dB | 0 – 100 % (0 = désactivée), 40 % par défaut |
| Gain | plugin : 0 à +12 dB vers le limiteur à −1 dBFS | 0 dB |

La porte mesure la crête avec 1 ms d'attaque et 50 ms de relâchement, reste ouverte 80 ms après le dernier signal,
s'ouvre en 2 ms et se ferme en 120 ms. Le limiteur du plugin est toujours actif pour le microphone. Sans le plugin, le
coupe-bas et l'EQ de la voix s'appliquent, mais pas la porte ni le gain.

### Mélangeur

Liste les sessions audio de la sortie par défaut (sons système compris) et écrit leur volume (0 à 100) et leur coupure
du son directement dans Windows. Rafraîchi toutes les 1.5 s tant que la fenêtre est à l'écran.

### Mode automatique par application

Toutes les 1.5 s, il regarde le programme au premier plan et les programmes ayant une session audio active sur la
sortie par défaut. La règle du programme au premier plan l'emporte ; à défaut, la première règle dont le programme joue
du son. Son mode est appliqué au profil actif de la sortie par défaut et, quand la règle ne s'applique plus, le mode
précédent revient. Si vous changez de mode à la main pendant qu'une règle est active, votre choix l'emporte. Les noms
sont comparés sans « .exe » et sans tenir compte de la casse.

### Raccourcis clavier

Raccourcis globaux enregistrés avec `RegisterHotKey` sur une fenêtre masquée : ils fonctionnent donc fenêtre fermée.
Chacun exige au moins un modificateur (Ctrl, Alt, Maj ou Win). Si un autre programme utilise déjà la combinaison, elle
est marquée comme non valide.

| Action | Par défaut |
|---|---|
| Activer / désactiver les effets | Ctrl+Alt+E |
| Mode sonore suivant | Ctrl+Alt+M |
| Profil suivant | Ctrl+Alt+P |
| Sortie audio suivante | Ctrl+Alt+O |

Ils agissent sur la sortie par défaut. Le cycle des modes suit l'ordre Fidélité, Musique, Cinéma, Jeu, Voix, À votre goût (seulement s'il a un réglage), Personnalisé. « Sortie audio suivante » saute les sorties masquées.

### Règles entre les fonctions

Les fonctions qui font le même travail forment un seul choix :

| Choix | Options |
|---|---|
| Mode sonore | Fidélité, Musique, Cinéma, Jeu, Voix, À votre goût ou Personnalisé |
| Carte Basses | Désactivé, Renfort (fixe ou dynamique) ou Psychoacoustiques |
| Carte Niveau | Normal, Volume+ ou Mode nuit |
| Carte Espace | Désactivé, Crossfeed ou 3D |
| Visée de la correction | Une courbe cible ou un autre modèle |

- Un mode n'active pas son renfort des basses si le profil utilise les basses psychoacoustiques.
- En mode Voix, la clarté des dialogues n'est pas appliquée (son réglage est conservé pour les autres modes).
- Ce qui peut s'additionner est signalé sur la carte : renfort des basses avec vibration, renfort par-dessus les basses de À votre
  goût, couleur par-dessus une imitation, et effets restés activés en Fidélité. **Ne laisser que la correction** met Fidélité et
  désactive basses, brillance des aigus, clarté des dialogues, crossfeed et 3D ; vos bandes, la balance et le niveau ne changent pas.
- Un profil enregistré par une version antérieure avec les deux effets de basses, ou avec Volume+ et le mode nuit, est appliqué tel
  quel jusqu'à ce que vous en choisissiez un.

---

## 5. Profils et périphériques

- **Par sortie** : chaque sortie de Windows est identifiée par le GUID de son point de terminaison et a sa propre liste
  de profils. Un seul, le **profil actif**, est écrit dans `lamekeq.txt`. Changer de profil s'applique immédiatement.
- **Sorties sans profil enregistré** : tant que vous ne changez rien sur une sortie, elle n'a pas de section dans
  `lamekeq.txt` et Equalizer APO ne reçoit rien de Lamek EQ pour elle.
- **Effets activés** désactivé : le profil est conservé, mais sa section n'est pas écrite.
- **+ Nouveau**, **Dupliquer** et **Supprimer** (seulement s'il reste au moins un autre profil) gèrent la liste. Un
  nouveau profil démarre neutre, en mode Personnalisé.

### Exportation et importation

**Exporter…** enregistre le profil en `.lamekeq` : du JSON indenté, avec des noms de propriétés en camelCase et les
valeurs énumérées sous forme de texte, dans une enveloppe :

```
{
  "format": "lamekeq-profile",
  "version": 1,
  "profile": { "name": "...", "mode": "Music", "bass": { ... }, "surround": { ... }, ... }
}
```

**Importer…** accepte `.lamekeq` et l'ancien `.oaprofile` (format `openaural-profile`), prend plusieurs fichiers à la
fois, les ajoute à la sortie sélectionnée avec un nouvel identifiant et active le dernier. Si le profil pointe vers une
tête SOFA ou HeSuVi qui n'existe pas sur ce PC, cette référence est abandonnée et la 3D utilise le modèle sphérique.

L'adaptation à vos oreilles est personnelle : elle n'est pas écrite à l'exportation et, si un fichier en contenait
une, elle est écartée à l'importation.

### Ordre et visibilité des sorties

L'ordre de la liste latérale se change par glisser-déposer ou en mode **Trier** ; les sorties jamais placées viennent
après, par nom. **Masquer de la liste** retire une sortie de la liste, du menu de la zone de notification et du
raccourci de sortie suivante ; ses profils s'appliquent toujours. Un double-clic ou **Utiliser comme sortie Windows** en
fait la sortie par défaut (rôles console et multimédia, comme « Définir en tant que périphérique par défaut » dans le
panneau de configuration Son).

### Annuler et versions précédentes

- **Annuler et rétablir** : jusqu'à 100 pas par sortie, en mémoire, jusqu'à la fermeture de l'application. Les changements de la même
  partie du profil à moins de 1.2 s d'intervalle forment un seul pas. Un pas ne touche que les profils qu'il a modifiés.
- **Versions précédentes** : conservées dans `history.json`. Une version est prise avant le premier changement de chaque série (une
  série se termine après 10 minutes sans changement), et une pour chaque profil supprimé. Toutes celles des dernières 24 heures sont
  gardées, puis la dernière de chaque jour antérieur, jusqu'à 30 par profil et 200 au total. Elles ne contiennent pas l'adaptation à
  vos oreilles : en reprendre une garde l'adaptation actuelle. Elles ne figurent pas dans le rapport de diagnostic.
- **Mode automatique par application** : ne compte pas comme un pas. À la fin de la règle, le mode, les basses et l'espace d'avant
  reviennent.

---

## 6. Fichiers, paramètres et données

### Dans votre dossier utilisateur : `%APPDATA%\LamekEQ`

| Fichier ou dossier | Contenu |
|---|---|
| `settings.json` | Tous les paramètres et profils, y compris l'adaptation à vos oreilles (seuils et filtres). S'il est endommagé, il est copié dans `settings.json.broken` et l'application démarre avec les valeurs par défaut. |
| `test-running` | N'existe que tant que `lamekeq.txt` contient le son d'un test (labo ou test de vibration). Si l'application a été interrompue brutalement, le démarrage suivant le voit, réécrit votre profil et le supprime. |
| `hearing.json` | Historique de la protection auditive : dose et secondes par jour, cinq semaines. |
| `history.json` | Versions précédentes des profils et profils supprimés, sans l'adaptation à vos oreilles. |
| `autoeq-index.md`, `eq\` | Index AutoEQ (valable 7 jours) et fichiers `ParametricEQ.txt` téléchargés. |
| `squig-index.json` | Index squig.link (valable 7 jours). |
| `downloads\` | Mesures et courbes cibles téléchargées ; réutilisées et disponibles hors ligne. |
| `hrtf\`, `hrir\` | Copies des têtes SOFA importées (format compact) et des fichiers HeSuVi. |
| `crash.log` | Erreurs non gérées, avec date et heure. |

### Dans le dossier d'Equalizer APO : `<config>`

| Chemin | Contenu |
|---|---|
| `config.txt` | Le fichier principal d'Equalizer APO. Lamek EQ n'y ajoute que son commentaire et sa ligne `Include:` et, si vous le demandez, transforme celle de HeSuVi en commentaire. |
| `config.txt.antes-de-lamekeq` | Copie de la configuration de démonstration, seulement si c'était ce qu'il contenait au moment de la connexion. |
| `LamekEQ\lamekeq.txt` | Ce que génère Lamek EQ. Ne le modifiez pas : il est écrasé à chaque enregistrement. |
| `LamekEQ\dev-xxxxxxxxxxxx\` | Les fichiers 3D `mid_<fs>.wav` et `side_<fs>.wav` de chaque sortie. Supprimés quand cette sortie cesse d'utiliser la 3D. |
| `LamekEQ\LamekEQDsp-<hash>.dll` | Copie du plugin nommée avec les 12 premiers chiffres de son SHA-256, pour qu'une DLL chargée par le moteur audio n'ait jamais besoin d'être écrasée. Les anciennes copies sont supprimées une fois libérées. |

### Dans le registre

| Clé | Utilisation |
|---|---|
| `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, valeur `LamekEQ` | Démarrage avec Windows : `"<path>\LamekEQ.exe" --minimized`. |
| `HKLM\SOFTWARE\EqualizerAPO` | Lecture seule : emplacement d'Equalizer APO. |
| `HKLM\...\MMDevices\Audio\Render` et `Capture` | Lecture seule : si Equalizer APO est activé sur chaque périphérique. |
| `HKLM\...\Uninstall\{7E3A2C5B-4F1D-4C8E-9B2A-6D5E4F3C2B1A}_is1` | Lecture seule : si cette copie est la copie installée (pour les mises à jour). |

### Confidentialité

Ce qui passe par Internet :

- Recherches AutoEQ : téléchargements depuis `raw.githubusercontent.com` (le dépôt public AutoEQ).
- Recherches squig.link : la liste des sites, l'index de chaque base, les mesures et les courbes cibles.
- Recherche de mises à jour : une requête à l'API publique de GitHub et, si vous mettez à jour, le téléchargement du
  programme d'installation.
- Chaque requête porte le nom et la version de l'application comme agent utilisateur (`LamekEQ/<version>`).

Ce qui ne quitte jamais votre PC : l'audio, les niveaux de la protection auditive, vos paramètres et profils, et le
rapport de diagnostic, qui est seulement enregistré sur votre bureau. Les boutons qui ouvrent des pages web (Equalizer
APO, VB-CABLE, le site de Lamek EQ, les notes de version) utilisent votre navigateur.

L'adaptation à vos oreilles n'est enregistrée que dans `settings.json`. Elle ne figure ni dans les profils exportés ni
dans le rapport de diagnostic. Tant qu'elle est active, ses filtres sont aussi dans `lamekeq.txt`, comme le reste de
l'EQ, car c'est ce qu'applique Equalizer APO.

---

## 7. Zone de notification, démarrage avec Windows, apparence et mises à jour

### Zone de notification

L'icône près de l'horloge a un menu reconstruit à chaque ouverture. Dans **Paramètres → Menu de la zone de
notification**, vous choisissez ses sections : **Périphériques de sortie** (un clic pour en faire la sortie par
défaut), **Profils** et **Modes d'écoute** de la sortie par défaut, **Effets activés** et **Couper une app**.
**Compact** place chaque liste dans un sous-menu dont le titre affiche le choix actuel. **Ouvrir Lamek EQ**,
**Paramètres…** et **Quitter** sont toujours là.

Avec **Fermer la fenêtre garde Lamek EQ près de l'horloge** (activé par défaut), fermer la fenêtre la masque ; si vous
le désactivez, fermer la fenêtre quitte l'application. Dans les deux cas, votre son reste configuré. Une seule instance
peut tourner : la relancer ramène la fenêtre au premier plan.

### Démarrage avec Windows

Écrit la valeur `LamekEQ` dans la clé `Run` de l'utilisateur actuel, avec l'argument `--minimized` : l'application
démarre dans la zone de notification sans afficher la fenêtre. Aucun droit d'administrateur n'est nécessaire. Le
programme d'installation écrit la même valeur si vous cochez cette option : l'un ou l'autre peut donc la supprimer.

### Apparence

- **Thème** : Comme Windows, Sombre, Clair ou Noir pur (OLED). **Couleur d'accent** : huit choix, dont celle de
  Windows.
- **Disposition** : **Cartes** (disposition libre, côte à côte) ou **Liste**. La liste affiche les quatre groupes
  (Personnalisation, Extras, Fidélité, Effets) sous forme de lignes avec le nom de leurs cartes visibles ; un groupe
  sans carte visible n'apparaît pas. Un clic sur un groupe l'ouvre et n'affiche que ses cartes, en pleine largeur et
  dans l'ordre de l'utilisateur ; **← Groupes** revient à la liste. Les groupes ne se plient ni ne se déplient un par
  un : en passant à la liste et au démarrage de l'application, on part toujours de la liste des groupes, et ouvrir un
  groupe ou revenir ramène le panneau en haut. Le groupe ouvert n'est pas mémorisé et `collapsedGroups` est toujours
  écrit vide. Avec
  **Personnaliser le panneau**, vous déplacez, élargissez ou masquez les cartes ; **Rétablir la disposition** revient à
  l'ordre par défaut.
- **Chaîne** (`view` = `Chain`) : les étapes sont Casque (votre casque, mesure), Tonalité (mode, réponse, basses et, repliés,
  égaliseur, aigus, dialogues et vibration), Espace, et Niveau (niveau, compensation physiologique, balance). L'état de chaque
  étape vient du profil en cours d'édition, et le triangle apparaît avec les mêmes avis que ses cartes. L'étape ouverte n'est
  pas mémorisée.
- **Index** (`view` = `Index`) : les mêmes étapes et les outils, dans une colonne. Avec Mode, Basses, Égaliseur et Dialogues s'ouvre la
  réponse ; avec le casque, sa mesure. La recherche ignore les majuscules et les accents, et regarde aussi les noms de ce que
  contient chaque carte. La fonction ouverte n'est pas mémorisée.
- **Cockpit** (`view` = `Cockpit`) et **Par zone** (`view` = `Zones`) : les cartes des étapes 1 à 4 de la chaîne, et les
  outils. Mode, Réponse, Analyseur et Mesure n'ont pas de tuile : elles vont en haut ou avec le casque. Les dessins du
  casque, des basses et de l'égaliseur viennent de la réponse réelle de leurs filtres avec les valeurs du profil ; les
  autres illustrent l'effet. L'interrupteur rétablit la dernière variante utilisée (renfort ou psychoacoustiques, Volume+
  ou nuit, 3D ou crossfeed) ; déplacer le curseur principal d'une fonction désactivée l'active, en une seule étape
  d'annulation. Avec le 7.1 réel, Espace n'a pas d'interrupteur. Par zone, l'égaliseur et la balance, qui n'en ont pas
  non plus, restent ouverts même s'ils reviennent à zéro. Ce qui est ouvert ou choisi n'est pas mémorisé.
- **Vue par défaut et sélecteur** : `ui.layout` et `view` gardent la vue avec laquelle l'application s'ouvre, et
  `hiddenViews` les noms de celles que le sélecteur ne propose pas. Celle par défaut est toujours proposée. Une nouvelle installation commence avec `Cockpit` ; des réglages existants gardent la leur et, si aucune n'est enregistrée, `Cards`. Changer de
  vue dans le sélecteur n'est pas enregistré.
- **Compatibilité descendante** : le mode À votre goût et les vues autres que Cartes et Liste sont enregistrés dans des
  champs à part (`tasteMode`, `view`), avec « Custom » et « Cards » dans les champs habituels, pour qu'une version antérieure à 1.1.0 puisse lire le
  fichier.
- **Langue** : anglais, espagnol, français, allemand, italien et portugais (Brésil).
- La fenêtre est dessinée en mode logiciel pour éviter les fenêtres entièrement blanches avec certains pilotes
  graphiques. La variable d'environnement `LAMEKEQ_GPU_RENDER=1` réactive le GPU.
- Le nom de l'application renvoie vers son site web, dans votre langue.

### Mises à jour

Dans **Paramètres → Mises à jour** :

1. Avec **Rechercher les mises à jour automatiquement** activé, l'application demande à l'API publique de GitHub la
   dernière version publiée du dépôt du projet 20 s après le démarrage, puis toutes les 12 heures. Les brouillons et les
   préversions sont ignorés. **Rechercher** lance la vérification à la main.
2. S'il existe une version plus récente, un bandeau apparaît sur le panneau. **Plus tard** cesse d'annoncer cette
   version (une version ultérieure sera annoncée).
3. **Mettre à jour** ne télécharge le programme d'installation que si son adresse fait partie des téléchargements de
   versions du projet lui-même, dans `%TEMP%\LamekEQ-update`. Il vérifie que sa taille correspond à ce que publie
   GitHub et, si GitHub fournit son SHA-256, que l'empreinte correspond ; sinon, il le supprime et n'installe rien.
4. Il l'exécute avec les droits d'administrateur et les arguments `/SILENT /SUPPRESSMSGBOXES /NORESTART /NOCANCEL /UPDATE=1`.
   Lamek EQ se ferme (le 7.1 réel rend d'abord le son à votre casque) et le programme d'installation le rouvre à la fin,
   sous votre utilisateur.

Avec `/UPDATE=1`, le programme d'installation ne télécharge ni n'installe Equalizer APO, VB-CABLE ou HeSuVi et conserve les
options choisies lors de l'installation. Il ne touche pas à vos paramètres dans `%APPDATA%\LamekEQ`. Une copie non
installée (celle du ZIP) ouvre seulement la page de téléchargement.

### Programme d'installation

**Dossier.** Lamek EQ a toujours son propre dossier. Si celui choisi n'existe pas, est vide, s'appelle « Lamek EQ » ou
contient déjà `LamekEQ.exe`, il est utilisé tel quel ; sinon (le Bureau, Téléchargements, la racine d'un disque…),
`\Lamek EQ` y est ajouté. Une installation antérieure est mise à jour là où elle se trouve.

**Extras.** La page « Complétez l'expérience » explique à quoi sert chaque programme et télécharge ceux qui sont cochés
depuis leur site officiel : Equalizer APO (coché par défaut), HeSuVi et VB-CABLE, installés dans cet ordre, chacun avec
son propre programme d'installation. Pour Equalizer APO et HeSuVi, le SHA-256 est aussi vérifié. Ceux déjà installés sont
grisés, et HeSuVi a besoin d'Equalizer APO, car ses fichiers vont dans le dossier de celui-ci.

### Assistant de démarrage et visite guidée

**Quand il s'affiche.** Au démarrage, l'application vérifie si `settings.json` existe avant de le charger, et garde
l'état dans `ui.welcomeDone` :

| Valeur | Signification |
|---|---|
| `false` | Nouvelle installation (il n'y avait pas de `settings.json`). L'assistant s'ouvre au démarrage par-dessus la fenêtre principale, qui s'affiche même si l'application a été lancée réduite. Il reste en attente jusqu'à ce qu'il soit terminé ou passé. |
| `true` | Terminé ou passé. Il ne se rouvre plus tout seul. |
| absente | Paramètres d'une version antérieure à l'assistant (une mise à jour). Il ne s'ouvre pas tout seul. |

Fermer la fenêtre de l'assistant de quelque façon que ce soit (**Passer l'assistant**, Échap, la croix, **Terminer**,
**Pas maintenant**, **Faire la visite**) écrit `true`. **Paramètres → Assistant de démarrage → Ouvrir l'assistant** le
rouvre à tout moment (s'il est déjà ouvert, il passe au premier plan). Il ne s'ouvre pas dans l'instance de
démonstration ni pendant la génération des captures de la documentation.

**Pages.** Bonjour → Votre équipement → Quel type d'utilisateur êtes-vous ? → l'une des deux branches. **Retour** se
trouve sur toutes les pages après la vérification, et **Passer l'assistant** sur toutes.

**Votre équipement.** Elle relit l'état d'Equalizer APO et le format des sorties, et affiche une ligne par
vérification avec son bouton de correction. Les vérifications bloquantes ne changent que le message (« Sans cela, rien
ne sera entendu… ») : **Continuer** n'est jamais désactivé, et **Vérifier à nouveau** relit tout. VB-CABLE et HeSuVi sont listés comme facultatifs : s'ils manquent, on indique à quoi
ils servent, mais ils ne comptent pas comme un avertissement.

| Vérification | Réussie si | Bouton | Bloquante |
|---|---|---|---|
| Equalizer APO | Il est installé. | Télécharger Equalizer APO | oui |
| Connexion avec Lamek EQ (si Equalizer APO est installé) | `config.txt` inclut `lamekeq.txt` (voir la section 2). | Connecter à Equalizer APO | oui |
| Sortie en cours de lecture : *nom* (si Equalizer APO est installé) | Equalizer APO est activé sur la sortie par défaut. | Ouvrir le sélecteur | oui |
| Format stéréo | La sortie par défaut a 2 canaux (ou son format est inconnu). | Ouvrir les paramètres de son | non |
| Aucune sortie audio (à la place des deux précédentes) | Windows n'a aucune sortie active. | — | oui |
| HeSuVi activé (affiché seulement si c'est le cas) | HeSuVi n'est pas actif dans `config.txt`. | Désactiver HeSuVi | non |
| Plugin Lamek EQ DSP | `LamekEQDsp.dll` se trouve à côté de l'application. | — | non |

**Branche « Je sais ce que je fais ».** Interrupteurs pour **Ce que vous utilisez** (Casque, IEM, Casque vibrant,
Enceintes ; seul Casque activé par défaut) et **Ce qui vous intéresse** (les trois premiers activés par défaut).
**Appliquer** laisse visibles exactement ces cartes, masque les autres et enregistre ; aucun réglage sonore ne change.
Vient ensuite la page des vues, puis le résumé.

| Réponse | Cartes visibles |
|---|---|
| Toujours | Mode sonore, Réponse de l'égaliseur |
| Correction du casque, avec Casque ou IEM | Votre casque, Mesure et courbe cible, Labo |
| Égaliseur, basses, aigus et volume | Égaliseur paramétrique, Basses, Brillance des aigus, Compensation physiologique, Niveau, Clarté des dialogues, Balance |
| Espace, avec Casque, IEM ou Casque vibrant | Espace |
| Casque vibrant | Vibration |
| Traitement du microphone | Microphone |
| Protection auditive | Protection auditive |
| Outils | Analyseur de spectre, Mélangeur, Mode automatique par application, Raccourcis clavier |

Ensuite, **Voici ce que vous aurez** liste les cartes visibles par groupe et explique où les changer ; de là,
**Terminer** ou **Faire la visite**. **Retour** revient aux questions, et appliquer à nouveau remplace le choix
précédent.

**Branche « Guidez-moi ».** Un seul choix d'usage et un d'équipement (Casque par défaut), et un champ facultatif avec le
modèle du casque. Chaque usage correspond à un mode sonore :

| Usage | Mode |
|---|---|
| Musique | Musique |
| Jeux | Jeu |
| Films et séries | Cinéma |
| Voix et appels | Voix |
| Un peu de tout | Fidélité |

**Continuer** :

1. Sélectionne dans la liste latérale la sortie par défaut de Windows et lui applique ce mode comme s'il était choisi
   sur sa carte (avec les valeurs de basses et de 3D que le mode recopie).
2. Ne laisse visibles que Mode sonore, Basses, Compensation physiologique et Protection auditive ; plus
   Votre casque, Espace et Labo sauf avec Enceintes, Vibration avec Casque vibrant, Clarté des dialogues et Microphone
   avec
   Voix et appels, et Clarté des dialogues avec Films et séries.
3. Si un modèle a été saisi (et que l'équipement n'est pas Enceintes), il le place dans la recherche AutoEQ de la carte
   Votre casque. Aucune correction n'est appliquée : le résultat se choisit sur la carte.

Vient ensuite la page des vues, et la dernière propose **Faire la visite** ou **Pas maintenant**.

**Vues.** Dans les deux branches, les six vues avec leur croquis : un clic choisit celle par défaut, et l'interrupteur
indique si elle figure dans le sélecteur. Ce sont les mêmes commandes que dans **Paramètres → Vues du panneau** : elles
s'appliquent et s'enregistrent aussitôt, donc **Passer l'assistant** ne les annule pas.

**Visite guidée.** Un calque sur la fenêtre principale l'assombrit sauf une découpe entourée d'un anneau autour de la
partie expliquée, avec une bulle à côté (à droite ou à gauche si elle tient, sinon en dessous ou au-dessus, toujours
dans la fenêtre ; elle se replace quand la fenêtre est redimensionnée). Avant de commencer, elle déplie la barre
latérale, quitte **Personnaliser le panneau** et, si la fenêtre était dans la zone de notification, l'affiche. Étapes :
l'en-tête de la barre latérale (nom, aide, paramètres), la liste des sorties, l'état du moteur, la barre des profils,
**Effets activés**, le panneau de cartes, **Personnaliser le panneau** et, centrée et sans découpe, l'icône de la zone
de notification. Boutons **Suivant** (**Terminer** à la dernière étape), **Retour** (dès la deuxième) et **Passer la
visite** (sauf à la dernière) ; clavier : Échap la quitte, → ou Entrée avance, ← recule. La visite ne change aucun
réglage.

Tout ce que choisit l'assistant n'est qu'un point de départ : les cartes masquées restent dans **Personnaliser le
panneau** et le mode se change sur sa carte.

---

## 8. Diagnostic et dépannage

### Les avertissements de la carte Espace

Quand Espace n'est pas sur Désactivé, la carte vérifie la sortie que vous modifiez et affiche le premier problème
trouvé, dans cet ordre :

| Avertissement | Condition | Que faire |
|---|---|---|
| « Les effets de ce profil sont désactivés… » | Le profil a **Effets activés** désactivé. | Activez-le en haut. |
| « Equalizer APO n'est pas activé sur cette sortie… » | Equalizer APO est installé mais ne fait pas partie des effets de cette sortie. | **Sélecteur de périphériques**, cochez la sortie et redémarrez. |
| « Windows a réglé cette sortie en 5.1 / 7.1 / mono… » | Le format de mixage de la sortie n'a pas 2 canaux. | Paramètres du son → la sortie → Configurer → Stéréo. Pour les jeux en 7.1, utilisez le 7.1 réel. |
| « Cette sortie fonctionne à … kHz… » | La 3D est choisie et la fréquence de la sortie ne fait pas partie des six prises en charge. | Paramètres du son → la sortie → Propriétés → Avancé. |
| « Vous réglez une sortie par laquelle Windows ne joue pas en ce moment… » | La sortie modifiée n'est pas celle par défaut (sauf si le 7.1 réel tourne dessus). | Double-cliquez sur la sortie, ou réglez celle marquée **Par défaut**. |

Les avertissements de format ont le bouton **Ouvrir les paramètres de son**. Le format est demandé à Windows une fois
par changement de périphérique.

### Le rapport de diagnostic

**Paramètres → Rapport de diagnostic → Créer le rapport** construit un texte contenant :

- la version de Lamek EQ, s'il s'agit de la copie installée ou d'une copie portable, l'architecture, la version de
  Windows, la langue, le thème, la vue actuelle et celle avec laquelle l'application s'ouvre ;
- Equalizer APO : s'il est installé, ses chemins, si `config.txt` inclut Lamek EQ, s'il reste l'ancienne ligne
  OpenAural, si `config.txt` contient d'autres réglages, s'il manque la connexion, la taille et la date de
  `lamekeq.txt`, les copies du plugin déployées, si le plugin est à côté de l'application et si HeSuVi est activé ;
- la sortie par défaut, l'état du 7.1 réel (câble trouvé et ses canaux) et l'avertissement Espace actuel ;
- chaque sortie (masquées comprises) : les marques `[PLAYING]`, `[EDITING]` et `[hidden]`, les derniers caractères de
  son GUID, son format (canaux et Hz), si elle a Equalizer APO et, pour le profil actif : effets, mode, basses, bandes,
  AutoEQ, Espace avec ses valeurs, vibration, dialogues, compensation physiologique et s'il a besoin du plugin ;
- l'état du microphone ;
- le contenu de `lamekeq.txt` et de `config.txt` (jusqu'à 400 lignes chacun, lignes de plus de 300 caractères
  coupées). Chaque filtre de l'adaptation à vos oreilles est remplacé par `(hearing fit: left out)`.

Avant l'enregistrement, le chemin de votre dossier utilisateur est remplacé par `%USERPROFILE%` et votre nom
d'utilisateur par `<user>`. Le rapport est enregistré sur le bureau sous `LamekEQ-diagnostico-YYYYMMDD-HHMM.txt` (ou
dans le dossier de données s'il n'y a pas de bureau), copié dans le presse-papiers, et l'Explorateur l'affiche
sélectionné. L'application ne l'envoie nulle part : c'est vous qui décidez de l'envoyer.

### « Je n'entends aucune différence » : liste de vérification

1. **Equalizer APO actif sur cette sortie.** Pas d'étiquette **Sans APO** dans la liste. Dans le rapport :
   `Equalizer APO: yes` sur la sortie.
2. **Connexion faite.** L'état du moteur indique « Connecté à Equalizer APO. ». Dans le rapport :
   `config.txt includes Lamek EQ: yes` et `Needs setup (button in the app): False`.
3. **Vous modifiez la sortie qui joue.** Dans le rapport, la même sortie porte `[PLAYING]` et `[EDITING]`.
4. **Effets activés.** Dans le rapport : `effects on`. Si le profil est désactivé, sa section n'existe pas dans
   `lamekeq.txt`.
5. **La section est écrite.** Le `lamekeq.txt` du rapport doit contenir une ligne `Device:` dont le GUID se termine
   comme l'`id …` de cette sortie, et l'état de l'application doit indiquer « Appliqué à » avec une heure récente.
6. **Format stéréo pour Espace et les dialogues.** Dans le rapport : `format: 2 ch`. Avec 6 ou 8 canaux, le crossfeed,
   la 3D et la clarté des dialogues ne sont pas appliqués.
7. **Fréquence prise en charge pour la 3D.** `format: … 44100 / 48000 / 88200 / 96000 / 176400 / 192000 Hz`. À toute
   autre fréquence, la 3D n'est pas appliquée (le crossfeed l'est, avec les coefficients de 48 kHz).
8. **La 3D est dans le fichier.** Cherchez des lignes `Convolution: dev-…/mid_….wav`. Si le 7.1 réel tourne sur ce
   casque, elles manquent volontairement : le pont fait la 3D.
9. **Plugin présent.** Pour Volume+, le mode nuit, les basses dynamiques et psychoacoustiques, la brillance des aigus,
   la vibration et la porte du microphone : `next to the app: True` et une ligne `VSTPlugin:` dans `lamekeq.txt`.
10. **Rien ne contourne Equalizer APO.** Un programme en mode exclusif ou utilisant ASIO ne passe pas par le moteur
    partagé de Windows.
11. **Autres réglages dans `config.txt`.** Si l'état indique que `config.txt` contient d'autres réglages, ils
    s'appliquent par-dessus Lamek EQ sur toutes les sorties et peuvent masquer ou doubler l'effet. HeSuVi activé a son
    propre avis, avec **Désactiver HeSuVi**.
12. **Des différences subtiles, par conception.** Changer de mode ne modifie que l'EQ du mode et les valeurs de basses
    et de 3D. La 3D compense sa coloration tonale et aligne son volume sur celui du son sans 3D, et le préampli baisse
    le niveau quand vous ajoutez des renforts. Ainsi, entre les modes, avec la sortie en 5.1/7.1 ou à une fréquence non
    prise en charge, la différence se réduit à quelques dB d'EQ.

Le guide présente d'autres cas dans [Dépannage](guide.fr.md#16-dépannage). Si rien de tout cela ne l'explique, créez le
rapport et envoyez-le avec votre question.

---

## 9. Désinstallation

Le programme de désinstallation exécute `LamekEQ.exe --uninstall-apo` (masqué, en attendant qu'il se termine), qui :

- retire de `config.txt` la ligne `Include:` de Lamek EQ, son commentaire et toute ligne de l'ancien nom (OpenAural), en
  laissant le reste de vos lignes tel quel ;
- supprime le dossier `config\LamekEQ` (et l'ancien `config\OpenAural` s'il existe). Si le moteur audio a encore une
  copie du plugin chargée, elle peut ne pas être supprimée avant un redémarrage ; sans la ligne `Include:`, elle n'est
  plus appliquée ;
- supprime la valeur `LamekEQ` de la clé `Run` (démarrage avec Windows).

Ce qui reste sur le PC :

- `%APPDATA%\LamekEQ` : paramètres, profils, caches, historique de la protection auditive et têtes importées.
  Supprimez-le à la main si vous le souhaitez.
- `config.txt.antes-de-lamekeq`, s'il a été créé : la configuration de démonstration d'origine d'Equalizer APO.
- Equalizer APO et VB-CABLE, qui ont leurs propres programmes de désinstallation.
- Les profils exportés, les rapports de diagnostic sur le bureau et les programmes d'installation téléchargés dans
  `%TEMP%\LamekEQ-update`.
