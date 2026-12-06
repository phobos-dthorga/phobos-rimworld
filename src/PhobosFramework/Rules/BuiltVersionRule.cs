using System.Reflection;

namespace Phobos.Framework.Rules;

/// <summary>
/// The version a mod's assembly was built as (Framework 0.509.0). Every project's assembly version is fixed at its first number
/// (<c>0.0.0.0</c> while a mod is below 1.0), so a new Framework version no longer changes the bytes of every mod built against it, and
/// an unchanged mod compiles byte for byte the same (Directory.Build.targets). The real version is in the informational version, which
/// this reads, then the file version; never <c>GetName().Version</c>, which holds only the first number. Game-free.
/// </summary>
public static class BuiltVersionRule
{
    /// <summary>The version <paramref name="assembly"/> was built as ("0.508.0"), or "?" when it carries none.</summary>
    public static string Of(Assembly assembly)
    {
        string? informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        string? file = assembly.GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version;
        return Choose(informational, file);
    }

    /// <summary>The informational version without any build metadata ("1.2.3+abc" gives "1.2.3"), else the file version without a
    /// trailing ".0" revision ("1.2.3.0" gives "1.2.3"), else "?".</summary>
    public static string Choose(string? informational, string? file)
    {
        if (!string.IsNullOrWhiteSpace(informational))
        {
            int plus = informational!.IndexOf('+');
            return (plus >= 0 ? informational.Substring(0, plus) : informational).Trim();
        }
        if (!string.IsNullOrWhiteSpace(file))
        {
            string[] parts = file!.Trim().Split('.');
            return parts.Length == 4 && parts[3] == "0" ? string.Join(".", parts, 0, 3) : file.Trim();
        }
        return "?";
    }
}
