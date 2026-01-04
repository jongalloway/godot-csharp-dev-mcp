using System.Text;
using GodotCSharpDevMcp.Core.Models;

namespace GodotCSharpDevMcp.Core.Services;

/// <summary>
/// Generates deterministic Godot 4 scene files (.tscn) with stable ordering.
/// </summary>
public sealed class GodotSceneWriter
{
    /// <summary>
    /// Generates a deterministic .tscn file content.
    /// </summary>
    /// <param name="rootNodeName">Name of the root node.</param>
    /// <param name="rootNodeType">Type of the root node.</param>
    /// <param name="childNodes">Optional list of child nodes.</param>
    /// <returns>The generated .tscn file content as a string.</returns>
    public string GenerateScene(string rootNodeName, string rootNodeType, List<SceneNode>? childNodes = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootNodeName, nameof(rootNodeName));
        ArgumentException.ThrowIfNullOrWhiteSpace(rootNodeType, nameof(rootNodeType));

        var sb = new StringBuilder();

        // Write header - minimal format 3 (Godot 4)
        // load_steps is 1 for minimal scene (just the scene resource itself)
        sb.AppendLine("[gd_scene load_steps=1 format=3]");
        sb.AppendLine();

        // Write root node
        sb.AppendLine($"[node name=\"{EscapeString(rootNodeName)}\" type=\"{rootNodeType}\"]");

        // Write child nodes if any, sorted by name for deterministic output
        if (childNodes != null && childNodes.Count > 0)
        {
            // Sort nodes by name for deterministic output
            var sortedNodes = childNodes.OrderBy(n => n.Name).ToList();

            foreach (var node in sortedNodes)
            {
                sb.AppendLine();
                sb.AppendLine($"[node name=\"{EscapeString(node.Name)}\" type=\"{node.Type}\" parent=\"{EscapeString(node.Parent)}\"]");

                // Write properties in sorted order for deterministic output
                if (node.Properties != null && node.Properties.Count > 0)
                {
                    var sortedProperties = node.Properties.OrderBy(kvp => kvp.Key);
                    foreach (var (key, value) in sortedProperties)
                    {
                        sb.AppendLine($"{key} = {value}");
                    }
                }
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// Escapes special characters in strings for .tscn format.
    /// </summary>
    private static string EscapeString(string input)
    {
        // For .tscn format, we need to escape quotes and backslashes
        return input.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }

    /// <summary>
    /// Validates that a node name is valid for Godot.
    /// </summary>
    /// <param name="nodeName">The node name to validate.</param>
    /// <returns>True if valid, false otherwise.</returns>
    public static bool IsValidNodeName(string nodeName)
    {
        if (string.IsNullOrWhiteSpace(nodeName))
            return false;

        // Godot node names cannot contain: @ : / " 
        // and some other special characters
        return !nodeName.Any(c => c is '@' or ':' or '/' or '"' or '\n' or '\r' or '\t');
    }

    /// <summary>
    /// Validates that a node type is a reasonable Godot type name.
    /// </summary>
    /// <param name="nodeType">The node type to validate.</param>
    /// <returns>True if valid, false otherwise.</returns>
    public static bool IsValidNodeType(string nodeType)
    {
        if (string.IsNullOrWhiteSpace(nodeType))
            return false;

        // Node types should be valid identifiers (alphanumeric + underscore, starting with letter or underscore)
        if (!(char.IsLetter(nodeType[0]) || nodeType[0] == '_'))
            return false;

        return nodeType.All(c => char.IsLetterOrDigit(c) || c == '_');
    }
}
