using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Klaybou
{
    public static class Say
    {
        public static readonly KeyValuePair<string, string>[] Languages = new[] { "fr|Français", "en|English", "de|Deutsch", "es|Español", "it|Italiano", "pt|Português", "id|Indonesia", "hi|हिन्दी", "ja|日本語", "ko|한국어", "zh|中文" }
            .Select(l => l.Split('|')).Select(l => new KeyValuePair<string, string>(l[0], l[1])).ToArray();

        static string language = OfComputer;
        static Dictionary<string, string> words = Load(language);

        public static string OfComputer
        {
            get
            {
                var code = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                return Languages.Any(l => l.Key == code) ? code : "en";
            }
        }

        public static string Language
        {
            get { return language; }
            set
            {
                if (value == language || !Languages.Any(l => l.Key == value)) return;
                language = value;
                words = Load(value);
            }
        }

        public static CultureInfo Culture { get { return CultureInfo.GetCultureInfo(language == "en" ? "en-US" : language == "pt" ? "pt-BR" : language == "zh" ? "zh-CN" : language); } }

        public static bool French
        {
            get { return language == "fr"; }
            set { Language = value ? "fr" : "en"; }
        }

        public static string It(string french)
        {
            string text;
            return French ? french : words.TryGetValue(french, out text) || English.TryGetValue(french, out text) ? text : french;
        }

        static Dictionary<string, string> Load(string code)
        {
            var found = new Dictionary<string, string>();
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(code + ".txt"))
            {
                if (stream == null) return found;
                using (var reader = new StreamReader(stream))
                    for (string line; (line = reader.ReadLine()) != null;)
                    {
                        var pair = line.Split('\t');
                        if (pair.Length == 2) found[pair[0].Replace("\\n", "\n")] = pair[1].Replace("\\n", "\n");
                    }
            }
            return found;
        }

        public static readonly Dictionary<string, string> English = new Dictionary<string, string>
        {
            { "L'app Claude n'a pas affiché cette session.", "The Claude app didn't show this session." },
            { "L'appel vocal n'est pas disponible sur cette session.", "Voice calls aren't available in this session." },
            { "L'appel n'a pas démarré. Réessaie depuis l'app Claude.", "The call didn't start. Try again from the Claude app." },
            { "Raccroche d'abord : tu es en appel avec une autre session.", "Hang up first: you're on a call with another session." },
            { "Cette session attend un choix : réponds-lui par la voix ou ouvre-la.", "This session is waiting for a choice: answer by voice or open it." },
            { "Un brouillon est déjà écrit dans cette session. Envoie-le ou efface-le d'abord.", "This session already has a draft. Send it or clear it first." },
            { "Le message n'est pas parti : l'app n'a pas proposé de l'envoyer.", "Message not sent: the app didn't offer to send it." },
            { "Le message n'est pas parti. Réessaie.", "Message not sent. Try again." },
            { "Capture d'écran", "Screenshot" },
            { "Entrée pour envoyer", "Press Enter to send" },
            { "J'envoie…", "Sending…" },
            { "Envoyé", "Sent" },
            { "L'app Claude n'est pas ouverte.", "The Claude app isn't open." },
            { "J'ouvre la session : réponds-y. Pour répondre d'ici, quitte l'app Claude et relance-la avec l'accessibilité (voir le README).", "Opening the session: answer there. To answer from here, quit the Claude app and start it with accessibility on (see the README)." },
            { "Argile", "Clay" }, { "Orange", "Orange" }, { "Pêche", "Peach" }, { "Rouge", "Red" }, { "Bordeaux", "Burgundy" }, { "Framboise", "Raspberry" }, { "Rose", "Pink" }, { "Lavande", "Lavender" }, { "Violet", "Purple" }, { "Bleu nuit", "Midnight blue" }, { "Bleu", "Blue" }, { "Bleu ciel", "Sky blue" }, { "Turquoise", "Turquoise" }, { "Menthe", "Mint" }, { "Vert", "Green" }, { "Vert sapin", "Forest green" }, { "Citron vert", "Lime" }, { "Jaune", "Yellow" }, { "Or", "Gold" }, { "Sable", "Sand" }, { "Chocolat", "Chocolate" }, { "Blanc", "White" }, { "Gris", "Gray" }, { "Anthracite", "Charcoal" }, { "Arc-en-ciel", "Rainbow" }, { "Ta couleur", "Your color" },
            { "Aucun", "None" }, { "Couronne", "Crown" }, { "Casquette", "Cap" }, { "Haut-de-forme", "Top hat" }, { "Bonnet de Noël", "Santa hat" }, { "Bonnet à pompon", "Beanie" }, { "Cow-boy", "Cowboy" },
            { "Cheveux de Tarzan", "Tarzan hair" }, { "Pagne léopard", "Leopard loincloth" }, { "Liane", "Vine" }, { "Cușmă", "Cușmă" }, { "Chemise brodée", "Embroidered shirt" }, { "Drapeau moldave", "Moldovan flag" }, { "Moldave", "Moldovan" }, { "Sorcier", "Wizard" }, { "Viking", "Viking" }, { "Oreilles de chat", "Cat ears" }, { "Auréole", "Halo" }, { "Lunettes", "Glasses" }, { "Moustache", "Moustache" }, { "Pirate", "Pirate" },
            { "Nez de clown", "Clown nose" }, { "Nœud papillon", "Bow tie" }, { "Écharpe", "Scarf" }, { "Cape", "Cape" }, { "Accessoires", "Accessories" }, { "Tête", "Head" }, { "Visage", "Face" }, { "Corps", "Body" },
            { "Lancer la démo", "Play the demo" },
            { "Désinstaller…", "Uninstall…" },
            { "Quitter", "Quit" },
            { "Klaybou est déjà lancé. Le remplacer par cette version ? Tes réglages sont gardés.", "Klaybou is already running. Replace it with this version? Your settings are kept." },
            { "Désinstaller Klaybou ? Tes réglages seront supprimés aussi.", "Uninstall Klaybou? Your settings will be deleted too." },
            { "L'installation n'a pas marché : ", "Installation failed: " },
            { "Il attend ta réponse.", "It's waiting for your answer." },
            { "Son plan est prêt, il attend ton accord.", "Its plan is ready and needs your approval." },
            { "Il a une question pour toi.", "It has a question for you." },
            { "Autorisation demandée : ", "Permission needed: " },
            { "Site vitrine", "Landing page" }, { "Bot Discord", "Discord bot" }, { "Serveur Minecraft", "Minecraft server" }, { "Notes de version", "Release notes" },
            { "Le plugin est installé et les 14 tests passent.", "The plugin is installed and all 14 tests pass." },
            { "Je garde l'ancienne commande /help ou je la remplace par le nouveau menu ?", "Should I keep the old /help command or replace it with the new menu?" },
            { "J'ouvre l'appel…", "Starting the call…" },
            { "Je t'écoute. Dis « c'est bon » pour raccrocher, ou ne dis plus rien.", "I'm listening. Say “that's all” to hang up, or just stop talking." },
            { "Demande-moi où j'en suis. Dis « c'est bon » pour raccrocher, ou ne dis plus rien.", "Ask me how it's going. Say “that's all” to hang up, or just stop talking." },
            { "Dis « c'est bon » pour fermer, ou « raccroche ».", "Say “looks good” to close this, or “hang up”." },
            { "Je t'écoute. Clique sur Raccrocher quand tu as fini.", "I'm listening. Click Hang up when you're done." },
            { "C'est noté, je raccroche.", "Got it, hanging up." },
            { "Appel terminé.", "Call ended." },
            { "Je change d'appel…", "Switching calls…" },
            { "Un appel est déjà ouvert et je n'arrive pas à le couper.", "A call is already open and I can't end it." },
            { "Annulé.", "Canceled." },
            { "Je raccroche…", "Hanging up…" },
            { "Je n'ai pas pu raccrocher : fais-le dans l'app Claude.", "I couldn't hang up: please do it in the Claude app." },
            { "L'appel n'a pas pu s'ouvrir. Ouvre la session dans l'app Claude.", "The call couldn't start. Open the session in the Claude app." },
            { "Plus personne ? Je raccroche dans {0} s.", "Still there? Hanging up in {0} s." },
            { "t'attendent", "need you" }, { "t'attend", "needs you" }, { "en cours", "working" }, { "finies", "done" }, { "finie", "done" },
            { "A besoin de toi", "Needs you" }, { "Te montre quelque chose", "Has something to show you" }, { "Vient de finir", "Just finished" },
            { "Répondre", "Answer" }, { "Écrire", "Write" }, { "Ouvrir", "Open" }, { "Voir le résultat", "See the result" },
            { "Fermer", "Close" }, { "Raccrocher", "Hang up" }, { "Écrire à ", "Write to " }, { "Envoyer", "Send" }, { "Copier", "Copy" },
            { "Voir dans le dossier", "Show in folder" }, { "Suivant", "Next" }, { "Précédent", "Previous" },
            { " autres sessions au repos", " more idle sessions" }, { " autre session au repos", " more idle session" },
            { "Couleur", "Color" }, { "Style", "Style" },
            { "Dessin simple, presque sans animation", "Simple drawing, almost no animation" }, { "Animations 3D", "3D animations" },
            { "3D animé", "Animated 3D" }, { "Léger", "Light" }, { "Terminé", "Done" },
            { "T'attend", "Needs you" }, { "En cours", "Working" }, { "Finie", "Done" }, { "Au repos", "Idle" },
            { "Parler à Claude", "Talk to Claude" }, { "Écrire à Claude", "Write to Claude" },
            { "à l'instant", "just now" },
            { "{0} dort", "{0} is asleep" },
            { "Paramètres", "Settings" }, { "Paramètres de {0}", "{0} settings" },
            { "Personnage", "Character" }, { "Affichage", "Display" }, { "Démarrage", "Startup" }, { "Comportement", "Behavior" },
            { "Nom", "Name" }, { "Thème", "Theme" }, { "Noir", "Dark" }, { "Taille", "Size" }, { "Petit", "Small" }, { "Normal", "Normal" }, { "Grand", "Large" },
            { "Position", "Position" }, { "Fais-le glisser où tu veux", "Drag it anywhere you like" }, { "En liberté sur l'écran", "Free on the screen" },
            { "Sur la barre des tâches", "On the taskbar" }, { "Sinon, il se pose juste au-dessus. Au milieu, il peut cacher des icônes.", "Otherwise it sits just above it. In the center, it may cover some icons." },
            { "En haut à gauche", "Top left" }, { "En haut au milieu", "Top center" }, { "En haut à droite", "Top right" }, { "À gauche", "Left" }, { "À droite", "Right" },
            { "En bas à gauche", "Bottom left" }, { "En bas au milieu", "Bottom center" }, { "En bas à droite", "Bottom right" },
            { "Quand le lancer ?", "When should it start?" },
            { "Quand j'allume mon ordinateur", "When I turn on my computer" }, { "Il est là dès que ta session s'ouvre.", "It's there as soon as you log in." },
            { "Quand j'ouvre Claude", "When I open Claude" }, { "Il apparaît avec l'app Claude et disparaît quand tu la quittes.", "It appears with the Claude app and leaves when you quit it." },
            { "Seulement quand je l'ouvre", "Only when I open it" }, { "Il ne se lance jamais tout seul.", "It never starts on its own." },
            { "Danser avec la musique", "Dance to music" }, { "Quand il travaille et qu'une appli joue de la musique.", "While it works and an app is playing music." },
            { "Mode Sigma", "Sigma mode" }, { "De temps en temps, pendant qu'il travaille.", "Now and then, while it works." },
            { "Annoncer les tâches finies", "Announce finished tasks" }, { "Une carte s'ouvre quelques secondes à la fin de chaque tâche.", "A card opens for a few seconds when a task ends." },
            { "Tout remettre par défaut", "Reset everything" }, { "Éteindre Klaybou", "Turn off Klaybou" },
            { "{0} tokens aujourd'hui, dont {1} écrits par Claude", "{0} tokens today, {1} of them written by Claude" },
            { "Sans compter {0} relus depuis le cache.", "Not counting {0} read back from the cache." },
            { "Guide", "Guide" }, { "Langue", "Language" }, { "Automatique", "Automatic" }, { "Petite pousse", "Little sprout" }, { "Équilibriste", "Balancing act" }, { "Lancé", "On the run" }, { "En surchauffe", "Overheating" }, { "Gros biscoteaux", "Big muscles" }, { "Grand patron", "Big boss" }, { "Bain d'or", "Gold bath" }, { "Pharaon", "Pharaoh" }, { "Dragon", "Dragon" }, { "En orbite", "In orbit" }, { "Zen absolu", "Pure zen" }, { "Bien réveillé", "Wide awake" }, { "À fond dedans", "Full steam" }, { "Gros appétit", "Big appetite" }, { "Roi des tokens", "Token king" }, { "Grand luxe", "High life" }, { "Force de la nature", "Force of nature" }, { "Monument historique", "Living monument" }, { "Légende galactique", "Galactic legend" }, { "Maître de l'univers", "Master of the universe" },
            { "Niveau {0} sur {1}", "Level {0} of {1}" }, { "{0} tokens au total", "{0} tokens in total" }, { "Débloqué à {0}", "Unlocked at {0}" }, { "Niveau maximum", "Highest level" }, { "{0} à {1}", "{0} at {1}" }, { "Clique pour changer de style", "Click for another style" },
            { "Micro pour les appels", "Microphone for calls" }, { "Celui de Windows", "Windows default" }, { "Le tien est débranché : celui de Windows prend le relais", "Yours is unplugged: using the Windows one" }, { "Klaybou et l'app Claude t'écoutent avec ce micro, dès le prochain appel.", "Klaybou and the Claude app listen with this microphone, from the next call." },
            { "Que lui demander ?", "What can I ask?" }, { "Pendant un appel, dis par exemple", "During a call, try saying" }, { "Dans la liste des sessions", "In the session list" },
            { "« Tu en es où ? »", "“How's it going?”" }, { "Il te raconte ce qu'il a fait et ce qu'il lui reste.", "It tells you what's done and what's left." },
            { "« Montre-moi une image du résultat »", "“Show me a picture of the result”" }, { "Elle s'ouvre en grand dans Klaybou, sans quitter ton jeu.", "It opens large in Klaybou, without leaving your game." },
            { "« Montre-moi le code »", "“Show me the code”" }, { "Tu le lis sans quitter ton jeu, puis tu dis à Claude quoi en faire.", "Read it without leaving your game, then tell Claude what to do with it." },
            { "« Ajoute un bouton pour partager »", "“Add a share button”" }, { "Demande ce que tu veux : il s'y met, et continue une fois l'appel fini.", "Ask for anything: it gets to work, and carries on after the call." },
            { "« L'image est bonne »", "“Looks good”" }, { "Ça ferme l'image, et l'appel continue.", "Closes the picture, and the call goes on." },
            { "« C'est bon »", "“That's all”" }, { "Ça raccroche. Sinon, 30 secondes de silence suffisent.", "Hangs up. Otherwise, 30 seconds of silence will do." },
            { "Le micro", "The microphone" }, { "Appelle une session et parle-lui.", "Call a session and talk to it." }, { "Le crayon", "The pencil" }, { "Écris-lui, sa réponse arrive au même endroit.", "Write to it, and its reply arrives in the same place." },
            { "Clique sur une session", "Click a session" }, { "Elle s'ouvre dans l'app Claude.", "It opens in the Claude app." }, { "Le graphique", "The chart" }, { "Tes tokens, et le Klaybou qui va avec.", "Your tokens, and the Klaybou to match." },
            { "L'engrenage, ou un clic droit", "The gear, or a right-click" }, { "Personnage, affichage, démarrage et comportement.", "Character, display, startup and behavior." },
            { "Voir mes tokens", "See my tokens" }, { "Tes tokens", "Your tokens" }, { "tokens depuis le {0}", "tokens since {0}" }, { "Je compte tes tokens…", "Counting your tokens…" }, { "Aucun token compté pour l'instant.", "No tokens counted yet." },
            { "Écrits par Claude", "Written by Claude" }, { "Lus par Claude", "Read by Claude" }, { "Relus depuis le cache", "Read back from cache" }, { "Aujourd'hui", "Today" }, { "7 jours", "7 days" }, { "30 jours", "30 days" },
            { "dont {0} hors cache", "{0} without cache" }, { "Par jour", "Per day" }, { "Record : {1} le {0}", "Highest: {1} on {0}" }, { "{0} : {1}", "{0}: {1}" }, { "Par modèle", "By model" }, { "{0} autres", "{0} others" }, { "Sessions de cet ordinateur, cache compris.", "Sessions on this computer, cache included." },
            { "Depuis le début", "All time" }, { "Par session", "By session" }, { "Par mois", "Per month" }, { "Record : {1} en {0}", "Highest: {1} in {0}" }, { "Je lis tes sessions… {0} %", "Reading your sessions… {0}%" }, { "Les sessions effacées ne sont pas dans ce classement.", "Deleted sessions are not in this ranking." }, { "Session sans nom", "Unnamed session" },
            { "Partager", "Share" }, { "Retour", "Back" }, { "Partager mes tokens", "Share my tokens" }, { "Copier l'image", "Copy picture" }, { "Enregistrer", "Save" }, { "Copiée. Colle-la où tu veux.", "Copied. Paste it anywhere." }, { "La copie n'a pas marché. Réessaie.", "Copying failed. Try again." }, { "Enregistrée dans tes images.", "Saved in your pictures." }, { "L'enregistrement n'a pas marché. Réessaie.", "Saving failed. Try again." }, { "Le nom de tes sessions n'apparaît pas dessus.", "Your session names are not on it." }, { "Mes tokens Claude Code", "My Claude Code tokens" }, { "tokens en {0} jours", "tokens in {0} days" },
            { "Dos", "Back" }, { "Main", "Hand" }, { "Tenues complètes", "Full outfits" }, { "Au hasard", "Surprise me" }, { "Tout enlever", "Take it all off" }, { "Toque", "Chef's hat" }, { "Chapeau de diplômé", "Graduation cap" }, { "Oreilles de lapin", "Bunny ears" }, { "Licorne", "Unicorn" }, { "Casquette à hélice", "Propeller cap" }, { "Casque de chantier", "Hard hat" }, { "Couronne de fleurs", "Flower crown" }, { "Béret", "Beret" }, { "Crête", "Mohawk" }, { "Cornes", "Horns" }, { "Sombrero", "Sombrero" }, { "Casque gamer", "Gaming headset" }, { "Lunettes de soleil", "Sunglasses" }, { "Lunettes cœur", "Heart glasses" }, { "Lunettes 3D", "3D glasses" }, { "Monocle", "Monocle" }, { "Barbe", "Beard" }, { "Masque de ninja", "Ninja mask" }, { "Casque VR", "VR headset" }, { "Cravate", "Tie" }, { "Chaîne en or", "Gold chain" }, { "Médaille", "Medal" }, { "Collier de fleurs", "Flower necklace" }, { "Ceinture de champion", "Champion belt" }, { "Tutu", "Tutu" }, { "Bouée canard", "Duck float" }, { "Sac à dos", "Backpack" }, { "Jetpack", "Jetpack" }, { "Ailes d'ange", "Angel wings" }, { "Ailes de chauve-souris", "Bat wings" }, { "Ailes de papillon", "Butterfly wings" }, { "Épée", "Sword" }, { "Sabre laser", "Laser sword" }, { "Baguette magique", "Magic wand" }, { "Pioche", "Pickaxe" }, { "Manette", "Game controller" }, { "Ballon", "Balloon" }, { "Glace", "Ice cream" }, { "Café", "Coffee" }, { "Gamer", "Gamer" }, { "Magicien", "Magician" }, { "Guerrier viking", "Viking warrior" }, { "Mineur", "Miner" }, { "Vacances", "On vacation" }, { "Grand chef", "Head chef" }, { "Diplômé", "Graduate" }, { "Champion", "Champion" }, { "Fiesta", "Fiesta" }, { "Ange", "Angel" }, { "Diable", "Devil" }, { "Fée licorne", "Unicorn fairy" }, { "Ninja", "Ninja" }, { "Pilote du futur", "Future pilot" }, { "Rappeur", "Rapper" }, { "Père Noël", "Santa Claus" },
            { "Coût estimé", "Estimated cost" }, { "Masqué", "Hidden" }, { "Ce que tes tokens coûteraient au prix public de l'API Claude. Avec un abonnement, ce n'est pas ce que tu paies.", "What your tokens would cost at the public Claude API price. With a subscription, this is not what you pay." }, { "{0} au prix de l'API", "{0} at API prices" }, { "Taux utilisé : 1 $ = {0} €", "Rate used: $1 = €{0}" },
            { "J'envoie ta réponse…", "Sending your answer…" }, { "Ta réponse n'est pas partie. Réessaie ou ouvre la session.", "Your answer wasn't sent. Try again or open the session." }, { "La question n'est plus affichée dans l'app Claude.", "The question is no longer shown in the Claude app." }, { "Valider", "Confirm" },
            { "GIF animé", "Animated GIF" }, { "Je prépare le GIF…", "Making the GIF…" }, { "GIF copié et enregistré dans tes images. Colle-le où tu veux.", "GIF copied and saved in your pictures. Paste it anywhere." },
            { "Voyageur du temps", "Time traveler" }, { "Roi des abysses", "King of the deep" }, { "Savant fou", "Mad scientist" }, { "Colosse", "Colossus" }, { "Maître des tempêtes", "Storm master" }, { "Phénix", "Phoenix" }, { "Cœur de diamant", "Diamond heart" }, { "Gardien des portails", "Portal keeper" }, { "Créateur de mondes", "World maker" }, { "Dieu des tokens", "God of tokens" }, { "Tout voir ({0})", "See all ({0})" }, { "Toutes les sessions", "All sessions" }, { "Tous les modèles", "All models" },
            { "Installer Klaybou", "Install Klaybou" }, { "Tes sessions Claude Code, sans quitter ton jeu.", "Your Claude Code sessions, without leaving your game." }, { "Installer", "Install" }, { "Juste l'essayer", "Just try it" }, { "Remplacer", "Replace" }, { "Désinstaller", "Uninstall" }, { "Annuler", "Cancel" },
            { "Passer", "Skip" }, { "La question n'a pas été passée. Réessaie ou ouvre la session.", "The question wasn't skipped. Try again or open the session." },
            { "Claude veut lancer cette commande", "Claude wants to run this command" }, { "Claude veut modifier ce fichier", "Claude wants to change this file" }, { "Claude veut lire ce fichier", "Claude wants to read this file" }, { "Claude veut utiliser {0}", "Claude wants to use {0}" }, { "Autoriser une fois", "Allow once" }, { "Refuser", "Deny" }, { "Ouvre la session pour répondre à cette demande.", "Open the session to answer this request." }, { "L'app Claude ne montre pas cette demande. Ouvre la session pour répondre.", "The Claude app isn't showing this request. Open the session to answer." },
            { "Annoncer les mises à jour", "Announce updates" }, { "Une fois par jour, il demande à GitHub si une nouvelle version est sortie.", "Once a day, it asks GitHub whether a new version is out." }, { "Télécharger la version {0}", "Download version {0}" }, { "Klaybou {0} est sorti", "Klaybou {0} is out" }, { "Télécharger", "Download" },
            { "Pas de préférence, choisis pour moi.", "No preference, choose for me." },
            { "Mettre à jour Klaybou avec cette version ? Tes réglages sont gardés.", "Update Klaybou with this version? Your settings are kept." }, { "Mettre à jour", "Update" },
            { "M'appeler à la fin d'une tâche", "Call me when a task is done" }, 
            { "Maj", "Shift" }, { "Parler ou raccrocher", "Talk or hang up" }, { "Ouvrir ou replier la liste", "Open or fold the list" }, { "Fermer la carte", "Close the card" }, { "Refuser ou fermer la carte", "Decline or close the card" }, { "Raccourcis clavier", "Keyboard shortcuts" }, { "Retirer", "Remove" }, { "Appuie sur une touche…", "Press a key…" }, { "Choisir une touche", "Choose a key" }, { "Une autre application utilise déjà cette touche. Choisis-en une autre.", "Another app already uses this key. Choose a different one." }, { "Elles marchent aussi en plein jeu, et le jeu ne les reçoit plus : prends des touches qui ne te servent pas.", "They also work while you play, and the game no longer receives them: pick keys you don't use." }, { "Cette touche sert à écrire : ajoute Ctrl ou Alt, ou prends une touche comme F9.", "This key is for typing: add Ctrl or Alt, or pick a key such as F9." },
            { "Raccourcis", "Shortcuts" }, { "Accessoires et tenues", "Accessories and outfits" }, { "Couleur et style", "Color and style" },
            { "Klaybou t'appelle, et tu décroches ou pas. Dis « alors ? », et Claude te raconte. Après une tâche de plus de 30 secondes.", "Klaybou calls you, and you pick up or not. Say “so?”, and Claude tells you about it. After a task of more than 30 seconds." }, { "Il a fini et t'appelle", "It's done and calling you" }, { "Décrocher", "Pick up" }, { "Pas maintenant", "Not now" }, { "Parler", "Talk" }, { "Dis « Alors ? »", "Say “So?”" }, { "Claude te raconte ce qu'il a fait.", "Claude will tell you what it did." },
            { "Avec une sonnerie", "With a ringtone" }, { "Coupe-la si tu préfères juste voir l'appel dans l'overlay.", "Turn it off if you'd rather just see the call in the overlay." },
            { "Notifications", "Notifications" }, { "Appels", "Calls" }, { "Tokens", "Tokens" }, { "Pour le plaisir", "Just for fun" },
            { "Vérifier les mises à jour", "Check for updates" }, { "Je vérifie…", "Checking…" }, { "Tu as la dernière version.", "You have the latest version." }, { "GitHub ne répond pas. Réessaie plus tard.", "GitHub is not answering. Try again later." },
            { "{0} lignes inchangées", "{0} unchanged lines" }, { "partout dans le fichier", "everywhere in the file" },
            { "Afficher les tokens", "Show tokens" }, { "La consommation du jour, par session et au total, dans la liste.", "Today's use, per session and in total, in the list." }
        };
    }
}
