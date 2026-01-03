# Known Limitations

This document tracks known limitations and workarounds for the Godot C# Dev MCP Server.

## Glob Pattern: Single Character Wildcard (`?`) Not Supported

**Status**: Limitation  
**Component**: Path validation and pattern matching  
**Affected**: `ServerConfiguration.AllowlistPatterns` and `ServerConfiguration.DenylistPatterns`

### Description

The path validator uses [Microsoft.Extensions.FileSystemGlobbing](https://learn.microsoft.com/en-us/dotnet/core/extensions/file-globbing) library for glob pattern matching. This library supports `*` (wildcard) and `**` (recursive directory) patterns but does **not** support `?` for single character matching.

### Examples

**Supported patterns:**
- `*.cs` - Matches any C# file
- `**/*.tscn` - Matches scene files in any subdirectory
- `src/**/*.cs` - Matches C# files under the src directory

**Not supported:**
- `file?.txt` - Would match `file1.txt`, `fileA.txt`, etc. (not supported)
- `test?.cs` - Would match `test1.cs`, `testA.cs`, etc. (not supported)

### Workarounds

1. **Use `*` wildcard instead**: 
   - Instead of `file?.txt`, use `file*.txt` (matches `file1.txt`, `file12.txt`, etc.)
   - More permissive but covers most use cases

2. **Use multiple specific patterns**:
   - Instead of `test?.cs`, use multiple patterns: `test1.cs`, `test2.cs`, `test3.cs`, etc.
   - More precise but requires listing all variations

3. **Use directory-based patterns**:
   - Instead of matching specific filenames, match by directory structure
   - Example: `tests/**/*.cs` instead of `test?.cs`

### Potential Future Enhancement

It is technically possible to add custom `?` support by:
1. Pre-processing patterns to expand `?` wildcards before passing to the library
2. Converting `?` to regex or multiple glob patterns
3. Wrapping the FileSystemGlobbing Matcher with custom logic

However, this approach has significant drawbacks:
- **Complexity**: Adds custom code and maintenance burden
- **Inconsistency**: Breaks standard glob semantics users expect from the underlying library
- **Limited value**: The `*` wildcard covers most practical use cases
- **Performance**: Pattern expansion could create many patterns from a single `?` pattern

**Recommendation**: Document the limitation and use `*` wildcards or multiple specific patterns instead.

### Related Documentation

- [Configuration & Safety Model](./Configuration-And-Safety.md)
- [Microsoft.Extensions.FileSystemGlobbing Documentation](https://learn.microsoft.com/en-us/dotnet/core/extensions/file-globbing)

---

*If you have a use case where `?` support is critical and cannot be worked around with `*` or multiple patterns, please open a GitHub issue describing your scenario.*
