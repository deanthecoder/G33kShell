// Code authored by Dean Edis (DeanTheCoder).
// Anyone is free to copy, modify, use, compile, or distribute this software,
// for any purpose. The software is provided as is, without warranty of any kind.

using System;
using System.Linq;
using DTC.Core;

namespace G33kShell.Desktop.Console.Screensavers.GoldenAxe;

/// <summary>Turns the three arcade figures on the skull's outstretched hand.</summary>
internal sealed class HeroSelection
{
    private const int ConfirmHoldTicks = 45;
    private const int FadeTicks = 18;
    private readonly ArcadeTitleCard m_skull;
    private readonly ArcadeData m_data;
    private readonly byte[][] m_pens;
    private readonly int m_demoHero;
    private int m_target, m_previousDirection, m_age;
    private double m_position;
    private readonly Action<ArcadeSound, float> m_playSound;
    private int m_confirmTicks, m_fadeTicks;

    internal float Brightness => 1f - m_fadeTicks / (float)FadeTicks;
    internal int Hero => (m_target % 3 + 3) % 3;
    internal Rgb[] Palette => m_skull.Palette;

    internal static HeroSelection Load(ArcadeData data, int hero, bool demo, Action<ArcadeSound, float> playSound = null)
    {
        var skull = ArcadeTitleCard.Load("select.png", 256);
        return skull == null ? null : new HeroSelection(data, skull, Math.Clamp(hero, 0, 2), demo, playSound);
    }

    private HeroSelection(ArcadeData data, ArcadeTitleCard skull, int hero, bool demo, Action<ArcadeSound, float> playSound)
    {
        m_data = data;
        m_playSound = playSound;
        m_skull = skull;
        m_demoHero = demo ? hero : -1;
        m_target = demo ? (hero + 1) % 3 : hero;
        m_position = m_target;
        int count = skull.Pixels.Max() + 1;
        byte Pen(Rgb color)
        {
            int index = Array.IndexOf(Palette, color, 0, count);
            if (index >= 0)
                return (byte)index;
            Palette[count] = color;
            return checked((byte)count++);
        }
        m_pens = HeroDefinition.All.Select(h => data.SpriteColors[h.Palette]
            .Select(c => Pen(new Rgb((byte)(c >> 16), (byte)(c >> 8), (byte)c))).ToArray()).ToArray();
    }

    internal bool Tick(GameInput input, int requestedHero = -1)
    {
        m_age++;
        if (m_confirmTicks == 0)
        {
            var direction = input.X;
            if (m_demoHero >= 0 && m_age == 36)
                requestedHero = m_demoHero;
            if (requestedHero >= 0)
            {
                var delta = (requestedHero - Hero + 3) % 3;
                m_target += delta == 2 ? -1 : delta;
            }
            else if (direction != 0 && direction != m_previousDirection)
                m_target -= direction;
            m_previousDirection = direction;
            if (input.AdvanceDialogue || m_demoHero >= 0 && m_age >= 146)
            {
                // The set-6 sound latch receives these commands on consecutive frames.
                m_playSound?.Invoke(Hero == 0 ? ArcadeSound.SpellCharge : ArcadeSound.FireballImpact, 0.5f);
                m_confirmTicks = 1;
            }
        }
        else
        {
            if (m_confirmTicks == 1)
                m_playSound?.Invoke(Hero == 0 ? ArcadeSound.FireballImpact : ArcadeSound.SpellCharge, 0.5f);
            m_confirmTicks++;
        }
        // One 120-degree turn takes about sixty set-6 video ticks.
        m_position += Math.Clamp(m_target - m_position, -1.0 / 60, 1.0 / 60);
        if (Math.Abs(m_target - m_position) < 1e-7)
            m_position = m_target;
        if (m_confirmTicks > ConfirmHoldTicks + 1 && m_position == m_target && m_fadeTicks < FadeTicks)
            m_fadeTicks++;
        return m_fadeTicks == FadeTicks;
    }

    internal void Draw(PixelScreenData screen, Rgb[] palette)
    {
        m_skull.Draw(screen, palette, Brightness);
        Span<(double Depth, int Hero, double X)> figures = stackalloc (double, int, double)[3];
        for (int i = 0; i < figures.Length; i++)
        {
            double angle = (i - m_position) * Math.Tau / 3;
            // The set-6 anchors turn around the left hand. Ax's frame sits slightly farther left.
            figures[i] = (Math.Cos(angle), i, (i == 0 ? 80 : 85) + 31 * Math.Sin(angle));
        }
        figures.Sort();
        foreach (var (depth, hero, x) in figures)
        {
            var frame = m_data.Frames[450 + hero];
            double scale = 0.81 + 0.19 * depth;
            int width = (int)Math.Round(frame.Width * scale), height = (int)Math.Round(frame.Height * scale);
            int left = (int)Math.Round(x - (frame.Ox + frame.Width) * scale);
            int top = (int)Math.Round(175 + 19 * depth + frame.Oy * scale);
            // Fully opaque at the front of the orbit, 45% opaque at the back.
            double distance = (1 - depth) / 2;
            byte opacity = (byte)Math.Round(255 * (1 - 0.55 * distance));
            screen.BeginTranslucentSprite(opacity);
            for (int row = 0; row < height; row++)
            {
                int source = (frame.Y + row * frame.Height / height) * m_data.SpriteStride + frame.X + frame.Width - 1;
                for (int col = 0; col < width; col++)
                {
                    byte pen = m_data.SpritePens[source - col * frame.Width / width];
                    if (pen is > 0 and < 15)
                        screen.SetPixel(left + col, top + row, m_pens[hero][pen]);
                }
            }
            screen.EndTranslucentSprite();
        }
    }
}
