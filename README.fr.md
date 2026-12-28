<p align="center"><img src="docs/fr/banner.webp" alt="Klaybou : tes sessions Claude Code, sans quitter ton jeu" width="100%"></p>

<p align="center">
Un petit overlay qui montre où en sont tes sessions Claude Code pendant que tu joues ou que tu fais autre chose.<br>
Tu vois qui travaille, qui a fini et qui a besoin de toi, et tu réponds à la voix ou par écrit.
</p>

<p align="center">
<b>Windows · macOS · Linux</b><br>
<a href="https://klaybou.wh-web.fr/"><b>Site web</b></a> · <a href="#installation">Installation</a> · <a href="#ce-que-tu-peux-faire">Ce que tu peux faire</a> · <a href="#à-ton-goût">À ton goût</a> · <a href="#tout-ce-quil-fait">Tout ce qu'il fait</a> · <a href="#vie-privée">Vie privée</a> · <a href="README.md">English</a>
</p>

<p align="center">
<a href="https://github.com/PerzivalFr/klaybou/releases/latest/download/Klaybou.exe"><b>Télécharger pour Windows</b></a> ·
<a href="https://github.com/PerzivalFr/klaybou/releases/latest/download/Klaybou-macos-arm64.zip"><b>Mac (puce Apple)</b></a> ·
<a href="https://github.com/PerzivalFr/klaybou/releases/latest/download/Klaybou-macos-x64.zip"><b>Mac (Intel)</b></a> ·
<a href="https://github.com/PerzivalFr/klaybou/releases/latest/download/Klaybou-linux-x64.tar.gz"><b>Linux</b></a> ·
<a href="https://github.com/PerzivalFr/klaybou/releases/latest/download/Klaybou-linux-arm64.tar.gz"><b>Linux (ARM)</b></a>
</p>

<p align="center"><img src="docs/fr/demo.webp" alt="Une tâche se termine, une autre session pose une question, et tu lui réponds à la voix" width="100%"></p>

> Fait par un utilisateur de Claude Code qui voulait suivre ses sessions sans quitter son jeu. Projet indépendant : il n'est ni créé, ni approuvé, ni pris en charge par Anthropic. « Claude » et « Claude Code » appartiennent à Anthropic.

## Ce que tu peux faire

<table>
<tr>
<td width="50%" valign="top"><img src="docs/fr/ask.webp" alt="Une question de Claude avec ses propositions"><br><b>Répondre à Claude en un clic</b><br>La question s'ouvre par-dessus ton jeu, en entier, avec ses propositions. Clique, ou passe la question : la suivante arrive, et Claude se remet au travail.</td>
<td width="50%" valign="top"><img src="docs/fr/list.webp" alt="Voir toutes tes sessions"><br><b>Voir toutes tes sessions</b><br>Clique sur le compteur : qui travaille, depuis quand, et ce que chacune a consommé aujourd'hui, en tokens et en euros.</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/fr/call.webp" alt="Répondre à la voix"><br><b>Répondre à la voix</b><br>Appelle n'importe quelle session. Dis « c'est bon », ou ne parle plus pendant 30 secondes, et ça raccroche.</td>
<td width="50%" valign="top"><img src="docs/fr/write.webp" alt="Ou par écrit"><br><b>Ou par écrit</b><br>Envoie un message depuis l'overlay et lis la réponse au même endroit.</td>
</tr>
</table>

Appeler et écrire ne marche que sous Windows pour l'instant : voir [ce qui marche, et où](#ce-qui-marche-et-où).

### Autoriser ou refuser

Claude demande ton accord pour lancer une commande ou modifier un fichier ? Tu lis exactement ce qu'il veut faire, et tu réponds d'un clic. Si une demande ne peut pas être montrée en entier ou reconnue à coup sûr dans l'app Claude, Klaybou n'y touche pas et te propose d'ouvrir la session.

