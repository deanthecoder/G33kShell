#!/usr/bin/env python3
# Code authored by Dean Edis (DeanTheCoder).
# Anyone is free to copy, modify, use, compile, or distribute this software,
# either in source code form or as a compiled binary, for any purpose.
#
# If you modify the code, please retain this copyright header,
# and consider contributing back to the repository or letting us know
# about your modifications. Your contributions are valued!
#
# THE SOFTWARE IS PROVIDED AS IS, WITHOUT WARRANTY OF ANY KIND.

"""Capture Golden Axe effect clips or full autoplay campaigns."""

import argparse
from collections import defaultdict
from functools import lru_cache
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import time
import wave


SCENES = ("title", "character-select", "enemy-pair", "turtle-surf", "forest-stamp", "village-stamp", "adder-defeat", "adder-entrance", "knight-door", "brothers-door", "bridge-barge", "castle-ending", "story-map1", "story-map2", "story-map3", "story-map4", "victory-map", "forest-opening", "shadows", "campfire", "camp-thieves", "dragon-fire", "magic", "landing-dust", "skeleton-dust",
          "weapon-swipes-ax", "weapon-swipes-tyris", "weapon-swipes-gilius", "weapon-swipes-enemies",
          "turtle-eye", "eagle-eye", "dragon-flame", "running-dust", "stone-bodies", "eagle-sunset", "eagle-clouds", "castle-camera", "potion-sparkles", "camera-follow", "ledge-camera", "dwarf-lightning", "villagers", "village-routing", "village-opening", "tyris-six", "tyris-seven", "tyris-eight", "tyris-dragon", "ax-one", "ax-two", "ax-three", "ax-four", "ax-five", "ax-six", "gilius-four", "gilius-one", "gilius-two", "gilius-three", "mounted-barge-chicken", "mounted-barge-blue", "mounted-barge-red", "hero-respawn", "autoplay-edge")
REPO = Path(__file__).resolve().parent.parent
TEST_PROJECT = REPO / "G33kShell.Desktop.Tests" / "G33kShell.Desktop.Tests.csproj"
CAPTURE_TEST = "G33kShell.Desktop.Tests.GoldenAxeCaptureTests.RenderClips"
CAMPAIGN_TEST = "G33kShell.Desktop.Tests.GoldenAxeCampaignCapture.Record"
HEROES = ("ax", "tyris", "gilius")


def encode(ffmpeg, source, destination, options):
    subprocess.run(
        [ffmpeg, "-hide_banner", "-loglevel", "error", "-nostdin",
         "-f", "rawvideo", "-pixel_format", "bgra", "-video_size", "320x224", "-framerate", "30",
         "-i", str(source), *options, str(destination)],
        check=True,
    )


def mix_campaign_audio(ffmpeg, timeline, destination):
    import numpy as np

    events = defaultdict(list)
    lines = timeline.read_text().splitlines()
    if not lines or not lines[-1].startswith("end "):
        raise ValueError("Campaign audio timeline is incomplete.")
    ticks = int(lines[-1].split()[1])
    for line in lines[:-1]:
        tick, kind, *values = line.split()
        events[int(tick)].append((kind, values))

    @lru_cache(maxsize=None)
    def clip(command):
        source = REPO / "G33kShell.Desktop/Assets/GoldenAxe/audio" / f"s{command:02x}.mp3"
        decoded = subprocess.check_output([ffmpeg, "-v", "error", "-nostdin", "-i", str(source),
                                           "-ar", "48000", "-ac", "1", "-f", "f32le", "pipe:1"])
        return np.frombuffer(decoded, dtype="<f4")

    # Each game tick owns exactly 800 samples at 48 kHz, including during maps and fades.
    active = {}
    track = position = loop_start = 0
    loop_end = -1
    gain = 0.0
    with wave.open(str(destination), "wb") as wav:
        wav.setparams((2, 2, 48000, 0, "NONE", "not compressed"))
        block = np.zeros((800, 2), dtype=np.float32)
        for tick in range(ticks):
            block.fill(0)
            for kind, values in events.pop(tick, ()):
                command = int(values[0])
                if kind == "s":
                    pan = float(values[2])
                    weights = np.array([1 - pan, pan], dtype=np.float32)
                    # Raylib's stereo pan curve, normalized to preserve the original centre volume.
                    gains = float(values[1]) * weights * (3 - weights * weights) / 1.375
                    active[command] = (0, gains)
                elif kind == "m":
                    if track != command:
                        track, position = command, 0
                    gain = float(values[1])
                    loop_start, loop_end = map(int, values[2:])
                else:
                    raise ValueError(f"Unknown audio event {kind}")
            if track:
                music = clip(track)
                end = min(loop_end, len(music)) if loop_end >= 0 else len(music)
                offset = 0
                while offset < len(block):
                    if position >= end:
                        if loop_end < 0 or loop_start >= end:
                            break
                        position = loop_start
                    count = min(len(block) - offset, end - position)
                    block[offset:offset + count] += music[position:position + count, None] * gain
                    position += count
                    offset += count
            for command, (start, gains) in list(active.items()):
                sound = clip(command)
                part = sound[start:start + len(block)]
                block[:len(part)] += part[:, None] * gains
                if start + len(part) == len(sound):
                    del active[command]
                else:
                    active[command] = (start + len(part), gains)
            wav.writeframesraw((np.clip(block, -1, 1) * 32767).astype("<i2").tobytes())
    return ticks / 60


