// ExternalMusicRules.cs - Pure rules for the player's own music file (1.0.4): which files are accepted, where a name
// ...

using System;
using System.IO;
using SuperSoundSliderThingPlus.Core;

namespace SuperSoundSliderThingPlus.Features.Music.Domain;

/// <summary>
///     Pure rules for the player's own music file (1.0.4): which file types are accepted, where a name without a folder
///     is looked for. No Unity / Valheim types and no ModLog (guard test): every branch is unit-tested.
/// </summary>
internal static class ExternalMusicRules
{
    private const double LogSeconds = 2d;

    /// <summary>A bigger file is refused: the game would unpack all of it into memory.</summary>
    internal const long MaxBytes = 120L * 1024 * 1024;

    /// <summary>The file types the game's audio loader reads on every system (.mp3 on Windows too).</summary>
    internal static readonly string[] Extensions = { ".wav", ".ogg", ".mp3" };

    /// <summary>Expected outcome: true for a path that ends in .wav, .ogg or .mp3 (case does not matter).</summary>
    internal static bool IsSupported(string path)
    {
        bool supported = false;
        string extension = !IsPath(path) ? string.Empty : Path.GetExtension(path.Trim());
        foreach (string known in Extensions)
        {
            supported |= string.Equals(extension, known, StringComparison.OrdinalIgnoreCase);
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("ExternalMusicRules.IsSupported", LogSeconds,
                $"ExternalMusicRules.IsSupported(path={path}): returns {supported}");
        }

        return supported;
    }

    /// <summary>
    ///     Expected outcome: the full path of the file to play, or null when nothing is written. A full path (with a
    ///     drive or a leading folder) is used as written; a bare name is looked for in <paramref name="musicFolder" />.
    /// </summary>
    internal static string ResolvePath(string written, string musicFolder)
    {
        string text = written == null ? string.Empty : written.Trim().Trim('"');
        string resolved = null;
        if (text.Length > 0)
        {
            resolved = !IsPath(text) || Path.IsPathRooted(text) || string.IsNullOrEmpty(musicFolder)
                ? text
                : Path.Combine(musicFolder, text);
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("ExternalMusicRules.ResolvePath", LogSeconds,
                $"ExternalMusicRules.ResolvePath(written={written}, musicFolder={musicFolder}): returns {resolved}");
        }

        return resolved;
    }

    /// <summary>Expected outcome: false for an empty text and for one with characters no path can have.</summary>
    private static bool IsPath(string text)
    {
        bool path = !string.IsNullOrWhiteSpace(text) && text.IndexOfAny(Path.GetInvalidPathChars()) < 0;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ExternalMusicRules.IsPath", LogSeconds,
                $"ExternalMusicRules.IsPath(text={text}): returns {path}");
        }

        return path;
    }
}
