using System.IO;
using System.Media;
using System.Windows.Media;
using AlarmClock.Models;

namespace AlarmClock.Services;

/// <summary>
/// Plays built-in synthesized alarm music (30 unique tones) or custom audio files.
/// Tones are generated once as WAV files under LocalAppData — no external assets needed.
/// </summary>
public sealed class AudioService : IDisposable
{
    private MediaPlayer? _mediaPlayer;
    private SoundPlayer? _soundPlayer;
    private readonly string _cacheDir;
    private bool _looping;
    private double _volume = 0.8;

    public AudioService()
    {
        _cacheDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AlarmClock",
            "Sounds",
            "v3");
        Directory.CreateDirectory(_cacheDir);
        EnsureBuiltInSounds();
    }

    public void Play(AlarmItem alarm)
    {
        Stop();
        _volume = Math.Clamp(alarm.Volume, 0, 1);
        _looping = true;

        try
        {
            if (alarm.UsesCustomSound)
                PlayMedia(alarm.CustomSoundPath);
            else
                PlayMedia(GetBuiltInPath(BuiltInSoundCatalog.Normalize(alarm.BuiltInSound)));
        }
        catch
        {
            SystemSounds.Exclamation.Play();
        }
    }

    public void Preview(BuiltInSound sound, double volume = 0.8)
    {
        Stop();
        _volume = Math.Clamp(volume, 0, 1);
        _looping = false;

        try
        {
            PlayMedia(GetBuiltInPath(BuiltInSoundCatalog.Normalize(sound)), loop: false);
        }
        catch
        {
            SystemSounds.Beep.Play();
        }
    }

    public void PreviewFile(string path, double volume = 0.8)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return;

        Stop();
        _volume = Math.Clamp(volume, 0, 1);
        _looping = false;
        PlayMedia(path, loop: false);
    }

    public void Stop()
    {
        _looping = false;

        if (_mediaPlayer is not null)
        {
            _mediaPlayer.MediaEnded -= OnMediaEnded;
            try { _mediaPlayer.Stop(); } catch { /* ignore */ }
            try { _mediaPlayer.Close(); } catch { /* ignore */ }
            _mediaPlayer = null;
        }

        if (_soundPlayer is not null)
        {
            try { _soundPlayer.Stop(); } catch { /* ignore */ }
            _soundPlayer.Dispose();
            _soundPlayer = null;
        }
    }

    private void PlayMedia(string path, bool? loop = null)
    {
        var shouldLoop = loop ?? _looping;
        _mediaPlayer = new MediaPlayer { Volume = _volume };
        _mediaPlayer.MediaEnded += OnMediaEnded;
        _mediaPlayer.Open(new Uri(path, UriKind.Absolute));
        _mediaPlayer.Play();
        _looping = shouldLoop;
    }

    private void OnMediaEnded(object? sender, EventArgs e)
    {
        if (_looping && _mediaPlayer is not null)
        {
            _mediaPlayer.Position = TimeSpan.Zero;
            _mediaPlayer.Play();
        }
    }

    private string GetBuiltInPath(BuiltInSound sound) =>
        Path.Combine(_cacheDir, BuiltInSoundCatalog.GetFileName(sound));

    private void EnsureBuiltInSounds()
    {
        foreach (var sound in BuiltInSoundCatalog.All)
        {
            var file = BuiltInSoundCatalog.GetFileName(sound);
            WriteIfMissing(file, () => ToneGenerator.GenerateForSound(sound));
        }
    }

    private void WriteIfMissing(string fileName, Func<byte[]> generator)
    {
        var path = Path.Combine(_cacheDir, fileName);
        if (File.Exists(path) && new FileInfo(path).Length > 44)
            return;

        File.WriteAllBytes(path, generator());
    }

    public void Dispose() => Stop();
}

public enum TonePattern
{
    BeepBeep = 0,
    Arpeggio = 1,
    SquarePulse = 2,
    SoftSweep = 3,
    RapidAlternating = 4,
    TwinTone = 5,
    RisingBell = 6,
    Sparkle = 7,
    PulseWave = 8,
    Marimba = 9
}

/// <summary>Creates distinct 16-bit mono WAV alarm tones for each built-in sound.</summary>
internal static class ToneGenerator
{
    private const int SampleRate = 44100;