<p align="center"><img src="docs/fr/permit.webp" alt="Une demande d'autorisation, avec la commande en entier et les boutons Autoriser une fois et Refuser" width="80%"></p>

### Voir le résultat sans changer de fenêtre

Demande une image du résultat ou le code, et ça s'ouvre sur place. Dis « l'image est bonne » pour la fermer et continuer à parler.

<p align="center"><img src="docs/fr/picture.webp" alt="Une image partagée par Claude pendant un appel" width="100%"></p>

| Pendant un appel, dis | Ce qui se passe |
|---|---|
| « Tu en es où ? » | Claude te raconte ce qu'il a fait et ce qu'il lui reste |
| « Montre-moi une image du résultat » | Elle s'ouvre en grand dans Klaybou |
| « Montre-moi le code » | Tu le lis sans quitter ton jeu |
| « C'est bon, vas-y, push » | Claude s'en occupe : dans un appel, tu lui demandes tout ce que tu veux |
| « L'image est bonne » | Ça ferme l'image, et l'appel continue |
| « C'est bon » | Ça raccroche |
| Plus rien pendant 30 secondes | Ça raccroche tout seul, après un compte à rebours de 10 secondes |

Ces phrases, et d'autres, sont dans le guide intégré qui s'ouvre au premier lancement.

## Compte tes tokens, monte en niveau

Une fenêtre additionne les 7 derniers jours, les 30 derniers ou tout depuis ta première session, et classe les sessions et les modèles les plus gourmands, avec la liste complète en un clic. Elle indique aussi ce que ça coûterait au prix public de l'API Claude, en euros ou en dollars. Avec un abonnement, ce n'est pas ce que tu paies, et tu peux le masquer.

<p align="center"><img src="docs/fr/tokens.webp" alt="La fenêtre des tokens, avec les totaux, un graphique et les sessions les plus gourmandes" width="80%"></p>

Un clic sur « Tout voir » ouvre la liste complète, avec le prix de chaque session ou de chaque modèle.

<p align="center"><img src="docs/fr/ranking.webp" alt="La liste complète des sessions avec leurs tokens et leur prix" width="80%"></p>

Envie de frimer ? **Partager** fait une image ou un GIF animé avec la période de ton choix, ton trophée et ce que ça aurait coûté, prêt à coller. Le nom de tes sessions n'apparaît pas dessus.

<p align="center"><img src="docs/fr/share.webp" alt="Image à partager : total de tokens, graphique et trophée du Roi des tokens" width="70%"></p>

Plus tu en utilises, plus Klaybou va loin : trente niveaux, chacun avec son personnage. En voici dix.

<p align="center"><img src="docs/fr/levels.webp" alt="Dix des trente niveaux, de la petite pousse au dieu des tokens" width="100%"></p>

## À ton goût

Un nom, 25 couleurs ou la tienne, et 62 accessoires à combiner : tête, visage, corps, dos et main. Pas envie de choisir ? Prends une des 18 tenues complètes, ou laisse faire le hasard.

<p align="center"><img src="docs/looks.webp" alt="Douze Klaybou avec des couleurs et des accessoires différents" width="100%"></p>

<details>
<summary>Voir les 59 accessoires</summary>

<p align="center"><img src="docs/fr/shelf.webp" alt="Les 59 accessoires, rangés par tête, visage, corps, dos et main" width="100%"></p>

</details>

<table>
<tr>
<td width="50%" valign="top"><img src="docs/fr/character.webp" alt="Couleur et style"><br><b>Couleur et style</b><br>Choisis une couleur, ou mélange la tienne.</td>
<td width="50%" valign="top"><img src="docs/fr/accessories.webp" alt="Accessoires"><br><b>Accessoires et tenues</b><br>Une bouée canard, un jetpack, un sabre laser, un casque VR et plein d'autres. En tenue de Tarzan, il se balance même à une liane.</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/fr/display.webp" alt="Thème, taille et position"><br><b>Thème, taille et position</b><br>Noir ou blanc, sur n'importe quel bord de l'écran ou sur la barre des tâches, en 11 langues.</td>
<td width="50%" valign="top"><img src="docs/fr/light.webp" alt="Mode léger"><br><b>Mode léger</b><br>Une mascotte 2D, presque sans animation, pour tout laisser à ton jeu.</td>
</tr>
</table>

