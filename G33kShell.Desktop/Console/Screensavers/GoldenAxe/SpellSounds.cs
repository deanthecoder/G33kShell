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
/// Set-6 sound latch timings. The accepted cast starts three frames after the button press.
/// </summary>
internal static class SpellSounds
{
    private static readonly (int Tick, ArcadeSound Sound)[][] s_ax =
    [
        [(48, ArcadeSound.SmallQuake), (49, ArcadeSound.RockRise)], // 1 potion
        [(48, ArcadeSound.SmallQuake), (49, ArcadeSound.RockRise)], // 2 potions
        [(48, ArcadeSound.LargeQuake), (49, ArcadeSound.RockRise),
         (67, ArcadeSound.RockImpact), (71, ArcadeSound.RockRise),
         (111, ArcadeSound.RockImpact), (115, ArcadeSound.RockRise),
         (135, ArcadeSound.RockImpact), (137, ArcadeSound.RockRise),
         (157, ArcadeSound.RockImpact), (159, ArcadeSound.RockRise),
         (177, ArcadeSound.RockImpact), (181, ArcadeSound.RockRise)], // 3 potions
        [(48, ArcadeSound.LargeQuake), (49, ArcadeSound.RockRise),
         (155, ArcadeSound.RockImpact), (159, ArcadeSound.RockRise),
         (199, ArcadeSound.RockImpact), (203, ArcadeSound.RockRise)], // 4 potions
        [(48, ArcadeSound.LargeQuake), (49, ArcadeSound.RockImpact)], // 5 potions
        [(48, ArcadeSound.Eruption), (94, ArcadeSound.Fire)], // 6 potions
    ];

    private static readonly (int Tick, ArcadeSound Sound)[][] s_tyris =
    [
        [(48, ArcadeSound.SmallFire), (180, ArcadeSound.SmallFireEnd)], // 1 potion
        [(48, ArcadeSound.SmallFire), (180, ArcadeSound.SmallFireEnd)], // 2 potions
        [(48, ArcadeSound.SmallFire), (180, ArcadeSound.SmallFireEnd)], // 3 potions
        [(48, ArcadeSound.SmallFire), (180, ArcadeSound.SmallFireEnd)], // 4 potions
        [(48, ArcadeSound.FireBurst)], // 5 potions
        [(48, ArcadeSound.SweepingFire)], // 6 potions
        [(48, ArcadeSound.FirePillars)], // 7 potions
        [(48, ArcadeSound.Meteor), (51, ArcadeSound.Fire)], // 8 potions
        [(106, ArcadeSound.DragonStrike)], // 9 potions
    ];

    private static readonly (int Tick, ArcadeSound Sound)[][] s_gilius =
    [
        [(48, ArcadeSound.Thunder), (66, ArcadeSound.LightningStrike)], // 1 potion
        [(48, ArcadeSound.LightningStrike)], // 2 potions
        [(48, ArcadeSound.LightningStrike)], // 3 potions
        [(48, ArcadeSound.Thunder), (66, ArcadeSound.LightningStrike)], // 4 potions
    ];

    internal static (int Tick, ArcadeSound Sound)[] For(string hero, int potions) =>
        (hero switch { "ax" => s_ax, "tyris" => s_tyris, _ => s_gilius })[potions - 1];
}
