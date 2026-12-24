using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LamekEQ.App.ViewModels;
using LamekEQ.Core.Dsp;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.Services;

/// <summary>
/// The tour video (docs\media\&lt;lang&gt;\video\tour.mp4): the demo instance drives itself through the main features,
/// frame by frame on a virtual clock (so it is smooth however busy the PC is), and ffmpeg (LAMEKEQ_FFMPEG) turns the
/// frames into an H.264 MP4. 1920 × 1080 at 30 fps: a title, eight scenes with captions, cross-fades and a closing card.
/// </summary>
internal static partial class MediaCapture
{
    private const int VideoWidth = 1920, VideoHeight = 1080, Fps = 30;

    private sealed record Caption(string Title, string Text);

    /// <summary>Captions per language (the site shows the English video for the other languages).</summary>
    private static Caption[] Captions(string lang) => lang == "es"
        ?
        [
            new("Todo en una pantalla", "Cada función con su gráfica, sobre la música que suena"),
            new("Tus auriculares, corregidos", "Busca tu modelo: más de 8.800 correcciones medidas en laboratorio"),
            new("Modos de sonido", "Música, cine, juego o voz: ecualización, graves y 3D de una vez"),
            new("Graves con cabeza", "Pegada en las canciones flojas, sin saturar las cargadas"),
            new("Sonido 3D y 7.1 real", "Altavoces virtuales con una cabeza medida, salas y 7.1 de verdad"),
            new("Laboratorio", "Ajusta el sonido a tu oído y descubre qué prefieres de verdad"),
            new("Cascos que vibran", "Refuerza la banda a la que reaccionan tus cascos hápticos"),
            new("A tu gusto", "Claro u OLED, tu color de acento y la barra lateral plegable"),
            new("Desde el primer lamento", "Gratis y libre · hernanrodeblas-tech.github.io/lamek-eq"),
        ]
        :
        [
            new("Everything on one screen", "Every feature with its own graph, over the music playing"),
            new("Your headphones, corrected", "Look up your model: over 8,800 lab-measured corrections"),
            new("Sound modes", "Music, films, games or voice: EQ, bass and 3D in one go"),
            new("Smart bass", "Punch for thin songs, no overload on heavy ones"),
            new("3D sound and real 7.1", "Virtual speakers with a measured head, rooms and true 7.1"),
            new("The Lab", "Fits the sound to your ears and finds out what you really prefer"),
            new("Haptic headphones", "Reinforces the band your vibrating headphones react to"),
            new("Your way", "Light or OLED, your accent colour and a folding sidebar"),
            new("From the first lament", "Free and open source · hernanrodeblas-tech.github.io/lamek-eq"),
        ];

    private sealed class Recorder(MainWindow window, Stream output)
    {
        private readonly byte[] _pixels = new byte[VideoWidth * VideoHeight * 4];
        private BitmapSource? _last;      // last frame written, for cross-fades
        private BitmapSource? _fadeFrom;  // the scene being faded out
        private int _fadeLeft;
        private const int FadeFrames = 12;
        public int Frames { get; private set; }

        public Caption? Caption { get; set; }
        private int _captionAge;

        public void StartScene(Caption? caption, bool keepCaption = false)
        {
            Caption = caption;
            if (!keepCaption) _captionAge = 0;
            if (_last is not null) { _fadeFrom = _last; _fadeLeft = FadeFrames; }
        }

        /// <summary>The window now, laid out and rendered.</summary>
        public static async Task<BitmapSource> Shot(Window w)
        {
            await Dispatcher.CurrentDispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
            await Task.Delay(15);
            return GrabWindow(w);
        }

        /// <summary>Writes the same picture for a number of frames (the caption still fades in over it).</summary>
        public async Task Hold(int frames, BitmapSource? shot = null)
        {
            shot ??= await Shot(window);
            for (int i = 0; i < frames; i++) Write(Compose(shot));
        }

        /// <summary>The window as it goes on by itself (the live bars), for a number of frames.</summary>
        public Task Live(int frames) => Animate(frames, _ => { });

        /// <summary>Changes the app over a number of frames (eased 0 → 1), grabbing each one.</summary>
        public async Task Animate(int frames, Action<double> step, Window? of = null)
        {
            for (int i = 1; i <= frames; i++)
            {
                double t = (double)i / frames;
                step(t < 0.5 ? 2 * t * t : 1 - Math.Pow(-2 * t + 2, 2) / 2);
                Write(Compose(await Shot(of ?? window)));
            }
        }

