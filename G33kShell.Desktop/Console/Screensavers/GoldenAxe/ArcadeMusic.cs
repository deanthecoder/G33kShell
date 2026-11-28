// Code authored by Dean Edis (DeanTheCoder).
// Anyone is free to copy, modify, use, compile, or distribute this software,
// either in source code form or as a compiled binary, for any purpose.
//
// If you modify the code, please retain this copyright header,
// and consider contributing back to the repository or letting us know
// about your modifications. Your contributions are valued!
//
// THE SOFTWARE IS PROVIDED AS IS, WITHOUT WARRANTY OF ANY KIND.

using System;

namespace G33kShell.Desktop.Console.Screensavers.GoldenAxe;

internal static class ArcadeMusic
{
    internal const float Volume = 0.55f;

    internal static int ForGame(Game game) => game.GameOver ? 0xc4 : game.RescuingCaptives ? 0xc9 :
        game.IsCamp ? 0xc6 : game.BossMusicReady ? (game.AreaIndex == 4 ? 0xc2 : 0xc0) : game.AreaIndex switch
        {
            0 => 0xc1, 1 => 0xc3, 2 => 0xc8, 3 => 0xcb, _ => 0xc0
        };

    internal static int Advance(int current, int requested, double elapsed, float sceneGain, ref float gain)
    {
        var step = (float)Math.Clamp(elapsed / 0.35, 0, 1);
        gain = current == requested ? Math.Min(1, gain + step) : Math.Max(0, gain - step);
        var track = gain == 0 ? requested : current;
        gain = Math.Min(sceneGain, gain);
        return track;
    }

    internal static (float Start, float End) Loop(int track) => track switch
    {
        0xc0 => (0.25f, 134.4191f),
        0xc1 => (0.5f, 148.6033f),
        0xc2 => (0f, 147.768f),
        0xc3 => (13.7488f, 137.7062f),
        0xc5 => (10.499f, 87.766f),
        0xc6 => (0.25f, 83.9558f),
        0xc7 => (26.6751f, 176.9164f),
        0xc8 => (0.25f, 122.3294f),
        0xcb => (0f, 40.7882f),
        _ => (0f, float.PositiveInfinity)
    };
}
