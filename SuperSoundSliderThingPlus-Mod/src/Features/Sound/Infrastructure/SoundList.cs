// SoundList.cs - The list of heard sounds (1.0.3, [Sound list] Log Sounds): every different sound the ...

using System;
using System.Collections.Generic;
using System.IO;
using KydlCore.Common;
using SuperSoundSliderThingPlus.Bootstrap;
using SuperSoundSliderThingPlus.Configuration;
using SuperSoundSliderThingPlus.Core;
using SuperSoundSliderThingPlus.Features.Sound.Domain;

namespace SuperSoundSliderThingPlus.Features.Sound.Infrastructure;

/// <summary>
///     The list of heard sounds (1.0.3, [Sound list] Log Sounds): every different sound the mod sees playing is written
///     ONCE to the BepInEx console / log and appended to BepInEx\cache\SuperSoundSliderThingPlus\sounds-heard.txt as
///     "kind: name" (kinds: sound, music, ambient). The names already in the file are read first, so a restart adds
///     only new ones. Main thread only; a file that cannot be written is reported once and the list goes on in memory.
/// </summary>
internal static class SoundList
{
    private const double LogSeconds = 2d;

    internal const string FileName = "sounds-heard.txt",
        KindSound = "sound",
        KindMusic = "music",
        KindAmbient = "ambient";

    internal const int MaxEntries = 5000;
    private static readonly HashSet<string> Seen = new(StringComparer.Ordinal);
    private static bool _loaded;
    private static bool _fileFailed;
    private static string _path;

    /// <summary>How many different sounds are in the list (memory).</summary>
    internal static int Count => Seen.Count;

    /// <summary>Is the list being written now? Callers check this before building anything.</summary>
    internal static bool On => ModSettings.LogSoundsOn;

