using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Klaybou;

public abstract class Drawn : Control
{
    public sealed override void Render(DrawingContext dc) => OnRender(dc);

    protected abstract void OnRender(DrawingContext dc);
}

public class Pane : Window
{
    const int MoveTime = 250;
    PixelPoint aim;
    long aimed = -MoveTime;

    // Sous X11, Position garde l'ancienne valeur tant que la fenêtre n'a pas bougé : régler Top annulait Left.
    PixelPoint Aim
    {
        get => Environment.TickCount64 - aimed < MoveTime ? aim : Position;
        set
        {
            aimed = Environment.TickCount64;
            Position = aim = value;
        }
    }

    public double Left
    {
        get => Aim.X / DesktopScaling;
        set => Aim = Aim.WithX((int)Math.Round(value * DesktopScaling));
    }

    public double Top
    {
        get => Aim.Y / DesktopScaling;
        set => Aim = Aim.WithY((int)Math.Round(value * DesktopScaling));
    }

    public Vector Late => new((Position.X - Aim.X) / DesktopScaling, (Position.Y - Aim.Y) / DesktopScaling);
}

public class Glyph : Avalonia.Controls.Shapes.Path
{
    public IBrush Foreground { get => Fill; set => Fill = value; }

    public Glyph(string code, double size)
    {
        Width = Height = size;
        Stretch = Stretch.Uniform;
        Data = Geometry.Parse(code switch
        {
            "\uE8BB" => "M4,2.6 L12,10.6 L20,2.6 L21.4,4 L13.4,12 L21.4,20 L20,21.4 L12,13.4 L4,21.4 L2.6,20 L10.6,12 L2.6,4 Z",
            "\uE713" => "F0 M9.97,4.68 L10.24,1.75 L13.76,1.75 L14.03,4.68 L15.75,5.39 L18.00,3.51 L20.49,6.00 L18.61,8.25 L19.32,9.97 L22.25,10.24 L22.25,13.76 L19.32,14.03 L18.61,15.75 L20.49,18.00 L18.00,20.49 L15.75,18.61 L14.03,19.32 L13.76,22.25 L10.24,22.25 L9.97,19.32 L8.25,18.61 L6.00,20.49 L3.51,18.00 L5.39,15.75 L4.68,14.03 L1.75,13.76 L1.75,10.24 L4.68,9.97 L5.39,8.25 L3.51,6.00 L6.00,3.51 L8.25,5.39 Z M12,8.6 A3.4,3.4 0 1 0 12,15.4 A3.4,3.4 0 1 0 12,8.6 Z",
            "\uE9D2" => "M3,13 L7,13 L7,21 L3,21 Z M10,3 L14,3 L14,21 L10,21 Z M17,8 L21,8 L21,21 L17,21 Z",
            "\uE70F" => "M3,17.2 L3,21 L6.8,21 L17.8,10 L14,6.2 Z M20.7,7 C21.1,6.6 21.1,6 20.7,5.6 L18.4,3.3 C18,2.9 17.4,2.9 17,3.3 L15.1,5.2 L18.9,9 Z",
            "\uE720" => "M12,14 C13.7,14 15,12.7 15,11 L15,5 C15,3.3 13.7,2 12,2 C10.3,2 9,3.3 9,5 L9,11 C9,12.7 10.3,14 12,14 Z M17.3,11 C17.3,14 14.8,16.1 12,16.1 C9.2,16.1 6.7,14 6.7,11 L5,11 C5,14.4 7.7,17.2 11,17.7 L11,21 L13,21 L13,17.7 C16.3,17.2 19,14.4 19,11 Z",
            "\uE724" => "M2,21 L23,12 L2,3 L2,10 L17,12 L2,14 Z",
            "\uE7E8" => "M11,2 L13,2 L13,12 L11,12 Z M17.79,6.11 A9,9 0 1 1 6.21,6.11 L7.5,7.64 A7,7 0 1 0 16.5,7.64 Z",
            "\uE76B" => "M15.4,7.4 L14,6 L8,12 L14,18 L15.4,16.6 L10.8,12 Z",
            _ => "M10,6 L8.6,7.4 L13.2,12 L8.6,16.6 L10,18 L16,12 Z"
        });
    }
}

