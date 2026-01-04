using System.Xml.Linq;
using GodotCSharpDevMcp.Core.Models;

namespace GodotCSharpDevMcp.Core.Parsers;

/// <summary>
/// Parser for C# .csproj files (XML format).
/// </summary>
public sealed class CSharpProjectParser
{
    /// <summary>
    /// Parses a .csproj file and extracts relevant information.
    /// </summary>
    /// <param name="content">The content of the .csproj file.</param>
    /// <returns>A CSharpProjectInfo instance with extracted data.</returns>
    public CSharpProjectInfo Parse(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return new CSharpProjectInfo();
        }

        try
        {
            var doc = XDocument.Parse(content);
            var projectInfo = new CSharpProjectInfo();

            // Find all PropertyGroup elements
            var propertyGroups = doc.Descendants("PropertyGroup");

            foreach (var propertyGroup in propertyGroups)
            {
                // Extract TargetFramework or TargetFrameworks
                var targetFramework = propertyGroup.Element("TargetFramework")?.Value;
                if (!string.IsNullOrWhiteSpace(targetFramework))
                {
                    projectInfo.TargetFrameworks.Add(targetFramework);
                }

                var targetFrameworks = propertyGroup.Element("TargetFrameworks")?.Value;
                if (!string.IsNullOrWhiteSpace(targetFrameworks))
                {
                    // Split by semicolon for multiple target frameworks
                    var frameworks = targetFrameworks.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    projectInfo.TargetFrameworks.AddRange(frameworks);
                }

                // Extract AssemblyName (use first occurrence)
                if (projectInfo.AssemblyName == null)
                {
                    var assemblyName = propertyGroup.Element("AssemblyName")?.Value;
                    if (!string.IsNullOrWhiteSpace(assemblyName))
                    {
                        projectInfo = projectInfo with { AssemblyName = assemblyName };
                    }
                }

                // Extract RootNamespace (use first occurrence)
                if (projectInfo.RootNamespace == null)
                {
                    var rootNamespace = propertyGroup.Element("RootNamespace")?.Value;
                    if (!string.IsNullOrWhiteSpace(rootNamespace))
                    {
                        projectInfo = projectInfo with { RootNamespace = rootNamespace };
                    }
                }

                // Extract Nullable (use first occurrence)
                if (projectInfo.Nullable == null)
                {
                    var nullable = propertyGroup.Element("Nullable")?.Value;
                    if (!string.IsNullOrWhiteSpace(nullable))
                    {
                        projectInfo = projectInfo with { Nullable = nullable };
                    }
                }

                // Extract LangVersion (use first occurrence)
                if (projectInfo.LangVersion == null)
                {
                    var langVersion = propertyGroup.Element("LangVersion")?.Value;
                    if (!string.IsNullOrWhiteSpace(langVersion))
                    {
                        projectInfo = projectInfo with { LangVersion = langVersion };
                    }
                }
            }

            return projectInfo;
        }
        catch (Exception)
        {
            // Return empty project info on parse error
            return new CSharpProjectInfo();
        }
    }
}
