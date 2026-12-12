using System;

namespace Amethyst.Api;

[Flags]
public enum ModFlags : ushort
{
    None = 0,
    RequireOnAllClients = 1 << 0,
    RequireOnHost = 1 << 1,
    DisableServerAuthority = 1 << 2
}

public readonly struct Mod : IEquatable<Mod>
{
    public Mod(string id, string version, ModFlags flags = ModFlags.None, string name = null)
    {
        Id = id ?? string.Empty;
        Version = version ?? string.Empty;
        Flags = flags;
        Name = name;
    }

    public string Id { get; }
    public string Version { get; }
    public ModFlags Flags { get; }
    public string Name { get; }

    public bool IsRequiredOnAllClients => (Flags & ModFlags.RequireOnAllClients) != 0;

    public bool Equals(Mod other) => string.Equals(Id, other.Id, StringComparison.Ordinal)
                                     && string.Equals(Version, other.Version, StringComparison.Ordinal);

    public override bool Equals(object obj) => obj is Mod other && Equals(other);

    public override int GetHashCode()
    {
        unchecked
        {
            return (StringComparer.Ordinal.GetHashCode(Id) * 397) ^ StringComparer.Ordinal.GetHashCode(Version);
        }
    }

    public static bool operator ==(Mod left, Mod right) => left.Equals(right);

    public static bool operator !=(Mod left, Mod right) => !left.Equals(right);

    public override string ToString() => (Name ?? Id) + " (" + Version + ")";
}