def capture_campaigns(dotnet, ffmpeg, heroes, output):
    subprocess.run([dotnet, "build", str(TEST_PROJECT), "-c", "Release", "--verbosity", "quiet"], cwd=REPO, check=True)
    for hero in heroes:
        start = time.monotonic()
        print(f"Recording {hero}...", flush=True)
        with tempfile.TemporaryDirectory(prefix=f".capture-{hero}-", dir=output) as temporary:
            scratch = Path(temporary)
            env = {**os.environ, "G33K_GOLDEN_AXE_CAPTURE_DIR": str(scratch),
                   "G33K_CAPTURE_HERO": str(HEROES.index(hero)), "G33K_CAPTURE_FFMPEG": str(Path(ffmpeg).resolve())}
            subprocess.run([dotnet, "test", str(TEST_PROJECT), "-c", "Release", "--no-build",
                            "--filter", f"FullyQualifiedName={CAMPAIGN_TEST}"], cwd=REPO, env=env, check=True)
            wav = scratch / "audio.wav"
            duration = mix_campaign_audio(ffmpeg, scratch / "audio.txt", wav)
            movie = scratch / f"golden-axe-{hero}.mp4"
            subprocess.run([ffmpeg, "-v", "error", "-nostdin", "-i", str(scratch / "video.mp4"), "-i", str(wav),
                            "-map", "0:v:0", "-map", "1:a:0", "-c:v", "copy", "-c:a", "aac", "-b:a", "160k",
                            "-movflags", "+faststart", str(movie)], check=True)
            movie.replace(output / movie.name)
            elapsed = time.monotonic() - start
            print(f"{output / movie.name} ({duration:.1f}s of gameplay in {elapsed:.1f}s, {duration / elapsed:.1f}x)", flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True, help="Directory for the finished clips.")
    parser.add_argument("--scene", choices=SCENES, action="append", help="Capture one scene. Repeat to select several.")
    parser.add_argument("--gif", action="store_true", help="Also export smaller looping GIF previews.")
    parser.add_argument("--campaign", action="store_true", help="Record winning campaigns with music and effects for all three heroes.")
    parser.add_argument("--hero", choices=HEROES, action="append", help="Limit --campaign to this hero. Repeat to select several.")
    parser.add_argument("--ffmpeg", help="FFmpeg executable to use. Defaults to PATH, then an installed imageio-ffmpeg copy.")
    args = parser.parse_args()
    if args.campaign and (args.scene or args.gif):
        parser.error("--scene and --gif are for short clips. Use --hero to select campaigns.")
    if args.hero and not args.campaign:
        parser.error("--hero requires --campaign.")
    if args.campaign:
        try:
            import numpy
        except ImportError:
            parser.error("Campaign audio mixing requires NumPy. Install it with python -m pip install numpy.")
    dotnet = shutil.which("dotnet")
    ffmpeg = shutil.which(os.path.expanduser(args.ffmpeg or "ffmpeg"))
    if not ffmpeg and not args.ffmpeg:
        try:
            import imageio_ffmpeg
            ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()
        except (ImportError, RuntimeError):
            pass
    if not dotnet or not ffmpeg:
        parser.error("The .NET SDK and FFmpeg are required. Supply --ffmpeg, add FFmpeg to PATH, or install imageio-ffmpeg.")
    if subprocess.run([ffmpeg, "-version"], stdout=subprocess.DEVNULL).returncode:
        parser.error("FFmpeg failed to start. Use --ffmpeg to select a working executable.")

    scenes = list(dict.fromkeys(args.scene or SCENES))
    output = args.output.expanduser().resolve()
    output.mkdir(parents=True, exist_ok=True)
    if args.campaign:
        capture_campaigns(dotnet, ffmpeg, dict.fromkeys(args.hero or HEROES), output)
        return
    with tempfile.TemporaryDirectory(prefix=".capture-", dir=output) as temporary:
        scratch = Path(temporary)
        env = {
            **os.environ,
            "G33K_GOLDEN_AXE_CAPTURE_DIR": str(scratch),
            "G33K_GOLDEN_AXE_CAPTURE_SCENES": ",".join(scenes),
        }
        subprocess.run([dotnet, "test", str(TEST_PROJECT), "--filter", f"FullyQualifiedName={CAPTURE_TEST}"],
                       cwd=REPO, env=env, check=True)
        for scene in scenes:
            source = scratch / f"{scene}.bgra"
            if not source.is_file() or source.stat().st_size == 0 or source.stat().st_size % (320 * 224 * 4):
                parser.exit(1, f"No complete frames were captured for {scene}.\n")
            video = scratch / f"{scene}.mp4"
            encode(ffmpeg, source, video, [
                "-vf", "scale=1280:896:flags=neighbor", "-c:v", "libx264", "-crf", "16",
                "-maxrate", "10M", "-bufsize", "20M", "-pix_fmt", "yuv420p", "-movflags", "+faststart",
            ])
            video.replace(output / video.name)
            print(output / video.name)
            if args.gif:
                gif = scratch / f"{scene}.gif"
                encode(ffmpeg, source, gif, [
                    "-filter_complex_threads", "1", "-filter_complex",
                    "fps=15,scale=640:448:flags=neighbor,split[a][b];"
                    "[a]palettegen=stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=4",
                    "-loop", "0",
                ])
                gif.replace(output / gif.name)
                print(output / gif.name)


if __name__ == "__main__":
    try:
        main()
    except subprocess.CalledProcessError as error:
        raise SystemExit(error.returncode) from error
