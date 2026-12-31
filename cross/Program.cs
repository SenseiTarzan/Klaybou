using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;
using Avalonia.Themes.Simple;

namespace Klaybou;

public class OverlayWindow : Pane
{
    static readonly TimeSpan ToastLength = TimeSpan.FromSeconds(8);

    readonly SessionReader reader;
    readonly TokenCounter tokens;
    DateTime counted;
    readonly OverlayView view = new();
    readonly LayoutTransformControl holder = new();
    readonly HashSet<string> hidden = new();
    readonly Dictionary<string, State> previous = new();
    readonly Beat animation = new();
    readonly DispatcherTimer refresh = new() { Interval = TimeSpan.FromSeconds(0.5) };
    readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew(), demo = new();
    List<Session> live = new();
    Session toast;
    Permit permit;
    Ask ask;
    Card shown;
    DateTime toastEnd;
    static readonly TimeSpan ShortestFrame = TimeSpan.FromMilliseconds(7);
    static readonly TimeSpan OutlineEvery = TimeSpan.FromSeconds(0.2);
    TimeSpan lastMove, lastOutline;
    TimeSpan? lastFrame;
    bool gliding, framing;
    Companion companion;
    CustomizeWindow customize;
    readonly Bookkeeper books;
    ConsumptionWindow consumption;
    bool claudeOpen = true;
    int reading, ticks;

    public event Action Quit = delegate { };

    public OverlayWindow(string home)
    {
        reader = new SessionReader(home);
        view.Tokens = tokens = new TokenCounter(home);
        Ui.Any = this;
        Ui.Overlay(this);
        Title = Settings.DefaultName;
        holder.Child = view;
        Content = holder;
        view.Clicked += c => Open(c.Session);
        view.Opened += Open;
        view.Picked += (a, option) => { a.Pick(option); Reply(a); };
        view.Confirmed += a => { a.Confirm(); Reply(a); };
        view.Reconsidered += a => { a.Back(); Draw(); };
        view.Decided += (p, allow) => { if (p.Ready) Answer.Decide(p, allow); Draw(); };
        view.Skipped += a => { a.Skip(); Reply(a); };
        view.Chosen += Open;
        view.Dismissed += c => Dismiss(c.Session);
        view.Customizing += Customize;
        view.Toggled += Pace;
        view.Counting += ShowTokens;
        books = new Bookkeeper(home);
        Shortcuts.Pressed += OnShortcut;
        Settings.Changed += Adopt;
        Opened += (_, _) => Adopt();
        LayoutUpdated += (_, _) => Yield();
        animation.Tick += seconds => Advance(seconds, Settings.Flat ? seconds : Math.Min(seconds, 0.1));
        refresh.Tick += (_, _) => Refresh();
        refresh.Start();
        Refresh();
    }

    public OverlayView View => view;

    public Companion Mate => companion;

    public void StartDemo()
    {
        previous.Clear();
        toast = null;
        view.Expanded = false;
        demo.Restart();
        Draw();
    }

    void Advance(double step, double glide)
    {
        if (demo.IsRunning) Draw();
        view.Tick(glide);
        companion?.Tick(step);
        Pace();
    }

    // Un minuteur donne des images irrégulières ; les mouvements suivent donc le rythme de l'écran.
    void Glide(bool on)
    {
        if (on == gliding) return;
        gliding = on;
        lastFrame = null;
        lastMove = clock.Elapsed;
        if (on) NextFrame();
    }

    void NextFrame()
    {
        if (framing) return;
        framing = true;
        RequestAnimationFrame(OnFrame);
    }

    void OnFrame(TimeSpan at)
    {
        framing = false;
        if (!gliding) return;
        if (lastFrame == null || at - lastFrame >= ShortestFrame)
        {
            var step = lastFrame == null ? ShortestFrame.TotalSeconds : Math.Min((at - lastFrame.Value).TotalSeconds, 0.034);
            lastFrame = at;
            lastMove = clock.Elapsed;
            Advance(step, step);
        }
        if (gliding) NextFrame();
    }

