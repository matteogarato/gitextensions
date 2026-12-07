using System.IO.Abstractions;
using GitCommands;
using NSubstitute;

namespace GitCommandsTests;

public class FileAssociatedIconProviderTests
{
    private readonly FileBase _file = null!;
    private readonly IFileSystem _fileSystem = null!;
    private FileAssociatedIconProvider _iconProvider = null!;

    public FileAssociatedIconProviderTests()
    {
        _file = Substitute.For<FileBase>();
        _fileSystem = Substitute.For<IFileSystem>();
        _fileSystem.File.Returns(_file);
        _iconProvider = new FileAssociatedIconProvider(_fileSystem);
        FileAssociatedIconProvider.ResetCache();
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", "")]
    public void Get_should_return_null_if_path_null_or_empty(string? workingDirectory, string? relativeFilePath)
    {
        _iconProvider.Get(workingDirectory!, relativeFilePath!).Should().BeNull();
    }

    [Fact]
    public void Get_should_return_null_for_extensionless_file()
    {
        _iconProvider.Get(@"c:\folder", "file").Should().BeNull();
    }

    [Fact]
    public void Get_if_file_does_not_exist_create_temp()
    {
        const string folder = @"c:\non_existent_folder";
        const string file = @"file.txt";
        _file.Exists(file).Returns(false);

        _iconProvider.Get(folder, file).Should().BeNull();

        string tempPath = Path.Combine(Path.GetTempPath(), file);
        _file.Received(1).WriteAllText(tempPath, string.Empty);
    }

    [Fact]
    public void Get_if_temp_file_cant_be_delete_ignore()
    {
        const string folder = @"c:\non_existent_folder";
        const string file = @"file.txt";
        _file.Exists(Arg.Any<string>()).Returns(false);
        _file.When(x => x.Delete(Arg.Any<string>()))
            .Do(x => throw new DivideByZeroException("boom"));

        _iconProvider.Get(folder, file).Should().BeNull();

        string tempPath = Path.Combine(Path.GetTempPath(), file);
        _file.Received(1).WriteAllText(tempPath, string.Empty);
    }

    [Fact]
    public void Get_should_add_entry_for_extension_once()
    {
        _iconProvider = new FileAssociatedIconProvider(); // use real file system
        FileAssociatedIconProvider.ResetCache();

        string tempFile = Path.GetTempFileName();
        string? folder = Path.GetDirectoryName(tempFile);
        string file = Path.GetFileName(tempFile);

        FileAssociatedIconProvider.CacheCount.Should().Be(0);
        _iconProvider.Get(folder!, file);
        _iconProvider.Get(folder!, file);
        _iconProvider.Get(folder!, file);
        _iconProvider.Get(folder!, file);
        FileAssociatedIconProvider.CacheCount.Should().Be(1);

        try
        {
            File.Delete(tempFile);
        }
        catch
        {
            // do nothing
        }
    }
}
