namespace GodotCSharpDevMcp.Core.Models;

/// <summary>
/// Information extracted from a Godot project.godot file.
/// </summary>
public sealed record GodotProjectInfo
{
    /// <summary>
    /// The project name as configured in project.godot.
    /// </summary>
    public string? ProjectName { get; init; }

    /// <summary>
    /// The main scene path (if configured).
    /// </summary>
    public string? MainScene { get; init; }

    /// <summary>
    /// Configured features relevant to C# usage (e.g., "C#", "Forward+", etc.).
    /// </summary>
    public IReadOnlyList<string> Features { get; init; } = Array.Empty<string>();
}