    public static byte[] GenerateForSound(BuiltInSound sound)
    {
        var id = (int)sound;
        // Unique musical character per sound
        var root = 196.0 + (id * 41.3) % 520.0; // G3–ish through high range
        var third = root * Math.Pow(2, 4.0 / 12.0);
        var fifth = root * Math.Pow(2, 7.0 / 12.0);
        var octave = root * 2.0;
        var freqs = new[] { root, third, fifth, octave };

        var pattern = (TonePattern)(id % 10);
        var duration = 1.6 + (id % 5) * 0.28;

        // Hand-tuned favorites for signature names
        return sound switch
        {
            BuiltInSound.Default => GenerateAlarmTone(2.0, new[] { 880.0, 988.0, 1047.0 }, TonePattern.BeepBeep),
            BuiltInSound.Chime => GenerateAlarmTone(2.5, new[] { 523.25, 659.25, 783.99, 1046.5 }, TonePattern.Arpeggio),
            BuiltInSound.Digital => GenerateAlarmTone(1.8, new[] { 1000.0, 1500.0 }, TonePattern.SquarePulse),
            BuiltInSound.Gentle => GenerateAlarmTone(3.0, new[] { 440.0, 554.37, 659.25 }, TonePattern.SoftSweep),
            BuiltInSound.Urgent => GenerateAlarmTone(1.5, new[] { 1200.0, 800.0 }, TonePattern.RapidAlternating),
            BuiltInSound.Helium => GenerateAlarmTone(2.2, new[] { 740.0, 988.0, 1175.0, 1480.0 }, TonePattern.Sparkle),
            BuiltInSound.Neon => GenerateAlarmTone(2.0, new[] { 659.25, 830.61, 987.77 }, TonePattern.TwinTone),
            BuiltInSound.Argon => GenerateAlarmTone(2.4, new[] { 392.0, 493.88, 587.33, 698.46 }, TonePattern.Marimba),
            BuiltInSound.Carbon => GenerateAlarmTone(2.1, new[] { 110.0, 220.0, 330.0, 440.0 }, TonePattern.PulseWave),
            BuiltInSound.Oxygen => GenerateAlarmTone(2.6, new[] { 523.25, 659.25, 783.99 }, TonePattern.RisingBell),
            BuiltInSound.Nitrogen => GenerateAlarmTone(2.0, new[] { 466.16, 587.33, 698.46 }, TonePattern.Arpeggio),
            BuiltInSound.Silicon => GenerateAlarmTone(1.9, new[] { 880.0, 1108.73, 1318.51 }, TonePattern.SquarePulse),
            BuiltInSound.Sodium => GenerateAlarmTone(2.3, new[] { 349.23, 440.0, 523.25 }, TonePattern.SoftSweep),
            BuiltInSound.Calcium => GenerateAlarmTone(2.1, new[] { 293.66, 369.99, 440.0, 554.37 }, TonePattern.Marimba),
            BuiltInSound.Iron => GenerateAlarmTone(1.7, new[] { 200.0, 400.0, 600.0 }, TonePattern.BeepBeep),
            BuiltInSound.Copper => GenerateAlarmTone(2.0, new[] { 277.18, 349.23, 415.30 }, TonePattern.TwinTone),
            BuiltInSound.Silver => GenerateAlarmTone(2.5, new[] { 698.46, 880.0, 1046.5, 1318.5 }, TonePattern.Sparkle),
            BuiltInSound.Gold => GenerateAlarmTone(2.8, new[] { 261.63, 329.63, 392.0, 523.25 }, TonePattern.RisingBell),
            BuiltInSound.Platinum => GenerateAlarmTone(2.2, new[] { 493.88, 622.25, 739.99 }, TonePattern.Arpeggio),
            BuiltInSound.Zinc => GenerateAlarmTone(1.8, new[] { 622.25, 830.61 }, TonePattern.RapidAlternating),
            BuiltInSound.Titanium => GenerateAlarmTone(2.0, new[] { 185.0, 277.18, 370.0, 554.37 }, TonePattern.PulseWave),
            BuiltInSound.Cobalt => GenerateAlarmTone(2.1, new[] { 415.30, 523.25, 622.25 }, TonePattern.TwinTone),
            BuiltInSound.Nickel => GenerateAlarmTone(1.9, new[] { 311.13, 392.0, 466.16 }, TonePattern.BeepBeep),
            BuiltInSound.Chromium => GenerateAlarmTone(2.0, new[] { 587.33, 739.99, 880.0 }, TonePattern.SquarePulse),
            BuiltInSound.Magnesium => GenerateAlarmTone(2.4, new[] { 329.63, 415.30, 493.88, 659.25 }, TonePattern.Marimba),
            BuiltInSound.Lithium => GenerateAlarmTone(2.0, new[] { 987.77, 1174.66, 1396.91 }, TonePattern.Sparkle),
            BuiltInSound.Xenon => GenerateAlarmTone(2.7, new[] { 174.61, 220.0, 261.63, 349.23 }, TonePattern.SoftSweep),
            BuiltInSound.Krypton => GenerateAlarmTone(2.1, new[] { 466.16, 554.37, 698.46, 932.33 }, TonePattern.Arpeggio),
            BuiltInSound.Aurora => GenerateAlarmTone(3.0, new[] { 392.0, 523.25, 659.25, 783.99, 987.77 }, TonePattern.RisingBell),
            BuiltInSound.Cosmos => GenerateAlarmTone(2.8, new[] { 130.81, 196.0, 261.63, 392.0 }, TonePattern.PulseWave),
            _ => GenerateAlarmTone(duration, freqs, pattern)
        };
    }

