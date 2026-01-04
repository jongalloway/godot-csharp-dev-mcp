using System.Text;
using GodotCSharpDevMcp.Core;
using GodotCSharpDevMcp.Core.Configuration;
using GodotCSharpDevMcp.Core.Models;
using GodotCSharpDevMcp.Core.Services;

namespace GodotCSharpDevMcp.Tests;

/// <summary>
/// Tests for C# script generation tool.
/// </summary>
public class CreateCsharpScriptTests : IDisposable
{
    private readonly string _tempWorkspaceRoot;
    private readonly IFileSystemService _service;
    private readonly long _maxFileSize = ServerConfiguration.DefaultMaxFileSizeBytes;

    public CreateCsharpScriptTests()
    {
        _tempWorkspaceRoot = Path.Combine(Path.GetTempPath(), $"godot-mcp-csharp-script-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempWorkspaceRoot);
        _service = new FileSystemService(_tempWorkspaceRoot, isReadOnly: false);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempWorkspaceRoot))
        {
            Directory.Delete(_tempWorkspaceRoot, recursive: true);
        }
    }

    [Fact]
    public async Task CreateCsharpScript_BasicScript_CreatesValidFile()
    {
        // Arrange
        var request = new CreateCsharpScriptRequest
        {
            Path = "Player.cs",
            ClassName = "Player",
            BaseType = "Node2D"
        };

        // Act
        var result = await _service.CreateCsharpScriptAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("Player", result.Data.ClassName);
        Assert.Equal("Node2D", result.Data.BaseType);
        Assert.True(result.Data.BytesWritten > 0);
        
        var absolutePath = Path.Combine(_tempWorkspaceRoot, "Player.cs");
        Assert.Equal(absolutePath, result.Data.AbsolutePath);
        Assert.True(File.Exists(absolutePath));

        var content = await File.ReadAllTextAsync(absolutePath);
        Assert.Contains("using Godot;", content);
        Assert.Contains("public partial class Player : Node2D", content);
        Assert.DoesNotContain("namespace", content);
        Assert.DoesNotContain("_Ready", content);
        Assert.DoesNotContain("_Process", content);
    }

    [Fact]
    public async Task CreateCsharpScript_WithNamespace_IncludesNamespace()
    {
        // Arrange
        var request = new CreateCsharpScriptRequest
        {
            Path = "Scripts/Enemy.cs",
            ClassName = "Enemy",
            BaseType = "CharacterBody2D",
            Namespace = "MyGame.Entities"
        };

        // Act
        var result = await _service.CreateCsharpScriptAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        
        var absolutePath = Path.Combine(_tempWorkspaceRoot, "Scripts/Enemy.cs");
        var content = await File.ReadAllTextAsync(absolutePath);
        Assert.Contains("using Godot;", content);
        Assert.Contains("namespace MyGame.Entities;", content);
        Assert.Contains("public partial class Enemy : CharacterBody2D", content);
    }

    [Fact]
    public async Task CreateCsharpScript_WithReadyMethod_GeneratesReadyStub()
    {
        // Arrange
        var request = new CreateCsharpScriptRequest
        {
            Path = "TestNode.cs",
            ClassName = "TestNode",
            BaseType = "Node",
            GenerateReady = true
        };

        // Act
        var result = await _service.CreateCsharpScriptAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        
        var absolutePath = Path.Combine(_tempWorkspaceRoot, "TestNode.cs");
        var content = await File.ReadAllTextAsync(absolutePath);
        Assert.Contains("public override void _Ready()", content);
    }

    [Fact]
    public async Task CreateCsharpScript_WithProcessMethod_GeneratesProcessStub()
    {
        // Arrange
        var request = new CreateCsharpScriptRequest
        {
            Path = "ProcessNode.cs",
            ClassName = "ProcessNode",
            BaseType = "Node",
            GenerateProcess = true
        };

        // Act
        var result = await _service.CreateCsharpScriptAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        
        var absolutePath = Path.Combine(_tempWorkspaceRoot, "ProcessNode.cs");
        var content = await File.ReadAllTextAsync(absolutePath);
        Assert.Contains("public override void _Process(double delta)", content);
    }

    [Fact]
    public async Task CreateCsharpScript_WithBothMethods_GeneratesBothStubs()
    {
        // Arrange
        var request = new CreateCsharpScriptRequest
        {
            Path = "FullNode.cs",
            ClassName = "FullNode",
            BaseType = "Control",
            GenerateReady = true,
            GenerateProcess = true
        };

        // Act
        var result = await _service.CreateCsharpScriptAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        
        var absolutePath = Path.Combine(_tempWorkspaceRoot, "FullNode.cs");
        var content = await File.ReadAllTextAsync(absolutePath);
        Assert.Contains("public override void _Ready()", content);
        Assert.Contains("public override void _Process(double delta)", content);
    }

    [Fact]
    public async Task CreateCsharpScript_WithoutCsExtension_ReturnsError()
    {
        // Arrange
        var request = new CreateCsharpScriptRequest
        {
            Path = "Invalid.txt",
            ClassName = "Invalid",
            BaseType = "Node"
        };

        // Act
        var result = await _service.CreateCsharpScriptAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
        Assert.Contains(".cs extension", result.Error.Message);
    }

    [Fact]
    public async Task CreateCsharpScript_WithInvalidClassName_ReturnsError()
    {
        // Arrange
        var request = new CreateCsharpScriptRequest
        {
            Path = "Test.cs",
            ClassName = "123Invalid",
            BaseType = "Node"
        };

        // Act
        var result = await _service.CreateCsharpScriptAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
        Assert.Contains("not a valid C# identifier", result.Error.Message);
    }

    [Fact]
    public async Task CreateCsharpScript_WithInvalidNamespace_ReturnsError()
    {
        // Arrange
        var request = new CreateCsharpScriptRequest
        {
            Path = "Test.cs",
            ClassName = "Test",
            BaseType = "Node",
            Namespace = "123.Invalid"
        };

        // Act
        var result = await _service.CreateCsharpScriptAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
        Assert.Contains("not a valid C# identifier", result.Error.Message);
    }

    [Fact]
    public async Task CreateCsharpScript_WithInvalidBaseType_ReturnsError()
    {
        // Arrange
        var request = new CreateCsharpScriptRequest
        {
            Path = "Test.cs",
            ClassName = "Test",
            BaseType = "123Invalid"
        };

        // Act
        var result = await _service.CreateCsharpScriptAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
        Assert.Contains("not a valid C# identifier", result.Error.Message);
    }

    [Fact]
    public async Task CreateCsharpScript_WithKeywordAsClassName_ReturnsError()
    {
        // Arrange
        var request = new CreateCsharpScriptRequest
        {
            Path = "Test.cs",
            ClassName = "class",
            BaseType = "Node"
        };

        // Act
        var result = await _service.CreateCsharpScriptAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
        Assert.Contains("not a valid C# identifier", result.Error.Message);
    }

    [Fact]
    public async Task CreateCsharpScript_WithKeywordAsBaseType_ReturnsError()
    {
        // Arrange
        var request = new CreateCsharpScriptRequest
        {
            Path = "Test.cs",
            ClassName = "Test",
            BaseType = "string"
        };

        // Act
        var result = await _service.CreateCsharpScriptAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
        Assert.Contains("not a valid C# identifier", result.Error.Message);
    }

    [Fact]
    public async Task CreateCsharpScript_WithKeywordInNamespace_ReturnsError()
    {
        // Arrange
        var request = new CreateCsharpScriptRequest
        {
            Path = "Test.cs",
            ClassName = "Test",
            BaseType = "Node",
            Namespace = "MyGame.public.Entities"
        };

        // Act
        var result = await _service.CreateCsharpScriptAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
        Assert.Contains("not a valid C# identifier", result.Error.Message);
    }

    [Fact]
    public async Task CreateCsharpScript_InReadOnlyMode_ReturnsError()
    {
        // Arrange
        var readOnlyService = new FileSystemService(_tempWorkspaceRoot, isReadOnly: true);
        var request = new CreateCsharpScriptRequest
        {
            Path = "Test.cs",
            ClassName = "Test",
            BaseType = "Node"
        };

        // Act
        var result = await readOnlyService.CreateCsharpScriptAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.ReadOnlyMode, result.Error!.Code);
    }

    [Fact]
    public async Task CreateCsharpScript_WithPathOutsideWorkspace_ReturnsError()
    {
        // Arrange
        var request = new CreateCsharpScriptRequest
        {
            Path = "../outside/Test.cs",
            ClassName = "Test",
            BaseType = "Node"
        };

        // Act
        var result = await _service.CreateCsharpScriptAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.PathOutsideWorkspace, result.Error!.Code);
    }

    [Fact]
    public async Task CreateCsharpScript_CreatesParentDirectories()
    {
        // Arrange
        var request = new CreateCsharpScriptRequest
        {
            Path = "Scripts/Entities/Player.cs",
            ClassName = "Player",
            BaseType = "Node2D",
            CreateParents = true
        };

        // Act
        var result = await _service.CreateCsharpScriptAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        
        var absolutePath = Path.Combine(_tempWorkspaceRoot, "Scripts/Entities/Player.cs");
        Assert.True(File.Exists(absolutePath));
    }

    [Fact]
    public async Task CreateCsharpScript_WithoutCreateParents_ReturnsError()
    {
        // Arrange
        var request = new CreateCsharpScriptRequest
        {
            Path = "NonExistent/Test.cs",
            ClassName = "Test",
            BaseType = "Node",
            CreateParents = false
        };

        // Act
        var result = await _service.CreateCsharpScriptAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
        Assert.Contains("Parent directory does not exist", result.Error.Message);
    }

    [Fact]
    public async Task CreateCsharpScript_OverwritesExistingFile()
    {
        // Arrange
        var scriptPath = Path.Combine(_tempWorkspaceRoot, "Overwrite.cs");
        await File.WriteAllTextAsync(scriptPath, "// Old content");
        
        var request = new CreateCsharpScriptRequest
        {
            Path = "Overwrite.cs",
            ClassName = "Overwrite",
            BaseType = "Node"
        };

        // Act
        var result = await _service.CreateCsharpScriptAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        
        var content = await File.ReadAllTextAsync(scriptPath);
        Assert.DoesNotContain("Old content", content);
        Assert.Contains("public partial class Overwrite : Node", content);
    }

    [Fact]
    public async Task CreateCsharpScript_DeterministicOutput_ProducesSameContent()
    {
        // Arrange
        var request = new CreateCsharpScriptRequest
        {
            Path = "Deterministic.cs",
            ClassName = "Deterministic",
            BaseType = "Node2D",
            Namespace = "Test",
            GenerateReady = true,
            GenerateProcess = true
        };

        // Act - Create twice
        var result1 = await _service.CreateCsharpScriptAsync(request, _maxFileSize);
        var content1 = await File.ReadAllTextAsync(Path.Combine(_tempWorkspaceRoot, "Deterministic.cs"));

        var result2 = await _service.CreateCsharpScriptAsync(request, _maxFileSize);
        var content2 = await File.ReadAllTextAsync(Path.Combine(_tempWorkspaceRoot, "Deterministic.cs"));

        // Assert
        Assert.True(result1.Success);
        Assert.True(result2.Success);
        Assert.Equal(content1, content2);
    }

    [Fact]
    public async Task CreateCsharpScript_ValidatesRequiredTokens()
    {
        // Arrange
        var request = new CreateCsharpScriptRequest
        {
            Path = "Validated.cs",
            ClassName = "Validated",
            BaseType = "CharacterBody2D",
            Namespace = "MyGame",
            GenerateReady = true
        };

        // Act
        var result = await _service.CreateCsharpScriptAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        
        var absolutePath = Path.Combine(_tempWorkspaceRoot, "Validated.cs");
        var content = await File.ReadAllTextAsync(absolutePath);
        
        // Validate required tokens exist
        Assert.Contains("using Godot;", content);
        Assert.Contains("namespace MyGame;", content);
        Assert.Contains("public partial class Validated : CharacterBody2D", content);
        Assert.Contains("public override void _Ready()", content);
    }

    [Fact]
    public async Task CreateCsharpScript_WithComplexBaseType_HandlesCorrectly()
    {
        // Arrange
        var request = new CreateCsharpScriptRequest
        {
            Path = "Complex.cs",
            ClassName = "Complex",
            BaseType = "Area2D"
        };

        // Act
        var result = await _service.CreateCsharpScriptAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        
        var absolutePath = Path.Combine(_tempWorkspaceRoot, "Complex.cs");
        var content = await File.ReadAllTextAsync(absolutePath);
        Assert.Contains("public partial class Complex : Area2D", content);
    }
}
