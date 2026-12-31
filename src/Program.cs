using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace Klaybou
{
    public class OverlayWindow : Window
    {
        static readonly TimeSpan ToastLength = TimeSpan.FromSeconds(8);
        static readonly TimeSpan ShortestFrame = TimeSpan.FromMilliseconds(7);
        static readonly TimeSpan CountEvery = TimeSpan.FromSeconds(15);
        static readonly TimeSpan ReplyLength = TimeSpan.FromSeconds(25);
        static readonly TimeSpan SentLength = TimeSpan.FromSeconds(2.5);
        static readonly TimeSpan FeedLength = TimeSpan.FromMinutes(20);
        static readonly TimeSpan FarewellLength = TimeSpan.FromSeconds(4);
        static readonly TimeSpan ShortestReported = TimeSpan.FromSeconds(30), RingLength = TimeSpan.FromSeconds(20);

        readonly string home;
        readonly SessionReader reader;
        readonly TokenCounter tokens;
        DateTime counted;
        readonly OverlayView view = new OverlayView();
        readonly HashSet<string> hidden = new HashSet<string>();
        readonly Dictionary<string, State> previous = new Dictionary<string, State>();
        readonly Dictionary<string, DateTime> began = new Dictionary<string, DateTime>();
        readonly Beat animation = new Beat();
        readonly Stopwatch demo = new Stopwatch();
        List<Session> live = new List<Session>();
        Session toast;
        DateTime toastEnd;
        bool toastIsReply, toastRings;
        VoiceCall call;
        Message message;
        volatile Feed feed;
        DateTime feedEnd;
        readonly Dictionary<string, DateTime> awaited = new Dictionary<string, DateTime>();
        readonly List<Shared> items = new List<Shared>();
        int shownItem;
        DateTime? callEnded;
        TimeSpan lastFrame;
        bool gliding;
        int reading;
        const int MaxItems = 12;
        Session exchange;
        Card shown;
        DateTime? messageSent;
        int ticks;
        readonly bool test;
        Companion companion;
        CustomizeWindow customize;
        readonly Bookkeeper books;
        ConsumptionWindow consumption;
        Ask ask;
        Permit permit;
        Launch? launch;
        string mic = Settings.Mic;
        Rect placed;
        volatile bool claudeOpen = true;

        public OverlayWindow(string home, bool startWithDemo, bool test)
        {
            this.test = test;
            this.home = home;
            reader = new SessionReader(home);
            view.Tokens = tokens = new TokenCounter(home);
            Title = "Klaybou";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            Width = OverlayView.SmallWidth;
            Height = OverlayView.SmallHeight;
            Content = view;

            if (!test) Shortcuts.Listen();
            Shortcuts.Pressed += OnShortcut;
            view.Clicked += OnCardClicked;
            view.Dismissed += c => Dismiss(c.Session);
            view.Opened += Open;
            view.Chosen += s => { if (s.State == State.Waiting) Talk(s); else Open(s); };
            view.Talked += s => Talk(s);
            view.PickedUp += s => Talk(s, true);
            view.HungUp += () => { if (call != null) call.HangUp(); };
            view.Writing += Write;
            view.Submitted += Submit;
            view.WriteClosed += CloseMessage;
            view.ItemClosed += () => { items.Clear(); Render(); };
            view.ItemTurned += step => { shownItem = (shownItem + step + items.Count) % items.Count; Render(); };
            view.Customizing += Customize;
            view.Toggled += SetPace;
            view.Counting += ShowTokens;
            view.Picked += Pick;
            view.Confirmed += a => { a.Confirm(); Reply(a); };
            view.Skipped += a => { a.Skip(); Reply(a); };
            view.Decided += (p, allow) => { if (p.Ready) Answer.Decide(p, allow); Render(); };
            view.Reconsidered += a => { a.Back(); Render(); };
            books = new Bookkeeper(home);
            Settings.Changed += Adopt;
            Closed += (s, e) =>
            {
                Settings.Changed -= Adopt;
                Shortcuts.Pressed -= OnShortcut;
                Glide(false);
                if (companion != null) companion.Close();
                if (customize != null) customize.Close();
                if (consumption != null) consumption.Close();
            };
            Loaded += (s, e) =>
            {
                Adopt();
                if (test || Settings.Guided) return;
                Settings.Guided = true;
                Settings.Save();
                ShowGuide();
            };

            animation.Tick += seconds => Advance(seconds, Settings.Flat ? seconds : Math.Min(seconds, 0.1));
            var refresh = new DispatcherTimer { Interval = TimeSpan.FromSeconds(0.5) };
            refresh.Tick += (s, e) => Refresh();
            refresh.Start();
            if (startWithDemo) StartDemo();
            Refresh();
        }

        void Advance(double step, double glide)
        {
            if (call != null || demo.IsRunning) Render();
            view.Tick(glide);
            if (companion != null) companion.Tick(step);
            SetPace();
        }

        // Un minuteur donne des images irrégulières ; les mouvements suivent donc le rythme de l'écran.
        void Glide(bool on)
        {
            if (on == gliding) return;
            gliding = on;
            lastFrame = TimeSpan.Zero;
            if (on) CompositionTarget.Rendering += OnFrame;
            else CompositionTarget.Rendering -= OnFrame;
        }

        void OnFrame(object sender, EventArgs e)
        {
            var at = ((RenderingEventArgs)e).RenderingTime;
            if (at - lastFrame < ShortestFrame) return;
            var step = lastFrame == TimeSpan.Zero ? ShortestFrame.TotalSeconds : Math.Min((at - lastFrame).TotalSeconds, 0.034);
            lastFrame = at;
            Advance(step, step);
        }

        void SetPace()
        {
            Place();
            var awake = Settings.Launch != Launch.Claude || claudeOpen || demo.IsRunning || customize != null || call != null || message != null;
            Reveal(this, awake && !view.Hidden);
            if (companion != null) Reveal(companion, awake);
            Glide(awake && view.Moving);
            var fps = awake && !gliding ? Math.Max(view.FramesPerSecond, companion == null ? 0 : companion.Rate) : 0;
            if (fps > 0) animation.Interval = 1.0 / fps;
            animation.Running = fps > 0;
        }

        public void StartDemo()
        {
            previous.Clear();
            hidden.RemoveWhere(k => k.StartsWith("demo-"));
            toast = null;
            view.Expanded = false;
            demo.Restart();
            Render();
        }

        public void Customize() { Customize(null); }

        public void ShowGuide() { Customize(CustomizeWindow.GuidePage); }

        void Customize(string page)
        {
            view.Expanded = false;
            Render();
            if (customize == null)
            {
                customize = new CustomizeWindow();
                customize.Closed += (s, e) => customize = null;
                customize.Quitting += Close;
                customize.Show();
            }
            if (page != null) customize.Turn(page);
            customize.Activate();
        }

        public void ShowTokens()
        {
            view.Expanded = false;
            Render();
            if (consumption == null)
            {
                consumption = new ConsumptionWindow(books);
                consumption.Closed += (s, e) => consumption = null;
                consumption.Show();
            }
            consumption.Activate();
        }

        void Adopt()
        {
            if (Settings.Free && companion == null)
            {
                companion = new Companion();
                companion.Clicked += () => { view.Expanded = !view.Expanded; Render(); };
                companion.Customizing += Customize;
                companion.Moved += () => { Lean(); Place(); };
                companion.Show();
            }
            else if (!Settings.Free && companion != null)
            {
                companion.Close();
                companion = null;
            }
            if (companion != null) companion.Restyle();
            Lean();
            view.Restyle();
            if (mic != Settings.Mic)
            {
                mic = Settings.Mic;
                if (!test && mic == "") ThreadPool.QueueUserWorkItem(_ => Mics.Route("claude", ""));
            }
            if (!test && launch != Settings.Launch)
            {
                launch = Settings.Launch;
                Setup.FollowLaunch();
            }
            Render();
        }

        void Lean()
        {
            if (companion == null) return;
            var spot = companion.Spot;
            var middle = new Point(spot.X + spot.Width / 2, spot.Y + spot.Height / 2);
            var right = middle.X < SystemParameters.PrimaryScreenWidth / 2;
            var height = middle.Y < SystemParameters.PrimaryScreenHeight / 3 ? 0 : middle.Y > SystemParameters.PrimaryScreenHeight * 2 / 3 ? 1 : 0.5;
            if (view.FloatsRight == right && view.FloatHeight == height) return;
            view.FloatsRight = right;
            view.FloatHeight = height;
            view.Restyle();
        }

        static void Reveal(Window window, bool shown)
        {
            if (shown && !window.IsVisible) window.Show();
            else if (!shown && window.IsVisible) window.Hide();
        }

        void Refresh()
        {
            Native.KeepOnTop(new WindowInteropHelper(this).Handle);
            if (companion != null) Native.KeepOnTop(new WindowInteropHelper(companion).Handle);
            Render();
            if (++ticks % 4 != 1) return;
            if (Interlocked.Exchange(ref reading, 1) == 1) return;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    ParkedWindow.Rescue();
                    claudeOpen = Settings.Launch != Launch.Claude || ClaudeApp.IsOpen();
                    var sessions = reader.Read();
                    var music = Music.IsPlaying();
                    var source = feed;
                    var fresh = source == null ? new List<Shared>() : source.Poll();
                    Dispatcher.BeginInvoke(new Action(() => { live = sessions; view.Music = music; if (source == feed) Show(fresh); Render(); }));
                    if (Settings.Tokens && DateTime.UtcNow - counted > CountEvery)
                    {
                        tokens.Poll();
                        counted = DateTime.UtcNow;
                    }
                    if (!test) Updates.Look();
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                finally { Interlocked.Exchange(ref reading, 0); }
            });
        }

        void Render()
        {
            var sessions = live;
            if (demo.IsRunning)
            {
                var t = demo.Elapsed.TotalSeconds;
                if (t < Demo.Length)
                {
                    sessions = Demo.At(t);
                    view.Expanded = Demo.ListOpen(t);
                }
                else
                {
                    demo.Reset();
                    previous.Clear();
                    toast = null;
                    view.Expanded = false;
                }
            }

            foreach (var s in sessions)
            {
                State before;
                var known = previous.TryGetValue(s.Id, out before);
                if (s.State == State.Working && !(known && (before == State.Working || before == State.Waiting))) began[s.Id] = DateTime.UtcNow;
                var rings = known && s.State == State.Done && before == State.Working && Rings(s);
                if (rings || known && s.State == State.Done && before == State.Working && (Settings.Toasts || demo.IsRunning))
                {
                    toast = s;
                    toastEnd = DateTime.UtcNow + (rings ? RingLength : ToastLength);
                    toastIsReply = false;
                    toastRings = rings;
                }
                DateTime asked;
                if (s.State == State.Done && awaited.TryGetValue(s.Id, out asked) && s.Since > asked)
                {
                    awaited.Remove(s.Id);
                    toast = s;
                    toastEnd = DateTime.UtcNow + ReplyLength;
                    toastIsReply = true;
                    toastRings = false;
                }
                previous[s.Id] = s.State;
            }
            if (toast != null && DateTime.UtcNow > toastEnd) toast = null;

            if (message != null && message.Sent)
            {
                if (messageSent == null) messageSent = DateTime.UtcNow;
                if (DateTime.UtcNow - messageSent.Value > SentLength) CloseMessage();
            }
            if (call != null && call.Phase != CallPhase.Ended) feedEnd = DateTime.UtcNow + FeedLength;
            if (feed != null && DateTime.UtcNow > feedEnd) feed = null;
            if (call != null && call.ItemDone)
            {
                items.Clear();
                call.ItemDone = false;
            }
            if (call != null) call.ItemOpen = items.Count > 0 && call.Phase == CallPhase.Live;

            var card = WithAsk(WithItem(CurrentCard(sessions)), sessions);
            shown = card;
            if (card != null && card.Ringing && Settings.Chimes) Bell.Ring();
            else Bell.Hush();
            view.Update(sessions, card);
            if (companion != null) companion.Update(sessions, card, view.Music);
            SetPace();
        }

        Card WithItem(Card card)
        {
            if (items.Count == 0 || demo.IsRunning) return card;
            if (card == null) card = new Card { Kind = CardKind.Share, Session = exchange };
            if (card.Session.Id != exchange.Id || card.Kind == CardKind.Write) return card;
            card.Item = items[shownItem];
            card.Position = shownItem + 1;
            card.Total = items.Count;
            return card;
        }

        void Follow(Session s)
        {
            exchange = s;
            items.Clear();
            feed = new Feed(home, s.Id);
            feedEnd = DateTime.UtcNow + FeedLength;
        }

        void Show(List<Shared> fresh)
        {
            if (fresh.Count == 0) return;
            items.AddRange(fresh);
            if (items.Count > MaxItems) items.RemoveRange(0, items.Count - MaxItems);
            shownItem = items.Count - 1;
        }

        void Write(Session s)
        {
            if (s.Link == null || message != null || call != null && call.Phase != CallPhase.Ended) return;
            Leave(s);
            messageSent = null;
            message = new Message(s, Win.GetForegroundWindow());
            Render();
            Native.LetFocus(new WindowInteropHelper(this).Handle, true);
            Activate();
            Win.Activate(new WindowInteropHelper(this).Handle);
            Dispatcher.BeginInvoke(new Action(view.FocusInput), DispatcherPriority.Input);
        }

        void Submit(string text)
        {
            if (message == null || message.Busy || message.Sent || text.Trim() == "") return;
            Follow(message.Session);
            message.Send(text);
            awaited[message.Session.Id] = DateTime.UtcNow;
            Render();
        }

        void CloseMessage()
        {
            if (message == null || message.Busy) return;
            if (!message.Sent) awaited.Remove(message.Session.Id);
            GiveFocusBack();
            message = null;
            Native.LetFocus(new WindowInteropHelper(this).Handle, false);
            Render();
        }

        void GiveFocusBack()
        {
            if (IsActive && Win.IsWindow(message.Before)) Win.Activate(message.Before);
        }

        void Pick(Ask given, int option)
        {
            given.Pick(option);
            Reply(given);
        }

        void Reply(Ask given)
        {
            if (given.Complete && !given.Busy && !given.Sent) Answer.Send(given);
            Render();
        }

        // Une même question garde ses réponses déjà données tant que Claude attend.
        Card WithAsk(Card card, List<Session> sessions)
        {
            if (card == null || demo.IsRunning && ask == null || card.Kind != CardKind.Waiting && card.Kind != CardKind.Call || card.Ended) return card;
            var asking = sessions.FirstOrDefault(s => s.Id == card.Session.Id && s.State == State.Waiting && s.Questions.Count > 0);
            if (asking == null) return WithPermit(card, sessions);
            if (ask == null || ask.Id != asking.AskId) ask = new Ask(asking);
            if (ask.Sent)
            {
                hidden.Add(AlertKey(asking));
                return card.Kind == CardKind.Call ? card : null;
            }
            card.Ask = ask;
            return card;
        }

        Card WithPermit(Card card, List<Session> sessions)
        {
            var asking = sessions.FirstOrDefault(s => s.Id == card.Session.Id && s.State == State.Waiting && s.Request != null);
            if (asking == null) return card;
            if (permit == null || permit.Request.Id != asking.Request.Id) permit = new Permit(asking);
            if (permit.Sent)
            {
                hidden.Add(AlertKey(asking));
                return card.Kind == CardKind.Call ? card : null;
            }
            card.Permit = permit;
            return card;
        }

        Card CurrentCard(List<Session> sessions)
        {
            if (demo.IsRunning)
            {
                var acted = Demo.CallAt(demo.Elapsed.TotalSeconds);
                if (acted != null) return acted;
            }
            if (call != null)
            {
                var ended = call.Phase == CallPhase.Ended;
                if (ended && callEnded == null) callEnded = DateTime.UtcNow;
                if (callEnded == null || DateTime.UtcNow - callEnded.Value < FarewellLength)
                    return new Card { Kind = CardKind.Call, Session = call.Session, Status = call.Status, Ended = ended, Prompting = call.Prompting, Level = call.Level, ClaudeTalking = call.ClaudeTalking, Length = call.Length };
                hidden.Remove(AlertKey(call.Session));
                items.Clear();
                call = null;
                callEnded = null;
            }
            if (message != null) return new Card { Kind = CardKind.Write, Session = message.Session, Status = message.Status, Busy = message.Busy || message.Sent };
            var waiting = sessions.LastOrDefault(s => s.State == State.Waiting && !hidden.Contains(AlertKey(s)));
            if (waiting != null) return new Card { Kind = CardKind.Waiting, Session = waiting };
            return toast != null ? new Card { Kind = CardKind.Done, Session = toast, Reply = toastIsReply, Ringing = toastRings } : null;
        }

        void OnCardClicked(Card card)
        {
            if (card.Kind == CardKind.Waiting) Talk(card.Session);
            else if (card.Kind == CardKind.Done) Open(card.Session);
        }

        void Talk(Session s, bool reports = false)
        {
            Leave(s);
            if (s.Link == null || call != null && call.Phase != CallPhase.Ended) return;
            callEnded = null;
            Follow(s);
            call = new VoiceCall(s, home, reports);
            call.Start();
            Render();
        }

        void OnShortcut(string name)
        {
            if (demo.IsRunning) return;
            if (name == "list") view.Expanded = !view.Expanded;
            else if (name == "close") CloseShown();
            else if (call != null && call.Phase != CallPhase.Ended) call.HangUp();
            else
            {
                var target = Partner();
                if (target != null) Talk(target, shown != null && shown.Ringing);
            }
            Render();
        }

        // La session de la carte affichée, sinon la dernière à qui on a parlé, sinon la plus récente.
        Session Partner()
        {
            if (shown != null && shown.Session != null && shown.Session.CanTalk) return shown.Session;
            var able = live.Where(s => s.CanTalk).ToList();
            return able.FirstOrDefault(s => exchange != null && s.Id == exchange.Id) ?? able.OrderByDescending(s => s.Since).FirstOrDefault();
        }

        void CloseShown()
        {
            if (items.Count > 0) items.Clear();
            else if (message != null) CloseMessage();
            else if (shown != null && shown.Kind != CardKind.Call) Dismiss(shown.Session);
            else view.Expanded = false;
        }

        bool Rings(Session s)
        {
            DateTime start;
            return Settings.Rings && !test && !demo.IsRunning && s.CanTalk && began.TryGetValue(s.Id, out start) && DateTime.UtcNow - start > ShortestReported
                && (call == null || call.Phase == CallPhase.Ended) && message == null && !ClaudeApp.IsInFront() && !Microphone.UsedByClaude();
        }

        void Leave(Session s)
        {
            view.Expanded = false;
            if (s.State == State.Done) reader.MarkSeen(s);
            Dismiss(s);
        }

        static string AlertKey(Session s) { return s.Id + "|" + s.AskId + s.Detail; }

        void Dismiss(Session s)
        {
            if (s.State == State.Waiting) hidden.Add(AlertKey(s));
            else toast = null;
            Render();
        }

        void Open(Session s)
        {
            Leave(s);
            if (s.Page != null) Process.Start(new ProcessStartInfo(s.Page) { UseShellExecute = true });
        }

        void Place()
        {
            // Agrandir la fenêtre vers le haut ou la gauche fait clignoter une image : là, elle garde sa taille.
            var steady = Settings.Spot != Spot.Top && Settings.Spot != Spot.TopLeft;
            var size = new Size((steady || view.NeedsWidth ? OverlayView.FullWidth : OverlayView.SmallWidth) * Settings.Size, (steady || view.NeedsRoom ? OverlayView.FullHeight : OverlayView.SmallHeight) * Settings.Size);
            var target = new Rect(Corner(size), size);
            if (target == placed) return;
            placed = target;
            Native.Place(this, target);
        }

        Point Corner(Size size)
        {
            var room = SystemParameters.WorkArea;
            double wide = SystemParameters.PrimaryScreenWidth, tall = SystemParameters.PrimaryScreenHeight;
            if (companion != null)
            {
                const double overlap = 6;
                var spot = companion.Spot;
                return new Point(view.FloatsRight ? spot.Right - overlap : spot.Left - size.Width + overlap,
                    view.FloatHeight == 0 ? spot.Top : view.FloatHeight == 1 ? spot.Bottom - size.Height : spot.Top + (spot.Height - size.Height) / 2);
            }
            switch (Settings.Spot)
            {
                case Spot.TopLeft: return new Point(room.Left, room.Top);
                case Spot.TopRight: return new Point(room.Right - size.Width, room.Top);
                case Spot.Left: return new Point(room.Left, room.Top + (room.Height - size.Height) / 2);
                case Spot.Right: return new Point(room.Right - size.Width, room.Top + (room.Height - size.Height) / 2);
                case Spot.BottomLeft: return new Point(room.Left, (Settings.OnTaskbar ? tall : room.Bottom) - size.Height);
                case Spot.Bottom: return new Point((wide - size.Width) / 2, (Settings.OnTaskbar ? tall : room.Bottom) - size.Height);
                case Spot.BottomRight: return new Point(room.Right - size.Width, (Settings.OnTaskbar ? tall : room.Bottom) - size.Height);
                default: return new Point((wide - size.Width) / 2, room.Top);
            }
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            Native.NeverTakeFocus(new WindowInteropHelper(this).Handle);
        }
    }

    static class Native
    {
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int index);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int index, int value);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hgt, uint flags);

        const int ExStyle = -20, NoActivate = 0x08000000, ToolWindow = 0x80;
        const uint NoSize = 1, NoMove = 2, NoActivatePos = 0x10, NoOrder = 4;

        public static void NeverTakeFocus(IntPtr h)
        {
            SetWindowLong(h, ExStyle, GetWindowLong(h, ExStyle) | NoActivate | ToolWindow);
        }

        public static void Place(Window window, Rect at)
        {
            var source = PresentationSource.FromVisual(window) as HwndSource;
            if (source == null || source.CompositionTarget == null)
            {
                window.Left = at.X;
                window.Top = at.Y;
                window.Width = at.Width;
                window.Height = at.Height;
                return;
            }
            var pixels = source.CompositionTarget.TransformToDevice;
            var corner = pixels.Transform(at.TopLeft);
            var size = pixels.Transform((Vector)at.Size);
            SetWindowPos(source.Handle, IntPtr.Zero, (int)Math.Round(corner.X), (int)Math.Round(corner.Y), (int)Math.Ceiling(size.X), (int)Math.Ceiling(size.Y), NoActivatePos | NoOrder);
        }

        public static void LetFocus(IntPtr h, bool allowed)
        {
            var style = GetWindowLong(h, ExStyle);
            SetWindowLong(h, ExStyle, allowed ? style & ~NoActivate : style | NoActivate);
        }

        public static void KeepOnTop(IntPtr h)
        {
            if (h != IntPtr.Zero) SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, NoSize | NoMove | NoActivatePos);
        }
    }

    static class Capture
    {
        const int Width = 800, Height = 470, Fps = 20;

        public static void Run(string folder)
        {
            Directory.CreateDirectory(folder);
            var view = new OverlayView();
            var scene = new Grid { Width = Width, Height = Height, Background = Backdrop() };
            view.VerticalAlignment = VerticalAlignment.Top;
            scene.Children.Add(view);

            for (var i = 0; i < Demo.Length * Fps; i++)
            {
                var t = (double)i / Fps;
                var sessions = Demo.At(t);
                view.Expanded = Demo.ListOpen(t);
                var card = Demo.CallAt(t);
                var waiting = sessions.FirstOrDefault(s => s.State == State.Waiting);
                if (card == null && waiting != null) card = new Card { Kind = CardKind.Waiting, Session = waiting };
                if (card == null && t >= 3 && t < 9) card = new Card { Kind = CardKind.Done, Session = sessions.First(s => s.State == State.Done) };
                view.Update(sessions, card);
                view.Tick(1.0 / Fps);

                scene.Measure(new Size(Width, Height));
                scene.Arrange(new Rect(0, 0, Width, Height));
                scene.UpdateLayout();
                var bitmap = new RenderTargetBitmap(Width, Height, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(scene);
                var png = new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(bitmap));
                using (var file = File.Create(Path.Combine(folder, i.ToString("000") + ".png"))) png.Save(file);
            }
        }

        static Brush Backdrop()
        {
            var g = new DrawingGroup();
            using (var dc = g.Open())
            {
                dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(0x5B, 0x86, 0xA8), Color.FromRgb(0xC9, 0xD8, 0xD2), 90), null, new Rect(0, 0, Width, Height));
                dc.DrawGeometry(new SolidColorBrush(Color.FromRgb(0x6F, 0x8F, 0x8C)), null, Geometry.Parse("M0,370 L140,270 L250,335 L400,215 L550,345 L670,280 L800,355 L800,470 L0,470 Z"));
                dc.DrawGeometry(new SolidColorBrush(Color.FromRgb(0x3F, 0x5E, 0x4B)), null, Geometry.Parse("M0,415 L190,385 L420,420 L630,390 L800,412 L800,470 L0,470 Z"));
            }
            return new DrawingBrush(g);
        }
    }

    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            AppContext.SetSwitch("Switch.System.IO.UseLegacyPathHandling", false);
            AppContext.SetSwitch("Switch.System.IO.BlockLongPaths", false);
            return Run(args);
        }

        // À part : charger WPF dans Main figerait l'ancienne gestion des chemins avant ces réglages.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static int Run(string[] args)
        {
            var language = Option(args, "--lang");
            Setup.Data = Option(args, "--data") ?? Setup.Data;
            if (language != null) Settings.Speak(language);

            var capture = Option(args, "--capture");
            if (capture != null) { Capture.Run(capture); return 0; }

            var wav = Option(args, "--hear");
            if (wav != null)
            {
                using (var output = new StreamWriter(Console.OpenStandardOutput()))
                using (var ear = new Ear())
                    output.WriteLine(Path.GetFileName(wav) + " : " + string.Join(" | ", ear.HearFile(wav)));
                return 0;
            }

            var home = Option(args, "--home")
                ?? Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR")
                ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude");

            var test = args.Contains("--home");
            if (args.Contains("--tokens"))
            {
                var counter = new TokenCounter(home);
                counter.Poll();
                using (var output = new StreamWriter(Console.OpenStandardOutput())) output.WriteLine("{0} {1} {2}", counter.Today.Read, counter.Today.Written, counter.Today.Cached);
                return 0;
            }
            if (args.Contains("--list"))
            {
                using (var output = new StreamWriter(Console.OpenStandardOutput()))
                    foreach (var s in new SessionReader(home).Read())
                        output.WriteLine("{0,-8} {1} | {2}", s.State, s.Name, s.Detail);
                return 0;
            }

            bool first;
            AppDomain.CurrentDomain.ProcessExit += (s, e) => ParkedWindow.RestoreAny();
            using (var gate = new Mutex(true, "Klaybou" + (test ? "-test" : ""), out first))
            {
                if (!first && (test || Setup.IsInstalled || !Prompt.Ask("Klaybou est déjà lancé. Le remplacer par cette version ? Tes réglages sont gardés.", "Remplacer"))) return 1;
                if (!first) return Install() ? 0 : 1;
                if (!test && !Settings.Saved)
                {
                    var closed = false;
                    var install = Setup.IsInstalled ? null : Prompt.Install(out closed);
                    if (closed) return 1;
                    if (install != null) Settings.Launch = install.Value;
                    else if (Setup.StartsWithWindows) Settings.Launch = Launch.Windows;
                    Settings.Save();
                    if (install != null)
                    {
                        gate.ReleaseMutex();
                        gate.Dispose();
                        return Install() ? 0 : 1;
                    }
                }
                else if (!test && !Setup.IsInstalled && Setup.HasOlderCopy && Prompt.Ask("Mettre à jour Klaybou avec cette version ? Tes réglages sont gardés.", "Mettre à jour"))
                {
                    gate.ReleaseMutex();
                    gate.Dispose();
                    return Install() ? 0 : 1;
                }
                var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
                var window = new OverlayWindow(home, args.Contains("--demo"), test);
                using (var tray = Tray(window))
                {
                    app.Run(window);
                    tray.Visible = false;
                }
            }
            return 0;
        }

        static bool Install()
        {
            try
            {
                Process.Start(Setup.Install());
                return true;
            }
            catch (Exception e)
            {
                Prompt.Tell(Say.It("L'installation n'a pas marché : ") + e.Message);
                return false;
            }
        }

        static string Option(string[] args, string name)
        {
            var i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        static Forms.NotifyIcon Tray(OverlayWindow window)
        {
            var menu = new Forms.ContextMenuStrip();
            var spoken = Say.Language;
            FillTray(menu, window);
            var icon = new Forms.NotifyIcon { Icon = TrayIcon(), Text = Settings.Name, ContextMenuStrip = menu, Visible = true };
            icon.DoubleClick += (s, e) => window.Customize();
            Settings.Changed += () =>
            {
                icon.Text = Settings.Name;
                if (spoken == Say.Language) return;
                spoken = Say.Language;
                FillTray(menu, window);
            };
            return icon;
        }

        static void FillTray(Forms.ContextMenuStrip menu, OverlayWindow window)
        {
            menu.Items.Clear();
            menu.Items.Add(Say.It("Paramètres"), null, (s, e) => window.Customize());
            menu.Items.Add(Say.It("Voir mes tokens"), null, (s, e) => window.ShowTokens());
            menu.Items.Add(Say.It("Que lui demander ?"), null, (s, e) => window.ShowGuide());
            menu.Items.Add(Say.It("Lancer la démo"), null, (s, e) => window.StartDemo());
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add(Say.It("Désinstaller…"), null, (s, e) =>
            {
                if (!Prompt.Ask("Désinstaller Klaybou ? Tes réglages seront supprimés aussi.", "Désinstaller")) return;
                Setup.Uninstall();
                window.Close();
            });
            menu.Items.Add(Say.It("Quitter"), null, (s, e) => window.Close());
        }

        static System.Drawing.Icon TrayIcon()
        {
            using (var file = Assembly.GetExecutingAssembly().GetManifestResourceStream("klaybou.ico")) return new System.Drawing.Icon(file, Forms.SystemInformation.SmallIconSize);
        }
    }
}
