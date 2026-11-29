// Code authored by Dean Edis (DeanTheCoder).
// Anyone is free to copy, modify, use, compile, or distribute this software,
// either in source code form or as a compiled binary, for any purpose.
// If you modify the code, please retain this copyright header.
// THE SOFTWARE IS PROVIDED AS IS, WITHOUT WARRANTY OF ANY KIND.

using System;
using DTC.Core;

namespace G33kShell.Desktop.Console.Screensavers.GoldenAxe;

internal sealed class PauseScreen
{
    private const int Stride = 32;
    private int m_direction;
    private double m_perchX, m_depth, m_ground, m_hops;
    private Game m_scene;

    public bool Paused { get; private set; }

    public void Toggle(Game game, bool onMap)
    {
        Paused = !Paused;
        if (!Paused || m_hops > 0 && m_scene == game)
            return;
        m_scene = null;
        m_hops = 0;
        if (onMap || game.Camp?.FrogPose() != null)
            return;

        // Try the side away from the hero first. Both hops need level, visible ground.
        var hero = game.Hero;
        var preferred = game.ProjectView(hero.X, hero.Z, hero.Y).X < ArcadeData.Width / 2 ? -1 : 1;
        foreach (var direction in new[] { preferred, -preferred })
        {
            var edge = 4096 - game.ViewCamera.X - 8 + (direction > 0 ? -12 : ArcadeData.Width + 12);
            for (var z = 4096; z <= 4400; z += 4)
            {
                var floor = game.Ground(edge + direction * 16, z);
                if (floor is <= 3840 or >= 5248 || game.ProjectView(edge, z, floor).Y is < 132 or > 194)
                    continue;
                var distance = 16;
                while (distance <= Stride * 2 && game.Ground(edge + direction * distance, z) == floor)
                    distance += 4;
                if (distance <= Stride * 2)
                    continue;
                m_scene = game;
                (m_direction, m_perchX, m_depth, m_ground) = (direction, edge + direction * Stride * 2, z, floor);
                return;
            }
        }
    }

    public void Draw(PixelScreenData screen, ArcadeRenderer renderer, Game game, double elapsed, Rgb ink = null)
    {
        if (m_scene != game)
            m_scene = null;
        if (m_scene != null)
        {
            m_hops = Math.Clamp(m_hops + (Paused ? 1 : -1) * Math.Clamp(elapsed, 0, 0.1) * 2.5, 0, 2);
            var phase = m_hops % 1;
            var perch = game.ProjectView(m_perchX, m_depth, m_ground);
            var edge = m_direction > 0 ? -12 : ArcadeData.Width + 12;
            var x = edge + (perch.X - edge) * m_hops / 2;
            var height = 48 * phase * (1 - phase);
            renderer.Sprite(screen, CampRound.HopFrame(Paused ? phase : 1 - phase), 0x6d,
                x, perch.Y - height, Paused ? m_direction < 0 : m_direction > 0);
            if (!Paused && m_hops == 0)
                m_scene = null;
        }
        if (Paused)
            renderer.DrawPauseLabel(screen, ink);
    }
}
