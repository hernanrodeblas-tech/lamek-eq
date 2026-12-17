using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LamekEQ.App.Services;

/// <summary>
/// The Lamek EQ mark: the oud of the legend seen from the front, in one piece (body, neck and the pegbox bent back),
/// with its sound hole and three staves of its ribbed back cut right through the body. Real holes, not lines painted
/// in a background colour, so it sits cleanly on any background. Drawn on a 100 × 100 grid; every icon (window,
/// taskbar, executable, tray) is rendered from this one definition. Black and white only: colour is the user's accent.
/// </summary>
public static class Glyph
{
    /// <summary>Body, neck and pegbox as one outline: the pegbox meets the neck in a clean mitre (no overlapping parts).</summary>
    private const string Outline =
        "M54,36.6 C68,39 82,47 82,62 C82,80 68,92 50,92 C32,92 18,80 18,62 C18,47 32,39 46,36.6 " +
        "L46,21.66 L35.17,10.83 L40.83,5.17 L54,18.34 Z";

    /// <summary>Staves: one from the sound hole down, two following the belly from top to bottom (they cut right through).</summary>
    private const string Staves = "M50,61 L50,97 M40,33 C34,52 34,76 40,97 M60,33 C66,52 66,76 60,97";
    private const double StaveWidth = 3.4;
    private static readonly Point HoleCentre = new(50, 58);
    private const double HoleRadius = 5.5;

    // Extent of the drawn mark on the grid, for centring.
    private const double Left = 18, Top = 5.17, Width = 64, Height = 86.83;

    /// <summary>The full mark (large sizes).</summary>
    public static Geometry Shape { get; } = Build(staveWidth: StaveWidth, holeRadius: HoleRadius);

    // Small sizes get their own drawing, as type does: thin staves turn into grey smudges and the hole closes up.
    private static readonly Geometry Medium = Build(staveWidth: 4.4, holeRadius: 6);

    /// <summary>The drawing for a mark about 22–40 px tall (the folded sidebar): the full one would show its staves as smudges.</summary>
    public static Geometry MediumShape => Medium;
    private static readonly Geometry Small = Build(staveWidth: 0, holeRadius: 6.8);

    /// <summary>The drawing for a size: silhouette and a larger hole up to 21 px of mark height, bolder staves up to 40 px, then the full mark.</summary>
    public static Geometry ShapeFor(double pixels) => pixels <= 21 ? Small : pixels <= 40 ? Medium : Shape;

    private static Geometry Build(double staveWidth, double holeRadius)
    {
        var body = Geometry.Parse(Outline);
        var hole = new EllipseGeometry(HoleCentre, holeRadius, holeRadius);
        Geometry shape = Geometry.Combine(body, hole, GeometryCombineMode.Exclude, null);
        if (staveWidth > 0)
        {
            var staves = Geometry.Parse(Staves).GetWidenedPathGeometry(
                new Pen(Brushes.Black, staveWidth) { StartLineCap = PenLineCap.Flat, EndLineCap = PenLineCap.Flat });
            shape = Geometry.Combine(shape, staves, GeometryCombineMode.Exclude, null);
        }
        shape.Freeze();
        return shape;
    }

    /// <summary>
    /// The mark at <paramref name="size"/> pixels: bare (tray, a little margin) or white-on-tile style when
    /// <paramref name="tile"/> is given (a rounded square behind it, for the window and the executable).
    /// </summary>
    public static BitmapSource Render(int size, Color glyph, Color? tile = null)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            double pad = tile is null ? 0.02 : size <= 24 ? 0.09 : 0.15;
            if (tile is { } t)
                dc.DrawRoundedRectangle(new SolidColorBrush(t), null, new Rect(0, 0, size, size), size * 0.22, size * 0.22);
            double k = size * (1 - 2 * pad) / Height;
            dc.PushTransform(new MatrixTransform(k, 0, 0, k, (size - Width * k) / 2 - Left * k, (size - Height * k) / 2 - Top * k));
            dc.DrawGeometry(new SolidColorBrush(glyph), null, ShapeFor(Height * k));
            dc.Pop();
        }
        var bmp = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(visual);
        var straight = new FormatConvertedBitmap(bmp, PixelFormats.Bgra32, null, 0);
        straight.Freeze();
        return straight;
    }

    /// <summary>The application icon: white mark on a black tile, readable on light and dark backgrounds alike.</summary>
    public static readonly int[] IconSizes = [16, 20, 24, 32, 40, 48, 64, 128, 256];

    public static void WriteAppIcon(string path) =>
        File.WriteAllBytes(path, IcoBytes(IconSizes.Select(s => Render(s, Colors.White, Color.FromRgb(0x11, 0x11, 0x11)))));

    /// <summary>The notification-area icon: the bare mark, black on a light taskbar and white on a dark one.</summary>
    public static System.Drawing.Icon TrayIcon(int size, bool lightTaskbar)
    {
        var frame = Render(size, lightTaskbar ? Color.FromRgb(0x11, 0x11, 0x11) : Colors.White);
        using var stream = new MemoryStream(IcoBytes([frame]));
        return new System.Drawing.Icon(stream, size, size);
    }

    /// <summary>Whether Windows draws the taskbar light (Settings → Personalisation → Colours).</summary>
    public static bool TaskbarIsLight()
    {
        using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return key?.GetValue("SystemUsesLightTheme") is int v && v != 0;
    }

    /// <summary>An .ico file: 32-bit BMP frames below 256 px (what every part of Windows reads), PNG at 256.</summary>
    private static byte[] IcoBytes(IEnumerable<BitmapSource> frames)
    {
        var data = frames.Select(f => (Size: f.PixelWidth, Bytes: f.PixelWidth >= 256 ? Png(f) : Dib(f))).ToList();
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        w.Write((short)0); w.Write((short)1); w.Write((short)data.Count);
        int offset = 6 + 16 * data.Count;
        foreach (var (size, bytes) in data)
        {
            byte dim = (byte)(size >= 256 ? 0 : size);
            w.Write(dim); w.Write(dim); w.Write((byte)0); w.Write((byte)0);
            w.Write((short)1); w.Write((short)32); w.Write(bytes.Length); w.Write(offset);
            offset += bytes.Length;
        }
        foreach (var (_, bytes) in data) w.Write(bytes);
        w.Flush();
        return ms.ToArray();
    }

    private static byte[] Png(BitmapSource frame)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(frame));
        using var ms = new MemoryStream();
        encoder.Save(ms);
        return ms.ToArray();
    }

    /// <summary>BITMAPINFOHEADER + bottom-up BGRA rows + an all-zero AND mask (the alpha channel does the job).</summary>
    private static byte[] Dib(BitmapSource frame)
    {
        int s = frame.PixelWidth;
        var pixels = new byte[s * s * 4];
        frame.CopyPixels(pixels, s * 4, 0);
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        w.Write(40); w.Write(s); w.Write(s * 2); w.Write((short)1); w.Write((short)32);
        w.Write(0); w.Write(s * s * 4); w.Write(0); w.Write(0); w.Write(0); w.Write(0);
        for (int y = s - 1; y >= 0; y--) w.Write(pixels, y * s * 4, s * 4);
        w.Write(new byte[(int)Math.Ceiling(s / 32.0) * 4 * s]);
        w.Flush();
        return ms.ToArray();
    }
}
