// Code authored by Dean Edis (DeanTheCoder).
// Anyone is free to copy, modify, use, compile, or distribute this software,
// either in source code form or as a compiled binary, for any purpose.
// If you modify the code, please retain this copyright header.
// THE SOFTWARE IS PROVIDED AS IS, WITHOUT WARRANTY OF ANY KIND.

using System;
using System.Linq;

namespace G33kShell.Desktop.Console.Screensavers.GoldenAxe;

/// <summary>
/// Runs the night-time rest and thief chase between main areas.
/// </summary>
/// <remarks>
/// Uses the recorded camp placements and preserves resources for the following area.
/// </remarks>
internal sealed class CampRound
{
    internal const int TimeLimit = 1050;
    internal const int ExitRoutingTicks = 90;
    internal const int ClearHoldTicks = 150;
    private readonly Game m_game;
    private readonly ArcadeData m_data;
    private readonly int m_bedsidePotions;
    private readonly (double X, double Z) m_frogOrigin;
    private int m_frogExitDirection;
    private (int Tick, double X, double Z, double Ground)? m_frogTakeoff;
    private int m_wakeTick;
    private int? m_clearedAt;
    public int Ticks { get; private set; }
    public bool TimeExpired => Ticks >= TimeLimit;
    public int DepthOffset { get; }
    public bool Complete { get; private set; }

    public CampRound(Game game, ArcadeData data, int bedsidePotions)
    {
        m_game = game;
        m_data = data;
        m_bedsidePotions = bedsidePotions;
        var hero = game.Hero;
        game.Actors.RemoveAll(a => a != hero);
        hero.Mount = hero.Victim = hero.HeldBy = null;
        hero.Vx = hero.Vy = 0;
        hero.Invulnerable = 0;
        hero.Facing = 1;
        var spot = data.CampSpawns.First(s => s.Routine == 0x2b0ae);
        hero.X = spot.X;
        // Keep the camp group above the HUD within the captured camera bounds.
        hero.Z = game.FindFloor(hero.X, spot.Z - 24, keepVisible: true);
        DepthOffset = (int)hero.Z - spot.Z;
        hero.Y = game.Ground(hero.X, hero.Z);
        // Each camp has a different back edge. Keep the frog on the same floor as the sleeper.
        var back = hero.Z;
        while (back >= 3976 && game.Ground(hero.X, back - 8) == hero.Y)
            back -= 8;
        m_frogOrigin = (hero.X - 76, back + 10);
        hero.SetState(FighterState.Sleeping);
        hero.Animation.HoldFrame(game.Character.SleepFrame);
        var fireX = hero.X + 24;
        var fire = game.Add(ActorKind.Campfire, Moves.Thief, 0x45, 1, fireX, game.FindFloor(fireX, hero.Z + 2));
        fire.Animation.Play(0x18aa6);
        for (var i = 0; i < bedsidePotions; i++)
        {
            var jar = game.Add(ActorKind.CampPotion, Moves.Thief, 0x4a, 1, hero.X - 28 + (i - (bedsidePotions - 1) / 2.0) * 12, hero.Z + 4);
            jar.Animation.Play(0x1870a);
        }
    }

    public (int Frame, double X, double Z, double Ground, double Height, bool Flip)? FrogPose()
    {
        if (m_frogTakeoff is not { } start)
            return PatrolPose();

        const int hopTicks = 20, pauseTicks = 3, stride = 48;
        var age = Ticks - start.Tick;
        var phase = Math.Min(age % (hopTicks + pauseTicks) / (double)hopTicks, 1);
        var x = start.X + m_frogExitDirection * stride * (age / (hopTicks + pauseTicks) + phase);
        var screenX = m_game.ProjectView(x, start.Z, 0).X;
        if (screenX < -20 || screenX > ArcadeData.Width + 20)
            return null;
        return (HopFrame(phase), x, start.Z, start.Ground, 52 * phase * (1 - phase), m_frogExitDirection < 0);
    }