public static class ScrollStyle
{
    public static ResourceDictionary Load() => new ResourceDictionary();
}

public static class Ui
{
    public const SweepDirection Back = SweepDirection.CounterClockwise;

    public const bool Calls = false;

    // L'app n'a pas de « Passer » pour une question seule : il faudrait lui écrire, ce qu'elle ne permet pas sous Linux.
    public static readonly bool AnswersByPage = OperatingSystem.IsLinux(), SkipsAlone = !OperatingSystem.IsLinux();

    public static List<KeyValuePair<string, string>> Mics => new();

    public static readonly KeyValuePair<string, string>[] Shortcuts = Klaybou.Shortcuts.Works ? new KeyValuePair<string, string>[] { new("list", "Ouvrir ou replier la liste"), new("close", "Fermer la carte") } : Array.Empty<KeyValuePair<string, string>>();

    public static string KeyLabel(string text) => Klaybou.Shortcuts.Label(text);

    public static bool KeyTaken(string name) => Klaybou.Shortcuts.IsTaken(name);

    public static void PauseKeys(bool on) => Klaybou.Shortcuts.Pause(on);

    public static void OnShortcut(Window window, Func<string, bool> use) => Klaybou.Shortcuts.Catch(window, use);

    public static Window Any;

    static readonly Lazy<WindowIcon> icon = new(() => new WindowIcon(typeof(Ui).Assembly.GetManifestResourceStream("klaybou.png")));

    public static WindowIcon Icon => icon.Value;

    public static Color Rgb(byte r, byte g, byte b) => Color.FromRgb(r, g, b);

    public static Screen Primary => Any?.Screens.Primary ?? Any?.Screens.All.FirstOrDefault();

    public static Rect Room => Scaled(Primary is { } screen ? Free(screen) : null);

    public static Rect Whole => Scaled(Primary?.Bounds);

    // X11 n'annonce qu'une zone libre pour tous les écrans : le panneau d'un voisin moins haut coupait le nôtre bien trop tôt.
    static PixelRect Free(Screen screen)
    {
        PixelRect whole = screen.Bounds, free = screen.WorkingArea;
        if (!OperatingSystem.IsLinux() || Any.Screens.ScreenCount < 2) return free;
        if (free.Width <= 0 || free.Height <= 0) return whole;
        var others = Any.Screens.All.Select(s => s.Bounds).Where(b => b != whole).ToList();
        int left = Panel(-whole.X, -free.X, others.Select(o => -o.X)), top = Panel(-whole.Y, -free.Y, others.Select(o => -o.Y));
        int right = Panel(whole.Right, free.Right, others.Select(o => o.Right)), bottom = Panel(whole.Bottom, free.Bottom, others.Select(o => o.Bottom));
        return new PixelRect(whole.X + left, whole.Y + top, whole.Width - left - right, whole.Height - top - bottom);
    }

    static int Panel(int edge, int free, IEnumerable<int> others) => others.Where(o => o >= free && o < edge).Select(o => o - free).DefaultIfEmpty(edge - free).Min();

    static Rect Scaled(PixelRect? area)
    {
        if (area is not { } r) return new Rect(0, 0, 1280, 720);
        var scale = OperatingSystem.IsMacOS() ? 1 : Primary.Scaling;
        return new Rect(r.X / scale, r.Y / scale, r.Width / scale, r.Height / scale);
    }

