using System.IO;
using System.Media;
using System.Windows.Media;
using AlarmClock.Models;

namespace AlarmClock.Services;

/// <summary>
/// Plays built-in synthesized alarm tones or custom audio files.
/// Built-in tones are generated as temporary WAV files (no external assets required).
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
            "Sounds");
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
            {
                PlayMedia(alarm.CustomSoundPath);
            }
            else
            {
                var path = GetBuiltInPath(alarm.BuiltInSound);
                PlayMedia(path);
            }
        }
        catch
        {
            // Fallback to system beep if media fails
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
            PlayMedia(GetBuiltInPath(sound), loop: false);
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
        Path.Combine(_cacheDir, sound switch
        {
            BuiltInSound.Chime => "chime.wav",
            BuiltInSound.Digital => "digital.wav",
            BuiltInSound.Gentle => "gentle.wav",
            BuiltInSound.Urgent => "urgent.wav",
            _ => "default.wav"
        });

    private void EnsureBuiltInSounds()
    {
        WriteIfMissing("default.wav", () => ToneGenerator.GenerateAlarmTone(
            durationSeconds: 2.0,
            frequencies: new[] { 880.0, 988.0, 1047.0 },
            pattern: TonePattern.BeepBeep));

        WriteIfMissing("chime.wav", () => ToneGenerator.GenerateAlarmTone(
            durationSeconds: 2.5,
            frequencies: new[] { 523.25, 659.25, 783.99, 1046.5 },
            pattern: TonePattern.Arpeggio));

        WriteIfMissing("digital.wav", () => ToneGenerator.GenerateAlarmTone(
            durationSeconds: 1.8,
            frequencies: new[] { 1000.0, 1500.0 },
            pattern: TonePattern.SquarePulse));

        WriteIfMissing("gentle.wav", () => ToneGenerator.GenerateAlarmTone(
            durationSeconds: 3.0,
            frequencies: new[] { 440.0, 554.37, 659.25 },
            pattern: TonePattern.SoftSweep));

        WriteIfMissing("urgent.wav", () => ToneGenerator.GenerateAlarmTone(
            durationSeconds: 1.5,
            frequencies: new[] { 1200.0, 800.0 },
            pattern: TonePattern.RapidAlternating));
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
    BeepBeep,
    Arpeggio,
    SquarePulse,
    SoftSweep,
    RapidAlternating
}

/// <summary>Creates simple 16-bit mono WAV alarm tones in memory.</summary>
internal static class ToneGenerator
{
    private const int SampleRate = 44100;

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
                _ => Math.Sin(2 * Math.PI * frequencies[0] * t) * envelope
            };

            samples[i] = (short)(Math.Clamp(sample, -1.0, 1.0) * short.MaxValue * 0.7);
        }

        return EncodeWav(samples);
    }

    private static double ComputeEnvelope(double t, double duration, TonePattern pattern)
    {
        var attack = 0.02;
        var release = 0.08;
        var a = t < attack ? t / attack : 1.0;
        var r = t > duration - release ? Math.Max(0, (duration - t) / release) : 1.0;

        if (pattern is TonePattern.BeepBeep or TonePattern.SquarePulse or TonePattern.RapidAlternating)
        {
            // Pulse gate for classic alarm feel
            var period = pattern == TonePattern.RapidAlternating ? 0.12 : 0.35;
            var on = (t % period) < period * 0.55;
            return a * r * (on ? 1.0 : 0.0);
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
