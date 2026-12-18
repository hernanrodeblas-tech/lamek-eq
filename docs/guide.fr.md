# Guide d'utilisation de Lamek EQ

*Depuis la première complainte*

[← Retour au README](../README.en.md) · [Guía en español](guia.md) · [English guide](guide.md)

Une visite de l'application, carte par carte. Les captures d'écran sont générées par l'application elle-même
(`tools\capture-media.ps1`) : elles correspondent donc toujours à la version actuelle.

**Sommaire**

1. [Avant de commencer : Equalizer APO](#1-avant-de-commencer--equalizer-apo)
2. [La fenêtre](#2-la-fenêtre)
3. [Corriger votre casque](#3-corriger-votre-casque)
4. [Lire les graphiques](#4-lire-les-graphiques)
5. [Modes sonores](#5-modes-sonores)
6. [Égaliseur paramétrique](#6-égaliseur-paramétrique)
7. [Basses](#7-basses)
8. [Espace : 3D et crossfeed](#8-espace--3d-et-crossfeed)
9. [Volume : compensation physiologique, Volume+ et mode nuit](#9-volume--compensation-physiologique-volume-et-mode-nuit)
10. [Balance](#10-balance)
11. [Voix : dialogues et microphone](#11-voix--dialogues-et-microphone)
12. [Analyseur et protection auditive](#12-analyseur-et-protection-auditive)
13. [Automatisation : profils, mode par application, raccourcis et zone de notification](#13-automatisation)
14. [Personnaliser le panneau](#14-personnaliser-le-panneau)
15. [Thèmes et paramètres](#15-thèmes-et-paramètres)
16. [Dépannage](#16-dépannage)

---

## 1. Avant de commencer : Equalizer APO

Lamek EQ ne traite pas le son lui-même : il prépare la configuration d'**Equalizer APO**, un moteur gratuit qui
fonctionne à l'intérieur du système audio de Windows. C'est pourquoi il n'y a ni latence ni périphérique virtuel, et
votre son reste configuré même lorsque l'application est fermée.

1. Téléchargez et installez [Equalizer APO](https://sourceforge.net/projects/equalizerapo/).
2. Son **Configurator** s'ouvre à la fin. Cochez les sorties sur lesquelles vous voulez Lamek EQ (casque, enceintes…)
   et redémarrez.
   - Avec un casque **Bluetooth**, cochez les deux entrées s'il y en a deux (stéréo et mains libres).
   - Si vous ajoutez une autre sortie plus tard, rouvrez-le depuis Lamek EQ avec **Sélecteur de périphériques**.
3. Ouvrez Lamek EQ. Dans le cadre **Moteur audio** (en bas à gauche), cliquez sur **Connecter à Equalizer APO** et
   acceptez la demande d'administrateur. Elle n'est demandée qu'une seule fois.

Quand tout est prêt, le cadre indique **Connecté à Equalizer APO**.

## 2. La fenêtre

<img src="media/en/main-dark.png" alt="Fenêtre principale" width="900">

- **À gauche, sorties audio** : chaque sortie de Windows avec un résumé de son profil. **Par défaut** marque la sortie
  par défaut de Windows ; **Sans APO** signale qu'Equalizer APO n'y est pas activé (voir le [dépannage](#16-dépannage)).
  **Faites glisser** les sorties pour les ranger dans votre ordre (le menu de la zone de notification le suit),
  **double-cliquez** sur l'une d'elles pour en faire la sortie de Windows, et le **clic droit** propose la même chose
  dans un menu. **Trier** permet de les déplacer avec des flèches (⤒ en envoie une tout en haut) et de **masquer** avec
  l'œil celles que vous n'utilisez pas : elles quittent la liste, la zone de notification et le raccourci de sortie
  suivante. Cliquez sur **Terminé** à la fin ; « Masquées : N » vous ramène à ce mode.
- **En haut** : la sortie que vous modifiez, l'interrupteur **Effets activés** (tout le traitement de cette sortie d'un
  coup) et **Personnaliser le panneau**.
- **Profil** : chaque sortie peut avoir plusieurs profils nommés. **+ Nouveau** en crée un vide, **Dupliquer** copie le
  profil actuel pour essayer des variantes et **Supprimer** l'efface. Le profil sélectionné est celui que vous entendez.
  **Exporter…** l'enregistre dans un fichier `.lamekeq` (copie, autre PC ou partage) et **Importer…** l'ajoute à la
  sortie choisie.
- **Cartes** : chaque fonction est une carte. Tout s'applique immédiatement ; il n'y a pas de bouton d'enregistrement.
- **Aide** : le bouton **?** en haut ouvre ce guide dans l'application, avec sommaire et recherche. Chaque carte a aussi
  un petit **?** dans son coin qui ouvre directement l'explication de cette fonction.

## 3. Corriger votre casque

<img src="media/en/cards/Headphones-search-dark.png" alt="Recherche de casque" width="450">

Tapez la marque et le modèle dans **Votre casque** et choisissez un résultat. Il y a deux sources :

- **AutoEQ** : des corrections toutes prêtes issues de mesures en laboratoire, environ 8 800 modèles. L'option la plus
  rapide. La recherche ignore les majuscules et les espaces : « hd600 » trouve « HD 600 ».
- **squig.link** : plus de 40 000 mesures de testeurs, surtout des intras. Lamek EQ calcule une correction vers la
  **Courbe cible** que vous choisissez (Harman IE 2019, Super 22, 5128 diffuse field, Harman 2015). Il propose aussi :
  - La **Moyenne avec** les mesures d'autres testeurs du même modèle, pour moins dépendre d'un seul exemplaire.
  - **Corriger chaque oreille séparément**, avec les filtres et le niveau propres à chaque côté.

L'interrupteur de la correction l'active ou la désactive sans la perdre ; **Retirer** l'enlève du profil.

## 4. Lire les graphiques

<img src="media/en/cards/EqGraph-dark.png" alt="Réponse de l'égaliseur" width="900">

**Réponse de l'égaliseur** montre ce que fait votre EQ : la ligne continue est le total (correction, mode, basses et
bandes), la ligne pointillée la correction du casque seule.

<img src="media/en/cards/Measurement-dark.png" alt="Mesure et courbe cible" width="900">

**Mesure et courbe cible** montre votre casque sans retouche (en gris), là où il devrait arriver (en pointillés) et le
résultat avec votre EQ (couleur d'accent). En dessous figure l'écart moyen avant et après : plus il est bas, plus vous
êtes proche de la cible.

## 5. Modes sonores

<img src="media/en/cards/Mode-dark.png" alt="Modes sonores" width="900">

| Mode | À quoi il sert |
|---|---|
| **Fidélité** | Votre casque tel que la correction le laisse : sans renfort de basses, sans 3D, sans coloration. |
| **Musique** | Un peu plus de basses et d'air, et une scène douce façon enceintes. |
| **Cinéma** | 7.1 virtuel dans une salle, dialogues ancrés devant et plus clairs, basses de cinéma. |
| **Jeu** | 7.1 virtuel large et presque sec pour situer les sons, plus de présence pour les pas et les signaux. |
| **Voix** | Podcasts, appels et vidéos : sans grondement, voix en avant, sifflantes adoucies. |
| **Personnalisé** | Sans couche de mode : seulement vos propres réglages. |

Choisir un mode règle aussi les basses et la 3D, que vous pouvez ensuite ajuster librement.

<img src="media/en/gif/modes.gif" alt="Changement de mode" width="600">

## 6. Égaliseur paramétrique

<img src="media/en/cards/ParametricEq-dark.png" alt="Égaliseur paramétrique" width="450">

Vos propres bandes, par-dessus la correction : **+ Ajouter une bande**, puis choisissez le type (cloche, plateau grave
ou plateau aigu), la fréquence, le gain et le Q (la largeur : plus il est élevé, plus la bande est étroite). Chaque
bande a son propre interrupteur. Le préampli s'ajuste tout seul pour ne jamais saturer.

## 7. Basses

<table>
<tr>
<td><img src="media/en/cards/Bass-dark.png" alt="Renfort des basses"></td>
<td><img src="media/en/cards/VirtualBass-dark.png" alt="Basses psychoacoustiques"></td>
</tr>
</table>

- **Renfort des basses** : quantité (jusqu'à +15 dB) et fréquence de coupure (40–200 Hz). Avec **Dynamique**, il
  renforce moins quand le morceau a déjà beaucoup de basses : les titres maigres gagnent en impact et les plus chargés
  ne gonflent pas et ne distordent pas.
- **Basses psychoacoustiques** : ajoute des harmoniques des basses profondes. L'oreille les interprète comme la basse
  elle-même : le son paraît donc plus profond sans demander davantage au haut-parleur. Utile à faible volume.
  Commencez entre 30 et 60 %.

<img src="media/en/gif/bass.gif" alt="Le graphique suit le réglage des basses" width="600">

<img src="media/en/cards/Exciter-dark.png" alt="Brillance des aigus" width="450">

- **Brillance des aigus** : la même idée pour les aigus. Elle ajoute des harmoniques au-dessus de la fréquence
  **Aigus au-dessus de** (2–8 kHz) : plus d'air et de détail sans monter le souffle, comme le ferait un égaliseur.
  Surtout sensible avec un casque au son sombre ou à faible volume ; commencez à 30–40 %.

### Basses psychoacoustiques, en détail

**Ce qu'elles font.** Elles prennent les basses situées sous la fréquence **Basses sous** (80 Hz par défaut) et y
ajoutent leurs **harmoniques** : le double et le triple de leur fréquence. Une grosse caisse à 40 Hz gagne un peu de 80
et de 120 Hz.

**Pourquoi ça marche.** L'oreille n'a pas besoin d'entendre la fondamentale pour la percevoir : quand elle entend les
harmoniques, elle la « reconstruit » (l'effet de *fondamentale manquante*). Ainsi, un haut-parleur qui ne descend pas
jusqu'à 40 Hz peut quand même donner l'impression de ces 40 Hz.

**Quand on le remarque.**

- Beaucoup avec les haut-parleurs d'un ordinateur portable, de petits écouteurs ou un casque sans infra-basses : les
  basses qu'ils ne pouvaient pas reproduire apparaissent.
- Peu avec un casque qui a déjà de bonnes infra-basses (beaucoup d'intras et de casques fermés) : la vraie basse est
  déjà là, et les harmoniques n'ajoutent qu'un peu de présence et de grain. C'est volontairement subtil.
- Davantage à faible volume, car l'oreille perd d'abord les basses profondes.

**Pour l'entendre :** réglez l'intensité à 100 % et la fréquence vers 100–120 Hz, choisissez un morceau avec des
infra-basses (électro, hip-hop) à faible volume, puis activez et désactivez la carte. Ensuite, baissez à votre goût :
30 à 60 % suffisent généralement.

**Ce qu'elles ne font pas :** elles n'augmentent pas le niveau des basses comme le renfort des basses : elles ne
saturent donc pas et ne font pas distordre le haut-parleur. Les deux peuvent s'utiliser ensemble.

### Vibration (casques haptiques)

<table>
<tr>
<td><img src="media/en/cards/Haptic-dark.png" alt="Vibration"></td>
<td><img src="media/en/haptic-test-dark.png" alt="Test de vibration"></td>
</tr>
</table>

Certains casques, comme le Skullcandy Crusher, ont des moteurs haptiques qui **vibrent avec les basses profondes**.
Leur propre curseur reste actif ; Lamek EQ contrôle le signal qu'ils reçoivent.

- **Force** : l'intensité de la vibration. Seule la bande de basses qui produit la vibration est renforcée (jusqu'à
  environ +14 dB) ; le reste du son ne change pas.
- **Plage de vibration** (15–150 Hz) : sur le graphique, vous faites glisser le début, le **pic** et la fin. Ça vibre le
  plus au pic, et de moins en moins vers les bords ; en dehors de la plage, presque rien ne change. La courbe montre ce
  que Lamek EQ fait réellement. Au clavier : les flèches déplacent la poignée choisie (Maj pour de grands pas) et Tab
  en sélectionne une autre.
- **Vibration en plus** : pour une musique pauvre en basses profondes. Elle les crée une octave sous les basses
  présentes, pour que le casque vibre aussi avec elles.
- **Coups seulement** : à 0 %, chaque note de basse fait vibrer. Plus la valeur est haute, plus la vibration se limite
  aux coups (grosses caisses, tirs, explosions) et moins aux notes graves longues. Pratique pour les jeux et les films
  d'action.
- **Suivre le mode sonore** : vibration complète pour Cinéma, Jeu et Personnalisé, 70 % pour Musique, aucune pour Voix
  et Fidélité. Désactivez-le pour garder la même force partout.

**Test de vibration** : appuyez sur **Test de vibration…** sur la carte.

1. Réglez un volume normal et appuyez sur **Lancer la tonalité**. Pendant la lecture, Lamek EQ est en pause sur ce
   casque pour que l'égaliseur ne colore pas le test.
2. Déplacez la fréquence à la main, ou appuyez sur **Balayage 15–150 Hz** (30 s).
3. Chaque fois que ça vibre le plus fort, appuyez sur **Ça vibre ici !** ou sur la barre d'espace.
4. Le résultat indique la plage dans laquelle ça vibre et où ça vibre le plus : du repère le plus bas au plus haut,
   avec le pic à la médiane (au moins un tiers d'octave de chaque côté). **Utiliser …–… Hz** l'applique sur la carte
   et active la vibration.

## 8. Espace : 3D et crossfeed

<img src="media/en/cards/Surround-dark.png" alt="Espace" width="450">

Tout ce qui change **l'endroit où se place la musique** au casque se trouve sur la carte **Espace**. En haut, vous
choisissez une seule option, car elles s'excluent mutuellement :

- **Désactivé** : stéréo classique, la gauche dans l'oreille gauche et la droite dans l'oreille droite. Au casque, le
  son s'entend « dans la tête ».
- **Crossfeed** : chaque oreille entend un peu l'autre canal, légèrement retardé et sans aigus, comme avec des
  enceintes. Il n'ajoute pas de salle et laisse le centre inchangé. Moins fatigant avec les enregistrements très larges
  (vieux jazz et rock). **Intensité** règle la part qui passe d'un côté à l'autre.
- **3D** : des haut-parleurs virtuels devant vous, dans une salle. Le son sort de votre tête. Ses options sont réparties
  en trois groupes, dans cet ordre :

### Tête

La 3D a besoin de savoir comment le son venant de chaque direction arrive à vos oreilles (la **HRTF** : la façon dont
votre tête et vos oreilles filtrent un son selon l'endroit d'où il vient).

La tête se choisit dans un seul sélecteur : **Modèle · KU 100 · SOFA · HeSuVi**. Une seule source sert à la fois : en
choisir une autre remplace la précédente. En dessous, la carte indique celle qui est utilisée et n'affiche que le
panneau de celle choisie.

- **Modèle** : une tête sphérique calculée. Neutre et légère.
- **KU 100** : une tête artificielle **mesurée**, incluse avec l'application (SADIE II, Université d'York). Elle sonne
  en général de façon plus naturelle et place mieux le son devant. Les oreilles diffèrent : essayez les deux et gardez
  celle qui place le plus nettement les haut-parleurs devant vous et hors de votre tête.
- **SOFA** : une autre tête mesurée, issue de bases publiques (SADIE II, HUTUBS, ARI…) ou de votre propre mesure. Son
  panneau contient la liste des fichiers SOFA déjà importés et **Importer un SOFA…** pour en ajouter un autre. Un gros
  fichier peut prendre une minute la première fois ; Lamek EQ en garde une copie compacte qui se charge ensuite
  instantanément.
- **HeSuVi** : un fichier HRIR **HeSuVi** (un WAV de 7 ou 14 canaux). Ce n'est pas seulement une tête : il apporte tout
  un ensemble de haut-parleurs 7.1 **avec sa salle**, capturé depuis un autre virtualiseur, mesuré dans une vraie pièce
  ou mesuré sur votre propre tête (par exemple avec Impulcifer). Son panneau liste les fichiers HeSuVi importés et ceux
  d'un HeSuVi installé, avec **Importer HeSuVi…** pour en ajouter un autre, et une note rappelle que le fichier apporte
  ses propres haut-parleurs et sa salle : c'est pourquoi la largeur de scène et la salle de Lamek EQ sont masquées.
  Lamek EQ ne fournit aucun fichier HeSuVi (beaucoup sont des captures de produits commerciaux) : apportez les vôtres.
  Ils sont copiés dans le dossier des paramètres, vous pouvez donc supprimer l'original.

Choisir **SOFA** ou **HeSuVi** utilise le dernier fichier importé (pour HeSuVi, si vous n'en avez importé aucun, le
premier du HeSuVi installé) ; s'il n'y en a aucun, la boîte de dialogue de fichier s'ouvre, et l'annuler ne change
rien.

**Obtenir des fichiers HeSuVi, étape par étape :**

1. Téléchargez **HeSuVi** (gratuit) depuis [sourceforge.net/projects/hesuvi](https://sourceforge.net/projects/hesuvi/)
   et installez-le. Son installateur se contente de décompresser des fichiers dans le dossier d'Equalizer APO
   (`config\HeSuVi`).
2. **Vous n'avez pas besoin d'ouvrir HeSuVi.** Si vous l'ouvrez, n'activez pas sa virtualisation : elle s'ajouterait à
   celle de Lamek EQ et vous entendriez la 3D deux fois. Si Equalizer APO contient des réglages d'un autre programme,
   Lamek EQ le signale dans son panneau Equalizer APO.
3. Fermez et rouvrez Lamek EQ. Sous **Tête**, appuyez sur **HeSuVi** : la liste comprend les fichiers du HeSuVi
   installé ; choisissez-en un et il s'applique immédiatement. (Si vos fichiers sont ailleurs, utilisez
   **Importer HeSuVi…**.)
4. Essayez-en plusieurs : chaque fichier correspond à un virtualiseur ou à une salle différente. Avec **5.1** ou
   **7.1**, vous entendez tout son ensemble de haut-parleurs. Pour revenir en arrière, appuyez sur **Modèle** ou
   **KU 100**.

Pour revenir à une tête intégrée, choisissez **Modèle** ou **KU 100**. Vos fichiers SOFA et HeSuVi importés restent
dans leurs listes pour la prochaine fois.

### Haut-parleurs virtuels

- **Stéréo** n'utilise que les deux haut-parleurs avant.
- **5.1** ajoute un **centre** (voix) et deux **arrière** (ambiance), tirés de la stéréo elle-même.
- **7.1** sépare les arrière en paires **latérales** (±90°) et **arrière** (±145°) pour envelopper un peu plus.
- **Canal central** et **Canaux arrière** règlent le volume des voix et de l'ambiance.

La musique stéréo n'a que deux canaux : le 5.1 et le 7.1 les répartissent sur plus de haut-parleurs mais ne peuvent pas
inventer d'information, c'est pourquoi le 5.1 et le 7.1 ne diffèrent que légèrement ; mais le 7.1 ne coûte rien de
plus, donc Cinéma et Jeu l'utilisent par défaut (et un 7.1 choisi ailleurs est également conservé).

### Scène et salle

- **Largeur de la scène** ouvre ou resserre les haut-parleurs avant (de ±20° à ±45°).
- **Type de salle** : **Studio** (petite et sèche, haut-parleurs à 1,4 m), **Salon** (haut-parleurs à 1,8 m) ou
  **Cinéma** (grande, haut-parleurs à 4 m, réverbération longue).
- **Salle** règle la quantité de réflexions et de réverbération que vous entendez. Les réflexions ne portent pas de
  basses : le grave ne gonfle pas et ne s'amincit pas non plus.

Dans tous les cas, Lamek EQ compense le timbre (la 3D ajoute de l'espace sans changer l'équilibre entre basses et
aigus) et ajuste le niveau : le son est aussi fort avec l'effet que sans.

### 7.1 réel

Avec de la musique stéréo, le 5.1 et le 7.1 virtuels répartissent deux canaux sur plus de haut-parleurs. Mais beaucoup
de **jeux et de films** ont un son **5.1 ou 7.1 réel**, chaque effet sur son propre canal. Pour en profiter :

1. Installez **VB-CABLE** (gratuit, [vb-audio.com/Cable](https://vb-audio.com/Cable/)) et redémarrez. Il crée un
   haut-parleur virtuel appelé **CABLE Input**.
2. Passez-le en 7.1 : dans le panneau Son de Windows (**Ouvrir les paramètres de son** sur la carte), choisissez
   **CABLE Input** → **Configurer** → **7.1 Surround** → **Suivant** jusqu'à **Terminer**.
3. Sur la carte **Espace** de votre casque, en 3D, activez **7.1 réel avec ce casque**.

Lamek EQ fait de **CABLE Input** la sortie de Windows : les jeux voient un système 7.1 et envoient leurs 8 canaux.
Lamek EQ place chaque canal sur son haut-parleur virtuel, avec la tête et la salle choisies (un fichier HeSuVi aussi),
et l'envoie à votre casque, où votre égaliseur, vos basses, la vibration… s'appliquent toujours.

- Quand arrive de la stéréo (musique), vous entendez la 3D habituelle avec votre 5.1 ou 7.1 virtuel ; quand arrive du
  vrai surround, elle bascule toute seule. L'état de la carte indique ce qui arrive.
- Le volume de Windows (touches, zone de notification) fonctionne toujours : Lamek EQ le transmet à votre casque,
  donc le son est aussi fort que sans le 7.1 réel et la compensation physiologique continue d'agir.
- Cela ajoute environ 80 ms de délai : imperceptible dans les films et correct pour la plupart des jeux.
- **Lamek EQ doit être ouvert.** En le désactivant ou en fermant l'app, la sortie de Windows revient au casque ; si
  l'app s'arrêtait brutalement, la rouvrir corrige tout. Choisir une autre sortie à la main désactive le 7.1 réel.

Tant que le 7.1 réel joue sur le casque que vous réglez, la carte masque ce qui ne compte pas : le choix **Désactivé /
Crossfeed / 3D** et le crossfeed disparaissent, et une note explique que le pont fait toujours la 3D avec la tête, la
largeur et la salle ci-dessous. **Haut-parleurs virtuels** reste affiché, avec une note : avec le 7.1 réel, il ne
s'applique qu'au son stéréo qui arrive par le câble (musique) ; les jeux et films en 7.1 utilisent leurs vrais canaux.

## 9. Volume : compensation physiologique, Volume+ et mode nuit

<table>
<tr>
<td><img src="media/en/cards/Loudness-dark.png" alt="Compensation physiologique"></td>
<td><img src="media/en/cards/Boost-dark.png" alt="Volume+"></td>
<td><img src="media/en/cards/Night-dark.png" alt="Mode nuit"></td>
</tr>
</table>

- **Compensation physiologique** : à faible volume, l'oreille entend moins les basses et les aigus. Lamek EQ suit le
  volume de Windows et les conserve. **Neutre au volume Windows de** indique le volume auquel rien ne change (votre
  volume habituel) ; **Utiliser le volume actuel** le reprend du volume que vous avez maintenant.
- **Volume+** : jusqu'à +12 dB au-delà des 100 % de Windows, avec un limiteur pour ne jamais distordre.
- **Mode nuit** : égalise le volume. Explosions moins fortes, dialogues plus forts : pour les films tard le soir.

## 10. Balance

<img src="media/en/cards/Balance-dark.png" alt="Balance" width="450">

Pour un casque dont un côté est plus fort que l'autre, ou si vos oreilles n'entendent pas de la même façon. Elle baisse
l'autre côté et ne monte jamais rien : elle ne peut donc pas saturer.

## 11. Voix : dialogues et microphone

<table>
<tr>
<td><img src="media/en/cards/Dialogue-dark.png" alt="Clarté des dialogues"></td>
<td><img src="media/en/cards/Microphone-dark.png" alt="Microphone"></td>
</tr>
</table>

- **Clarté des dialogues** : dans les films et les séries, les dialogues sont au centre. Cette carte relève la bande de
  la voix au centre et l'abaisse un peu dans l'ambiance. Relever le centre resserre aussi un peu l'image stéréo dans
  cette bande : le maximum reste donc modéré. Elle se combine bien avec le **Mode nuit**.
- **Microphone** : traite votre micro pour tous les programmes qui enregistrent depuis celui-ci (Discord, Teams, OBS…).
  1. Choisissez le microphone et activez la carte.
  2. Si elle signale qu'Equalizer APO n'est pas activé sur ce micro, cliquez sur **Ouvrir le sélecteur**, cochez le
     micro dans l'onglet des périphériques de capture et redémarrez.
  3. Réglez :
     - **Coupe-bas** : supprime les grondements, les chocs sur le bureau et les plosives.
     - **Clarté de la voix** : un son moins « en boîte », plus de présence.
     - **Porte de bruit** : coupe le bruit de fond entre les mots ; montez-la si l'on entend le ventilateur ou le
       clavier.
     - **Gain** : pour les micros faibles. Un limiteur l'empêche de saturer.

## 12. Analyseur et protection auditive

<img src="media/en/cards/Analyzer-dark.png" alt="Analyseur de spectre" width="900">

**Analyseur de spectre** : montre ce que la sortie par défaut joue en ce moment, en bandes de 1/6 d'octave, avec un
repère des crêtes récentes. Il n'écoute que lorsque la fenêtre est ouverte et n'ajoute rien au son.

<img src="media/en/cards/Hearing-dark.png" alt="Protection auditive" width="450">

**Protection auditive** : estime le niveau auquel vous écoutez et le cumule sur la semaine, selon les recommandations
de l'OMS pour une écoute sûre : 80 dB(A) pendant 40 heures par semaine correspondent à 100 % ; chaque tranche de 3 dB
en plus divise le temps par deux.

- **Votre casque à 100 % du volume** : le niveau qu'il atteint avec un signal à pleine échelle. Si vous ne le
  connaissez pas, laissez 100 dB ; les tests avec mesures l'indiquent souvent (ou la sensibilité en dB/mW). Plus la
  valeur est proche de la réalité, meilleure est l'estimation.
- **M'avertir à 100 %** affiche une notification près de l'horloge, une fois par jour au maximum.
- Elle fonctionne en arrière-plan, même fenêtre fermée. Si vous n'en voulez pas, désactivez-la. Seuls les niveaux
  quotidiens sont gardés, jamais l'audio ; **Effacer l'historique** les supprime.

C'est une **estimation**, pas une mesure médicale : un moyen de remarquer quand vous écoutez trop fort ou trop
longtemps.

## 13. Automatisation

- **Profils par périphérique** : chaque sortie mémorise son profil. Passez du casque aux enceintes et chacun sonne avec
  ses propres réglages, **même avec Lamek EQ fermé**.

<table>
<tr>
<td><img src="media/en/cards/AutoSwitch-dark.png" alt="Mode automatique par application"></td>
<td><img src="media/en/cards/Hotkeys-dark.png" alt="Raccourcis clavier"></td>
</tr>
</table>

- **Mode automatique par application** : ajoutez des règles programme → mode, p. ex. `cs2` → Jeu ou `spotify` → Musique.
  - Le programme au premier plan l'emporte ; sinon, celui qui joue du son.
  - Quand il se ferme, votre mode précédent revient.
  - Si vous changez de mode à la main, votre choix est respecté.
- **Raccourcis clavier** : fonctionnent partout, même fenêtre fermée.
  - Par défaut : Ctrl+Alt+E (effets), M (mode), P (profil) et O (sortie).
  - Pour en changer un, cliquez dans sa case et tapez la combinaison.
- **Zone de notification** (près de l'horloge), clic droit pour :
  - changer la sortie par défaut de Windows ;
  - changer de profil ;
  - changer de mode d'écoute ;
  - activer ou désactiver les effets ;
  - couper le son d'une application qui joue.

  Dans **Paramètres → Menu de la zone de notification**, vous choisissez les sections affichées (Ouvrir, Paramètres et
  Quitter sont toujours là) et, avec **Compact**, chaque liste devient un sous-menu qui affiche déjà le choix actuel
  (« Profil · Jeux › »).
- **Mélangeur** (carte) : volume et coupure du son pour chaque programme qui joue sur la sortie par défaut, avec son
  icône. C'est le même volume par application que dans le mélangeur de Windows, à portée de main dans Lamek EQ.

## 14. Personnaliser le panneau

<img src="media/en/gif/customize.gif" alt="Personnaliser le panneau" width="700">

Cliquez sur **Personnaliser le panneau**. Chaque carte affiche des flèches pour la déplacer, un bouton pour passer de
pleine largeur à demi-colonne, et un autre pour la masquer. **Rétablir la disposition** restaure l'ordre d'origine et
**Terminé** met fin à la personnalisation.

Les deux icônes à côté de **Personnaliser le panneau** changent la vue : **cartes** (libres, côte à côte) ou **liste**.
La liste affiche les quatre groupes, un par ligne, avec le nom des cartes qu'ils contiennent : **Personnalisation**
(mode, égaliseur, graves, aigus, loudness…), **Extras** (spectre, protection auditive, micro, mélangeur,
automatisation), **Fidélité** (votre casque et sa mesure) et **Effets** (vibration et espace 3D). Cliquez sur un groupe
pour l'ouvrir : vous ne voyez que ses cartes, en pleine largeur et dans votre ordre ; **← Groupes** revient à la liste.
Quand vous passez à la liste ou démarrez l'application, les groupes commencent toujours repliés : Lamek EQ ne retient
que la vue choisie. Un groupe dont toutes les cartes sont masquées n'apparaît pas.

## 15. Thèmes et paramètres

<img src="media/en/settings-dark.png" alt="Paramètres" width="420">

La roue dentée à côté du nom de l'application ouvre **Paramètres** :

- **Langue** : anglais, espagnol, français, allemand, italien ou portugais (Brésil).
- **Thème** :
  - **Comme Windows** (par défaut) : clair si Windows est en mode clair et noir pur (OLED) s'il est en sombre, même
    s'il change pendant que l'application est ouverte.
  - **Sombre** ou **Clair**.
  - **Noir pur (OLED)** : économise de l'énergie et évite la lueur sur les écrans OLED.
- **Couleur d'accent** : sept couleurs ou la **Couleur d'accent de Windows** (le cercle avec l'icône d'écran).
- Démarrer avec Windows, et garder Lamek EQ près de l'horloge quand la fenêtre est fermée.

<img src="media/en/themes.png" alt="Thèmes" width="900">

**Mises à jour.** Lamek EQ demande à GitHub au démarrage et toutes les 12 heures s'il existe une nouvelle version (rien
de vous n'est envoyé ; désactivable dans **Paramètres → Mises à jour**, où se trouve aussi **Rechercher**). Si c'est le
cas, un avis apparaît en haut du panneau : **Mettre à jour** télécharge le programme d'installation, vérifie que c'est
exactement celui publié, demande l'autorisation à Windows, l'installe avec vos mêmes options et Lamek EQ se rouvre. Vos
profils et réglages ne sont pas touchés. **Plus tard** cesse d'avertir pour cette version. Avec la version ZIP (non
installée), le bouton est **Télécharger** et ouvre la page de la version.

### Assistant de démarrage et visite guidée

La première fois que vous ouvrez Lamek EQ après l'avoir installé (sans paramètres enregistrés), l'**assistant de
démarrage** s'ouvre. Si vous mettez à jour depuis une version antérieure, il n'apparaît pas tout seul, mais vous pouvez
l'ouvrir quand vous voulez.

1. **Bonjour, je suis Lamek.** Lamek se présente ; appuyez sur **Commencer**.
2. **Votre équipement** : il vérifie ce qu'il faut pour que le son soit entendu, chaque point avec son bouton pour le
   corriger :
   - **Equalizer APO** installé (**Télécharger Equalizer APO**).
   - **Connexion avec Lamek EQ** (**Connecter à Equalizer APO** ; une seule fois, Windows demande l'autorisation).
   - **Sortie en cours de lecture** : Equalizer APO doit y être activé (**Ouvrir le sélecteur**, cochez-la et
     redémarrez).
   - **Format stéréo** : le crossfeed et la 3D ne fonctionnent qu'en stéréo (**Ouvrir les paramètres de son**).
   - **Plugin Lamek EQ DSP** : sans lui, les basses dynamiques, Volume+, le mode nuit et la vibration restent sans
     effet.

   **Vérifier à nouveau** relance la vérification. Vous pouvez **Continuer** même s'il manque quelque chose.
3. **Quel type d'utilisateur êtes-vous ?**
   - **Je sais ce que je fais** : vous cochez **ce que vous utilisez** (casque, IEM, casque vibrant, enceintes), **ce
     qui vous intéresse** (correction du casque, égaliseur et tonalité, espace, microphone, protection auditive, outils)
     et la **disposition** (cartes ou liste par groupes). **Appliquer** ne laisse visibles que les cartes
     correspondantes et affiche un résumé de ce que vous aurez, groupe par groupe, et où le changer. De là, **Terminer**
     ou **Faire la visite**.
   - **Guidez-moi** : vous choisissez l'usage principal (**Musique**, **Jeux**, **Films et séries**, **Voix et
     appels** ou **Un peu de tout**), ce qui est branché et, si vous voulez, le modèle de votre casque. Lamek EQ règle
     le mode sonore correspondant (Musique, Jeu, Cinéma, Voix ou Fidélité) sur la sortie en cours de lecture, laisse un
     panneau réduit à l'essentiel et cherche votre modèle dans AutoEQ : choisissez le résultat sur la carte **Votre
     casque**. Il propose ensuite la visite (**Faire la visite** ou **Pas maintenant**).

La **visite guidée** assombrit la fenêtre sauf la partie expliquée et la parcourt étape par étape : l'en-tête de la
barre latérale (nom, aide, paramètres), vos sorties, le moteur (Equalizer APO), les profils, **Effets activés**, les
cartes, **Personnaliser le panneau** et l'icône de la zone de notification. Utilisez **Suivant**, **Retour** ou
**Passer la visite** ; Échap la quitte et les flèches avancent ou reculent.

Vos choix ne fixent que le point de départ : les cartes masquées restent dans **Personnaliser le panneau** et tout se
change ensuite. Fermer l'assistant ou appuyer sur **Passer l'assistant** compte comme terminé, et il ne revient plus
tout seul. Pour le relancer : **Paramètres → Assistant de démarrage → Ouvrir l'assistant**.

## 16. Dépannage

**Je n'entends aucun changement.**
- Vérifiez que la sortie n'a pas le badge **Sans APO**. Si elle l'a, cliquez sur **Sélecteur de périphériques**, cochez
  cette sortie et redémarrez.
- Vérifiez que **Effets activés** est allumé et que le profil n'est pas vide. Le mode **Fidélité** sans correction ne
  change rien, volontairement.

**Mon casque Bluetooth n'a pas d'effets.**
Dans le Configurator d'Equalizer APO, cochez les deux entrées du périphérique (stéréo et mains libres) et redémarrez.

**« Le plugin Lamek EQ DSP n'est pas à côté de l'application ».**
Volume+, le mode nuit, les basses dynamiques et psychoacoustiques, la brillance des aigus et le microphone utilisent un
petit plugin fourni avec l'application (`LamekEQDsp.dll`). S'il manque, copiez à nouveau tout le dossier de
l'application.

**La fenêtre est vide.**
Lamek EQ dessine déjà en mode logiciel pour éviter cela. Si cela arrive quand même, signalez-le en indiquant le modèle
de votre carte graphique.

**Tout désinstaller.**
Supprimez le dossier `config\LamekEQ` dans le dossier d'Equalizer APO et la ligne `Include:` que Lamek EQ a ajoutée à
la fin de `config\config.txt`. Vos paramètres se trouvent dans `%APPDATA%\LamekEQ`.

**Espace (crossfeed ou 3D) ne change rien.**
Regardez l'avis orange de la carte Espace : il indique si la sortie est en 5.1/7.1 (Espace n'agit qu'en stéréo), si elle
n'a pas Equalizer APO, si les effets du profil sont désactivés ou si vous réglez une sortie qui n'est pas celle qui joue.
S'il n'y a pas d'avis et que rien ne s'entend, créez un rapport dans **Paramètres → Rapport de diagnostic** et joignez-le
à votre question : il est enregistré sur le bureau et copié dans le presse-papiers, avec votre dossier utilisateur
masqué. Les détails sont dans la [référence technique](technical.fr.md).