    public static void Overlay(Window window)
    {
        Dialog(window);
        window.ShowInTaskbar = false;
        window.ShowActivated = false;
        window.Topmost = true;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        // KDE ramène une fenêtre ordinaire dans la zone libre commune à tous les écrans. Ailleurs, Cinnamon cacherait un Dock sous un jeu en plein écran.
        if (!OperatingSystem.IsLinux() || !(Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP") ?? "").Contains("KDE")) return;
        Foremost.Make(window);
    }

    public static void Dialog(Window window)
    {
        window.WindowDecorations = WindowDecorations.None;
        window.TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent };
        window.Background = Brushes.Transparent;
        window.CanResize = false;
        window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        window.Icon = Icon;
        window.LayoutUpdated += (_, _) => { if (window.Content is Border frame) Touchable.Only(window, frame.Bounds); };
    }

    public static void Browse(string address) { Open(address); }

    public static void Open(string address)
    {
        var info = OperatingSystem.IsWindows() ? new ProcessStartInfo(address) { UseShellExecute = true } : new ProcessStartInfo(OperatingSystem.IsMacOS() ? "open" : "xdg-open") { UseShellExecute = false };
        if (!OperatingSystem.IsWindows()) info.ArgumentList.Add(address);
        try { Process.Start(info); }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or FileNotFoundException) { }
    }

    public static void Reveal(string path) => Open(System.IO.Path.GetDirectoryName(path));

    public static void Tip(Control target, string text) => Avalonia.Controls.ToolTip.SetTip(target, text);

    static bool Left(PointerEventArgs e, Control target) => e.GetCurrentPoint(target).Properties.IsLeftButtonPressed;

    public static void OnPress(Control target, Action action) => target.PointerPressed += (_, e) =>
    {
        if (!Left(e, target)) return;
        e.Handled = true;
        action();
    };

    public static void OnRightClick(Control target, Action action) => target.PointerReleased += (_, e) =>
    {
        if (e.InitialPressMouseButton == MouseButton.Right) action();
    };

    public static void OnHover(Control target, Action enter, Action leave)
    {
        target.PointerEntered += (_, _) => enter();
        target.PointerExited += (_, _) => leave();
    }

    public static void OnDrag(Control target, Action<Point> press, Action<Point> move, Action release)
    {
        var held = false;
        Point At(PointerEventArgs e) => TopLevel.GetTopLevel(target) is Pane pane ? pane.TranslatePoint(e.GetPosition(pane) + pane.Late, target) ?? e.GetPosition(target) : e.GetPosition(target);
        target.PointerPressed += (_, e) =>
        {
            if (!Left(e, target)) return;
            held = e.Handled = true;
            e.Pointer.Capture(target);
            press(At(e));
        };
        target.PointerMoved += (_, e) => { if (held) move(At(e)); };
        target.PointerReleased += (_, e) =>
        {
            if (!held) return;
            held = false;
            e.Pointer.Capture(null);
            release();
        };
    }

    public static void OnKeys(TextBox box, Action enter, Action escape) => box.AddHandler(InputElement.KeyDownEvent, (_, e) =>
    {
        if (e.Key != Key.Escape && e.Key != Key.Enter) return;
        e.Handled = true;
        if (e.Key == Key.Escape) escape();
        else if (!e.KeyModifiers.HasFlag(KeyModifiers.Shift)) enter();
        else box.SelectedText = "\n";
    }, RoutingStrategies.Tunnel);

    public static void OnTouch(Control target, Action action)
    {
        PixelPoint? last = null;
        target.AddHandler(InputElement.PointerMovedEvent, (_, e) =>
        {
            var at = target.PointToScreen(e.GetPosition(target));
            if (at == last) return;
            last = at;
            action();
        }, RoutingStrategies.Tunnel);
        target.AddHandler(InputElement.PointerPressedEvent, (_, _) => action(), RoutingStrategies.Tunnel);
        target.AddHandler(InputElement.PointerWheelChangedEvent, (_, _) => action(), RoutingStrategies.Tunnel);
    }

    public static void OnEscape(Window window, Action action) => window.AddHandler(InputElement.KeyDownEvent, (_, e) => { if (e.Key == Key.Escape) action(); }, RoutingStrategies.Tunnel);

    public static void Focus(TextBox box) => box.Focus();

    public static void MoveBy(Window window, Control handle) => handle.PointerPressed += (_, e) => { if (Left(e, handle)) window.BeginMoveDrag(e); };

