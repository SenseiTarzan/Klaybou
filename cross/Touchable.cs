using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Avalonia.Media.Imaging;

namespace Klaybou;

// X11 donne à une fenêtre tous les clics de son rectangle, même là où elle est transparente : on lui dit quelles parties comptent.
static class Touchable
{
    const int Input = 2, Set = 0, Unsorted = 0, Cell = 4, Faint = 24;

    [StructLayout(LayoutKind.Sequential)]
    record struct Area(short X, short Y, ushort Width, ushort Height);

    [DllImport("libX11.so.6")] static extern IntPtr XOpenDisplay(string name);
    [DllImport("libX11.so.6")] static extern int XFlush(IntPtr display);
    [DllImport("libXext.so.6")] static extern void XShapeCombineRectangles(IntPtr display, IntPtr window, int kind, int x, int y, Area[] areas, int count, int operation, int ordering);

    static readonly Lazy<IntPtr> display = new(() => XOpenDisplay(null));
    static readonly ConditionalWeakTable<Window, Area[]> known = new();

    public static void Only(Window window, params Rect[] parts)
    {
        if (!OperatingSystem.IsLinux() || window.TryGetPlatformHandle() is not { HandleDescriptor: "XID" } handle || display.Value == IntPtr.Zero) return;
        var scale = window.RenderScaling;
        var areas = parts.Select(p => p.Intersect(new Rect(window.ClientSize))).Where(p => p.Width > 0 && p.Height > 0).Select(p =>
        {
            double left = Math.Floor(p.X * scale), top = Math.Floor(p.Y * scale);
            return new Area((short)left, (short)top, (ushort)(Math.Ceiling(p.Right * scale) - left), (ushort)(Math.Ceiling(p.Bottom * scale) - top));
        }).ToArray();
        if (known.TryGetValue(window, out var before) && before.SequenceEqual(areas)) return;
        known.AddOrUpdate(window, areas);
        XShapeCombineRectangles(display.Value, handle.Handle, Input, 0, 0, areas, areas.Length, Set, Unsorted);
        XFlush(display.Value);
    }

    public static void OnlyDrawn(Window window)
    {
        if (!OperatingSystem.IsLinux() || !window.IsVisible) return;
        int wide = (int)Math.Ceiling(window.ClientSize.Width / Cell), tall = (int)Math.Ceiling(window.ClientSize.Height / Cell);
        if (wide == 0 || tall == 0) return;
        using var drawn = new RenderTargetBitmap(new PixelSize(wide, tall), new Vector(96.0 / Cell, 96.0 / Cell));
        drawn.Render(window);
        var pixels = Ui.Pixels(drawn);
        var parts = new List<Rect>();
        for (var y = 0; y < tall; y++)
            for (var x = 0; x < wide; x++)
            {
                var from = x;
                while (x < wide && pixels[(y * wide + x) * 4 + 3] > Faint) x++;
                if (x > from) parts.Add(new Rect(from * Cell, y * Cell, (x - from) * Cell, Cell).Inflate(Cell));
            }
        Only(window, parts.ToArray());
    }
}
