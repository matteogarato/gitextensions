using CommonTestUtils;
using GitCommands;
using GitCommands.Config;
using GitCommands.DiffMergeTools;
using GitCommands.Git;
using GitExtensions.Extensibility.Configurations;
using NSubstitute;

namespace GitCommandsTests.DiffMergeTools;

public class DiffMergeToolConfigurationManagerTests
{
    private const string _diffToolName = "customDiffTool";
    private const string _mergeToolName = "customMergeTool";
    private const string _mergeToolNameNoGui = "customMergeToolNoGui";

    private const string _diffToolKey = "diff.guitool";
    private const string _mergeToolKey = "merge.guitool";
    private const string _mergeToolNoGuiKey = "merge.tool";
    private DiffMergeToolConfigurationManager _configurationManager = null!;
    private IConfigValueStore _fileSettings = null!;

    public DiffMergeToolConfigurationManagerTests()
    {
        _fileSettings = Substitute.For<IConfigValueStore>();

        _configurationManager = new DiffMergeToolConfigurationManager(() => _fileSettings);

        _fileSettings.GetValue(SettingKeyString.DiffToolKey).Returns(_diffToolName);
        _fileSettings.GetValue(SettingKeyString.MergeToolKey).Returns(_mergeToolName);
        _fileSettings.GetValue(SettingKeyString.MergeToolNoGuiKey).Returns(_mergeToolNameNoGui);
    }

    [Fact]
    public void Check_that_application_toolkey_is_same_as_test_constant()
    {
        // Test cases requires constants, test that they are equal
        SettingKeyString.DiffToolKey.Should().Be(_diffToolKey);
        SettingKeyString.MergeToolKey.Should().Be(_mergeToolKey);
        SettingKeyString.MergeToolNoGuiKey.Should().Be(_mergeToolNoGuiKey);
    }

    [Fact]
    public void ConfiguredDiffTool_should_return_null_if_config_file_unset()
    {
        new DiffMergeToolConfigurationManager(() => null).ConfiguredDiffTool.Should().BeNull();
    }

    [Fact]
    public void ConfiguredDiffTool_should_return_value_in_config_file()
    {
        _configurationManager.ConfiguredDiffTool.Should().Be(_diffToolName);
    }

    [Fact]
    public void ConfiguredMergeTool_should_return_null_if_config_file_unset()
    {
        new DiffMergeToolConfigurationManager(() => null).ConfiguredMergeTool.Should().BeNull();
    }