    public static void KeepScroll(ScrollViewer list, double kept, Action<double> remember)
    {
        list.Loaded += (_, _) => list.Offset = new Vector(0, kept);
        list.ScrollChanged += (_, e) => { if (e.OffsetDelta.Y != 0) remember(list.Offset.Y); };
    }

    public static void Scale(Control target, double size)
    {
        if (target.Parent is LayoutTransformControl holder) holder.LayoutTransform = new ScaleTransform(size, size);
    }

    public static void Font(Control target) => TextElement.SetFontFamily(target, Look.TextFont);

    public static void Tabular(TextBlock text) => text.FontFeatures = FontFeatureCollection.Parse("tnum");

    public static void Show(Control target, bool shown) => target.Opacity = shown ? 1 : 0;

    public static void Smooth(Image image) => RenderOptions.SetBitmapInterpolationMode(image, BitmapInterpolationMode.HighQuality);

    public static void Shadow(Border frame) => frame.BoxShadow = BoxShadows.Parse("0 4 24 0 #59000000");

    public static void Copy(string text) => _ = Any.Clipboard.SetTextAsync(text);

    public static IImage Snapshot(Control scene, double width, double height, double sharpness)
    {
        scene.Measure(new Size(width, height));
        scene.Arrange(new Rect(0, 0, width, height));
        using var drawn = new RenderTargetBitmap(new PixelSize((int)(width * sharpness), (int)(height * sharpness)), new Vector(96 * sharpness, 96 * sharpness));
        drawn.Render(scene);
        // Affichée telle quelle, une image de plus de 96 points par pouce serait agrandie et coupée.
        var picture = new WriteableBitmap(drawn.PixelSize, new Vector(96, 96), drawn.Format, drawn.AlphaFormat);
        using var target = picture.Lock();
        drawn.CopyPixels(target);
        return picture;
    }

    public static void Save(IImage picture, string file) => ((Bitmap)picture).Save(file);

    public static byte[] Pixels(IImage picture)
    {
        var bitmap = (Bitmap)picture;
        var stride = bitmap.PixelSize.Width * 4;
        var pixels = new byte[stride * bitmap.PixelSize.Height];
        var pinned = System.Runtime.InteropServices.GCHandle.Alloc(pixels, System.Runtime.InteropServices.GCHandleType.Pinned);
        try { bitmap.CopyPixels(new PixelRect(bitmap.PixelSize), pinned.AddrOfPinnedObject(), pixels.Length, stride); }
        finally { pinned.Free(); }
        if (bitmap.Format == PixelFormat.Rgba8888) for (var i = 0; i < pixels.Length; i += 4) (pixels[i], pixels[i + 2]) = (pixels[i + 2], pixels[i]);
        return pixels;
    }

    public static bool CopyFile(string file)
    {
        _ = Send();
        return true;

        async System.Threading.Tasks.Task Send()
        {
            if (await Any.StorageProvider.TryGetFileFromPathAsync(new Uri(file)) is { } found) await Any.Clipboard.SetFileAsync(found);
        }
    }

    public static bool Copy(IImage picture)
    {
        _ = Any.Clipboard.SetBitmapAsync((Bitmap)picture);
        return true;
    }

    public static void Clipped(DrawingContext dc, Geometry shape, Action draw) { using (dc.PushGeometryClip(shape)) draw(); }

    public static void Masked(DrawingContext dc, IBrush mask, Rect area, Action draw) { using (dc.PushOpacityMask(mask, area)) draw(); }

    public static void Faded(DrawingContext dc, double opacity, Action draw) { using (dc.PushOpacity(opacity)) draw(); }

    public static void Lowered(DrawingContext dc, double by, Action draw) { using (dc.PushTransform(Matrix.CreateTranslation(0, by))) draw(); }

