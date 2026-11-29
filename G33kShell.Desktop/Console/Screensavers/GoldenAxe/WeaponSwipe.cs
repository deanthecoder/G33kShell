// Code authored by Dean Edis (DeanTheCoder).
// Anyone is free to copy, modify, use, compile, or distribute this software,
// either in source code form or as a compiled binary, for any purpose.
//
// If you modify the code, please retain this copyright header,
// and consider contributing back to the repository or letting us know
// about your modifications. Your contributions are valued!
//
// THE SOFTWARE IS PROVIDED AS IS, WITHOUT WARRANTY OF ANY KIND.

namespace G33kShell.Desktop.Console.Screensavers.GoldenAxe;

/// <summary>
/// Selects the arcade's weapon trail for the current attack pose.
/// </summary>
internal static class WeaponSwipe
{
    public const int SilverPalette = 0x16;
    public const int GoldPalette = 0x17;

    public static (int Frame, int Palette, int Dx, int Dy, bool Flip)? Sample(Fighter actor)
    {
        if (actor.Mount != null ||
            actor.State is not (FighterState.Attacking or FighterState.Jumping))
            return null;

        var animation = actor.Animation;
        if (actor.Kind != ActorKind.Hero)
        {
            var pose = animation.Current;
            if (!actor.IsEnemy || pose.EnemySwipe is not { } swipe)
                return null;
            // Set-6 routine 0xbebe attaches to the displayed body pose, then mirrors the local X offset.
            int bank = actor.Kind switch
            {
                ActorKind.Heninger => 0x20,
                ActorKind.Longmoan => 0x7e,
                ActorKind.Amazon => 0x67,
                ActorKind.Skeleton => 0x75,
                ActorKind.Knight => 0x89,
                _ => actor.Palette // Bad Brothers and Death Adder use their own bank.
            };
            return (swipe.Frame, bank, (pose.Dx + swipe.Dx) * actor.Facing, pose.Dy + swipe.Dy,
                swipe.Flip ^ (actor.Facing < 0));
        }
        // Offsets are from the actor's origin, including the body pose offset.
        // Back attacks reverse the hero's facing before playing their mirrored poses.
        var (frame, dx, dy) = (animation.Address, animation.Index) switch
        {
            // Ax
            (0xe13a, 3 or 4) => (73, 21, -42),
            (0xe13a, 5) => (74, 33, -32),
            (0xe13a, 6) when actor.Connected => (75, 4, -31),
            (0xe25e, 2) => (76, 20, -31),
            (0xe25e, 3 or 4) => (77, 41, -35),
            (0xe25e, 5) => (78, 32, -74),
            (0xe25e, 6) => (79, -5, -66),
            (0xe38c, 1) => (80, -34, -47),
            (0xe38c, 2) => (81, -32, -28),
            (0xe38c, 3) => (82, -6, -24),
            (0xe38c, 4 or 5) => (83, 31, -31),
            (0xe38c, 6) => (84, 27, -71),
            (0xe38c, 7) => (85, -6, -68),
            (0xe4d6, 1) => (86, 12, -53),
            (0xe4d6, 2) => (87, -13, -57),
            (0xe4d6, 3) => (88, 22, -60),
            (0xe4d6, 4) => (89, 28, -64),
            (0xe4d6, 5) => (90, 10, -65),
            (0xe4d6, 6 or 7) => (91, 43, -42),

            // Tyris
            (0x11a3e, 3) => (367, 14, -42),
            (0x11a3e, 4 or 5) => (368, 25, -24),
            (0x11a3e, 6) when actor.Connected => (369, -1, -24),
            (0x11b62, 2) => (370, 2, -27),
            (0x11b62, 3 or 4) => (371, 32, -29),
            (0x11b62, 5) => (372, 23, -60),
            (0x11da0, 2) => (373, -8, -53),
            (0x11da0, 3) => (374, 19, -57),
            (0x11da0, 4) => (375, 27, -59),
            (0x11da0, 5) => (376, 15, -62),
            (0x11da0, 6 or 7) => (377, 45, -39),

            (0xe5e0 or 0x11eaa, 1) => (92, -9, -50),
            (0xe5e0 or 0x11eaa, 2) => (93, 31, -9),

            // Gilius
            (0x151fc, 2) => (950, -12, -28),
            (0x151fc, 3 or 4) => (951, 30, -14),
            (0x151fc, 5) when actor.Connected => (952, 4, 1),
            (0x15300, 1) => (953, -21, -11),
            (0x15300, 2) => (954, 22, -10),
            (0x15300, 3 or 4) => (955, 41, -20),
            (0x15300, 5) => (956, 7, -36),
            (0x1542e, 3) => (948, 0, -50),
            (0x1542e, 4 or 5) => (949, 31, -44),
            (0x1568c, 0 or 3) => (958, 37, 8),
            (0x1568c, 2) => (957, -6, -34),
            _ => default
        };
        if (frame == 0)
            return null;

        var palette = frame is >= 948 and <= 958 ? GoldPalette : SilverPalette;
        var flip = (animation.Current.Flags & 1) != 0 ^ actor.Facing < 0;
        return (frame, palette, dx * actor.Facing, dy, flip);
    }
}
