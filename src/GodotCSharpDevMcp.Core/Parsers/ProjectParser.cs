using GodotCSharpDevMcp.Core.Models;

namespace GodotCSharpDevMcp.Core.Parsers;

/// <summary>
/// Main parser for Godot + C# projects.
/// Orchestrates parsing of both project.godot and .csproj files.
/// </summary>
public sealed class ProjectParser
{
    private readonly GodotProjectParser _godotParser = new();
    private readonly CSharpProjectParser _csharpParser = new();

    /// <summary>
    /// Parses both project.godot and .csproj files into a unified project model.
    /// </summary>
    /// <param name="godotProjectContent">Content of the project.godot file (optional).</param>
    /// <param name="csprojContent">Content of the .csproj file (optional).</param>
    /// <returns>A ProjectModel combining information from both files.</returns>
    public ProjectModel Parse(string? godotProjectContent = null, string? csprojContent = null)
    {
        var godotInfo = string.IsNullOrWhiteSpace(godotProjectContent)
            ? null
            : _godotParser.Parse(godotProjectContent);

        var csharpInfo = string.IsNullOrWhiteSpace(csprojContent)
            ? null
            : _csharpParser.Parse(csprojContent);

        return new ProjectModel
        {
            GodotProject = godotInfo,
            CSharpProject = csharpInfo
        };
    }
}
