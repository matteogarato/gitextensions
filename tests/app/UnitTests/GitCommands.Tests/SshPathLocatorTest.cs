using System.IO.Abstractions;
using GitCommands;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace GitCommandsTests;

public class SshPathLocatorTest
{
    private readonly IFileSystem _fileSystem = null!;

    public SshPathLocatorTest()
    {
        _fileSystem = Substitute.For<IFileSystem>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("nul")]
    [InlineData(@"y:\unknown\dir")]
    [InlineData("$?")]
    public void GetSshFromGitDir_should_return_null_if_invalid_gitgir(string? gitdir)
    {
        SshPathLocator sshPathLocator = new(_fileSystem);
        sshPathLocator.GetSshFromGitDir(gitdir!).Should().BeNull();
    }

    [Fact]
    public void GetSshFromGitDir_should_return_null_if_system_access_throwing()
    {
        const string path = @"C:\";
        DirectoryBase directoryBase = Substitute.For<DirectoryBase>();
        directoryBase.GetParent(path).Throws<Exception>();
        _fileSystem.Directory.Returns(directoryBase);
        SshPathLocator sshPathLocator = new(_fileSystem);
        sshPathLocator.GetSshFromGitDir(path).Should().BeNull();
    }

    [Fact]
    public void GetSshFromGitDir_on_gitBinDir_having_no_ssh_exe_in_parent_directory_children_should_return_null()
    {
        string path = SetUpFileSystemWithSshExePathsAs();
        SshPathLocator sshPathLocator = new(_fileSystem);
        sshPathLocator.GetSshFromGitDir(path).Should().BeNull();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GetSshFromGitDir_on_gitBinDir_should_work_with_or_without_trailing_separator(bool withTrailingSeparator)
    {
        const string sshExe = @"C:\someotherdir\ssh.exe";
        string path = SetUpFileSystemWithSshExePathsAs(sshExe);
        SshPathLocator sshPathLocator = new(_fileSystem);
        sshPathLocator.GetSshFromGitDir(@"C:\someotherdir" + (withTrailingSeparator ? @"\" : "")).Should().BeNull();
    }

    private string SetUpFileSystemWithSshExePathsAs(params string[] sshExePaths)
    {
        const string path = @"C:\somedir";
        const string parentPath = @"C:\";
        DirectoryInfoBase gitBinDir = Substitute.For<DirectoryInfoBase>();
        gitBinDir.FullName.Returns(path);
        DirectoryInfoBase gitDir = Substitute.For<DirectoryInfoBase>();
        gitDir.FullName.Returns(parentPath);
        DirectoryBase directoryBase = Substitute.For<DirectoryBase>();
        directoryBase.GetParent(path).Returns(gitDir);

        // a single trailing separator is considered a sub-directory by Directory.GetParent
        directoryBase.GetParent(path + @"\").Returns(gitBinDir);

        directoryBase.EnumerateFiles(parentPath, "ssh.exe", SearchOption.AllDirectories).Returns(sshExePaths);
        _fileSystem.Directory.Returns(directoryBase);
        return path;
    }
}