    /// <summary>
    ///     The list's line for a sound: "kind: name - English name" (the name as the game writes it, without "(Clone)",
    ///     then its English name).
    /// </summary>
    internal static string LineOf(string kind, string name)
    {
        string clean = CleanName(name);
        string english = SoundEnglish.Of(CustomSoundRules.Normalise(clean));
        string line = kind + ": " + clean +
                      (english.Length > 0 && !english.Equals(clean, StringComparison.OrdinalIgnoreCase)
                          ? " - " + english
                          : string.Empty);
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SoundList.LineOf:32", LogSeconds,
                    $"SoundList.LineOf: returns {line} (line 32) - inputs (kind={kind}, name={name})");
            }

            return line;
        }
    }

    /// <summary>
    ///     Expected outcome: true when the sound is new to the list (it was written to the console and the file); false
    ///     for a known sound, an empty name, a full list or while the list is off.
    /// </summary>
    internal static bool Add(string kind, string name)
    {
        if (!On || string.IsNullOrEmpty(name))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SoundList.Add:36", LogSeconds,
                    $"SoundList.Add: returns false (line 36) - inputs (kind={kind}, name={name})");
            }

            return false;
        }

        string line = LineOf(kind, name);
        if (!_loaded)
        {
            Load();
        }

        if (Seen.Count >= MaxEntries || !Seen.Add(line))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SoundList.Add:39", LogSeconds,
                    $"SoundList.Add: returns false (line 39) - inputs (kind={kind}, name={name})");
            }

            return false;
        }

        ModLog.Info("Sound list: " + line);
        Append(line);
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SoundList.Add:42", LogSeconds,
                    $"SoundList.Add: returns true (line 42) - inputs (kind={kind}, name={name})");
            }

            return true;
        }
    }

    /// <summary>Is the sound in the list (memory)?</summary>
    internal static bool Has(string kind, string name)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SoundList.Has(kind={kind}, name={name}): {Seen.Count} sound(s) known");
        }

        return Seen.Contains(LineOf(kind, name));
    }

    /// <summary>Is the line in the file (tests)? Reads the file fresh.</summary>
    internal static bool FileHas(string kind, string name)
    {
        string path = Path();
        bool has = File.Exists(path) && Array.IndexOf(File.ReadAllLines(path), LineOf(kind, name)) >= 0;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SoundList.FileHas(kind={kind}, name={name}): {has}");
        }

        return has;
    }

    /// <summary>Deletes the file and forgets the memory (tests start from an empty list).</summary>
    internal static bool Restart()
    {
        string path = Path();
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        bool clean = Reset() && !File.Exists(path);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SoundList.Restart(): file {path} deleted, clean={clean}");
        }

        return clean;
    }

    /// <summary>Forgets the memory (tests); the file stays.</summary>
    internal static bool Reset()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SoundList.Reset(): forgetting {Seen.Count} sound(s)");
        }

        Seen.Clear();
        _loaded = false;
        _fileFailed = false;
        {
            bool reset = Seen.Count == 0;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"SoundList.Reset: returns {reset} (line 52)");
            }

            return reset;
        }
    }

    private static string CleanName(string name)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SoundList.CleanName", LogSeconds, $"SoundList.CleanName(name={name})");
        }

        {
            string cleanName = (name ?? string.Empty).Replace("(Clone)", string.Empty).Replace("(clone)", string.Empty)
                .Trim();
            if (RuleLog.IsOn())
            {
                ModLog.Every("SoundList.CleanName:58", LogSeconds,
                    $"SoundList.CleanName: returns {cleanName} (line 58)");
            }

            return cleanName;
        }
    }

    private static string Path()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SoundList.Path", LogSeconds, $"SoundList.Path(): cached={_path != null}");
        }

        if (_path == null)
        {
            _path = ModCache.File(Plugin.ModName, FileName);
        }

        {
            string pathResult = _path;
            if (RuleLog.IsOn())
            {
                ModLog.Every("SoundList.Path:65", LogSeconds, $"SoundList.Path: returns {pathResult} (line 65)");
            }

            return pathResult;
        }
    }

    private static void Load()
    {
        _loaded = true;
        try
        {
            ReadSeen();
            ModLog.Verbose("SoundList: " + Seen.Count + " sound(s) read from " + FileName);
        }
        catch (IOException ex)
        {
            _fileFailed = true;
            ModLog.Warn("SoundList: reading " + FileName + " failed - " + ex.GetType().FullName + ": " + ex.Message +
                        " (the list goes on in the console only)");
        }
        catch (UnauthorizedAccessException ex)
        {
            _fileFailed = true;
            ModLog.Warn("SoundList: reading " + FileName + " failed - " + ex.GetType().FullName + ": " + ex.Message +
                        " (the list goes on in the console only)");
        }
    }

    /// <summary>Reads the sound names of the list file (if there is one) into the seen set.</summary>
    private static void ReadSeen()
    {
        string[] lines = File.Exists(Path()) ? File.ReadAllLines(Path()) : new string[0];
        foreach (string line in lines)
        {
            if (line.Length > 0)
            {
                Seen.Add(line.Trim());
            }
        }

        ModLog.Verbose($"SoundList.ReadSeen: {lines.Length} line(s) read");
    }

    private static void Append(string line)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("SoundList.Append", LogSeconds, $"SoundList.Append(line={line})");
        }

        if (_fileFailed)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("SoundList.Append:92", LogSeconds,
                    $"SoundList.Append: returns (line 92) - inputs (line={line})");
            }

            return;
        }

        try
        {
            File.AppendAllText(Path(), line + Environment.NewLine);
        }
        catch (IOException ex)
        {
            _fileFailed = true;
            ModLog.Warn("SoundList: writing " + FileName + " failed - " + ex.GetType().FullName + ": " + ex.Message +
                        " (the list goes on in the console only)");
        }
        catch (UnauthorizedAccessException ex)
        {
            _fileFailed = true;
            ModLog.Warn("SoundList: writing " + FileName + " failed - " + ex.GetType().FullName + ": " + ex.Message +
                        " (the list goes on in the console only)");
        }
    }
}