    private (int Frame, double X, double Z, double Ground, double Height, bool Flip) PatrolPose()
    {
        // Three hops across the clearing, then retrace them, pausing on each landing.
        ReadOnlySpan<int> stops = [0, 38, 94, 157, 94, 38, 0];
        ReadOnlySpan<int> depths = [0, 4, 1, 7, 1, 4, 0];
        ReadOnlySpan<int> landingTicks = [0, 78, 135, 231, 315, 376, 479];
        var tick = Ticks % landingTicks[^1];
        var hop = 0;
        while (tick >= landingTicks[hop + 1])
            hop++;
        const int flightTicks = 28;
        var t = Math.Max(0, tick - landingTicks[hop + 1] + flightTicks) / (double)flightTicks;
        var dx = stops[hop + 1] - stops[hop];
        var x = m_frogOrigin.X + stops[hop] + dx * t;
        var z = m_frogOrigin.Z + depths[hop] + (depths[hop + 1] - depths[hop]) * t;
        var height = 4 * t * (1 - t) * (8 + Math.Abs(dx) / 8.0);
        return (HopFrame(t), x, z, m_game.Ground(x, z), height, dx < 0);
    }

    internal static int HopFrame(double phase) =>
        phase is <= 0 or >= 1 ? 588 : phase < 0.32 ? 589 : phase < 0.69 ? 590 : 591;

    private void UpdateFrog()
    {
        var hero = m_game.Hero;
        if (m_frogTakeoff.HasValue || hero.State == FighterState.Sleeping)
            return;
        var frog = PatrolPose();
        if (m_frogExitDirection == 0)
        {
            var dx = hero.X - frog.X;
            var dz = hero.Z - frog.Z;
            if (dx * dx + dz * dz > 44 * 44)
                return;
            var screenX = m_game.ProjectView(frog.X, frog.Z, 0).X;
            m_frogExitDirection = screenX < ArcadeData.Width / 2 ? -1 : 1;
        }
        // Finish an airborne hop before turning towards the exit.
        if (frog.Height == 0)
            m_frogTakeoff = (Ticks, frog.X, frog.Z, frog.Ground);
    }

    public void BeforeTick()
    {
        Ticks++;
        var hero = m_game.Hero;
        if (Ticks == 150)
        {
            foreach (var spawn in m_data.CampSpawns.Where(s => s.Routine is 0x17c7c or 0x17d00 or 0x17d24))
                m_game.Spawn(spawn);
        }
        if (hero.State == FighterState.Sleeping && m_wakeTick == 0 &&
            (m_bedsidePotions > 0
                ? m_game.Actors.Count(a => a.Kind == ActorKind.CampPotion && !a.IsGone) < m_bedsidePotions
                : m_game.Actors.Any(a => a.Kind == ActorKind.Thief && Math.Abs(a.X - hero.X) < 40 && Math.Abs(a.Z - hero.Z) < 12)))
            m_wakeTick = Ticks + 20;
        // Wake shortly after the theft, or when a thief approaches an empty-handed hero.
        // Keep a deadline in case terrain prevents the thieves from reaching camp.
        if (hero.State == FighterState.Sleeping && (m_wakeTick > 0 && Ticks >= m_wakeTick || Ticks >= 450))
            hero.SetState(FighterState.GettingUp, hero.Moves.GetUp);
    }

    public void AfterTick()
    {
        UpdateFrog();
        if (m_clearedAt == null && Ticks > 400 && !m_game.Actors.Any(a => a.Kind == ActorKind.Thief && !a.IsGone) &&
            (Ticks >= 1300 || !m_game.Actors.Any(a => !a.IsGone && a.Kind is ActorKind.Potion or ActorKind.CampPotion or ActorKind.Food)))
            m_clearedAt = Ticks;

        Complete = Ticks - m_clearedAt >= ClearHoldTicks;
    }
}