    void Pace()
    {
        var awake = Settings.Launch != Launch.Claude || claudeOpen || demo.IsRunning || customize != null;
        Place(awake && !view.Hidden);
        Yield();
        if (companion != null && companion.IsVisible != awake) { if (awake) companion.Show(); else companion.Hide(); }
        // Changer la zone sous la souris peut faire perdre un clic en cours.
        if (companion is { IsPointerOver: false } && clock.Elapsed - lastOutline > OutlineEvery)
        {
            lastOutline = clock.Elapsed;
            Touchable.OnlyDrawn(companion);
        }
        Glide(awake && IsVisible && view.Moving);
        var fps = awake && !gliding ? Math.Max(view.FramesPerSecond, companion?.Rate ?? 0) : 0;
        if (fps > 0) animation.Interval = 1.0 / fps;
        animation.Running = fps > 0;
    }

    // Tout ce qui entoure le panneau est vide : les clics doivent aller aux fenêtres du dessous.
    void Yield()
    {
        if (view.TransformToVisual(this) is { } matrix) Touchable.Only(this, view.Shown.TransformToAABB(matrix));
    }

    void Place(bool shown)
    {
        if (shown != IsVisible)
        {
            if (shown) Show();
            else Hide();
        }
        if (!shown) return;
        var steady = Settings.Spot != Spot.Top && Settings.Spot != Spot.TopLeft;
        var open = steady ? view.NeedsRoom : view.NeedsRoom || view.NeedsWidth;
        double wide = (view.NeedsWidth ? OverlayView.FullWidth : OverlayView.SmallWidth) * Settings.Size, tall = (open ? OverlayView.FullHeight : OverlayView.SmallHeight) * Settings.Size;
        var at = Corner(new Size(wide, tall));
        if (Width != wide) Width = wide;
        if (Height != tall) Height = tall;
        if (Left != at.X) Left = at.X;
        if (Top != at.Y) Top = at.Y;
    }

    Point Corner(Size size)
    {
        var room = Ui.Room;
        var whole = Ui.Whole;
        if (companion != null)
        {
            const double overlap = 6;
            var spot = companion.Spot;
            return new Point(view.FloatsRight ? spot.Right - overlap : spot.Left - size.Width + overlap,
                view.FloatHeight == 0 ? spot.Top : view.FloatHeight == 1 ? spot.Bottom - size.Height : spot.Top + (spot.Height - size.Height) / 2);
        }
        var bottom = (Settings.OnTaskbar ? whole.Bottom : room.Bottom) - size.Height;
        double middle = whole.Left + (whole.Width - size.Width) / 2, right = room.Right - size.Width, half = room.Top + (room.Height - size.Height) / 2;
        return Settings.Spot switch
        {
            Spot.TopLeft => new Point(room.Left, room.Top),
            Spot.TopRight => new Point(right, room.Top),
            Spot.Left => new Point(room.Left, half),
            Spot.Right => new Point(right, half),
            Spot.BottomLeft => new Point(room.Left, bottom),
            Spot.Bottom => new Point(middle, bottom),
            Spot.BottomRight => new Point(right, bottom),
            _ => new Point(middle, room.Top)
        };
    }

    public void ShowTokens()
    {
        view.Expanded = false;
        Draw();
        if (consumption == null)
        {
            consumption = new ConsumptionWindow(books);
            consumption.Closed += (_, _) => consumption = null;
            consumption.Show();
        }
        consumption.Activate();
    }

    public void Customize() => Customize(null);

    public void ShowGuide() => Customize(CustomizeWindow.GuidePage);

