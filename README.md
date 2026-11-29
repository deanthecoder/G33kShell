[![Twitter Follow](https://img.shields.io/twitter/follow/deanthecoder?style=social)](https://twitter.com/deanthecoder)

# G33kShell
Boot into a CRT desktop with a BIOS memory check, glowing phosphor text and a shell you can actually use. When you step away, your terminal can turn into an aquarium, teach itself Pong or play through Golden Axe.

![G33kShell Screenshot](img/BIOS1.png)
![G33kShell Screenshot](img/BIOS2.png)
![G33kShell Screenshot](img/Login.png)

[Download G33kShell for Windows or macOS](https://github.com/deanthecoder/G33kShell/releases)

## At the prompt

- Find a file with `find`, search its contents with `grep` and open its folder with `reveal`. Numbered results let you type `cat $4` to read the fourth file without retyping its path.
- Pull a command back from history, copy its output with `clip`, or type `man <command>` for help right in the terminal.
- Switch between amber plasma, green phosphor and monochrome DOS skins. The shell remembers your skin, screensaver and working directory between sessions.

## Golden Axe

Choose Ax Battler, Tyris Flare or Gilius Thunderhead and fight your way to Death Adder. Ride a fire-breathing dragon, chase potion thieves and cast each hero’s signature magic. The original arcade artwork sits alongside drifting feathers, smoke and firelight. Keep an eye on the back of the clearing when the party stops for the night.

[Play the full standalone Golden Axe game for Windows and Mac](https://github.com/deanthecoder/GoldenAxe).

![A frog hops behind the sleeping dwarf as thieves enter camp](img/golden-axe-camp-frog.gif)

| At the prompt | What happens |
| --- | --- |
| `screensaver goldenaxe_color` | Watch the heroes play in colour. |
| `screensaver goldenaxe_play_color_sfx` | Take control with arcade music and sound effects. |

Leave off `_color` to use your terminal’s monochrome palette. Sound is off by default. In play mode, use the **arrow keys** to move, **Ctrl** to attack, **Space** to jump and **Tab** for magic. **P** pauses or resumes. Double-tap left or right to run. **Escape** backs out of hero selection to the title. During play it returns to the shell.

## Screensavers

Type `screensaver -l` to browse, then `screensaver <name>` to try one. Use `screensaver random` for a rotation. In the AI games, add `_train` to watch them learn. They keep their trained weights between sessions.

| Screensaver | Description |
| --- | --- |
| `aquarium` | Amber pixel aquarium with schooling fish, swaying weed, feeding and fading habitat changes. |
| `asciiroids` | AI Asteroids in ASCII. Add `_train` to teach it. |
| `badapple` | Mono pixel-art silhouette animation in the Bad Apple style. |
| `boids` | Flocking boids orbit a wandering sphere. |
| `bounce` | Breakout-style brick field with ricocheting faces. |
| `clock` | Big retro clock for the night shift. |
| `conway` | Conway's Game of Life, always plotting. |
| `crystal` | Growing crystal shard in chunky pixels. |
| `cube` | Spinning 3D wireframe cube. |
| `defrag` | Disk defrag blocks click into place. |
| `donut` | The classic spinning ASCII torus. |
| `earth` | Rotating ASCII Earth, tiny and proud. |
| `fire` | Flickering fire buffer, CRT cozy. |
| `fluid` | Low-res fluid sim, surprisingly hypnotic. |
| `goldenaxe` | Watch Ax, Tyris or Gilius fight through the arcade campaign, or pick up the controls yourself. |
| `heist` | Your last screen gets stolen, then returned. |
| `lemmings` | Tiny lemmings on an endless march. |
| `mandelbrot` | Mandelbrot zooms in chunky characters. |
| `matrix` | Matrix-style code rain. |
| `neo` | Matrix corridor with glowing trails. |
| `pipes` | Chunky monochrome 3D pipes grow through a shaded pixel grid. |
| `plasma` | Old-school plasma waves. |
| `pong` | AI pong duel. Add `_train` to coach it. |
| `quiverbloom` | A luminous parametric creature blooms and quivers in monochrome. |
| `sand` | Sand pours over your last screen and settles. |
| `science` | A roaming glass lens refracts a snapshot of your terminal. |
| `scroller` | Retro text scroller for demo vibes. |
| `snake` | AI snake that learns. Add `_train`. |
| `stars` | Warp-speed starfield. |
| `swirl` | Hypnotic swirl patterns. |
| `tbibm` | The British IBM tribute with Friday-night swagger. |
| `terminator` | Pixelated Terminator portrait. |
| `tiefighter` | 3D Tie Fighter flyby. |
| `tron` | Light-cycle trails with a tracking camera. |
| `tunnel` | Endless ASCII tunnel run. |
| `twister` | Column twist effect. |
| `willy` | Miner Willy marches across the screen. |
| `worms` | Glowing worms wriggle across the grid. |
| `xenon` | Xenon 2 shopkeeper cameo. |

## Credits and license

Thanks to **atomic14** for the Golden Axe extraction and documentation that made starting this native C# recreation much easier. Golden Axe and its original game data and artwork belong to Sega. [atomic14’s Golden Axe project](https://github.com/atomic14/golden-axe)

The aquarium uses Kenney’s CC0 Fish Pack. Quiverbloom was inspired by Vitaliy Kaurov’s visualization and equations shared by Daniel Sanchez. [Kenney Fish Pack](https://kenney.nl/assets/fish-pack) · [Wolfram Community visualization](https://community.wolfram.com/groups/-/m/t/3516580)

G33kShell source code © Dean Edis. [MIT License](LICENSE)