        /// <summary>A full-screen card (title and closing): the mark, the name and a line under it.</summary>
        public void Card(int frames, string line1, string line2)
        {
            for (int i = 0; i < frames; i++) Write(TitleCard(line1, line2, Math.Min(1, (i + 1) / 18.0)));
        }

        private BitmapSource Compose(BitmapSource shot)
        {
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawRectangle(Brushes.Black, null, new Rect(0, 0, VideoWidth, VideoHeight));
                // The window above a caption band, as large as fits.
                double band = 150, top = 36;
                double k = Math.Min((VideoWidth - 120) / (double)shot.PixelWidth, (VideoHeight - band - top - 20) / (double)shot.PixelHeight);
                double w = shot.PixelWidth * k, h = shot.PixelHeight * k, x = (VideoWidth - w) / 2;
                dc.DrawImage(shot, new Rect(x, top, w, h));
                if (Caption is { } c)
                {
                    double a = Math.Min(1, ++_captionAge / 12.0);
                    var title = Text(c.Title, 46, FontWeights.SemiBold, Color.FromArgb((byte)(255 * a), 0xF2, 0xF2, 0xF2));
                    var text = Text(c.Text, 28, FontWeights.Normal, Color.FromArgb((byte)(255 * a), 0x9A, 0x9A, 0xA4));
                    double y = top + h + 30 - (1 - a) * 12;
                    dc.PushTransform(new TranslateTransform(x + 58, y));
                    dc.DrawGeometry(new SolidColorBrush(Color.FromArgb((byte)(255 * a), 0xF2, 0xF2, 0xF2)), null, GlyphAt(0, 2, 44));
                    dc.Pop();
                    dc.DrawText(title, new Point(x + 112, y - 4));
                    dc.DrawText(text, new Point(x + 112, y + 52));
                }
            }
            return Bitmap(dv);
        }

