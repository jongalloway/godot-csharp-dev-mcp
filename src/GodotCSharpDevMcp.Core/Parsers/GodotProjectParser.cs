using System.Text.RegularExpressions;
using GodotCSharpDevMcp.Core.Models;

namespace GodotCSharpDevMcp.Core.Parsers;

/// <summary>
/// Parser for Godot project.godot files (INI-like format).
/// </summary>
public sealed class GodotProjectParser
{
    /// <summary>
    /// Parses a project.godot file and extracts relevant information.
    /// </summary>
    /// <param name="content">The content of the project.godot file.</param>
    /// <returns>A GodotProjectInfo instance with extracted data.</returns>
    public GodotProjectInfo Parse(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return new GodotProjectInfo();
        }

        try
        {
            var projectInfo = new GodotProjectInfo();
            
            // Parse project name from [application] section
            var projectName = ExtractValue(content, "config/name");
            if (projectName != null)
            {
                projectInfo = projectInfo with { ProjectName = UnquoteValue(projectName) };
            }

            // Parse main scene from [application] section
            var mainScene = ExtractValue(content, "run/main_scene");
            if (mainScene != null)
            {
                projectInfo = projectInfo with { MainScene = UnquoteValue(mainScene) };
            }

            // Parse features from [application] section
            var featuresValue = ExtractValue(content, "config/features");
            if (featuresValue != null)
            {
                var features = ParseFeatures(featuresValue);
                projectInfo = projectInfo with { Features = features };
            }

            return projectInfo;
        }
        catch (Exception ex)
        {
            // Log diagnostic details to stderr for debugging
            Console.Error.WriteLine($"Error parsing project.godot file: {ex.Message}");
            
            // Return empty project info on parse error
            return new GodotProjectInfo();
        }
    }

    /// <summary>
    /// Extracts a value for a given key from the INI-like content.
    /// </summary>
    private static string? ExtractValue(string content, string key)
    {
        // Match pattern: key="value" or key=value
        var pattern = $@"{Regex.Escape(key)}\s*=\s*(.+)";
        var match = Regex.Match(content, pattern, RegexOptions.Multiline);
        
        if (match.Success && match.Groups.Count > 1)
        {
            return match.Groups[1].Value.Trim();
        }

        return null;
    }

    /// <summary>
    /// Removes surrounding quotes from a value if present.
    /// </summary>
    private static string UnquoteValue(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        value = value.Trim();
        
        if (value.StartsWith("\"") && value.EndsWith("\"") && value.Length >= 2)
        {
            return value[1..^1];
        }

        return value;
    }

    /// <summary>
    /// Parses features from a PackedStringArray value.
    /// Expected format: PackedStringArray("4.4", "C#", "Forward+")
    /// </summary>
    private static IReadOnlyList<string> ParseFeatures(string featuresValue)
    {
        var features = new List<string>();
        
        // Match PackedStringArray(...) pattern
        var match = Regex.Match(featuresValue, @"PackedStringArray\((.*?)\)");
        if (match.Success && match.Groups.Count > 1)
        {
            var content = match.Groups[1].Value;
            
            // Split by comma and extract quoted values
            var valueMatches = Regex.Matches(content, @"""([^""]+)""");
            features.AddRange(
                valueMatches
                    .Where(m => m.Groups.Count > 1)
                    .Select(m => m.Groups[1].Value)
            );
        }

        return features;
    }
}
