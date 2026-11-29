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
using System.Collections.Generic;
using System.IO;
using Raylib_cs;

namespace G33kShell.Desktop.Console.Screensavers.GoldenAxe;

/// <summary>
/// Streams one arcade music track and mixes short, independently triggered effects.
/// </summary>
internal sealed class ArcadeAudio : IDisposable
{
    internal const float EffectVolume = 0.8f;
    private readonly Dictionary<ArcadeSound, Sound> m_effects = [];
    private readonly object m_lock = new();
    private Music m_music;
    private int m_track;
    private float m_gain;
    private bool m_closed;
    private bool m_resumeMusic;
    private readonly List<Sound> m_pausedSounds = [];

    private ArcadeAudio() { }

    public static ArcadeAudio TryOpen()
    {
        try
        {
            Raylib.InitAudioDevice();
            return Raylib.IsAudioDeviceReady() ? new ArcadeAudio() : null;
        }
        catch (Exception ex) when (ex is DllNotFoundException or BadImageFormatException)
        {
            System.Diagnostics.Trace.TraceWarning($"Golden Axe audio unavailable: {ex.Message}");
            return null;
        }
    }

    private static string Clip(int command) => Path.Combine(ArcadeData.AssetDirectory, "audio", $"s{command:x2}.mp3");

    public void Play(ArcadeSound command, float pan)
    {
        lock (m_lock)
        {
            if (m_closed)
                return;
            if (!m_effects.TryGetValue(command, out var sound))
            {
                sound = Raylib.LoadSound(Clip((int)command));
                m_effects.Add(command, sound);
                if (Raylib.IsSoundValid(sound))
                    Raylib.SetSoundVolume(sound, EffectVolume);
            }
            if (Raylib.IsSoundValid(sound))
            {
                // Raylib 5.5 takes the left-channel weight. Our pan increases to screen right.
                Raylib.SetSoundPan(sound, 1 - pan);
                Raylib.PlaySound(sound);
            }
        }
    }

    public void Update(int requested, double elapsed, float sceneGain)
    {
        lock (m_lock)
        {
            if (m_closed)
                return;
            var next = ArcadeMusic.Advance(m_track, requested, elapsed, sceneGain, ref m_gain);
            if (next != m_track)
            {
                if (Raylib.IsMusicValid(m_music))
                    Raylib.UnloadMusicStream(m_music);
                m_music = default;
                m_track = next;
                if (next != 0)
                {
                    m_music = Raylib.LoadMusicStream(Clip(next));
                    if (Raylib.IsMusicValid(m_music))
                    {
                        m_music.Looping = false;
                        Raylib.SetMusicVolume(m_music, 0);
                        Raylib.PlayMusicStream(m_music);
                    }
                }
            }
            if (!Raylib.IsMusicValid(m_music))
                return;
            Raylib.SetMusicVolume(m_music, ArcadeMusic.Volume * m_gain);
            Raylib.UpdateMusicStream(m_music);
            // Return to the recorded loop after the intro. Ending and game-over play once.
            var (start, end) = ArcadeMusic.Loop(m_track);
            if (Raylib.GetMusicTimePlayed(m_music) >= end)
                Raylib.SeekMusicStream(m_music, start);
        }
    }

    public void SetPaused(bool paused)
    {
        lock (m_lock)
        {
            if (m_closed)
                return;
            if (paused)
            {
                m_resumeMusic = Raylib.IsMusicValid(m_music) && Raylib.IsMusicStreamPlaying(m_music);
                if (m_resumeMusic)
                    Raylib.PauseMusicStream(m_music);
                foreach (var sound in m_effects.Values)
                {
                    if (!Raylib.IsSoundValid(sound) || !Raylib.IsSoundPlaying(sound))
                        continue;
                    Raylib.PauseSound(sound);
                    m_pausedSounds.Add(sound);
                }
            }
            else
            {
                if (m_resumeMusic)
                    Raylib.ResumeMusicStream(m_music);
                foreach (var sound in m_pausedSounds)
                    Raylib.ResumeSound(sound);
                m_pausedSounds.Clear();
            }
        }
    }

    public void Dispose()
    {
        lock (m_lock)
        {
            if (m_closed)
                return;
            m_closed = true;
            if (Raylib.IsMusicValid(m_music))
                Raylib.UnloadMusicStream(m_music);
            foreach (var sound in m_effects.Values)
                if (Raylib.IsSoundValid(sound))
                    Raylib.UnloadSound(sound);
            Raylib.CloseAudioDevice();
        }
    }
}
