using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace Klaybou
{
    public enum CardKind { Waiting, Done, Call, Write, Share }

    public class Card
    {
        public CardKind Kind;
        public Session Session;
        public string Status = "";
        public bool Ended;
        public double Level;
        public bool ClaudeTalking;
        public TimeSpan Length;
        public bool Busy, Reply, Ringing, Prompting;
        public Shared Item;
        public int Position, Total;
        public Ask Ask;
        public Permit Permit;

        public string AskKey { get { return Ask != null ? Ask.Key : Permit != null ? Permit.Key : ""; } }
        public bool Answerable { get { return Ask != null || Permit != null; } }

        public string ItemKey { get { return Item == null ? "" : Item.Id + Position + "/" + Total; } }
        public string Key { get { return Kind + "|" + Session.Id + "|" + (Kind == CardKind.Call ? Ended + "/" + Prompting : Kind == CardKind.Write || Kind == CardKind.Share ? "" : Ringing + Session.Detail); } }
    }

    public class OverlayView : Canvas
    {
        public const double FullWidth = 1040, SmallWidth = 780, FullHeight = 920, SmallHeight = 72;
        const double HeaderHeight = 40;
        static readonly FontFamily Code = new FontFamily("Cascadia Mono, Consolas, Menlo, DejaVu Sans Mono, monospace");
        const int RecentIdle = 3;
        const double CornerGap = 24, FloatGap = 18;

        public event Action<Card> Clicked = delegate { };
        public event Action<Card> Dismissed = delegate { };
        public event Action<Session> Opened = delegate { };
        public event Action<Session> Chosen = delegate { };
        public event Action<Session> Talked = delegate { };
        public event Action HungUp = delegate { };
        public event Action<Session> Writing = delegate { };
        public event Action<string> Submitted = delegate { };
        public event Action WriteClosed = delegate { };
        public event Action ItemClosed = delegate { };
        public event Action<Ask, int> Picked = delegate { };
        public event Action<Ask> Confirmed = delegate { };
        public event Action<Ask> Skipped = delegate { };
        public event Action<Ask> Reconsidered = delegate { };
        public event Action<Session> PickedUp = delegate { };
        public event Action<Permit, bool> Decided = delegate { };
        public event Action<int> ItemTurned = delegate { };
        public event Action Customizing = delegate { };
        public event Action Counting = delegate { };
        public event Action Toggled = delegate { };

        static readonly TimeSpan Forgotten = TimeSpan.FromSeconds(15);
        bool expanded;
        DateTime touched;

        public bool Expanded
        {
            get { return expanded; }
            set
            {
                if (value && !expanded) Touch();
                expanded = value;
            }
        }

        void Touch() { touched = DateTime.UtcNow; }
        public bool Music;
        public TokenCounter Tokens;
        public bool FloatsRight;
        public double FloatHeight = 1;

        readonly Island island = new Island { Width = FullWidth, Height = FullHeight };
        readonly Border header = new Border { Height = HeaderHeight, Background = Brushes.Transparent, Cursor = Cursors.Hand };
        readonly Border body = new Border();
        readonly Spring width = new Spring(180), height = new Spring(HeaderHeight), radius = new Spring(18), glow = new Spring(0);
        readonly List<StateMark> marks = new List<StateMark>(), rowMarks = new List<StateMark>();
        List<Session> sessions = new List<Session>();
        Card card;
        readonly Mascot small = new Mascot(54, "sleep") { Margin = new Thickness(-8, -10, 4, -8) };
        readonly Actor actor;
        Mascot large;
        double scrolled;
        string draft = "";
        TextBlock status, length;
        TextBox input;
        VoiceWave wave;
        Color tint = Look.ClayColor;
        string headerKey = "", bodyKey = "", listKey = "", cardKey = "", itemKey = "", askKey = "";
        double fade = 1, contentHeight;

        public OverlayView()
        {
            Width = FullWidth;
            Height = FullHeight;
            actor = new Actor(small);
            Ui.Font(this);
            Adopt();
            Children.Add(island);
            Children.Add(body);
            Children.Add(header);
            Ui.OnPress(header, () =>
            {
                Expanded = !Expanded;
                scrolled = 0;
                Update(sessions, card);
                Toggled();
            });
            Ui.OnRightClick(header, () => Customizing());
            Ui.OnTouch(this, Touch);
            Lay();
        }

        static Edge Side
        {
            get
            {
                switch (Settings.Spot)
                {
                    case Spot.Free: return Edge.Float;
                    case Spot.Left: return Edge.Left;
                    case Spot.Right: return Edge.Right;
                    case Spot.BottomLeft: case Spot.Bottom: case Spot.BottomRight: return Edge.Bottom;
                    default: return Edge.Top;
                }
            }
        }

        void Adopt()
        {
            var spot = Settings.Spot;
            var side = Side;
            Resources = ScrollStyle.Load();
            Ui.Scale(this, Settings.Size);
            HorizontalAlignment = spot == Spot.Top || spot == Spot.Bottom ? HorizontalAlignment.Center
                : spot == Spot.TopLeft || spot == Spot.Left || spot == Spot.BottomLeft || spot == Spot.Free && FloatsRight ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            VerticalAlignment = side == Edge.Top ? VerticalAlignment.Top : side == Edge.Bottom ? VerticalAlignment.Bottom
                : side == Edge.Float && FloatHeight == 0 ? VerticalAlignment.Top : side == Edge.Float && FloatHeight == 1 ? VerticalAlignment.Bottom : VerticalAlignment.Center;
        }

        public void Restyle()
        {
            Adopt();
            if (card != null && card.Kind == CardKind.Write && input != null) draft = input.Text;
            headerKey = cardKey = listKey = "?";
            large = null;
            actor.Forget();
            Update(sessions, card);
            fade = 1;
            Lay();
        }

        Rect Panel()
        {
            double w = width.Value, h = height.Value;
            var side = Side;
            var x = side == Edge.Left ? 0 : side == Edge.Right ? FullWidth - w
                : side == Edge.Float ? (FloatsRight ? FloatGap : FullWidth - FloatGap - w)
                : HorizontalAlignment == HorizontalAlignment.Center ? (FullWidth - w) / 2 : HorizontalAlignment == HorizontalAlignment.Left ? CornerGap : FullWidth - CornerGap - w;
            var y = side == Edge.Top ? 0 : side == Edge.Bottom ? FullHeight - h
                : VerticalAlignment == VerticalAlignment.Top ? FloatGap : VerticalAlignment == VerticalAlignment.Bottom ? FullHeight - FloatGap - h : (FullHeight - h) / 2;
            return new Rect(x, y, w, h);
        }

        public Rect Shown { get { return Panel(); } }

        public bool Moving { get { return fade < 1 || !width.Resting || !height.Resting || !radius.Resting; } }

        double OpenWidth { get { return card != null && card.Item != null ? 900 : Settings.Free && (card == null || card.Ask == null) ? 500 : 660; } }

        public bool NeedsWidth { get { return card != null && (card.Item != null || card.Ask != null) || width.Value > SmallWidth - 60; } }

        public bool Hidden { get { return Settings.Free && !NeedsRoom && !Moving; } }

        public bool NeedsRoom { get { return bodyKey != "" || height.Value > HeaderHeight + 1; } }

        public int FramesPerSecond
        {
            get
            {
                if (wave != null) return Settings.Flat ? 10 : 30;
                return large != null ? large.Rate : Settings.Free ? (card != null || Expanded) && marks.Count > 0 && !Settings.Flat ? 12 : 0 : actor.Rate;
            }
        }

        public void Tick(double seconds)
        {
            if (card == null && !Settings.Free) actor.Tick(seconds);
            if (large != null) large.Tick(seconds);
            if (wave != null) wave.Tick(seconds);
            if (!Settings.Flat) foreach (var m in marks.Concat(rowMarks)) m.Tick(seconds);
            if (!Moving && glow.Resting) return;

            fade = Settings.Flat ? 1 : Math.Min(1, fade + seconds / 0.32);
            foreach (var spring in new[] { width, height, radius, glow })
            {
                if (Settings.Flat) spring.Settle();
                else spring.Tick(seconds);
            }
            Lay();
        }

        void Lay()
        {
            var panel = Panel();
            island.Shape(panel, Side, radius.Value, tint, Math.Max(0, Math.Min(1, glow.Value)));
            var up = Side == Edge.Bottom;
            var left = panel.X + (panel.Width - body.Width) / 2;
            var top = up ? panel.Bottom - HeaderHeight - contentHeight : panel.Y + HeaderHeight;
            SetLeft(body, left);
            SetTop(body, top);
            body.Clip = Ui.Moved(island.Outline, -left, -top);
            var shown = Math.Max(0, fade * 1.5 - 0.5);
            body.Opacity = 1 - Math.Pow(1 - shown, 2);
            header.Width = Math.Max(60, width.Value);
            SetLeft(header, panel.X);
            SetTop(header, up ? panel.Bottom - HeaderHeight : panel.Y);
        }

        public void Update(List<Session> current, Card next)
        {
            sessions = current;
            card = next;
            if (expanded && DateTime.UtcNow - touched > Forgotten) expanded = false;

            var nextHeader = Count(State.Waiting) + "/" + Count(State.Working) + "/" + Count(State.Done) + "/" + (next == null) + Expanded;
            var nextCard = next == null ? "" : next.Key;
            var nextList = Expanded ? "." + string.Join("/", current.Select(s => s.Id + s.State + s.Name + s.Detail + Age(s) + Spent(s))) + Total() + Updates.Newer : "";
            var nextItem = next == null ? "" : next.ItemKey;
            var nextAsk = next == null ? "" : next.AskKey;
            var structure = nextCard + "#" + Expanded + nextItem + (next == null ? "" : next.Ask != null ? next.Ask.Id + next.Ask.Answers.Count : next.Permit != null ? next.Permit.Request.Id : "");

            if (nextHeader != headerKey)
            {
                headerKey = nextHeader;
                BuildHeader(next == null);
            }
            if (next == null && !Settings.Free) actor.Mood(Count(State.Working), Count(State.Waiting), Music);
            if (nextCard != cardKey || nextList != listKey || nextItem != itemKey || nextAsk != askKey)
            {
                var arriving = cardKey == "" || !cardKey.StartsWith(next == null ? "?" : next.Kind + "|" + next.Session.Id);
                if (structure != bodyKey && !(nextCard == cardKey && (large != null || Settings.Free))) fade = 0;
                BuildBody(next, arriving, nextCard != cardKey);
                cardKey = nextCard;
                itemKey = nextItem;
                askKey = nextAsk;
                listKey = nextList;
                bodyKey = nextCard == "" && !Expanded ? "" : structure;
                Aim();
            }
            if (next != null && next.Kind == CardKind.Write)
            {
                if (status.Text != next.Status) status.Text = next.Status;
                input.IsEnabled = !next.Busy;
            }
            if (next != null && next.Kind == CardKind.Call)
            {
                if (status != null && status.Text != next.Status) status.Text = next.Status;
                if (length != null) length.Text = (int)next.Length.TotalMinutes + ":" + next.Length.Seconds.ToString("00");
                if (wave != null) { wave.Level = next.Level; wave.Claude = next.ClaudeTalking; }
            }
        }

        void Aim()
        {
            header.Child.Measure(new Size(FullWidth, HeaderHeight));
            var open = bodyKey != "";
            body.Width = OpenWidth;
            if (open) body.Child.Measure(new Size(OpenWidth, FullHeight));
            width.Target = open ? OpenWidth : Math.Ceiling(header.Child.DesiredSize.Width) + 36;
            if (open) contentHeight = Math.Ceiling(body.Child.DesiredSize.Height);
            height.Target = open ? HeaderHeight + contentHeight + (Side == Edge.Bottom ? 16 : 0) : HeaderHeight;
            radius.Target = open ? 28 : 18;
            glow.Target = card != null ? 1 : 0;
            if (card != null) tint = card.Kind == CardKind.Done ? Look.GreenColor : card.Kind == CardKind.Call || card.Kind == CardKind.Share ? Look.BlueColor : Look.ClayColor;
        }

        int Count(State state) { return sessions.Count(s => s.State == state); }

        void BuildHeader(bool withMascot)
        {
            marks.Clear();
            if (small.Parent != null) ((Panel)small.Parent).Children.Remove(small);
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            if (withMascot && !Settings.Free) row.Children.Add(small);
            var before = row.Children.Count;
            AddCount(row, State.Waiting, Count(State.Waiting) > 1 ? Say.It("t'attendent") : Say.It("t'attend"));
            AddCount(row, State.Working, Say.It("en cours"));
            AddCount(row, State.Done, Count(State.Done) > 1 ? Say.It("finies") : Say.It("finie"));
            if (row.Children.Count == before) row.Children.Add(Look.Label(string.Format(Say.It("{0} dort"), Settings.Name), 13, Look.Muted));
            else ((FrameworkElement)row.Children[before]).Margin = new Thickness(0);
            var bar = new Grid();
            bar.Children.Add(row);
            if (withMascot && Expanded)
            {
                if (Settings.Free) row.Margin = new Thickness(64, 0, 0, 0);
                bar.Children.Add(Look.HeaderButton("\uE713", Say.It("Paramètres"), 14, () => Customizing()));
                if (Settings.Tokens) bar.Children.Add(Look.HeaderButton("\uE9D2", Say.It("Voir mes tokens"), 46, () => Counting()));
            }
            header.Child = bar;
            if (bodyKey == "") Aim();
        }

        void AddCount(Panel row, State state, string label)
        {
            var n = Count(state);
            if (n == 0) return;
            var item = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(18, 0, 0, 0) };
            var mark = new StateMark(state, new Thickness(0, 1, 7, 0));
            marks.Add(mark);
            item.Children.Add(mark);
            var number = Look.Label(n.ToString(), 13, Look.Text);
            number.FontWeight = FontWeights.SemiBold;
            number.Margin = new Thickness(0, 0, 4, 0);
            item.Children.Add(number);
            item.Children.Add(Look.Label(label, 13, Look.Soft));
            row.Children.Add(item);
        }

        void BuildBody(Card next, bool arriving, bool cardChanged)
        {
            var stack = new StackPanel();
            rowMarks.Clear();
            if (next != null)
            {
                UIElement block;
                var old = body.Child as StackPanel;
                if (!cardChanged && old != null && old.Children.Count > 0)
                {
                    block = old.Children[0];
                    old.Children.Clear();
                }
                else block = BuildCard(next, arriving);
                stack.Children.Add(block);
                if (next.Item != null) stack.Children.Add(BuildItem(next));
                if (next.Ask != null) stack.Children.Add(BuildAsk(next.Ask));
                else if (next.Permit != null) stack.Children.Add(BuildPermit(next.Permit));
            }
            else
            {
                large = null;
                wave = null;
                status = length = null;
            }
            if (Expanded && (next == null || next.Item == null && !next.Answerable)) stack.Children.Add(BuildList());
            body.Child = stack;
        }

        UIElement BuildCard(Card c, bool arriving)
        {
            var s = c.Session;
            status = length = null;
            wave = null;

            var clips = c.Kind == CardKind.Waiting || c.Kind == CardKind.Write || c.Kind == CardKind.Share || c.Ringing ? new[] { "enter", "raise", "wave" } : c.Kind == CardKind.Done ? new[] { "enter", Actor.NextFinale() } : new[] { "talk" };
            if (Settings.Free) large = null;
            else if (arriving || large == null || c.Kind != CardKind.Call) large = new Mascot(176, clips) { Margin = new Thickness(0, -36, 0, Settings.Flat ? 0 : -18), VerticalAlignment = VerticalAlignment.Bottom };
            else if (large.Parent is Panel) ((Panel)large.Parent).Children.Remove(large);

            var title = new TextBlock { FontFamily = Look.TitleFont, FontSize = 18, FontWeight = FontWeights.SemiBold, Foreground = Look.Text, TextTrimming = TextTrimming.CharacterEllipsis };
            title.Inlines.Add(new Run(s.Name));

            var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 2, 0, 22) };
            if (c.Kind == CardKind.Call) AddCall(texts, title, c);
            else if (c.Kind == CardKind.Write) AddWriting(texts, title, c);
            else
            {
                texts.Children.Add(title);
                var line = Look.Label(c.Kind == CardKind.Waiting ? Say.It("A besoin de toi") : c.Kind == CardKind.Share ? Say.It("Te montre quelque chose") : Say.It(c.Ringing ? "Il a fini et t'appelle" : "Vient de finir"), 13, c.Kind == CardKind.Waiting ? Look.Clay : c.Kind == CardKind.Share ? Look.Blue : Look.Green);
                line.FontWeight = FontWeights.SemiBold;
                line.Margin = new Thickness(0, 1, 0, 0);
                texts.Children.Add(line);
                if (s.Detail != "" && c.Kind != CardKind.Share && !c.Answerable) {
                    var detail = Paragraph(s.Detail);
                    if (c.Reply) detail.MaxHeight = 180;
                    texts.Children.Add(detail);
                }

                // La colonne de la croix est libre à cette hauteur ; au-delà, les boutons passent à la ligne.
                var actions = new WrapPanel { Margin = new Thickness(0, 14, -48, -8) };
                if (c.Kind == CardKind.Waiting)
                {
                    if (s.CanTalk && c.Answerable)
                    {
                        actions.Children.Add(Look.Button("\uE720", Say.It("Répondre"), Look.Text, Look.Glass, Look.GlassHover, () => Clicked(c), Cap("talk")));
                        actions.Children.Add(Look.Button(null, Say.It("Ouvrir"), Look.Text, Look.Glass, Look.GlassHover, () => Opened(s)));
                    }
                    else if (s.CanTalk)
                    {
                        actions.Children.Add(Look.Button("\uE720", Say.It("Répondre"), Look.Ink, Look.ClayFill, Look.ClayHover, () => Clicked(c), Cap("talk")));
                        actions.Children.Add(Look.Button("\uE70F", Say.It("Écrire"), Look.Text, Look.Glass, Look.GlassHover, () => Writing(s)));
                        actions.Children.Add(Look.Button(null, Say.It("Ouvrir"), Look.Text, Look.Glass, Look.GlassHover, () => Opened(s)));
                    }
                    else if (CanAnswer(s) && c.Answerable) actions.Children.Add(Look.Button(null, Say.It("Ouvrir"), Look.Text, Look.Glass, Look.GlassHover, () => Opened(s)));
                    else actions.Children.Add(Look.Button(null, Say.It("Ouvrir"), Look.Ink, Look.ClayFill, Look.ClayHover, () => Opened(s)));
                }
                else if (c.Ringing)
                {
                    actions.Children.Add(Look.Button("\uE720", Say.It("Décrocher"), Look.Ink, Look.ClayFill, Look.ClayHover, () => PickedUp(s), Cap("talk")));
                    actions.Children.Add(Look.Button("\uE778", Say.It("Pas maintenant"), Look.Text, Look.Glass, Look.GlassHover, () => Dismissed(c), Cap("close")));
                }
                else if (c.Kind == CardKind.Done)
                {
                    if (s.CanTalk)
                    {
                        actions.Children.Add(Look.Button("\uE720", Say.It("Parler"), Look.Text, Look.Glass, Look.GlassHover, () => Talked(s), Cap("talk")));
                        actions.Children.Add(Look.Button("\uE70F", Say.It("Écrire"), Look.Text, Look.Glass, Look.GlassHover, () => Writing(s)));
                    }
                    actions.Children.Add(Look.Button(null, Say.It(s.CanTalk ? "Ouvrir" : "Voir le résultat"), Look.Text, Look.Glass, Look.GlassHover, () => Opened(s)));
                }
                else if (s.CanTalk && c.Kind != CardKind.Waiting) actions.Children.Add(Look.Button("\uE70F", Say.It("Écrire"), Look.Text, Look.Glass, Look.GlassHover, () => Writing(s)));
                foreach (var button in actions.Children.OfType<Border>()) button.Margin = new Thickness(0, 0, 8, 8);
                texts.Children.Add(actions);
            }

            var grid = new Grid { MinHeight = 128, Background = Brushes.Transparent };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(large == null ? 24 : 178) });
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(48) });
            if (large != null) grid.Children.Add(large);
            Grid.SetColumn(texts, 1);
            grid.Children.Add(texts);
            if (c.Kind != CardKind.Call)
            {
                var close = Look.RoundIcon("\uE8BB", Say.It("Fermer"), () => { if (c.Kind == CardKind.Write) WriteClosed(); else if (c.Kind == CardKind.Share) ItemClosed(); else Dismissed(c); });
                close.VerticalAlignment = VerticalAlignment.Top;
                Grid.SetColumn(close, 2);
                grid.Children.Add(close);
                if ((c.Kind == CardKind.Waiting || c.Kind == CardKind.Done) && !c.Answerable)
                {
                    grid.Cursor = Cursors.Hand;
                    Ui.OnPress(grid, () => Clicked(c));
                }
            }
            return grid;
        }

        // Une combinaison trop longue ferait déborder le bouton : elle reste lisible dans les réglages.
        static string Cap(string name)
        {
            var key = Ui.KeyLabel(Settings.Keys[name]);
            return key.Length > 14 ? "" : key;
        }

        void AddCall(Panel texts, TextBlock title, Card c)
        {
            var top = new DockPanel();
            if (!c.Ended)
            {
                length = Look.Label("0:00", 13, Look.Muted);
                length.Margin = new Thickness(12, 0, 0, 0);
                length.MinWidth = 44;
                length.TextAlignment = TextAlignment.Right;
                Ui.Tabular(length);
                DockPanel.SetDock(length, Dock.Right);
                top.Children.Add(length);
            }
            top.Children.Add(title);
            texts.Children.Add(top);
            if (c.Prompting)
            {
                var cue = Look.Label(Say.It("Dis « Alors ? »"), 28, Look.Clay);
                cue.FontFamily = Look.TitleFont;
                cue.FontWeight = FontWeights.Bold;
                cue.TextWrapping = TextWrapping.Wrap;
                cue.Margin = new Thickness(0, 6, 0, 0);
                texts.Children.Add(cue);
            }
            status = Paragraph(c.Status);
            status.Margin = new Thickness(0, 2, 0, 0);
            if (c.Prompting) status.FontSize = 15;
            texts.Children.Add(status);
            if (c.Ended) return;

            var row = new DockPanel { Margin = new Thickness(0, 14, -8, 0) };
            var hang = Look.Button("\uE778", Say.It("Raccrocher"), Look.Snow, Look.Red, Look.RedHover, () => HungUp(), Cap("talk"));
            hang.Margin = new Thickness(0);
            DockPanel.SetDock(hang, Dock.Right);
            row.Children.Add(hang);
            wave = new VoiceWave { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
            row.Children.Add(wave);
            texts.Children.Add(row);
        }

        void AddWriting(Panel texts, TextBlock title, Card c)
        {
            title.Inlines.Clear();
            title.Inlines.Add(new Run(Say.It("Écrire à ") + c.Session.Name));
            texts.Children.Add(title);
            input = new TextBox
            {
                AcceptsReturn = false,
                TextWrapping = TextWrapping.Wrap,
                MaxLength = 8000,
                MaxHeight = 140,
                MinHeight = 24,
                FontSize = 14,
                Foreground = Look.Text,
                CaretBrush = Look.Text,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                SelectionBrush = Look.Clay,
                Text = draft
            };
            draft = "";
            input.CaretIndex = input.Text.Length;
            Ui.OnKeys(input, () => Submitted(input.Text), () => WriteClosed());
            input.SizeChanged += (o, e) => Aim();
            texts.Children.Add(new Border { Background = Look.Glass, CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 9, 10, 9), Margin = new Thickness(0, 10, 0, 0), Child = input });

            var row = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
            var send = Look.Button("\uE724", Say.It("Envoyer"), Look.Ink, Look.ClayFill, Look.ClayHover, () => Submitted(input.Text));
            send.Margin = new Thickness(0, 0, 14, 0);
            send.VerticalAlignment = VerticalAlignment.Top;
            DockPanel.SetDock(send, Dock.Left);
            row.Children.Add(send);
            status = Look.Label(c.Status, 12.5, Look.Muted);
            status.TextWrapping = TextWrapping.Wrap;
            row.Children.Add(status);
            texts.Children.Add(row);
        }

        public void FocusInput()
        {
            if (input != null) Ui.Focus(input);
        }

        UIElement BuildItem(Card c)
        {
            var item = c.Item;
            var bar = new DockPanel { Margin = new Thickness(20, 0, 12, 10) };
            var close = Look.RoundIcon("\uE8BB", Say.It("Fermer"), () => ItemClosed());
            DockPanel.SetDock(close, Dock.Right);
            bar.Children.Add(close);
            if (item.Code != null) AddTool(bar, Look.Chip(Say.It("Copier"), false, () => Ui.Copy(item.Code)));
            if (item.Path != null) AddTool(bar, Look.Chip(Say.It("Voir dans le dossier"), false, () => Ui.Reveal(item.Path)));
            if (c.Total > 1)
            {
                AddTool(bar, Look.RoundIcon("\uE76C", Say.It("Suivant"), () => ItemTurned(1)));
                AddTool(bar, Look.Label(c.Position + " / " + c.Total, 12.5, Look.Muted));
                AddTool(bar, Look.RoundIcon("\uE76B", Say.It("Précédent"), () => ItemTurned(-1)));
            }
            var name = Look.Label(item.Title, 13.5, Look.Text);
            name.FontWeight = FontWeights.SemiBold;
            bar.Children.Add(name);

            var stack = new StackPanel();
            stack.Children.Add(bar);
            if (item.Picture != null)
                stack.Children.Add(new Image { Source = item.Picture, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, MaxHeight = 560, Margin = new Thickness(20, 0, 20, 0) });
            else if (item.Code != null)
                stack.Children.Add(new Border
                {
                    Background = Look.Well,
                    CornerRadius = new CornerRadius(12),
                    Margin = new Thickness(20, 0, 20, 0),
                    Child = new ScrollViewer
                    {
                        MaxHeight = 480,
                        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                        HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                        Content = new TextBlock { Text = item.Code, FontFamily = Code, FontSize = 13, LineHeight = 19, Foreground = Look.Text, Margin = new Thickness(16, 12, 16, 14) }
                    }
                });
            return new Border { BorderBrush = Look.Line, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(0, 12, 0, 22), Child = stack };
        }

        UIElement BuildAsk(Ask ask)
        {
            var question = ask.Current;
            var stack = new StackPanel();
            var top = new DockPanel { Margin = new Thickness(2, 0, 0, 0) };
            if (ask.Questions.Count > 1)
            {
                var step = Look.Label(Math.Min(ask.Answers.Count + 1, ask.Questions.Count) + " / " + ask.Questions.Count, 12.5, Look.Muted);
                step.VerticalAlignment = VerticalAlignment.Top;
                step.Margin = new Thickness(14, 3, 2, 0);
                DockPanel.SetDock(step, Dock.Right);
                top.Children.Add(step);
            }
            top.Children.Add(new TextBlock { Text = question.Text, FontSize = 15, LineHeight = 21, FontWeight = FontWeights.SemiBold, Foreground = Look.Text, TextWrapping = TextWrapping.Wrap });
            stack.Children.Add(top);

            var options = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
            for (var i = 0; i < question.Options.Count; i++) options.Children.Add(BuildOption(ask, i));
            stack.Children.Add(options);

            var bottom = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
            if (question.Several && !ask.Complete) bottom.Children.Add(Look.Button(null, Say.It("Valider"), Look.Ink, Look.ClayFill, Look.ClayHover, () => Confirmed(ask)));
            if (!ask.Complete && (Ui.SkipsAlone || question.Several || ask.Questions.Count > 1)) bottom.Children.Add(Look.Button(null, Say.It("Passer"), Look.Text, Look.Glass, Look.GlassHover, () => Skipped(ask)));
            if (ask.Answers.Count > 0 && !ask.Busy) bottom.Children.Add(Look.Button(null, Say.It("Retour"), Look.Text, Look.Glass, Look.GlassHover, () => Reconsidered(ask)));
            if (ask.Status != "")
            {
                var state = Look.Label(ask.Status, 13, Look.Soft);
                state.Margin = new Thickness(4, 0, 0, 0);
                bottom.Children.Add(state);
            }
            if (bottom.Children.Count > 0) stack.Children.Add(bottom);
            var scroll = new ScrollViewer { MaxHeight = 520, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = stack, Padding = new Thickness(0, 0, 4, 0) };
            return new Border { BorderBrush = Look.Line, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(22, 14, 16, 20), Child = scroll };
        }

        UIElement BuildPermit(Permit permit)
        {
            var request = permit.Request;
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock { Text = request.Title, FontSize = 15, LineHeight = 21, FontWeight = FontWeights.SemiBold, Foreground = Look.Text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(2, 0, 0, 0) });
            if (request.About != "") stack.Children.Add(new TextBlock { Text = request.About, FontSize = 13, LineHeight = 18, Foreground = Look.Muted, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(2, 2, 0, 0) });
            if (request.Compared)
            {
                var signs = request.Shown.Split('\n').Where(l => l != "").Select(l => l[0]).ToList();
                var tally = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2, 6, 0, -2) };
                var more = Look.Label("+" + signs.Count(s => s == '+'), 12.5, Look.Green);
                more.Margin = new Thickness(0, 0, 10, 0);
                tally.Children.Add(more);
                tally.Children.Add(Look.Label("−" + signs.Count(s => s == '-'), 12.5, Look.Lost));
                stack.Children.Add(tally);
            }
            if (request.Body != "")
                stack.Children.Add(new Border
                {
                    Background = Look.Well,
                    CornerRadius = new CornerRadius(12),
                    Margin = new Thickness(0, 10, 0, 0),
                    Child = new ScrollViewer
                    {
                        MaxHeight = 300,
                        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                        Content = request.Compared ? BuildChanges(request) : new TextBlock { Text = request.Shown, FontFamily = Code, FontSize = 12.5, LineHeight = 18, Foreground = Look.Text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(14, 10, 14, 11) }
                    }
                });

            var bottom = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
            if (CanAnswer(permit.Session) && request.Complete && !permit.Busy)
            {
                bottom.Children.Add(Look.Button(null, Say.It("Autoriser une fois"), Look.Ink, Look.ClayFill, Look.ClayHover, () => Decided(permit, true)));
                bottom.Children.Add(Look.Button(null, Say.It("Refuser"), Look.Text, Look.Glass, Look.GlassHover, () => Decided(permit, false)));
            }
            var said = permit.Status != "" || permit.Busy ? permit.Status : request.Complete ? "" : Say.It("Ouvre la session pour répondre à cette demande.");
            if (said != "")
            {
                var state = Look.Label(said, 13, Look.Soft);
                state.TextWrapping = TextWrapping.Wrap;
                state.MaxWidth = 360;
                state.VerticalAlignment = VerticalAlignment.Center;
                state.Margin = new Thickness(4, 0, 0, 0);
                bottom.Children.Add(state);
            }
            if (bottom.Children.Count > 0) stack.Children.Add(bottom);
            return new Border { BorderBrush = Look.Line, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(20, 14, 20, 20), Child = stack };
        }

        static FrameworkElement BuildChanges(Request request)
        {
            var stack = new StackPanel { Margin = new Thickness(0, 8, 0, 9) };
            var lines = request.Shown.Split('\n');
            for (var i = 0; i < lines.Length;)
            {
                var sign = lines[i] == "" ? ' ' : lines[i][0];
                var from = i;
                while (i < lines.Length && (lines[i] == "" ? ' ' : lines[i][0]) == sign) i++;
                var folded = sign == '=';
                var text = string.Join("\n", lines.Skip(from).Take(i - from).Select(l => folded ? "⋯ " + l.Substring(2) : l));
                stack.Children.Add(new Border
                {
                    Background = sign == '+' ? Look.Added : sign == '-' ? Look.Removed : Brushes.Transparent,
                    Child = new TextBlock { Text = text, FontFamily = Code, FontSize = 12.5, LineHeight = 18, Foreground = sign == '+' || sign == '-' ? Look.Text : Look.Muted, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(14, 1, 14, 1) }
                });
            }
            return stack;
        }

        UIElement BuildOption(Ask ask, int rank)
        {
            var question = ask.Current;
            var option = question.Options[rank];
            var given = ask.Complete && ask.Answers[ask.Answers.Count - 1].Contains(rank);
            var picked = given || ask.Picked.Contains(rank);
            var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var label = new TextBlock { Text = option.Key, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = Look.Text, TextWrapping = TextWrapping.Wrap };
            texts.Children.Add(label);
            if (option.Value != "") texts.Children.Add(new TextBlock { Text = option.Value, FontSize = 12.5, LineHeight = 17, Foreground = Look.Muted, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 1, 0, 0) });
            var mark = new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(question.Several ? 5 : 9), BorderThickness = new Thickness(picked ? 5.5 : 1.5), BorderBrush = picked ? Look.ClayFill : Look.Muted, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 13, 0) };
            var row = new DockPanel();
            DockPanel.SetDock(mark, Dock.Left);
            row.Children.Add(mark);
            row.Children.Add(texts);
            var tile = new Border { Padding = new Thickness(14, 9, 14, 10), Margin = new Thickness(0, 0, 0, 6), CornerRadius = new CornerRadius(13), Background = Look.Glass, Child = row };
            if (!ask.Busy && !ask.Complete) Look.Interactive(tile, Look.Glass, Look.GlassHover, () => Picked(ask, rank));
            else if (!picked) tile.Opacity = 0.45;
            return tile;
        }

        static void AddTool(Panel bar, FrameworkElement tool)
        {
            tool.Margin = new Thickness(0, 0, 6, 0);
            tool.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(tool, Dock.Right);
            bar.Children.Add(tool);
        }

        UIElement BuildList()
        {
            var rows = new StackPanel { Margin = new Thickness(10, 0, 10, 0) };
            foreach (var s in sessions.Where(x => x.State != State.Idle)) rows.Children.Add(BuildRow(s));
            foreach (var s in sessions.Where(x => x.State == State.Idle).Take(RecentIdle)) rows.Children.Add(BuildRow(s));
            var idle = Count(State.Idle) - RecentIdle;
            if (idle > 0)
            {
                var rest = Look.Label(idle + (idle > 1 ? Say.It(" autres sessions au repos") : Say.It(" autre session au repos")), 12.5, Look.Muted);
                rest.Margin = new Thickness(14, 8, 14, 0);
                rows.Children.Add(rest);
            }
            var stack = new StackPanel();
            var list = new ScrollViewer { MaxHeight = 360, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = rows };
            Ui.KeepScroll(list, scrolled, at => scrolled = at);
            stack.Children.Add(list);
            var total = Total();
            if (total != "")
            {
                var spent = Look.Label(total, 12.5, Look.Muted);
                spent.Margin = new Thickness(24, 12, 24, 0);
                if (Tokens.Today.Cached > 0) Ui.Tip(spent, string.Format(Say.It("Sans compter {0} relus depuis le cache."), Usage.Short(Tokens.Today.Cached)));
                stack.Children.Add(spent);
            }
            if (Updates.Newer != "")
            {
                var news = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(24, 12, 24, 0) };
                var text = Look.Label(string.Format(Say.It("Klaybou {0} est sorti"), Updates.Newer), 13, Look.Text);
                text.VerticalAlignment = VerticalAlignment.Center;
                text.Margin = new Thickness(0, 0, 12, 0);
                news.Children.Add(text);
                var get = Look.Chip(Say.It("Télécharger"), false, Updates.Open);
                get.Margin = new Thickness(0);
                news.Children.Add(get);
                stack.Children.Add(news);
            }
            return new Border { BorderBrush = Look.Line, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(0, 10, 0, 18), Child = stack };
        }

        string Total()
        {
            if (Tokens == null || !Settings.Tokens || Tokens.Today.Fresh == 0) return "";
            return string.Format(Say.It("{0} tokens aujourd'hui, dont {1} écrits par Claude"), Usage.Short(Tokens.Today.Fresh), Usage.Short(Tokens.Today.Written)) + (Prices.Shown ? "  ·  " + Prices.Text(Tokens.Today.Cost) : "");
        }

        string Spent(Session s)
        {
            var usage = Tokens == null || !Settings.Tokens ? null : Tokens.Of(s.Id);
            return usage == null || usage.Fresh == 0 ? "" : Usage.Short(usage.Fresh) + " tokens" + (Prices.Shown ? "  ·  " + Prices.Text(usage.Cost).Substring(2) : "");
        }

        UIElement BuildRow(Session s)
        {
            var mark = new StateMark(s.State, new Thickness(0, 0, 14, 0));
            rowMarks.Add(mark);
            var side = Look.Label((s.State == State.Waiting ? Say.It("T'attend") : s.State == State.Working ? Say.It("En cours") : s.State == State.Done ? Say.It("Finie") : Say.It("Au repos")) + ", " + Age(s), 12.5, s.State == State.Waiting ? Look.Clay : Look.Muted);
            FrameworkElement end = side;
            var cost = Spent(s);
            if (cost != "")
            {
                var tokens = Look.Label(cost, 12.5, Look.Muted);
                side.HorizontalAlignment = tokens.HorizontalAlignment = HorizontalAlignment.Right;
                var lines = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                lines.Children.Add(side);
                lines.Children.Add(tokens);
                end = lines;
            }
            end.Margin = new Thickness(16, 0, 0, 0);
            var name = Look.Label(s.Name, 14, Look.Text);
            name.FontWeight = FontWeights.SemiBold;
            var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            texts.Children.Add(name);
            if (s.Detail != "")
            {
                var detail = Look.Label(s.Detail, 12.5, Look.Muted);
                detail.Margin = new Thickness(0, 1, 0, 0);
                texts.Children.Add(detail);
            }
            var dock = new DockPanel();
            DockPanel.SetDock(mark, Dock.Left);
            DockPanel.SetDock(end, Dock.Right);
            dock.Children.Add(mark);
            if (s.CanTalk)
            {
                foreach (var button in new[] { Look.RowButton("\uE720", Say.It("Parler à Claude"), () => Talked(s)), Look.RowButton("\uE70F", Say.It("Écrire à Claude"), () => Writing(s)) })
                {
                    DockPanel.SetDock(button, Dock.Right);
                    dock.Children.Add(button);
                }
            }
            dock.Children.Add(end);
            dock.Children.Add(texts);
            var row = new Border { MinHeight = 44, Padding = new Thickness(14, 6, 8, 7), CornerRadius = new CornerRadius(12), Child = dock };
            Look.Interactive(row, Brushes.Transparent, Look.RowHover, () => Chosen(s));
            return row;
        }

        static bool CanAnswer(Session s) { return s.CanTalk || Ui.AnswersByPage && s.Page != null; }

        static TextBlock Paragraph(string text)
        {
            var t = Look.Label(text, 14, Look.Soft);
            t.TextWrapping = TextWrapping.Wrap;
            t.LineHeight = 20;
            t.MaxHeight = 60;
            t.Margin = new Thickness(0, 6, 0, 0);
            return t;
        }

        static string Age(Session s)
        {
            var span = DateTime.UtcNow - s.Since;
            if (span.TotalMinutes < 1) return Say.It("à l'instant");
            if (span.TotalHours < 1) return (int)span.TotalMinutes + " min";
            return (int)span.TotalHours + " h";
        }
    }
}