        private static BitmapSource TitleCard(string line1, string line2, double a)
        {
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawRectangle(Brushes.Black, null, new Rect(0, 0, VideoWidth, VideoHeight));
                var white = Color.FromArgb((byte)(255 * a), 0xF2, 0xF2, 0xF2);
                dc.DrawGeometry(new SolidColorBrush(white), null, GlyphAt(VideoWidth / 2.0 - 60, 250 + (1 - a) * 20, 140));
                var name = new FormattedText("Lamek", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face(FontWeights.Bold), 110, new SolidColorBrush(white), 1);
                var eq = new FormattedText(" EQ", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face(FontWeights.Normal), 110,
                    new SolidColorBrush(Color.FromArgb((byte)(255 * a), 0x9A, 0x9A, 0xA4)), 1);
                double nx = (VideoWidth - name.Width - eq.Width) / 2;
                dc.DrawText(name, new Point(nx, 450));
                dc.DrawText(eq, new Point(nx + name.Width, 450));
                var l1 = Text(line1, 40, FontWeights.Normal, Color.FromArgb((byte)(220 * a), 0xC8, 0xC8, 0xD0), italic: true);
                dc.DrawText(l1, new Point((VideoWidth - l1.Width) / 2, 610));
                var l2 = Text(line2, 28, FontWeights.Normal, Color.FromArgb((byte)(255 * a), 0x8E, 0x8E, 0x99));
                dc.DrawText(l2, new Point((VideoWidth - l2.Width) / 2, 690));
            }
            return Bitmap(dv);
        }

        private void Write(BitmapSource frame)
        {
            if (_fadeFrom is not null && _fadeLeft > 0)
            {
                var dv = new DrawingVisual();
                using (var dc = dv.RenderOpen())
                {
                    dc.DrawImage(frame, new Rect(0, 0, VideoWidth, VideoHeight));
                    dc.PushOpacity((double)_fadeLeft / (FadeFrames + 1));
                    dc.DrawImage(_fadeFrom, new Rect(0, 0, VideoWidth, VideoHeight));
                    dc.Pop();
                }
                frame = Bitmap(dv);
                if (--_fadeLeft == 0) _fadeFrom = null;
            }
            frame.CopyPixels(_pixels, VideoWidth * 4, 0);
            output.Write(_pixels, 0, _pixels.Length);
            _last = frame;
            Frames++;
        }

        private static BitmapSource Bitmap(DrawingVisual dv)
        {
            var rtb = new RenderTargetBitmap(VideoWidth, VideoHeight, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(dv);
            rtb.Freeze();
            return rtb;
        }

        private static Typeface Face(FontWeight weight, bool italic = false) =>
            new(new FontFamily("Segoe UI Variable Display, Segoe UI"), italic ? FontStyles.Italic : FontStyles.Normal, weight, FontStretches.Normal);

        private static FormattedText Text(string s, double size, FontWeight weight, Color color, bool italic = false) =>
            new(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face(weight, italic), size, new SolidColorBrush(color), 1);

        /// <summary>The Lamek EQ mark, <paramref name="height"/> px tall with its top-left at (x, y).</summary>
        private static Geometry GlyphAt(double x, double y, double height)
        {
            var g = Glyph.Shape.Clone();
            double k = height / 86.83;
            g.Transform = new MatrixTransform(k, 0, 0, k, x - 18 * k, y - 5.17 * k);
            return g;
        }
    }

    /// <summary>Records the tour and encodes it; returns the number of frames.</summary>
    private static async Task<int> RecordTourAsync(MainWindow window, MainViewModel vm, string ffmpeg, string folder)
    {
        Directory.CreateDirectory(folder);
        var mp4 = Path.Combine(folder, "tour.mp4");
        var psi = new ProcessStartInfo(ffmpeg)
        {
            UseShellExecute = false, RedirectStandardInput = true, RedirectStandardError = true, CreateNoWindow = true,
            ArgumentList =
            {
                "-y", "-f", "rawvideo", "-pix_fmt", "bgra", "-s", $"{VideoWidth}x{VideoHeight}", "-r", $"{Fps}", "-i", "-",
                "-c:v", "libx264", "-preset", "slow", "-crf", "20", "-pix_fmt", "yuv420p", "-movflags", "+faststart", mp4,
            },
        };
        using var ff = Process.Start(psi)!;
        var errors = ff.StandardError.ReadToEndAsync();
        var rec = new Recorder(window, ff.StandardInput.BaseStream);
        var cap = Captions(Language);
        var ed = vm.Editor!;

        // The look a new user gets with Windows in dark mode; a wide window for a 16:9 frame.
        vm.Theme = AppTheme.Oled; vm.Accent = AccentColor.Teal; vm.IsSidebarCollapsed = false;
        double w0 = window.Width, h0 = window.Height;
        window.Width = 1500; window.Height = 880;
        window.DashboardScroll.ScrollToTop();
        await Settle(1200);

        double OffsetOf(string id) => CardElement(window, id) is { } el
            ? Math.Max(0, el.TransformToAncestor((Visual)window.DashboardScroll.Content).Transform(new Point()).Y - 8) : 0;
        Task ScrollTo(double y, int frames)
        {
            double from = window.DashboardScroll.VerticalOffset;
            return rec.Animate(frames, t => window.DashboardScroll.ScrollToVerticalOffset(from + (y - from) * t));
        }

        // Title.
        rec.Card(75, cap[8].Title, "");
        var original = ed.Mode;
        bool bassOn = ed.BassEnabled; double gain0 = ed.BassGainDb, width0 = ed.Width;

        // 1. The cockpit: choosing a tile brings its main setting.
        vm.Dashboard.IsCockpit = true;
        vm.Dashboard.Panel.Choose("Surround");
        window.DashboardScroll.ScrollToTop();
        await Settle(1200);
        rec.StartScene(cap[0]);
        var poster = await Recorder.Shot(window);
        await rec.Live(60);
        foreach (var id in new[] { "Headphones", "Exciter", "Loudness" })
        {
            vm.Dashboard.Panel.Choose(id);
            await rec.Live(26);
        }

        // 2. Sound modes: tiles and curve change together.
        rec.StartScene(cap[2]);
        foreach (var mode in new[] { SoundMode.Fidelity, SoundMode.Music, SoundMode.Movie, SoundMode.Game })
        {
            ed.SelectMode(mode);
            await rec.Live(40);
        }
        ed.SelectMode(original);

        // 3. Bass.
        rec.StartScene(cap[3]);
        ed.BassEnabled = true;
        vm.Dashboard.Panel.Choose("Bass");
        await rec.Live(12);
        await rec.Animate(40, t => ed.BassGainDb = Math.Round(gain0 + (11 - gain0) * t, 1));
        await rec.Live(14);
        await rec.Animate(30, t => ed.BassGainDb = Math.Round(11 - 6 * t, 1));
        await rec.Live(16);

        // 4. Headphones: type a model, see the measured corrections.
        vm.Dashboard.IsCards = true;
        window.DashboardScroll.ScrollToTop();
        await Settle(1200);
        rec.StartScene(cap[1]);
        await ScrollTo(OffsetOf("Headphones"), 24);
        await rec.Hold(8);
        var query = "Sennheiser HD 6";
        for (int i = 1; i <= query.Length; i++)
        {
            ed.SearchText = query[..i];
            await rec.Hold(3);
        }
        await WaitFor(() => ed.SearchResults.Count > 0, 15);
        await rec.Hold(64);
        ed.SearchText = "";
        // The modes left plain stereo speakers behind. Settled first: the results fold away and the cards move up.
        ed.Layout71 = true;
        await Settle(600);

        // 5. 3D: rooms, width, and the real 7.1 section.
        rec.StartScene(cap[4]);
        await ScrollTo(OffsetOf("Surround"), 26);
        foreach (var room in new[] { RoomPreset.Studio, RoomPreset.Living, RoomPreset.Cinema })
        {
            ed.RoomType = room;
            await rec.Hold(20);
        }
        await rec.Animate(36, t => ed.Width = Math.Round(0.2 + 0.7 * t, 2));
        // Down to the end of the card: the three steps of the real 7.1.
        double bottom = CardElement(window, "Surround") is { } space ? OffsetOf("Surround") + space.ActualHeight + 24 - window.DashboardScroll.ViewportHeight : 0;
        await ScrollTo(Math.Max(OffsetOf("Surround"), bottom), 30);
        await rec.Hold(50);
        ed.Width = width0;

        // 6. The Lab: a hearing fit already done and a sound going round the head. Nothing is played.
        rec.StartScene(cap[5]);
        vm.OpenEarFitCommand.Execute(null);
        await Settle(500);
        if (Application.Current.Windows.OfType<EarFitWindow>().FirstOrDefault() is { DataContext: EarFitViewModel ear } earWindow)
        {
            ear.SimulateForDemo(EarFitStage.Done);
            await Settle(700);
            await rec.Hold(75, await Recorder.Shot(earWindow));
            earWindow.Close();
        }
        vm.OpenStageCommand.Execute(null);
        await Settle(500);
        if (Application.Current.Windows.OfType<StageWindow>().FirstOrDefault() is { DataContext: StageViewModel stage } stageWindow)
        {
            stage.SimulateForDemo(false);
            await Settle(700);
            rec.StartScene(cap[5], keepCaption: true);
            double turn0 = stage.Azimuth;
            await rec.Animate(110, t => stage.Azimuth = (turn0 + 330 * t + 180) % 360 - 180, stageWindow);
            stageWindow.Close();
        }
        await Settle(300);

        // 7. Vibration. On before looking for the card: its neighbours change height with it.
        double amount0 = ed.HapticAmount;
        ed.BassOff = true; ed.HapticEnabled = true;
        await Settle(600);
        rec.StartScene(cap[6]);
        await ScrollTo(OffsetOf("Haptic"), 26);
        await rec.Animate(40, t => ed.HapticAmount = Math.Round(0.2 + 0.7 * t, 2));
        await rec.Hold(20);
        ed.HapticAmount = amount0; ed.HapticEnabled = false; ed.BassBoost = true;

        // 8. Looks: light, accents, OLED, the folding sidebar, another view.
        vm.Dashboard.IsCockpit = true;
        vm.Dashboard.Panel.Choose("Surround");
        window.DashboardScroll.ScrollToTop();
        await Settle(900);
        rec.StartScene(cap[7]);
        foreach (var (theme, accent) in new[] { (AppTheme.Light, AccentColor.Blue), (AppTheme.Light, AccentColor.Violet), (AppTheme.Oled, AccentColor.Amber), (AppTheme.Oled, AccentColor.Teal) })
        {
            vm.Theme = theme; vm.Accent = accent;
            await rec.Live(26);
        }
        foreach (var view in new[] { DashboardLayout.Zones, DashboardLayout.Index, DashboardLayout.Chain })
        {
            vm.Dashboard.Layout = view;
            await Settle(300);
            await rec.Live(28);
        }
        vm.Dashboard.IsCockpit = true;
        await Settle(300);
        vm.IsSidebarCollapsed = true;
        await rec.Live(32);
        vm.IsSidebarCollapsed = false;

        // Closing card.
        rec.StartScene(null);
        rec.Card(110, cap[8].Title, cap[8].Text);

        ed.SelectMode(original);
        ed.BassEnabled = bassOn; ed.BassGainDb = gain0;
        window.Width = w0; window.Height = h0;

        ff.StandardInput.Close();
        await ff.WaitForExitAsync();
        if (ff.ExitCode != 0) throw new InvalidOperationException("ffmpeg failed: " + (await errors)[^Math.Min(600, (await errors).Length)..]);

        // Poster (shown before the video plays): the headphones scene.
        var still = new JpegBitmapEncoder { QualityLevel = 88 };
        still.Frames.Add(BitmapFrame.Create(poster));
        using (var f = File.Create(Path.Combine(folder, "tour.jpg"))) still.Save(f);
        return rec.Frames;
    }
}
