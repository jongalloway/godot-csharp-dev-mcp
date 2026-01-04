namespace GodotCSharpDevMcp.Core.Models;

/// <summary>
/// Combined project information from both Godot and C# project files.
/// </summary>
public sealed record ProjectModel
{
    /// <summary>
    /// Information from project.godot file.
    /// </summary>
    public GodotProjectInfo? GodotProject { get; init; }

    /// <summary>
    /// Information from .csproj file.
    /// </summary>
    public CSharpProjectInfo? CSharpProject { get; init; }
}
