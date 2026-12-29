using System.IO;
using System.Text.Json;
using Magnifier.App.Localization;
using Magnifier.Core;

namespace Magnifier.App;

// Developer trial profile for relay output timing. Kept apart from settings.json so a
// bad trial never damages the user's layout/theme settings.
internal sealed record PointerTimingProfile
{
    public const int CurrentSchemaVersion = 1;
    public int SchemaVersion { get; init; } = CurrentSchemaVersion;
    public long Revision { get; init; }
    public PointerTimingSettings Applied { get; init; } = PointerTimingSettings.Default;
    public PointerTimingSettings? Previous { get; init; }
    public PointerTimingSettings SlotA { get; init; } = PointerTimingSettings.Default;
    public PointerTimingSettings SlotB { get; init; } = PointerTimingSettings.Presets[1].Value;

    public static PointerTimingProfile Default { get; } = new();

    public bool IsValid() => SchemaVersion == CurrentSchemaVersion && Revision >= 0
        && Applied?.IsValid() == true && Previous?.IsValid() != false
        && SlotA?.IsValid() == true && SlotB?.IsValid() == true;
}

internal static class PointerTimingStore
{
    internal static string FilePath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Magnifier", "pointer-timing.json");

    // Error is null when the profile was read or absent; otherwise the baseline is used
    // and the damaged file stays untouched until the user explicitly applies a value.
    public static (PointerTimingProfile Profile, string? Error) Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return (PointerTimingProfile.Default, null);
            return ReadJson(File.ReadAllText(FilePath));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return (PointerTimingProfile.Default, string.Format(Loc.Instance["Timing_Error_ReadFailed_Format"], exception.Message));
        }
    }

    internal static (PointerTimingProfile Profile, string? Error) ReadJson(string json)
    {
        try
        {
            var profile = JsonSerializer.Deserialize<PointerTimingProfile>(json);
            if (profile is null) return (PointerTimingProfile.Default, Loc.Instance["Timing_Error_Empty"]);
            if (profile.SchemaVersion != PointerTimingProfile.CurrentSchemaVersion)
                return (PointerTimingProfile.Default, string.Format(Loc.Instance["Timing_Error_Version_Format"], profile.SchemaVersion));
            return profile.IsValid() ? (profile, null)
                : (PointerTimingProfile.Default, Loc.Instance["Timing_Error_Range"]);
        }
        catch (JsonException)
        {
            return (PointerTimingProfile.Default, Loc.Instance["Timing_Error_Damaged"]);
        }
    }

    public static bool Save(PointerTimingProfile profile)
    {
        if (!profile.IsValid()) return false;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            var temporary = FilePath + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(profile));
            File.Move(temporary, FilePath, true);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
