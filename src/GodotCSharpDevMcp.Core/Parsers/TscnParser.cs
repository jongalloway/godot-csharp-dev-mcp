using System.Text;
using System.Text.RegularExpressions;

namespace GodotCSharpDevMcp.Core.Parsers;

/// <summary>
/// Parser and modifier for Godot .tscn scene files.
/// Provides deterministic parsing and modification while preserving file structure.
/// </summary>
public sealed partial class TscnParser
{
    // Compiled regex patterns for better performance
    [GeneratedRegex(@"name=""([^""]+)""")]
    private static partial Regex NodeNameRegex();
    
    [GeneratedRegex(@"type=""([^""]+)""")]
    private static partial Regex NodeTypeRegex();
    
    [GeneratedRegex(@"parent=""([^""]+)""")]
    private static partial Regex NodeParentRegex();
    
    [GeneratedRegex(@"^([a-zA-Z_][a-zA-Z0-9_.]*)\s*=\s*(.+)$")]
    private static partial Regex PropertyRegex();

    /// <summary>
    /// Represents a node in a .tscn file.
    /// </summary>
    public sealed record TscnNode
    {
        public required string Name { get; init; }
        public required string Type { get; init; }
        public string? Parent { get; init; }
        public Dictionary<string, string> Properties { get; init; } = new();
        public int LineNumber { get; init; }
    }

    /// <summary>
    /// Parses a .tscn file and extracts node information.
    /// </summary>
    public List<TscnNode> ParseNodes(string content)
    {
        var nodes = new List<TscnNode>();
        if (string.IsNullOrWhiteSpace(content))
            return nodes;

        var lines = content.Split('\n');
        TscnNode? currentNode = null;
        var lineNumber = 0;

        foreach (var line in lines)
        {
            lineNumber++;
            var trimmedLine = line.Trim();

            // Check for node section: [node name="NodeName" type="NodeType" parent="."]
            if (trimmedLine.StartsWith("[node "))
            {
                if (currentNode != null)
                {
                    nodes.Add(currentNode);
                }

                var nodeInfo = ParseNodeHeader(trimmedLine);
                if (nodeInfo != null)
                {
                    currentNode = nodeInfo with { LineNumber = lineNumber };
                }
            }
            else if (currentNode != null && !string.IsNullOrWhiteSpace(trimmedLine) && !trimmedLine.StartsWith("["))
            {
                // Property line: key = value
                var propertyMatch = PropertyRegex().Match(trimmedLine);
                if (propertyMatch.Success)
                {
                    var key = propertyMatch.Groups[1].Value;
                    var value = propertyMatch.Groups[2].Value;
                    currentNode.Properties[key] = value;
                }
            }
            else if (trimmedLine.StartsWith("[") && !trimmedLine.StartsWith("[node ") && currentNode != null)
            {
                // New section (not a node), save current node if any
                nodes.Add(currentNode);
                currentNode = null;
            }
        }

        if (currentNode != null)
        {
            nodes.Add(currentNode);
        }

        return nodes;
    }

    /// <summary>
    /// Parses a node header line and extracts node information.
    /// </summary>
    private TscnNode? ParseNodeHeader(string headerLine)
    {
        // Pattern: [node name="NodeName" type="NodeType" parent="."]
        var nameMatch = NodeNameRegex().Match(headerLine);
        var typeMatch = NodeTypeRegex().Match(headerLine);
        var parentMatch = NodeParentRegex().Match(headerLine);

        if (!nameMatch.Success || !typeMatch.Success)
            return null;

        return new TscnNode
        {
            Name = nameMatch.Groups[1].Value,
            Type = typeMatch.Groups[1].Value,
            Parent = parentMatch.Success ? parentMatch.Groups[1].Value : null
        };
    }

