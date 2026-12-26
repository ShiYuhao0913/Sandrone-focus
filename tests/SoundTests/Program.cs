using System.Diagnostics;
using System.IO;
using Atelier;

static class Program
{
    static void Check(bool value, string what)
    {
        if (!value) throw new InvalidOperationException(what);
        Console.WriteLine("PASS " + what);
    }

    [STAThread]
    static void Main()
    {
        AlertTests.Run(Check);
        // Never send actual voices to the speakers. Construct silent test data.
        var zero = new MemoryStream();
        using (var writer = new BinaryWriter(zero, System.Text.Encoding.ASCII, true))
        {
            const int size = 32000; // half a second
            writer.Write("RIFF"u8); writer.Write(36 + size); writer.Write("WAVEfmt "u8);
            writer.Write(16); writer.Write((short)1); writer.Write((short)1);
            writer.Write(32000); writer.Write(64000); writer.Write((short)2); writer.Write((short)16);
            writer.Write("data"u8); writer.Write(size); writer.Write(new byte[size]);
        }
        var wav = zero.ToArray();
        var devs = VoicePlayer.Devices();
        var preferred = VoicePlayer.DefaultDevice();
        Console.WriteLine($"Active outputs {devs.Length}, default available {preferred.Length > 0}");
        using var player = new VoicePlayer();
        Check(!player.IsPlaying, "idle");
        Check(!player.Play(wav, "nonexistent", 50), "missing endpoint");
        Check(!player.Play([], preferred, 50), "empty stream");
        Check(!player.Play(wav[..44], preferred, 50), "truncated stream");
        Check(!player.Play(wav, preferred, 0), "zero volume");
        Check(!VoicePlayer.IsAvailable("nonexistent"), "missing selection");
        if (preferred.Length == 0)
        {
            Console.WriteLine("SKIP hardware test (no default endpoint)");
            return;
        }
        Check(devs[0] == preferred && VoicePlayer.IsAvailable(preferred), "default endpoint");
        var clock = Stopwatch.StartNew();
        Check(player.Play(wav, preferred, 30) && player.IsPlaying, "start silent PCM");
        long startupMs = clock.ElapsedMilliseconds;
        while (player.IsPlaying && clock.ElapsedMilliseconds < 5000)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
        Check(!player.IsPlaying && player.Started && !player.Failed && clock.ElapsedMilliseconds - startupMs >= 400, "endpoint start and async drain");
        Console.WriteLine($"Dispatch {startupMs} ms / total {clock.ElapsedMilliseconds} ms");
        AlertTests.RunEndpoint(player,wav,preferred,Check);
        Check(player.Play(wav, preferred, 40) && player.Play(wav, preferred, 80), "replace clip");
        player.Stop(); player.Stop();
        Check(!player.IsPlaying, "cancel");
        player.Dispose();
        Check(!player.Play(wav, preferred, 50), "disposed");
    }
}