### Ou en liberté

Pose la mascotte où tu veux sur l'écran, ses cartes s'ouvrent à côté d'elle.

<p align="center"><img src="docs/fr/free.webp" alt="La mascotte seule sur l'écran, avec une carte à côté d'elle" width="80%"></p>

## Une mascotte qui a sa vie

Elle travaille quand Claude travaille, fait la sieste quand il ne se passe rien, danse quand il y a de la musique et fête chaque tâche finie.

<p align="center"><img src="docs/fr/moments.webp" alt="Klaybou qui travaille, dort, danse, soulève des haltères et plus encore" width="100%"></p>

## Tout ce qu'il fait

**Suivre tes sessions**

- Le compteur montre qui t'attend, qui travaille et qui a fini, sur le bord de l'écran, sur la barre des tâches ou à côté de la mascotte.
- La liste donne l'état de chaque session, depuis quand, ses tokens du jour et leur coût. Elle se replie toute seule après 15 secondes sans y toucher.
- Une carte s'ouvre quelques secondes quand une tâche se termine.

**Répondre sans quitter ton jeu**

- Les questions de Claude s'affichent en entier avec leurs propositions, à choix unique ou multiple, et s'enchaînent s'il y en a plusieurs. Tu peux en passer une, ou revenir sur une réponse avant l'envoi.
- Les demandes d'autorisation montrent la commande ou la modification en entier, avec les lignes ajoutées en vert et les lignes supprimées en rouge : tu l'autorises une fois, ou tu la refuses. Klaybou ne décide jamais à ta place.
- Appels vocaux, avec le micro de ton choix. Ils raccrochent quand tu dis « c'est bon » ou après 30 secondes de silence, mais pas si tu enchaînes avec une demande.
- En option, Klaybou t'appelle à la fin d'une tâche, avec ou sans sonnerie. Tu décroches ou pas ; dis « alors ? », et Claude te raconte ce qu'il a fait.
- Messages écrits, avec la réponse au même endroit.
- Des touches de ton clavier, au choix, pour parler ou raccrocher, ouvrir la liste, refuser un appel ou fermer une carte, même en plein jeu.
- Images et code partagés par Claude, affichés en grand.

**Suivre tes tokens**

- Total sur 7 jours, 30 jours ou depuis le début, avec un graphique par jour ou par mois.
- Classement des sessions et des modèles, avec la liste complète et le prix de chacun.
- Coût estimé en euros ou en dollars, que tu peux masquer.
- Trente niveaux, chacun avec son personnage animé.
- Une image ou un GIF animé à partager.

**Le mettre à ton goût**

- 62 accessoires sur cinq emplacements, 18 tenues complètes, un tirage au hasard, 25 couleurs ou la tienne.
- Thème noir ou blanc, trois tailles, huit positions ou en liberté sur l'écran.
- Mode 2D léger, danse avec la musique, mode Sigma.
- Lancement avec l'ordinateur, avec Claude, ou seulement à la main.
- Onze langues et un guide intégré.
- Une annonce quand une nouvelle version est sortie, que tu peux couper, et un bouton dans les paramètres pour vérifier toi-même.

## Ce qui marche, et où

