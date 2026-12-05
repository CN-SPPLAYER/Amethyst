using System;
using AmongUs.GameOptions;
using Amethyst;

namespace Amethyst;

internal static class AmethystRoleDescriptions
{
    
    internal static string Short(RoleTypes role)
        => Lookup("RoleInfo." + role.ToString());

    internal static string Long(RoleTypes role)
        => Lookup("RoleInfoLong." + role.ToString());

    private static string Lookup(string key)
    {
        try
        {
            string text = AmethystText.T(key);
            
            if (string.IsNullOrEmpty(text) || text == key) return string.Empty;
            return text;
        }
        catch { return string.Empty; }
    }


}
