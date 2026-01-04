namespace GodotCSharpDevMcp.Core.Models;

/// <summary>
/// Information extracted from a C# .csproj file.
/// </summary>
public sealed record CSharpProjectInfo
{
    /// <summary>
    /// Target framework(s) specified in the project.
    /// </summary>
    public IReadOnlyList<string> TargetFrameworks { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Assembly name (if specified).
    /// </summary>
    public string? AssemblyName { get; init; }

    /// <summary>
    /// Root namespace (if specified).
    /// </summary>
    public string? RootNamespace { get; init; }

    /// <summary>
    /// Nullable reference type setting (if specified).
    /// </summary>
    public string? Nullable { get; init; }

    /// <summary>
    /// C# language version (if specified).
    /// </summary>
    public string? LangVersion { get; init; }
}