    void Customize(string page)
    {
        view.Expanded = false;
        Draw();
        if (customize == null)
        {
            customize = new CustomizeWindow();
            customize.Closed += (_, _) => customize = null;
            customize.Quitting += () => (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown();
            customize.Show();
        }
        if (page != null) customize.Turn(page);
        customize.Activate();
    }

    void Adopt()
    {
        if (Settings.Free && companion == null)
        {
            companion = new Companion();
            companion.Clicked += () => { view.Expanded = !view.Expanded; Draw(); };
            companion.Customizing += Customize;
            companion.Moved += () => { Lean(); Place(!view.Hidden); };
            companion.Show();
        }
        else if (!Settings.Free && companion != null)
        {
            companion.Close();
            companion = null;
        }
        companion?.Restyle();
        Lean();
        view.Restyle();
        if (!OperatingSystem.IsWindows() && Setup.StartsWithSystem != (Settings.Launch != Launch.Never)) Setup.StartsWithSystem = Settings.Launch != Launch.Never;
        Draw();
    }

    void Lean()
    {
        if (companion == null) return;
        var spot = companion.Spot;
        var room = Ui.Whole;
        var right = spot.Center.X < room.Center.X;
        var height = spot.Center.Y < room.Top + room.Height / 3 ? 0 : spot.Center.Y > room.Top + room.Height * 2 / 3 ? 1 : 0.5;
        if (view.FloatsRight == right && view.FloatHeight == height) return;
        view.FloatsRight = right;
        view.FloatHeight = height;
        view.Restyle();
    }

    void Refresh()
    {
        Draw();
        // Certains bureaux n'envoient plus d'images à une fenêtre cachée : le mouvement se termine quand même.
        if (gliding && clock.Elapsed - lastMove > TimeSpan.FromSeconds(0.4)) Advance(0.4, 0.4);
        if (++ticks % 4 != 1 || Interlocked.Exchange(ref reading, 1) == 1) return;
        Task.Run(() =>
        {
            try
            {
                var sessions = reader.Read();
                foreach (var session in sessions) session.Silent = true;
                var music = Music.IsPlaying();
                var open = Settings.Launch != Launch.Claude || ClaudeIsOpen();
                Dispatcher.UIThread.Post(() => { live = sessions; view.Music = music; claudeOpen = open; Draw(); });
                if (Settings.Tokens && DateTime.UtcNow - counted > TimeSpan.FromSeconds(15))
                {
                    tokens.Poll();
                    counted = DateTime.UtcNow;
                }
                if (!App.Options.Contains("--home")) Updates.Look();
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            finally { Interlocked.Exchange(ref reading, 0); }
        });
    }

    static bool ClaudeIsOpen()
    {
        foreach (var process in System.Diagnostics.Process.GetProcesses())
            using (process)
            {
                try { if (process.ProcessName == "Claude" || process.ProcessName == "claude-desktop") return true; }
                catch (InvalidOperationException) { }
            }
        return false;
    }

    void Draw()
    {
        var sessions = live;
        if (demo.IsRunning)
        {
            var t = demo.Elapsed.TotalSeconds;
            if (t < Demo.Length)
            {
                sessions = Demo.At(t);
                foreach (var session in sessions) session.Silent = true;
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
            if (previous.TryGetValue(s.Id, out var before) && s.State == State.Done && before == State.Working && (Settings.Toasts || demo.IsRunning))
            {
                toast = s;
                toastEnd = DateTime.UtcNow + ToastLength;
            }
            previous[s.Id] = s.State;
        }
        if (toast != null && DateTime.UtcNow > toastEnd) toast = null;
        var waiting = sessions.LastOrDefault(s => s.State == State.Waiting && !hidden.Contains(AlertKey(s)));
        var card = waiting != null ? WithPermit(WithAsk(new Card { Kind = CardKind.Waiting, Session = waiting }))
            : toast != null ? new Card { Kind = CardKind.Done, Session = toast } : null;
        shown = card;
        view.Update(sessions, card);
        companion?.Update(sessions, card, view.Music);
        Pace();
    }

    // Une même question garde ses réponses déjà données tant que Claude attend.
    Card WithAsk(Card card)
    {
        if (card.Session.Questions.Count == 0) return card;
        if (ask == null || ask.Id != card.Session.AskId) ask = new Ask(card.Session);
        if (ask.Sent)
        {
            hidden.Add(AlertKey(card.Session));
            return null;
        }
        card.Ask = ask;
        return card;
    }

    void Reply(Ask given)
    {
        if (!Ui.AnswersByPage || given.Session.Page == null) Open(given.Session);
        else if (given.Complete) Answer.Send(given);
        Draw();
    }

    // La même demande garde son état tant que Claude attend.
    Card WithPermit(Card card)
    {
        if (card == null || card.Kind != CardKind.Waiting || card.Ask != null || card.Session.Request == null) return card;
        if (permit == null || permit.Request.Id != card.Session.Request.Id) permit = new Permit(card.Session);
        if (permit.Sent)
        {
            hidden.Add(AlertKey(card.Session));
            return null;
        }
        card.Permit = permit;
        return card;
    }

    static string AlertKey(Session s) => s.Id + "|" + s.AskId + s.Detail;

    void Dismiss(Session s)
    {
        if (s.State == State.Waiting) hidden.Add(AlertKey(s));
        else toast = null;
        Draw();
    }

    void OnShortcut(string name)
    {
        if (demo.IsRunning) return;
        if (name == "list") view.Expanded = !view.Expanded;
        else if (shown != null) Dismiss(shown.Session);
        else view.Expanded = false;
        Draw();
    }

    void Open(Session s)
    {
        view.Expanded = false;
        if (s.State == State.Done) reader.MarkSeen(s);
        Dismiss(s);
        if (s.Page != null) Ui.Open(s.Page);
    }
}

public class App : Application
{
    public static string[] Options = Array.Empty<string>();

    public override void Initialize()
    {
        Styles.Add(new SimpleTheme());
        Styles.Add(Bars());
        RequestedThemeVariant = ThemeVariant.Dark;
    }

    static Style Bars() => new(x => x.OfType<ScrollBar>()) { Setters = { new Setter(ScrollBar.AllowAutoHideProperty, true), new Setter(TemplatedControl.BackgroundProperty, Brushes.Transparent) } };

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var home = Program.Option(Options, "--home") ?? Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude");
            var window = new OverlayWindow(home);
            desktop.MainWindow = window;
            Tray(window, () => desktop.Shutdown());
            if (!Settings.Guided && !Options.Contains("--home") && !Options.Contains("--check"))
            {
                Settings.Guided = true;
                Settings.Save();
                Dispatcher.UIThread.Post(window.ShowGuide);
            }
            if (Options.Contains("--demo")) window.StartDemo();
            if (!Options.Contains("--check")) Shortcuts.Listen();
            if (Options.Contains("--check")) DispatcherTimer.RunOnce(() => { Console.WriteLine("ok bar=" + window.IsVisible + " " + window.Position + " " + window.Bounds.Size + (window.Mate == null ? "" : " free=" + window.Mate.IsVisible + " " + window.Mate.Position + " " + window.Mate.Bounds.Size)); Console.WriteLine("music=" + Music.IsPlaying()); desktop.Shutdown(); }, TimeSpan.FromSeconds(4));
        }
        base.OnFrameworkInitializationCompleted();
    }

    void Tray(OverlayWindow window, Action quit)
    {
        var menu = new NativeMenu();
        void Add(string label, Action action)
        {
            var item = new NativeMenuItem(Say.It(label));
            item.Click += (_, _) => action();
            Settings.Changed += () => item.Header = Say.It(label);
            menu.Add(item);
        }
        Add("Paramètres", window.Customize);
        Add("Voir mes tokens", window.ShowTokens);
        Add("Que lui demander ?", window.ShowGuide);
        Add("Lancer la démo", window.StartDemo);
        menu.Add(new NativeMenuItemSeparator());
        Add("Quitter", quit);
        var icon = new TrayIcon { Icon = Ui.Icon, ToolTipText = Settings.Name, Menu = menu, IsVisible = true };
        icon.Clicked += (_, _) => window.Customize();
        Settings.Changed += () => icon.ToolTipText = Settings.Name;
        TrayIcon.SetIcons(this, new TrayIcons { icon });
    }
}

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        App.Options = args;
        Setup.Data = Option(args, "--data") ?? Setup.Data;
        if (Option(args, "--lang") is { } language) Settings.Speak(language);
        Directory.CreateDirectory(Setup.Data);
        FileStream only = null;
        try { only = new FileStream(Path.Combine(Setup.Data, "running"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
        catch (IOException) { return 1; }
        using (only) return Build().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder Build() => AppBuilder.Configure<App>().UsePlatformDetect().With(new MacOSPlatformOptions { ShowInDock = false });

    public static string Option(string[] args, string name)
    {
        var i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }
}