    public static IBrush Gradient(Point from, Point to, bool absolute, params GradientStop[] stops)
    {
        var unit = absolute ? RelativeUnit.Absolute : RelativeUnit.Relative;
        var brush = new LinearGradientBrush { StartPoint = new RelativePoint(from, unit), EndPoint = new RelativePoint(to, unit) };
        foreach (var stop in stops) brush.GradientStops.Add(stop);
        return brush.ToImmutable();
    }

    public static IBrush Glow(Color tint, byte strength) => new RadialGradientBrush
    {
        GradientStops = { new GradientStop(Color.FromArgb(strength, tint.R, tint.G, tint.B), 0), new GradientStop(Color.FromArgb(0, tint.R, tint.G, tint.B), 1) }
    }.ToImmutable();

    public static IBrush Brush(Color color) => new Avalonia.Media.Immutable.ImmutableSolidColorBrush(color);

    public static Pen Pen(IBrush brush, double width, bool round) => new Pen(brush, width) { LineJoin = PenLineJoin.Round, LineCap = round ? PenLineCap.Round : PenLineCap.Flat };

    public static Geometry Placed(Geometry shape, Matrix matrix)
    {
        var copy = shape.Clone();
        copy.Transform = new MatrixTransform(matrix);
        return copy;
    }

    public static Geometry Moved(Geometry shape, double x, double y) => Placed(shape, (shape.Transform?.Value ?? Matrix.Identity) * Matrix.CreateTranslation(x, y));

    public static Geometry Rounded(Rect rect, double radius) => new RectangleGeometry(rect, radius, radius);

    public static Geometry Path(string data) => Geometry.Parse(data);

    public static IImage Picture(Action<DrawingContext> draw)
    {
        var drawing = new DrawingGroup();
        using (var dc = drawing.Open()) draw(dc);
        return new DrawingImage(drawing) { Viewbox = new Rect(0, 0, 48, 48) };
    }

    public static IImage Frame(byte[] pixels, int size, int stride, int offset)
    {
        var frame = new WriteableBitmap(new PixelSize(size, size), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
        using var target = frame.Lock();
        for (var y = 0; y < size; y++) System.Runtime.InteropServices.Marshal.Copy(pixels, offset + y * stride, target.Address + y * target.RowBytes, size * 4);
        return frame;
    }

    public static Sheet Load(Stream png, bool mask)
    {
        using var codec = SkiaSharp.SKCodec.Create(png);
        using var picture = SkiaSharp.SKBitmap.Decode(codec, new SkiaSharp.SKImageInfo(codec.Info.Width, codec.Info.Height, SkiaSharp.SKColorType.Bgra8888, SkiaSharp.SKAlphaType.Premul));
        var pixels = picture.Bytes;
        if (mask) pixels = Enumerable.Range(0, pixels.Length / 4).Select(i => pixels[i * 4]).ToArray();
        return new Sheet { Pixels = pixels, Width = picture.Width, Height = picture.Height };
    }
}

public static class Wpf
{
    public static void BeginInvoke(this Dispatcher dispatcher, Action action) => dispatcher.Post(action);

    public static void Finish(this StreamGeometryContext context, bool closed) => context.EndFigure(closed);

    public static void BeginFigure(this StreamGeometryContext context, Point at, bool filled, bool closed) => context.BeginFigure(at, filled);

    public static void LineTo(this StreamGeometryContext context, Point to, bool stroked, bool smooth) => context.LineTo(to, stroked);

    public static void ArcTo(this StreamGeometryContext context, Point to, Size size, double angle, bool large, SweepDirection sweep, bool stroked, bool smooth) => context.ArcTo(to, size, angle, large, sweep, stroked);

    public static void DrawRoundedRectangle(this DrawingContext dc, IBrush brush, IPen pen, Rect rect, double x, double y) => dc.DrawRectangle(brush, pen, rect, x, y);

    extension(TextBox box)
    {
        public ScrollBarVisibility VerticalScrollBarVisibility { get => ScrollViewer.GetVerticalScrollBarVisibility(box); set => ScrollViewer.SetVerticalScrollBarVisibility(box, value); }

        public bool IsKeyboardFocused => box.IsFocused;
    }
}
