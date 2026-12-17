using System.Text;

namespace LamekEQ.Core.Dsp;

/// <summary>Writes mono 32-bit IEEE float WAV files (readable by libsndfile, which Equalizer APO uses).</summary>
public static class WavWriter
{
    public static byte[] ToBytes(ReadOnlySpan<float> samples, int sampleRate)
    {
        const short channels = 1;
        const short bits = 32;
        int dataBytes = samples.Length * 4;
        using var ms = new MemoryStream(58 + dataBytes);
        using var w = new BinaryWriter(ms, Encoding.ASCII);
        w.Write("RIFF"u8);
        w.Write(4 + (8 + 18) + (8 + 4) + (8 + dataBytes));
        w.Write("WAVE"u8);
        w.Write("fmt "u8);
        w.Write(18);
        w.Write((short)3); // WAVE_FORMAT_IEEE_FLOAT
        w.Write(channels);
        w.Write(sampleRate);
        w.Write(sampleRate * channels * bits / 8);
        w.Write((short)(channels * bits / 8));
        w.Write(bits);
        w.Write((short)0); // cbSize
        w.Write("fact"u8);
        w.Write(4);
        w.Write(samples.Length);
        w.Write("data"u8);
        w.Write(dataBytes);
        foreach (var s in samples) w.Write(s);
        w.Flush();
        return ms.ToArray();
    }

    /// <summary>Writes atomically (temp file + replace) so Equalizer APO never reads a half-written file.</summary>
    public static void Write(string path, ReadOnlySpan<float> samples, int sampleRate) =>
        AtomicFile.WriteAllBytes(path, ToBytes(samples, sampleRate));
}

/// <summary>Write-then-rename helper.</summary>
public static class AtomicFile
{
    /// <summary>
    /// Replacing a file fails while another process has it open without delete sharing — e.g. Equalizer APO
    /// re-reading its configuration right after our previous write. That lasts milliseconds, so retry briefly.
    /// </summary>
    private static readonly int[] RetryDelaysMs = [20, 40, 80, 150, 250, 400, 600];

    public static void WriteAllBytes(string path, byte[] bytes)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(path))!;
        Directory.CreateDirectory(dir);
        var tmp = Path.Combine(dir, $".{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");
        File.WriteAllBytes(tmp, bytes);
        try
        {
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    File.Move(tmp, path, overwrite: true);
                    return;
                }
                catch (Exception e) when (e is UnauthorizedAccessException or IOException && attempt < RetryDelaysMs.Length)
                {
                    Thread.Sleep(RetryDelaysMs[attempt]);
                }
            }
        }
        finally
        {
            if (File.Exists(tmp)) try { File.Delete(tmp); } catch (IOException) { }
        }
    }

    public static void WriteAllText(string path, string text) =>
        WriteAllBytes(path, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(text));
}