    /// <summary>
    /// Adds a node to a .tscn file deterministically.
    /// </summary>
    public string AddNode(string content, string parentPath, string nodeName, string nodeType, Dictionary<string, string>? properties = null)
    {
        var nodes = ParseNodes(content);
        
        // Validate parent exists
        var parentNode = FindNodeByPath(nodes, parentPath);
        if (parentNode == null && parentPath != ".")
        {
            throw new InvalidOperationException($"Parent node '{parentPath}' not found in scene.");
        }

        // Check if node already exists
        var newNodePath = parentPath == "." ? nodeName : $"{parentPath}/{nodeName}";
        if (FindNodeByPath(nodes, newNodePath) != null)
        {
            throw new InvalidOperationException($"Node '{newNodePath}' already exists in scene.");
        }

        // Determine the parent attribute value for the new node
        string parentAttribute = parentPath == "." ? "." : parentPath;

        // Build the new node section
        var newNodeSection = new StringBuilder();
        newNodeSection.AppendLine();
        newNodeSection.Append($"[node name=\"{nodeName}\" type=\"{nodeType}\"");
        // Add parent attribute - this tool adds child nodes, not root nodes
        // Root children have parent=".", nested children have parent="ParentPath"
        newNodeSection.Append($" parent=\"{parentAttribute}\"");
        newNodeSection.AppendLine("]");

        // Add properties in sorted order for determinism
        if (properties != null && properties.Count > 0)
        {
            foreach (var prop in properties.OrderBy(p => p.Key))
            {
                newNodeSection.AppendLine($"{prop.Key} = {prop.Value}");
            }
        }

        // Find insertion point: after the last child of the parent or after the parent itself
        int insertionIndex = FindInsertionPoint(content, nodes, parentPath);

        // Insert the new node section
        var lines = content.Split('\n').ToList();
        var newNodeText = newNodeSection.ToString().TrimEnd('\r', '\n');
        var newLines = newNodeText.Split('\n', StringSplitOptions.None);
        // Insert in reverse to preserve order at the insertion index
        for (var i = newLines.Length - 1; i >= 0; i--)
        {
            lines.Insert(insertionIndex, newLines[i]);
        }

        return string.Join('\n', lines);
    }

    /// <summary>
    /// Finds a node by its full path.
    /// </summary>
    private TscnNode? FindNodeByPath(List<TscnNode> nodes, string path)
    {
        if (path == ".")
        {
            // "." represents the root - any node without a parent attribute
            return nodes.FirstOrDefault(n => n.Parent == null);
        }

        // Build full paths for all nodes
        var nodePaths = new Dictionary<TscnNode, string>();
        foreach (var node in nodes)
        {
            var fullPath = BuildNodePath(node, nodes);
            nodePaths[node] = fullPath;
        }

        return nodePaths.FirstOrDefault(kvp => kvp.Value == path).Key;
    }

    /// <summary>
    /// Builds the full path for a node.
    /// </summary>
    private string BuildNodePath(TscnNode node, List<TscnNode> allNodes)
    {
        if (node.Parent == null || node.Parent == ".")
        {
            // Root node or direct child of root
            return node.Name;
        }

        // For nested nodes, the parent field is the parent's path
        // Build the full path by prepending the parent path
        return $"{node.Parent}/{node.Name}";
    }

    /// <summary>
    /// Finds the insertion point for a new child node of the specified parent.
    /// </summary>
    private int FindInsertionPoint(string content, List<TscnNode> nodes, string parentPath)
    {
        var lines = content.Split('\n').ToList();

        // Find all children of the parent
        var children = nodes.Where(n => n.Parent == parentPath).ToList();

        if (children.Count > 0)
        {
            // Insert after the last child
            var lastChild = children.OrderByDescending(c => c.LineNumber).First();
            
            // Find the end of the last child's section
            // LineNumber is 1-based, so convert to 0-based for array indexing
            int lineIndex = lastChild.LineNumber - 1;
            while (lineIndex < lines.Count)
            {
                var line = lines[lineIndex].Trim();
                if (line.StartsWith("[") && !line.StartsWith($"[node name=\"{lastChild.Name}\""))
                {
                    // Found the next section
                    return lineIndex;
                }
                lineIndex++;
            }
            return lines.Count;
        }
        else
        {
            // No children, insert after the parent node's section
            var parentNode = FindNodeByPath(nodes, parentPath);
            if (parentNode != null)
            {
                // LineNumber is 1-based, so convert to 0-based for array indexing
                int lineIndex = parentNode.LineNumber - 1;
                while (lineIndex < lines.Count)
                {
                    var line = lines[lineIndex].Trim();
                    if (line.StartsWith("[") && !line.StartsWith($"[node name=\"{parentNode.Name}\""))
                    {
                        // Found the next section
                        return lineIndex;
                    }
                    lineIndex++;
                }
                return lines.Count;
            }
            else if (parentPath == ".")
            {
                // Root node - insert at the end
                return lines.Count;
            }
        }

        return lines.Count;
    }
}