    public static byte[] GenerateAlarmTone(double durationSeconds, double[] frequencies, TonePattern pattern)
    {
        var sampleCount = (int)(SampleRate * durationSeconds);
        var samples = new short[sampleCount];

        for (var i = 0; i < sampleCount; i++)
        {
            var t = i / (double)SampleRate;
            var envelope = ComputeEnvelope(t, durationSeconds, pattern);
            var sample = pattern switch
            {
                TonePattern.BeepBeep => BeepBeep(t, frequencies) * envelope,
                TonePattern.Arpeggio => Arpeggio(t, frequencies, durationSeconds) * envelope,
                TonePattern.SquarePulse => SquarePulse(t, frequencies) * envelope,
                TonePattern.SoftSweep => SoftSweep(t, frequencies, durationSeconds) * envelope,
                TonePattern.RapidAlternating => RapidAlternating(t, frequencies) * envelope,
                TonePattern.TwinTone => TwinTone(t, frequencies) * envelope,
                TonePattern.RisingBell => RisingBell(t, frequencies, durationSeconds) * envelope,
                TonePattern.Sparkle => Sparkle(t, frequencies) * envelope,
                TonePattern.PulseWave => PulseWave(t, frequencies) * envelope,
                TonePattern.Marimba => Marimba(t, frequencies, durationSeconds) * envelope,
                _ => Math.Sin(2 * Math.PI * frequencies[0] * t) * envelope
            };

            samples[i] = (short)(Math.Clamp(sample, -1.0, 1.0) * short.MaxValue * 0.72);
        }

        return EncodeWav(samples);
    }

    private static double ComputeEnvelope(double t, double duration, TonePattern pattern)
    {
        var attack = pattern is TonePattern.Marimba or TonePattern.Sparkle ? 0.005 : 0.02;
        var release = pattern is TonePattern.RisingBell ? 0.2 : 0.08;
        var a = t < attack ? t / attack : 1.0;
        var r = t > duration - release ? Math.Max(0, (duration - t) / release) : 1.0;

        if (pattern is TonePattern.BeepBeep or TonePattern.SquarePulse or TonePattern.RapidAlternating or TonePattern.PulseWave)
        {
            var period = pattern == TonePattern.RapidAlternating ? 0.12
                : pattern == TonePattern.PulseWave ? 0.28
                : 0.35;
            var on = (t % period) < period * 0.55;
            return a * r * (on ? 1.0 : 0.0);
        }

        if (pattern == TonePattern.Marimba)
        {
            var noteLen = 0.22;
            var local = t % noteLen;
            var decay = Math.Exp(-local * 12);
            return a * r * decay;
        }

        return a * r;
    }

