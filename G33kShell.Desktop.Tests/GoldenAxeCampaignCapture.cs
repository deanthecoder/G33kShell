// Code authored by Dean Edis (DeanTheCoder).
// Anyone is free to copy, modify, use, compile, or distribute this software,
// for any purpose. The software is provided as is, without warranty of any kind.

using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using G33kShell.Desktop.Console;
using G33kShell.Desktop.Console.Screensavers.GoldenAxe;
using NUnit.Framework;

namespace G33kShell.Desktop.Tests;

public sealed class GoldenAxeCampaignCapture
{
    private readonly ArcadeData[] m_areas = new ArcadeData[ArcadeData.AreaCount];
    private readonly int[] m_pixels = new int[ArcadeData.Width * ArcadeData.Height];
    private PixelScreenData m_screen;
    private Stream m_video;
    private StreamWriter m_audio;
    private int m_tick;
    private int m_track;
    private float m_gain;

    [Test, Explicit("Run through tools/capture-golden-axe.py --campaign.")]
    public void Record()
    {
        var directory = Environment.GetEnvironmentVariable("G33K_GOLDEN_AXE_CAPTURE_DIR");
        if (directory == null)
            Assert.Ignore("Select campaign mode in the capture script.");
        var hero = int.Parse(Environment.GetEnvironmentVariable("G33K_CAPTURE_HERO")!);
        for (var area = 0; area < m_areas.Length; area++)
            m_areas[area] = new ArcadeData(ArcadeData.AssetDirectory, area);
        m_screen = new PixelScreenData(ArcadeData.Width, ArcadeData.Height, m_areas[0].Palette);

        // Find a real winning run before spending time rendering its frames.
        var seed = Enumerable.Range(0, 64).FirstOrDefault(s => Play(hero, s, false), -1);
        Assert.That(seed, Is.GreaterThanOrEqualTo(0), "Autoplay exhausted 64 seeds without a full victory.");
        TestContext.Progress.WriteLine($"Recording {HeroDefinition.All[hero].Name} with seed {seed}.");
        var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("G33K_CAPTURE_FFMPEG")!)
        {
            UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true
        };
        foreach (var arg in new[] { "-hide_banner", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "bgra",
            "-s", "320x224", "-r", "30", "-i", "pipe:0", "-vf", "scale=1280:896:flags=neighbor",
            "-c:v", "libx264", "-preset", "veryfast", "-crf", "17", "-pix_fmt", "yuv420p", Path.Combine(directory, "video.mp4") })
            start.ArgumentList.Add(arg);
        using var encoder = Process.Start(start)!;
        using var audio = File.CreateText(Path.Combine(directory, "audio.txt"));
        m_audio = audio;
        m_video = encoder.StandardInput.BaseStream;
        try
        {
            Opening(hero);
            Assert.That(Play(hero, seed, true), Is.True, "Replay diverged from the winning simulation.");
            if (m_tick % 2 != 0)
                FinishTick(0, 0); // Match the final 30 Hz frame with two audio ticks.
            audio.WriteLine($"end {m_tick}");
        }
        finally
        {
            m_video.Close();
            encoder.WaitForExit();
        }
        Assert.That(encoder.ExitCode, Is.Zero);
        TestContext.Progress.WriteLine($"Captured {m_tick} ticks through the victory map.");
    }

    private void Opening(int hero)
    {
        var data = m_areas[0];
        var intro = ArcadeTitleCard.Load("intro.png", data.Palette.Length);
        const int introDuration = GoldenAxeCanvas.IntroDurationTicks;
        const double fadeTicks = GoldenAxeCanvas.IntroFadeTicks;
        for (var i = 0; intro != null && i < introDuration; i++)
        {
            if (m_tick % 2 == 0)
                intro.Draw(m_screen, intro.Palette, Math.Min(1, Math.Min(i, introDuration - i) / fadeTicks));
            FinishTick(0, 1);
        }
        var card = ArcadeTitleCard.TryLoad(Path.Combine(ArcadeData.LocalAssetDirectory, "title.png"), data.Palette.Length);
        var title = card == null ? AnimatedTitle.Load(data) : null;
        if (title == null)
            card ??= ArcadeTitleCard.Load("title.png", data.Palette.Length) ?? throw new IOException("Missing Golden Axe title artwork.");
        var duration = title == null ? ArcadeTitleCard.DurationTicks : AnimatedTitle.DurationTicks;
        for (var i = 0; i < duration; i++)
        {
            if (m_tick % 2 == 0)
            {
                var brightness = intro == null ? 1 : Math.Min(1, i / fadeTicks);
                if (title != null)
                {
                    title.Draw(m_screen, title.Palette, i);
                    ArcadeTitleCard.ApplyBrightness(m_screen, brightness);
                }
                else
                    card.Draw(m_screen, card.Palette, brightness);
            }
            FinishTick(0xc5, 1);
        }
        var selection = HeroSelection.Load(data, hero, demo: true, playSound: RecordSound);
        while (selection != null && !selection.Tick(default))
        {
            if (m_tick % 2 == 0)
                selection.Draw(m_screen, selection.Palette);
            FinishTick(0xc5, selection.Brightness);
        }
    }

    private bool Play(int hero, int seed, bool record)
    {
        var controller = new CodedController();
        var game = new Game(m_areas[0], hero, new Random(seed), playOpening: true);
        foreach (var data in m_areas)
        {
            if (data.AreaIndex != 0)
                game = game.ContinueIn(data);
            if (record)
                game.PlaySound = RecordSound;
            var renderer = record ? new ArcadeRenderer(data) : null;
            var palettes = record ? GoldenAxeCanvas.CreateFadePalettes(data.Palette, data.Black) : null;
            while (true)
            {
                var end = 0;
                for (var ticks = 0; end < GoldenAxeCanvas.EndDelayTicks(game); ticks++)
                {
                    if (ticks >= 36000 || game.GameOver)
                        return false;
                    game.Tick(controller.Read(game));
                    if (game.Complete)
                        end++;
                    if (!record)
                        continue;
                    var fade = GoldenAxeCanvas.FadeLevel(game, end);
                    if (m_tick % 2 == 0)
                    {
                        m_screen.SetPalette(palettes[fade]);
                        renderer.Draw(m_screen, game, effects: true, effectOpacity: (byte)(255 * fade / 30));
                    }
                    FinishTick(ArcadeMusic.ForGame(game), fade / 30f);
                }
                if (game.IsCamp || data.AreaIndex == m_areas.Length - 1)
                    break;
                game.StartCamp();
            }
            if (record)
            {
                using var map = IArcadeMap.Load(data) ?? throw new IOException($"Missing map for area {data.AreaIndex}.");
                for (var tick = 0; map.AdvanceTo(tick / 60.0); tick++)
                {
                    if (m_tick % 2 == 0)
                        map.Draw(m_screen, null, tick / 60.0);
                    FinishTick(0xc7, 1);
                }
            }
        }
        return true;
    }

    private void RecordSound(ArcadeSound sound, float pan) =>
        m_audio.WriteLine(FormattableString.Invariant($"{m_tick} s {(int)sound} {ArcadeAudio.EffectVolume:R} {pan:R}"));

    private void FinishTick(int music, float volume)
    {
        var previousGain = m_gain;
        var track = ArcadeMusic.Advance(m_track, music, 1d / 60, volume, ref m_gain);
        if (track != m_track || m_gain != previousGain)
        {
            var (start, end) = ArcadeMusic.Loop(track);
            var loopEnd = float.IsFinite(end) ? (int)Math.Round(end * 48000d) : -1;
            m_audio.WriteLine(FormattableString.Invariant($"{m_tick} m {track} {ArcadeMusic.Volume * m_gain:R} {(int)Math.Round(start * 48000d)} {loopEnd}"));
            m_track = track;
        }
        if (m_tick++ % 2 == 0)
        {
            m_screen.CopyToBgra(m_pixels);
            m_video.Write(MemoryMarshal.AsBytes(m_pixels.AsSpan()));
        }
    }
}