| | Windows | macOS et Linux |
|---|---|---|
| Sessions, tokens, mascotte, positions, personnalisation | Oui | Oui |
| Ouvrir une session dans Claude | Oui | Oui |
| Voir les questions et les demandes d'autorisation de Claude | Oui | Oui |
| Répondre à une question, autoriser ou refuser une demande | Oui | Linux : avec [l'accessibilité](#linux). macOS : pas encore |
| Appels, choix du micro, messages, images et code partagés | Oui | Pas encore |
| Raccourcis clavier | Oui | Linux : sous KDE, pour la liste et la carte. macOS : pas encore |
| Danser avec la musique | Oui | Linux : oui, navigateurs compris. macOS : Spotify et Musique |

La version macOS et Linux est récente. Elle démarre et passe ses tests automatiques sur de vraies machines macOS et Linux, mais personne ne l'a encore utilisée au quotidien : les retours sont les bienvenus.

## Installation

### Windows

Il faut Windows 10 (1809 ou plus récent) ou Windows 11, et l'app de bureau Claude avec tes sessions dans l'onglet Code.

1. Télécharge [Klaybou.exe](https://github.com/PerzivalFr/klaybou/releases/latest/download/Klaybou.exe).
2. Ouvre-le, choisis quand il doit se lancer, puis clique sur **Installer**. Pas besoin des droits d'administrateur. **Juste l'essayer** le lance sans rien installer.

<p align="center"><img src="docs/fr/install.webp" alt="La fenêtre d'installation, avec le choix du lancement" width="70%"></p>

Le programme n'est pas signé : Windows peut afficher un avertissement la première fois.

### macOS 14 ou plus récent

1. Télécharge et décompresse [Klaybou-macos-arm64.zip](https://github.com/PerzivalFr/klaybou/releases/latest/download/Klaybou-macos-arm64.zip) (puce Apple) ou [Klaybou-macos-x64.zip](https://github.com/PerzivalFr/klaybou/releases/latest/download/Klaybou-macos-x64.zip) (Intel), et place `Klaybou.app` dans Applications.
2. L'app n'est pas validée par Apple, donc macOS la bloque la première fois. Va dans **Réglages Système > Confidentialité et sécurité**, puis choisis **Ouvrir quand même**.

### Linux

Télécharge [Klaybou-linux-x64.tar.gz](https://github.com/PerzivalFr/klaybou/releases/latest/download/Klaybou-linux-x64.tar.gz), ou [Klaybou-linux-arm64.tar.gz](https://github.com/PerzivalFr/klaybou/releases/latest/download/Klaybou-linux-arm64.tar.gz) pour ARM, puis :

```sh
tar xzf Klaybou-linux-x64.tar.gz
./klaybou/install.sh
```

Les fenêtres sont placées avec X11 : sous Wayland, il faut XWayland.

Pour répondre aux questions et aux demandes d'autorisation de Claude depuis Klaybou, quitte l'app Claude et lance-la avec l'accessibilité :

```sh
env ACCESSIBILITY_ENABLED=1 claude-desktop --force-renderer-accessibility
```

Klaybou presse alors les boutons à ta place, comme un lecteur d'écran. Il n'autorise ou ne refuse que sur une carte qui montre la commande que tu as lue. Avec l'accessibilité, les autres programmes de ta session peuvent aussi lire et presser les boutons de Claude.

### Ensuite

Fais un clic droit sur la mascotte, ou sur son icône orange près de l'horloge ou dans la barre des menus, pour la personnaliser. Cette icône permet aussi de quitter, et de désinstaller sous Windows.

### Mettre à jour

Tes réglages et ton Klaybou personnalisé sont gardés. Pas besoin de désinstaller l'ancienne version.

- **Windows** : ouvre le nouveau `Klaybou.exe` et accepte de remplacer l'ancien.
- **macOS** : quitte Klaybou, puis remplace `Klaybou.app` dans Applications.
- **Linux** : relance `install.sh`, puis ouvre Klaybou.

## Bon à savoir

Sous Windows :

- **Il clique dans l'app Claude à ta place.** Il n'existe pas d'API publique pour ça : une mise à jour de l'app peut casser les appels et les messages, le temps que l'overlay soit adapté.
- Un jeu en plein écran exclusif le cache. Utilise le mode fenêtré ou sans bordure.

<details>
<summary>Les appels, les langues et les limites connues</summary>

- Si tu choisis un micro, Klaybou le règle aussi pour l'app Claude dans le mélangeur de volume de Windows. Reprends « Celui de Windows » pour l'annuler.
- Pendant un appel ou un envoi, la fenêtre Claude est déplacée hors de l'écran, puis remise à sa place.
- L'interface suit la langue de ton ordinateur, ou celle que tu choisis : français, anglais, allemand, espagnol, italien, portugais, indonésien, hindi, japonais, coréen ou chinois. Les textes sont dans `lang` : les corrections de personnes dont c'est la langue sont les bienvenues. L'overlay cherche les boutons de l'app Claude dans toutes les langues qu'elle propose.
- « C'est bon » et « raccroche » marchent en français, anglais, allemand, espagnol, italien, portugais, indonésien, hindi, japonais, coréen et chinois. Klaybou les lit dans la transcription de l'appel que Claude Code enregistre. Quand Claude travaille, elle peut arriver en retard ; le français et l'anglais passent aussi par la reconnaissance vocale de Windows, immédiate. Dans tous les cas, l'appel se coupe après 30 secondes de silence.
- Le coût en euros ou en dollars utilise les prix publics de l'API et un taux de change fixes, ceux de décembre 2026, pour que Klaybou n'ait pas à aller les chercher sur internet. Depuis le début, c'est une estimation.

Testé sur Windows 11, avec un seul écran à 100 % et l'app Claude en français. Les écrans multiples, les autres tailles d'affichage et les autres langues sont prévus dans le code, mais pas encore essayés sur une vraie machine.

</details>

## Vie privée

Klaybou n'envoie tes sessions, tes messages et tes réglages à personne. Sa seule connexion : une fois par jour, et quand tu cliques sur « Vérifier les mises à jour », il demande à GitHub si une nouvelle version est sortie, sans rien envoyer sur toi (GitHub voit ton adresse IP, comme n'importe quel site). Tu peux couper la vérification automatique dans **Comportement**.

Il lit les fichiers de session que Claude Code garde dans `~/.claude`, y compris la transcription de tes appels vocaux, et demande à Windows si de la musique est en cours. Pendant un appel, la reconnaissance vocale de Windows écoute en local les phrases ci-dessus.

Les réglages et un petit journal sont dans `%LOCALAPPDATA%\Klaybou` sous Windows, `~/Library/Application Support/Klaybou` sous macOS et `~/.config/klaybou` sous Linux. Le journal contient les heures et les étapes des appels, pas ce que tu dis ou écris. Le compte des tokens y est aussi gardé, avec le titre de tes sessions, pour ne les lire en entier qu'une seule fois.

## Compiler

<details>
<summary>Le compiler toi-même</summary>

**Windows** : rien à installer, le compilateur C# fourni avec Windows suffit.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

**macOS et Linux** : les paquets se construisent depuis n'importe quel système avec le SDK .NET 10 et Python 3. L'app macOS se construit sur un Mac, nécessaire pour la signer.

```sh
python cross/package.py dotnet dist
```

L'essentiel du code de `src` est commun. `src/Ui.cs` (WPF) et `cross/Ui.cs` ([Avalonia](https://avaloniaui.net)) contiennent ce qui diffère.

`Klaybou.exe --demo --home .` lance une courte démo avec des sessions inventées.

La mascotte est modelée et animée par `art/claude3d.py` et `art/scenes.py` (les niveaux de tokens) dans [Blender](https://www.blender.org) 5, et `art/pack.py` transforme les images en planches dans `art/sprites`. Tu n'en as besoin que pour modifier le personnage.

</details>

## Licence

[MIT](LICENSE) : utilise-le, modifie-le et partage-le librement, tant que tu gardes le texte de la licence. Il est fourni sans aucune garantie.

Les versions macOS et Linux contiennent .NET, Avalonia, SkiaSharp et HarfBuzz : leurs licences sont dans [THIRD-PARTY-NOTICES.txt](cross/THIRD-PARTY-NOTICES.txt).