    private static double BeepBeep(double t, double[] freqs)
    {
        var f = freqs[(int)(t * 2) % freqs.Length];
        return Math.Sin(2 * Math.PI * f * t);
    }

    private static double Arpeggio(double t, double[] freqs, double duration)
    {
        var idx = (int)(t / duration * freqs.Length * 2) % freqs.Length;
        return Math.Sin(2 * Math.PI * freqs[idx] * t);
    }

    private static double SquarePulse(double t, double[] freqs)
    {
        var f = freqs[(int)(t * 4) % freqs.Length];
        return Math.Sin(2 * Math.PI * f * t) >= 0 ? 0.55 : -0.55;
    }

    private static double SoftSweep(double t, double[] freqs, double duration)
    {
        var progress = t / duration;
        var f0 = freqs[0];
        var f1 = freqs[^1];
        var f = f0 + (f1 - f0) * progress;
        var mix = Math.Sin(2 * Math.PI * f * t) * 0.6;
        mix += Math.Sin(2 * Math.PI * freqs[Math.Min(1, freqs.Length - 1)] * t) * 0.3;
        return mix;
    }

    private static double RapidAlternating(double t, double[] freqs)
    {
        var f = freqs[(int)(t * 8) % freqs.Length];
        return Math.Sin(2 * Math.PI * f * t);
    }

    private static double TwinTone(double t, double[] freqs)
    {
        var f1 = freqs[0];
        var f2 = freqs[Math.Min(1, freqs.Length - 1)];
        return Math.Sin(2 * Math.PI * f1 * t) * 0.55 + Math.Sin(2 * Math.PI * f2 * t) * 0.45;
    }

    private static double RisingBell(double t, double[] freqs, double duration)
    {
        var progress = t / Math.Max(0.001, duration);
        var idx = Math.Min(freqs.Length - 1, (int)(progress * freqs.Length));
        var f = freqs[idx];
        var harm = Math.Sin(2 * Math.PI * f * t) * 0.7
                   + Math.Sin(2 * Math.PI * f * 2 * t) * 0.2
                   + Math.Sin(2 * Math.PI * f * 3 * t) * 0.1;
        return harm;
    }

    private static double Sparkle(double t, double[] freqs)
    {
        var f = freqs[(int)(t * 6) % freqs.Length];
        var shimmer = 1.0 + 0.15 * Math.Sin(2 * Math.PI * 6 * t);
        return Math.Sin(2 * Math.PI * f * t) * shimmer * 0.75
               + Math.Sin(2 * Math.PI * f * 2.01 * t) * 0.2;
    }

    private static double PulseWave(double t, double[] freqs)
    {
        var f = freqs[(int)(t * 3) % freqs.Length];
        // Soft square-ish via odd harmonics
        var s = 0.0;
        for (var h = 1; h <= 5; h += 2)
            s += Math.Sin(2 * Math.PI * f * h * t) / h;
        return s * 0.55;
    }

    private static double Marimba(double t, double[] freqs, double duration)
    {
        var noteLen = 0.22;
        var idx = (int)(t / noteLen) % freqs.Length;
        var f = freqs[idx];
        var local = t % noteLen;
        // Inharmonic partials for wooden tone
        return Math.Sin(2 * Math.PI * f * t) * 0.7
               + Math.Sin(2 * Math.PI * f * 3.99 * t) * 0.2
               + Math.Sin(2 * Math.PI * f * 10.5 * t) * 0.05 * Math.Exp(-local * 20);
    }

    private static byte[] EncodeWav(short[] samples)
    {
        const int bitsPerSample = 16;
        const int channels = 1;
        var dataSize = samples.Length * sizeof(short);
        var stream = new MemoryStream(44 + dataSize);
        using var writer = new BinaryWriter(stream);

        writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + dataSize);
        writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
        writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
        writer.Write(16);
        writer.Write((short)1); // PCM
        writer.Write((short)channels);
        writer.Write(SampleRate);
        writer.Write(SampleRate * channels * bitsPerSample / 8);
        writer.Write((short)(channels * bitsPerSample / 8));
        writer.Write((short)bitsPerSample);
        writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
        writer.Write(dataSize);

        foreach (var s in samples)
            writer.Write(s);

        return stream.ToArray();
    }
}