    [Fact]
    public void ConfiguredMergeTool_should_return_value_in_config_file()
    {
        _configurationManager.ConfiguredMergeTool.Should()
            .Be(GitVersion.Current.SupportGuiMergeTool ? _mergeToolName : _mergeToolNameNoGui);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("\t")]
    public void ConfigureDiffMergeTool_should_return_if_tool_unset(string? toolName)
    {
        using (new NoAssertContext())
        {
            _configurationManager.ConfigureDiffMergeTool(toolName!, DiffMergeToolType.Diff, "", "");
        }

        _fileSettings.DidNotReceive().SetValue(Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public void ConfigureDiffMergeTool_should_return_if_file_unset()
    {
        _fileSettings = null!;

        _configurationManager.ConfigureDiffMergeTool("bla", DiffMergeToolType.Diff, "", "");
    }

    [Theory]
    [InlineData("bla", DiffMergeToolType.Diff, @"c:\some\path\to the tool\MyTool.exe",
        "--wait --diff \"$LOCAL\" \"$REMOTE\"", _diffToolKey, "difftool.bla.path", "difftool.bla.cmd")]
    [InlineData("bla", DiffMergeToolType.Merge, @"c:\some\path\to the tool\MyTool.exe", "--wait \"$MERGED\"",
        _mergeToolKey, "mergetool.bla.path", "mergetool.bla.cmd")]
    public void ConfigureDiffMergeTool_should_configure_tool(string? toolName, DiffMergeToolType toolType,
        string toolPath, string toolCommand,
        string expectedValueKey, string expectedPathKey, string expectedCommandKey)
    {
        _configurationManager.ConfigureDiffMergeTool(toolName!, toolType, toolPath, toolCommand);

        _fileSettings.Received(3).SetValue(Arg.Any<string>(), Arg.Any<string>());
        _fileSettings.Received(1).SetValue(expectedValueKey, "bla");
        _fileSettings.Received(1).SetValue(expectedPathKey, toolPath.ToPosixPath());
        _fileSettings.Received(1).SetValue(expectedCommandKey, toolCommand.ToPosixPath());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("\t")]
    public void GetToolCommand_should_return_empty_if_toolName_unset(string? toolName)
    {
        _fileSettings.GetValue(Arg.Any<string>()).Returns("");

        _configurationManager.GetToolCommand(toolName, DiffMergeToolType.Merge).Should().BeEmpty();
        _fileSettings.Received(0).GetValue(Arg.Any<string>());
    }

    [Theory]
    [InlineData("bla", DiffMergeToolType.Diff, "difftool.bla.cmd")]
    [InlineData("bla", DiffMergeToolType.Merge, "mergetool.bla.cmd")]
    public void GetToolCommand_should_return_command_for_toolName_if_set(string? toolName, DiffMergeToolType toolType,
        string expectedValueKey)
    {
        string command = "--wait --diff \"$LOCAL\" \"$REMOTE\"";
        _fileSettings.GetValue(expectedValueKey).Returns(command);

        _configurationManager.GetToolCommand(toolName, toolType).Should().Be(command);
        _fileSettings.Received(1).GetValue(Arg.Any<string>());
        _fileSettings.Received(1).GetValue(expectedValueKey);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("\t")]
    public void LoadDiffMergeToolConfig_should_throw_if_toolName_unset(string? toolName)
    {
        ((Action)(() => _configurationManager.LoadDiffMergeToolConfig(toolName!, ""))).Should()
            .Throw<ArgumentException>();
    }

    [Fact]
    public void LoadDiffMergeToolConfig_should_create_tool_config_with_userSuppliedPath_if_tool_unregistered()
    {
        DiffMergeToolConfiguration config =
            _configurationManager.LoadDiffMergeToolConfig("bla", @"c:\some\path\to the tool\bla.exe");

        config.Should().NotBeNull();
        config.ExeFileName.Should().Be("bla.exe");
        config.Path.Should().Be("c:/some/path/to the tool/bla.exe");
        config.DiffCommand.Should().BeEmpty();
        config.MergeCommand.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("\t")]
    public void LoadDiffMergeToolConfig_should_create_tool_config_if_tool_unregistered(string? userSuppliedPath)
    {
        DiffMergeToolConfiguration config = _configurationManager.LoadDiffMergeToolConfig("bla", userSuppliedPath);

        config.Should().NotBeNull();
        config.ExeFileName.Should().Be("bla.exe");
        config.Path.Should().Be(string.Empty);
        config.DiffCommand.Should().BeEmpty();
        config.MergeCommand.Should().BeEmpty();
    }

    [Fact]
    public void LoadDiffMergeToolConfig_should_create_tool_config_if_tool_unregistered_but_exists_path()
    {
        DiffMergeToolConfiguration config = _configurationManager.LoadDiffMergeToolConfig("notepad", null);

        config.Should().NotBeNull();
        config.ExeFileName.Should().Be("notepad.exe");
        config.Path.Length.Should().BeGreaterThan(0); // e.g. C:/WINDOWS/system32/notepad.exe
        config.DiffCommand.Should().BeEmpty();
        config.MergeCommand.Should().BeEmpty();
    }

    [Fact]
    public void LoadDiffMergeToolConfig_should_load_tool_config_if_tool_registered()
    {
        SemanticMerge tool = new();

        string toolPath = @"c:\some\path\to the tool\MyTool.exe";
        _fileSettings.GetValue($"mergetool.{tool.Name}.path").Returns(toolPath);
        _configurationManager = new DiffMergeToolConfigurationManager(() => _fileSettings, FindFileInFolders);

        DiffMergeToolConfiguration config = _configurationManager.LoadDiffMergeToolConfig(tool.Name, null);

        config.Should().NotBeNull();
        config.ExeFileName.Should().Be(tool.ExeFileName);
        config.Path.Should().Be(toolPath.ToPosixPath());
        config.DiffCommand.Should().Be(tool.DiffCommand);
        config.MergeCommand.Should().Be(tool.MergeCommand);

        return;

        string FindFileInFolders(string fileName, IEnumerable<string?> folders)
        {
            folders.Should().BeEquivalentTo(new[] { toolPath }.Union(tool.SearchPaths));
            return toolPath;
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("\t")]
    public void GetToolPath_should_return_empty_if_toolName_unset(string? toolName)
    {
        _fileSettings.GetValue(Arg.Any<string>()).Returns("");

        _configurationManager.GetToolPath(toolName, DiffMergeToolType.Merge).Should().BeEmpty();
        _fileSettings.Received(0).GetValue(Arg.Any<string>());
    }

    [Theory]
    [InlineData("bla", DiffMergeToolType.Diff, "difftool.bla.path")]
    [InlineData("bla", DiffMergeToolType.Merge, "mergetool.bla.path")]
    public void GetToolPath_should_return_command_for_toolName_if_set(string? toolName, DiffMergeToolType toolType,
        string expectedValueKey)
    {
        string toolPath = @"c:\some\path\to the tool\MyTool.exe";
        _fileSettings.GetValue(expectedValueKey).Returns(toolPath);

        _configurationManager.GetToolPath(toolName, toolType).Should().Be(toolPath);
        _fileSettings.Received(1).GetValue(Arg.Any<string>());
        _fileSettings.Received(1).GetValue(expectedValueKey);
    }

    [Theory]
    [InlineData(DiffMergeToolType.Diff, _diffToolKey, "difftool")]
    [InlineData(DiffMergeToolType.Merge, _mergeToolKey, "mergetool")]
    public void GetInfo(DiffMergeToolType toolType, string expectedToolKey, string expectedPrefix)
    {
        (string toolKey, string prefix) info = _configurationManager.GetTestAccessor().GetInfo(toolType);

        info.toolKey.Should().Be(expectedToolKey);
        info.prefix.Should().Be(expectedPrefix);
    }

    [Fact]
    public void GetToolSetting_should_return_empty_if_toolName_is_empty()
    {
        _fileSettings.GetValue(Arg.Any<string>()).Returns(string.Empty);
        string? settings = _configurationManager.GetTestAccessor()
            .GetToolSetting(string.Empty, DiffMergeToolType.Diff, "");

        settings.Should().BeEmpty();
        _fileSettings.Received(1).GetValue(Arg.Any<string>());
        _fileSettings.Received(1).GetValue(SettingKeyString.DiffToolKey);
    }

    [Theory]
    [InlineData(DiffMergeToolType.Diff, "difftool")]
    [InlineData(DiffMergeToolType.Merge, "mergetool")]
    public void GetToolSetting_should_load_setting_for_requested_toolName(DiffMergeToolType toolType,
        string expectedPrefix)
    {
        string? settings = _configurationManager.GetTestAccessor()
            .GetToolSetting(_diffToolName, toolType, "customSuffix");

        settings.Should().BeEmpty();
        _fileSettings.GetValue($"{expectedPrefix}.{_diffToolName}.customSuffix");
    }
}
