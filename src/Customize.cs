using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Klaybou
{
    public class CustomizeWindow : Window
    {
        const double Wide = 880, Tall = 620;
        static readonly string[] Pages = { "Personnage", "Affichage", "Démarrage", "Comportement", "Raccourcis", "Guide" };
        const string WardrobePart = "Accessoires";
        public static readonly string GuidePage = Pages[5];

        readonly Mascot model = new Mascot(220, "wave");
        readonly Beat beat = new Beat();
        readonly TextBox name = new TextBox { MaxLength = Settings.LongestName, FontSize = 14, Background = Brushes.Transparent, BorderThickness = new Thickness(0), VerticalContentAlignment = VerticalAlignment.Center };
        readonly StackPanel version = new StackPanel { MinHeight = 96, Margin = new Thickness(0, 4, 0, 0) };
        UpdateCheck checkShown;
        string newerShown = "";
        TextBlock caption;
        string page = Pages[0];
        bool renaming, mixing, fitted = true;
        string awaited = "", advice = "";
        bool dressing;
        double scrolled;
        DateTime mixed;

        public event Action Quitting = delegate { };

        public CustomizeWindow()
        {
            Ui.Dialog(this);
            Width = Wide + 40;
            Height = Tall + 40;
            Ui.Font(this);
            FontFamily = Look.TextFont;
            name.Text = Settings.Name;
            name.TextChanged += (s, e) =>
            {
                renaming = true;
                Settings.Change(() => Settings.Name = Settings.Tidy(name.Text));
                renaming = false;
            };
            beat.Tick += seconds =>
            {
                model.Tick(seconds);
                if (Updates.Check != checkShown || Updates.Newer != newerShown) ShowVersion();
                if (fitted) return;
                if (Sprites.CanFit) Build();
                else Sprites.PrepareFittings();
            };
            Sprites.PrepareFittings();
            if (Updates.Check != UpdateCheck.Asking) Updates.Check = UpdateCheck.None;
            Settings.Changed += OnChanged;
            Closed += (s, e) =>
            {
                Settings.Changed -= OnChanged;
                beat.Running = false;
                if (awaited != "") Ui.PauseKeys(false);
            };
            Ui.OnShortcut(this, Assign);
            Ui.OnEscape(this, Close);
            Build();
        }

        public void Turn(string to)
        {
            if (awaited != "") Await("");
            dressing = to == WardrobePart;
            page = dressing ? Pages[0] : to;
            scrolled = 0;
            Build();
        }

        void OnChanged()
        {
            if (mixing) return;
            if (renaming) caption.Text = Settings.Name;
            else Build();
        }

        void Build()
        {
            Title = string.Format(Say.It("Paramètres de {0}"), Settings.Name);
            Resources = ScrollStyle.Load();
            Look.Detach(model);
            Look.Detach(name);
            fitted = true;
            model.Play(page == GuidePage ? "talk" : "wave");
            beat.Interval = 1.0 / Math.Max(2, model.Rate);
            beat.Running = true;
            if (!name.IsKeyboardFocused && name.Text != Settings.Name) name.Text = Settings.Name;
            name.Foreground = name.CaretBrush = Look.Text;

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(250) });
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.Children.Add(BuildPreview());
            var right = BuildPage();
            Grid.SetColumn(right, 1);
            grid.Children.Add(right);

            var frame = new Border { Width = Wide, Height = Tall, CornerRadius = new CornerRadius(22), Background = Look.Surface, BorderBrush = Look.Rim.Brush, BorderThickness = new Thickness(1), Child = grid };
            Ui.Shadow(frame);
            Content = frame;
        }

        UIElement BuildPreview()
        {
            caption = new TextBlock { Text = Settings.Name, FontFamily = Look.TitleFont, FontSize = 22, FontWeight = FontWeights.SemiBold, Foreground = Look.Text, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(12, 0, 12, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            stack.Children.Add(model);
            stack.Children.Add(caption);
            Look.Detach(version);
            ShowVersion();
            stack.Children.Add(version);
            var side = new Border { Background = Look.Raised, CornerRadius = new CornerRadius(21, 0, 0, 21), Child = stack };
            Ui.MoveBy(this, side);
            return side;
        }

        void ShowVersion()
        {
            checkShown = Updates.Check;
            newerShown = Updates.Newer;
            version.Children.Clear();
            var label = Look.Label("Version " + Updates.Current, 12, Look.Muted);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            version.Children.Add(label);

            FrameworkElement button;
            if (newerShown != "") button = Look.Button(null, string.Format(Say.It("Télécharger la version {0}"), newerShown), Look.Ink, Look.ClayFill, Look.ClayHover, Updates.Open);
            else button = Look.Chip(Say.It(checkShown == UpdateCheck.Asking ? "Je vérifie…" : "Vérifier les mises à jour"), false, Updates.Ask);
            button.HorizontalAlignment = HorizontalAlignment.Center;
            button.Margin = new Thickness(0, 10, 0, 0);
            version.Children.Add(button);

            if (newerShown != "" || checkShown != UpdateCheck.UpToDate && checkShown != UpdateCheck.Failed) return;
            var answer = Look.Label(Say.It(checkShown == UpdateCheck.UpToDate ? "Tu as la dernière version." : "GitHub ne répond pas. Réessaie plus tard."), 12, checkShown == UpdateCheck.UpToDate ? Look.Green : Look.Clay);
            answer.TextWrapping = TextWrapping.Wrap;
            answer.TextAlignment = TextAlignment.Center;
            answer.HorizontalAlignment = HorizontalAlignment.Center;
            answer.Margin = new Thickness(16, 8, 16, 0);
            version.Children.Add(answer);
        }

        FrameworkElement BuildPage()
        {
            var tabs = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var p in Pages.Where(x => x != Pages[4] || Ui.Shortcuts.Length > 0))
            {
                var to = p;
                tabs.Children.Add(Look.Chip(Say.It(p), p == page, () => Turn(to)));
            }
            var top = new DockPanel { Margin = new Thickness(26, 20, 16, 0) };
            var close = Look.RoundIcon("\uE8BB", Say.It("Fermer"), Close);
            close.VerticalAlignment = VerticalAlignment.Top;
            DockPanel.SetDock(close, Dock.Right);
            top.Children.Add(close);
            top.Children.Add(tabs);

            var options = new StackPanel { Margin = new Thickness(26, 16, 26, 0) };
            if (page == Pages[0])
            {
                options.Children.Add(BuildParts());
                if (dressing) AddWardrobe(options);
                else AddCharacter(options);
            }
            else if (page == Pages[1]) AddDisplay(options);
            else if (page == Pages[2]) AddLaunch(options);
            else if (page == Pages[3]) AddBehavior(options);
            else if (page == Pages[4]) AddShortcuts(options);
            else Guide.Fill(options, Head);

            var bottom = new DockPanel { Margin = new Thickness(26, 12, 26, 22), LastChildFill = false };
            var done = Look.Button(null, Say.It("Terminé"), Look.Ink, Look.ClayFill, Look.ClayHover, Close);
            done.Margin = new Thickness(0);
            DockPanel.SetDock(done, Dock.Right);
            bottom.Children.Add(done);
            bottom.Children.Add(Look.Button(null, Say.It("Tout remettre par défaut"), Look.Text, Look.Glass, Look.GlassHover, () => { Settings.Defaults(); }));
            bottom.Children.Add(Look.Button("\uE7E8", Say.It("Éteindre Klaybou"), Look.Text, Look.Glass, Look.GlassHover, () => Quitting()));

            var all = new Grid();
            all.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            all.RowDefinitions.Add(new RowDefinition());
            all.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = options };
            Ui.KeepScroll(scroll, scrolled, at => scrolled = at);
            Grid.SetRow(scroll, 1);
            Grid.SetRow(bottom, 2);
            all.Children.Add(top);
            all.Children.Add(scroll);
            all.Children.Add(bottom);
            return all;
        }

        UIElement BuildParts()
        {
            var parts = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var wardrobe in new[] { false, true })
            {
                var to = wardrobe ? WardrobePart : Pages[0];
                var chip = Look.Chip(Say.It(wardrobe ? "Accessoires et tenues" : "Couleur et style"), dressing == wardrobe, () => Turn(to));
                chip.Margin = new Thickness(wardrobe ? 4 : 0, 0, 0, 0);
                parts.Children.Add(chip);
            }
            return new Border { Background = Look.Glass, CornerRadius = new CornerRadius(19), Padding = new Thickness(4), Margin = new Thickness(0, 0, 0, 4), HorizontalAlignment = HorizontalAlignment.Left, Child = parts };
        }

        void AddCharacter(Panel page)
        {
            Head(page, "Nom", null);
            page.Children.Add(new Border { Height = 38, Width = 240, HorizontalAlignment = HorizontalAlignment.Left, Background = Look.Glass, CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 0, 10, 0), Child = name });

            Head(page, "Couleur", Settings.Color.Label);
            var colors = new WrapPanel { Margin = new Thickness(-3, 0, 0, 0) };
            foreach (var c in Settings.Colors)
            {
                var color = c;
                colors.Children.Add(Look.Swatch(color.Id == "rainbow" ? Tint.Rainbow(0.78, 0.60, 0.4) : Look.Solid(color.Color), color.Label, color == Settings.Color, () => Settings.Change(() => Settings.Color = color)));
            }
            page.Children.Add(colors);

            page.Children.Add(BuildMixer());

            Head(page, "Style", Settings.Flat ? "Dessin simple, presque sans animation" : "Animations 3D");
            Row(page, new[] { Tuple.Create(Say.It("3D animé"), !Settings.Flat, new Action(() => Settings.Flat = false)), Tuple.Create(Say.It("Léger"), Settings.Flat, new Action(() => Settings.Flat = true)) });
        }

        void AddWardrobe(Panel page)
        {
            fitted = Sprites.CanFit;
            var outfit = Settings.Outfits.FirstOrDefault(o => o.IsWorn);
            Head(page, "Tenues complètes", outfit == null ? null : outfit.Name);
            Row(page, new[] { Tuple.Create(Say.It("Au hasard"), false, new Action(Settings.Shuffle)), Tuple.Create(Say.It("Tout enlever"), false, new Action(() => Settings.Wear(new Outfit("", "", "", "", "", "")))) });
            var tiles = new WrapPanel { Margin = new Thickness(-3, 4, 0, 0) };
            foreach (var o in Settings.Outfits)
            {
                var chosen = o;
                tiles.Children.Add(Look.Tile(Sprites.Fitting(chosen.Ids), Say.It(chosen.Name), chosen == outfit, () => Settings.Change(() => Settings.Wear(chosen))));
            }
            page.Children.Add(tiles);
            Shelf(page, "Tête", Settings.Hats, Settings.Hat, a => Settings.Hat = a);
            Shelf(page, "Visage", Settings.Faces, Settings.Face, a => Settings.Face = a);
            Shelf(page, "Corps", Settings.Bodies, Settings.Body, a => Settings.Body = a);
            Shelf(page, "Dos", Settings.Backs, Settings.Back, a => Settings.Back = a);
            Shelf(page, "Main", Settings.Hands, Settings.Hand, a => Settings.Hand = a);
        }

        static void Shelf(Panel page, string title, Choice[] choices, Choice worn, Action<Choice> wear)
        {
            Head(page, title, worn.Id == "" ? null : worn.Label);
            var tiles = new WrapPanel { Margin = new Thickness(-3, 0, 0, 0) };
            foreach (var c in choices)
            {
                var choice = c;
                tiles.Children.Add(Look.Tile(Sprites.Fitting(choice.Id), choice.Label, choice == worn, () => Settings.Change(() => wear(choice))));
            }
            page.Children.Add(tiles);
        }

        UIElement BuildMixer()
        {
            double hue, saturation, lightness;
            Tint.Split(Settings.Color.Color, out hue, out saturation, out lightness);
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
            var label = Look.Label(Say.It("Ta couleur"), 13, Look.Muted);
            label.Margin = new Thickness(0, 0, 12, 0);
            row.Children.Add(label);

            var hues = new Slide(Tint.Rainbow(0.85, 0.58, 0), hue / 360, 170);
            var tones = new Slide(null, 0, 110);
            var vivid = new Slide(null, 0, 90);
            Action<double, double, double> show = (h, s, l) =>
            {
                tones.Paint(Ui.Gradient(new Point(0, 0), new Point(1, 0), false, new GradientStop(Tint.From(h, s, 0.12), 0), new GradientStop(Tint.From(h, s, 0.5), 0.5), new GradientStop(Tint.From(h, s, 0.94), 1)));
                vivid.Paint(Ui.Gradient(new Point(0, 0), new Point(1, 0), false, new GradientStop(Tint.From(h, 0, l), 0), new GradientStop(Tint.From(h, 1, l), 1)));
            };
            tones.Value = (lightness - 0.12) / 0.82;
            vivid.Value = saturation;
            show(hue, saturation, lightness);
            Action<bool> mix = last =>
            {
                double h = Math.Min(359, hues.Value * 360), s = vivid.Value, l = 0.12 + 0.82 * tones.Value;
                show(h, s, l);
                if (!last && ((DateTime.UtcNow - mixed).TotalMilliseconds < 90 || Sprites.Busy)) return;
                mixed = DateTime.UtcNow;
                mixing = !last;
                Settings.Change(() => Settings.Color = Settings.Own(Tint.From(h, s, l)));
                mixing = false;
            };
            hues.Moved += () => { if (vivid.Value < 0.15) vivid.Value = 0.7; };
            foreach (var slide in new[] { hues, tones, vivid })
            {
                slide.Moved += () => mix(false);
                slide.Dropped += () => mix(true);
                row.Children.Add(slide);
            }
            return row;
        }

        void AddDisplay(Panel page)
        {
            Head(page, "Thème", null);
            Row(page, new[] { Tuple.Create(Say.It("Noir"), !Settings.White, new Action(() => Settings.White = false)), Tuple.Create(Say.It("Blanc"), Settings.White, new Action(() => Settings.White = true)) });

            Head(page, "Taille", null);
            var labels = new[] { "Petit", "Normal", "Grand" };
            Row(page, Settings.Sizes.Select((size, i) => Tuple.Create(Say.It(labels[i]), size == Settings.Size, new Action(() => Settings.Size = size))));

            Head(page, "Langue", null);
            var languages = new[] { new KeyValuePair<string, string>("", Say.It("Automatique")) }.Concat(Say.Languages);
            Row(page, languages.Select(l => Tuple.Create(l.Value, l.Key == Settings.Language, new Action(() => Settings.Language = l.Key))));

            Head(page, "Position", Settings.Free ? "Fais-le glisser où tu veux" : null);
            page.Children.Add(BuildScreen());
            Row(page, new[] { Tuple.Create(Say.It("En liberté sur l'écran"), Settings.Free, new Action(() => Settings.Spot = Settings.Free ? Spot.Top : Spot.Free)) });
            if (Settings.Spot == Spot.BottomLeft || Settings.Spot == Spot.Bottom || Settings.Spot == Spot.BottomRight)
                Switch(page, "Sur la barre des tâches", "Sinon, il se pose juste au-dessus. Au milieu, il peut cacher des icônes.", Settings.OnTaskbar, () => Settings.OnTaskbar = !Settings.OnTaskbar);
        }

        UIElement BuildScreen()
        {
            const double w = 290, h = 150;
            var screen = new Grid { Width = w, Height = h };
            screen.Children.Add(new Border { Background = Look.Line, VerticalAlignment = VerticalAlignment.Bottom, Height = 14, CornerRadius = new CornerRadius(0, 0, 11, 11) });
            foreach (var s in new[] { Spot.TopLeft, Spot.Top, Spot.TopRight, Spot.Left, Spot.Right, Spot.BottomLeft, Spot.Bottom, Spot.BottomRight })
            {
                var spot = s;
                var chosen = spot == Settings.Spot;
                var mark = new Border { Width = 52, Height = 18, CornerRadius = new CornerRadius(7), Background = chosen ? Look.ClayFill : Look.GlassHover };
                var hit = new Border
                {
                    Padding = new Thickness(8),
                    Background = Brushes.Transparent,
                    Cursor = Cursors.Hand,
                    Child = mark,
                    HorizontalAlignment = spot == Spot.Top || spot == Spot.Bottom ? HorizontalAlignment.Center : spot == Spot.TopLeft || spot == Spot.Left || spot == Spot.BottomLeft ? HorizontalAlignment.Left : HorizontalAlignment.Right,
                    VerticalAlignment = spot <= Spot.TopRight ? VerticalAlignment.Top : spot <= Spot.Right ? VerticalAlignment.Center : VerticalAlignment.Bottom,
                    Margin = new Thickness(0, 0, 0, spot >= Spot.BottomLeft && !(chosen && Settings.OnTaskbar) ? 12 : 0)
                };
                Ui.Tip(hit, Say.It(SpotNames[spot]));
                if (!chosen) Ui.OnHover(hit, () => mark.Background = Look.Muted, () => mark.Background = Look.GlassHover);
                Ui.OnPress(hit, () => Settings.Change(() => Settings.Spot = spot));
                screen.Children.Add(hit);
            }
            return new Border { Width = w + 2, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 10), CornerRadius = new CornerRadius(12), Background = Look.Glass, BorderBrush = Look.Line, BorderThickness = new Thickness(1), Child = screen };
        }

        static readonly Dictionary<Spot, string> SpotNames = new Dictionary<Spot, string>
        {
            { Spot.TopLeft, "En haut à gauche" }, { Spot.Top, "En haut au milieu" }, { Spot.TopRight, "En haut à droite" }, { Spot.Left, "À gauche" }, { Spot.Right, "À droite" },
            { Spot.BottomLeft, "En bas à gauche" }, { Spot.Bottom, "En bas au milieu" }, { Spot.BottomRight, "En bas à droite" }
        };

        void AddLaunch(Panel page)
        {
            Head(page, "Quand le lancer ?", null);
            Option(page, "Quand j'allume mon ordinateur", "Il est là dès que ta session s'ouvre.", Settings.Launch == Launch.Windows, () => Settings.Launch = Launch.Windows);
            Option(page, "Quand j'ouvre Claude", "Il apparaît avec l'app Claude et disparaît quand tu la quittes.", Settings.Launch == Launch.Claude, () => Settings.Launch = Launch.Claude);
            Option(page, "Seulement quand je l'ouvre", "Il ne se lance jamais tout seul.", Settings.Launch == Launch.Never, () => Settings.Launch = Launch.Never);
        }

        void AddBehavior(Panel page)
        {
            Section(page, "Notifications");
            Switch(page, "Annoncer les tâches finies", "Une carte s'ouvre quelques secondes à la fin de chaque tâche.", Settings.Toasts, () => Settings.Toasts = !Settings.Toasts);
            Switch(page, "Annoncer les mises à jour", "Une fois par jour, il demande à GitHub si une nouvelle version est sortie.", Settings.Updates, () => Settings.Updates = !Settings.Updates);
            if (Ui.Calls)
            {
                Section(page, "Appels");
                Switch(page, "M'appeler à la fin d'une tâche", "Klaybou t'appelle, et tu décroches ou pas. Dis « alors ? », et Claude te raconte. Après une tâche de plus de 30 secondes.", Settings.Rings, () => Settings.Rings = !Settings.Rings);
                if (Settings.Rings) Switch(page, "Avec une sonnerie", "Coupe-la si tu préfères juste voir l'appel dans l'overlay.", Settings.Chimes, () => Settings.Chimes = !Settings.Chimes);
                AddMics(page);
            }
            Section(page, "Tokens");
            Switch(page, "Afficher les tokens", "La consommation du jour, par session et au total, dans la liste.", Settings.Tokens, () => Settings.Tokens = !Settings.Tokens);
            Head(page, "Coût estimé", null);
            Row(page, new[] { Tuple.Create("€", "EUR"), Tuple.Create("$", "USD"), Tuple.Create(Say.It("Masqué"), "none") }.Select(c => Tuple.Create(c.Item1, Prices.Currency == c.Item2, new Action(() => Settings.Money = c.Item2))));
            page.Children.Add(Note("Ce que tes tokens coûteraient au prix public de l'API Claude. Avec un abonnement, ce n'est pas ce que tu paies."));
            Section(page, "Pour le plaisir");
            Switch(page, "Danser avec la musique", "Quand il travaille et qu'une appli joue de la musique.", Settings.Dances, () => Settings.Dances = !Settings.Dances);
            Switch(page, "Mode Sigma", "De temps en temps, pendant qu'il travaille.", Settings.Sigma, () => Settings.Sigma = !Settings.Sigma);
        }

        void AddShortcuts(Panel page)
        {
            Head(page, "Raccourcis clavier", null);
            foreach (var shortcut in Ui.Shortcuts)
            {
                var name = shortcut.Key;
                var set = Settings.Keys[name];
                var row = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, 2) };
                var title = Look.Label(Say.It(shortcut.Value), 13.5, Look.Text);
                title.VerticalAlignment = VerticalAlignment.Center;
                title.Margin = new Thickness(0, 0, 0, 6);
                row.Children.Add(title);
                if (set != "" && awaited != name) AddRight(row, Look.Chip(Say.It("Retirer"), false, () => Settings.Change(() => Settings.Keys[name] = "")));
                AddRight(row, Look.Chip(awaited == name ? Say.It("Appuie sur une touche…") : set == "" ? Say.It("Choisir une touche") : Ui.KeyLabel(set), awaited == name, () => { Await(awaited == name ? "" : name); Build(); }));
                page.Children.Add(row);
                if (awaited == name && advice != "" || Ui.KeyTaken(name)) page.Children.Add(Note(awaited == name ? advice : "Une autre application utilise déjà cette touche. Choisis-en une autre."));
            }
            page.Children.Add(Note("Elles marchent aussi en plein jeu, et le jeu ne les reçoit plus : prends des touches qui ne te servent pas."));
        }

        static void AddRight(DockPanel row, FrameworkElement chip)
        {
            DockPanel.SetDock(chip, Dock.Right);
            row.Children.Add(chip);
        }

        void Await(string name)
        {
            awaited = name;
            advice = "";
            Ui.PauseKeys(name != "");
        }

        bool Assign(string keys)
        {
            if (awaited == "") return false;
            if (keys == "")
            {
                advice = "Cette touche sert à écrire : ajoute Ctrl ou Alt, ou prends une touche comme F9.";
                Build();
                return true;
            }
            var name = awaited;
            Await("");
            if (keys == "Escape") Build();
            else Settings.Change(() =>
            {
                foreach (var other in Settings.Keys.Keys.Where(k => Settings.Keys[k] == keys).ToArray()) Settings.Keys[other] = "";
                Settings.Keys[name] = keys;
            });
            return true;
        }

        static void AddMics(Panel page)
        {
            var mics = Ui.Mics;
            var chosen = mics.Any(m => m.Key == Settings.Mic) ? Settings.Mic : "";
            Head(page, "Micro pour les appels", chosen != Settings.Mic ? "Le tien est débranché : celui de Windows prend le relais" : null);
            var choices = new[] { new KeyValuePair<string, string>("", Say.It("Celui de Windows")) }.Concat(mics);
            Row(page, choices.Select(m => Tuple.Create(m.Value, m.Key == chosen, new Action(() => Settings.Mic = m.Key))));
            page.Children.Add(Note("Klaybou et l'app Claude t'écoutent avec ce micro, dès le prochain appel."));
        }

        static TextBlock Note(string text)
        {
            var note = Look.Label(Say.It(text), 12.5, Look.Muted);
            note.TextWrapping = TextWrapping.Wrap;
            return note;
        }

        static void Section(Panel page, string title)
        {
            var label = Look.Label(Say.It(title), 17, Look.Text);
            label.FontFamily = Look.TitleFont;
            label.FontWeight = FontWeights.SemiBold;
            label.Margin = new Thickness(0, page.Children.Count == 0 ? 0 : 26, 0, 4);
            page.Children.Add(label);
        }

        static void Head(Panel page, string title, string detail)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, page.Children.Count == 0 ? 4 : 14, 0, 8) };
            var label = Look.Label(Say.It(title), 13.5, Look.Text);
            label.FontWeight = FontWeights.SemiBold;
            row.Children.Add(label);
            if (detail != null)
            {
                var value = Look.Label(Say.It(detail), 13, Look.Muted);
                value.Margin = new Thickness(8, 0, 0, 0);
                row.Children.Add(value);
            }
            page.Children.Add(row);
        }

        static void Row(Panel page, IEnumerable<Tuple<string, bool, Action>> choices)
        {
            var row = new WrapPanel();
            foreach (var c in choices)
            {
                var choice = c;
                row.Children.Add(Look.Chip(choice.Item1, choice.Item2, () => Settings.Change(choice.Item3)));
            }
            page.Children.Add(row);
        }

        static void Option(Panel page, string title, string detail, bool chosen, Action choose)
        {
            var dot = new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(9), BorderThickness = new Thickness(chosen ? 5.5 : 1.5), BorderBrush = chosen ? Look.ClayFill : Look.Muted };
            Line(page, title, detail, dot, choose);
        }

        static void Switch(Panel page, string title, string detail, bool on, Action toggle)
        {
            var knob = new Border { Width = 16, Height = 16, CornerRadius = new CornerRadius(8), Background = on ? Look.Ink : Look.Muted, HorizontalAlignment = on ? HorizontalAlignment.Right : HorizontalAlignment.Left, Margin = new Thickness(3, 0, 3, 0) };
            Line(page, title, detail, new Border { Width = 40, Height = 22, CornerRadius = new CornerRadius(11), Background = on ? Look.ClayFill : Look.GlassHover, Child = knob }, toggle);
        }

        static void Line(Panel page, string title, string detail, FrameworkElement mark, Action change)
        {
            var texts = new StackPanel();
            var head = Look.Label(Say.It(title), 14, Look.Text);
            head.FontWeight = FontWeights.SemiBold;
            texts.Children.Add(head);
            var note = Look.Label(Say.It(detail), 12.5, Look.Muted);
            note.TextWrapping = TextWrapping.Wrap;
            note.Margin = new Thickness(0, 2, 0, 0);
            texts.Children.Add(note);
            mark.Margin = new Thickness(0, 0, 14, 0);
            mark.VerticalAlignment = VerticalAlignment.Center;
            var row = new DockPanel();
            row.Children.Add(mark);
            row.Children.Add(texts);
            var line = new Border { Padding = new Thickness(14, 11, 14, 12), Margin = new Thickness(0, 6, 0, 2), CornerRadius = new CornerRadius(14), Child = row };
            Look.Interactive(line, Look.Glass, Look.GlassHover, () => Settings.Change(change));
            page.Children.Add(line);
        }
    }
}
