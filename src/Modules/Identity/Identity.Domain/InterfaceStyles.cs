namespace RentalPlatform.Identity.Domain;

/// <summary>The site's three looks a user can choose in their profile (see docs/backlog/E14-1.md).</summary>
public static class InterfaceStyles
{
    /// <summary>Map-first search (default).</summary>
    public const string Lagoon = "lagoon";

    /// <summary>Editorial: big photos and curated rows.</summary>
    public const string Notes = "notes";

    /// <summary>Dense facts, table view and compare.</summary>
    public const string Nomad = "nomad";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal) { Lagoon, Notes, Nomad };
}
