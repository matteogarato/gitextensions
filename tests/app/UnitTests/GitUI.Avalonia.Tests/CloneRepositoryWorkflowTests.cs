using System.ComponentModel.Design;
using System.IO.Abstractions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using GitCommands.Git;
using GitExtensions.Extensibility;
using GitExtensions.Extensibility.Git;
using GitExtUtils;
using GitUI.CommandsDialogs;
using Microsoft.VisualStudio.Threading;
using NSubstitute;
using IMessageBoxHost = GitExtensions.Shims.WinForms.IMessageBoxHost;
using IWin32Window = GitExtensions.Shims.WinForms.IWin32Window;
using MessageBoxButtons = GitExtensions.Shims.WinForms.MessageBoxButtons;
using MessageBoxDefaultButton = GitExtensions.Shims.WinForms.MessageBoxDefaultButton;
using MessageBoxIcon = GitExtensions.Shims.WinForms.MessageBoxIcon;
using ShimHost = GitExtensions.Shims.WinForms.ShimHost;

namespace GitUI.AvaloniaTests;

public sealed class CloneRepositoryWorkflowTests : IDisposable
{
    private readonly IGitExecutorProvider _executorProvider;
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"ge-clone-{Guid.NewGuid():N}");
    private readonly ServiceContainer _serviceContainer = new();

    public CloneRepositoryWorkflowTests()
    {
        ThreadHelper.JoinableTaskContext = new JoinableTaskContext();
        IFileSystem fileSystem = new FileSystem();
        GitDirectoryResolver gitDirectoryResolver = new(fileSystem);
        _serviceContainer.AddService(fileSystem);
        _serviceContainer.AddService<IGitDirectoryResolver>(gitDirectoryResolver);
        GitCommands.ServiceContainerRegistry.RegisterServices(_serviceContainer);
        _executorProvider = _serviceContainer.GetRequiredService<IGitExecutorProvider>();
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        _serviceContainer.Dispose();
        Directory.Delete(_root, true);
    }

    [Fact]
    public void BuildCloneCommand_should_clone_a_local_repository()
    {
        GitModule source = CreateRepository(Path.Combine(_root, "source"));
        Commit(source, "source commit");
        string destination = Path.Combine(_root, "cloned");
        Directory.CreateDirectory(destination);
        GitModule destinationModule = new(_executorProvider, destination);

        ExecutionResult result = destinationModule.GitExecutable.Execute(
            CloneRepositoryWorkflow.BuildCloneCommand(
                destinationModule,
                source.WorkingDir,
                destination,
                false,
                false),
            cancellationToken: TestContext.Current.CancellationToken);

        result.ExitedSuccessfully.Should().BeTrue(result.AllOutput);
        ((string)destinationModule.GitExecutable.GetOutput("rev-parse HEAD").Trim()).Should()
            .Be(source.GitExecutable.GetOutput("rev-parse HEAD").Trim());
        ((string)destinationModule.GitExecutable.GetOutput("config --get remote.origin.url").Trim()).Should()
            .Be(source.WorkingDir);
    }

    [Fact]
    public void BuildCloneCommand_should_reject_a_relative_destination()
    {
        GitModule module = new(_executorProvider, _root);

        Action buildCommand = () => CloneRepositoryWorkflow.BuildCloneCommand(
            module,
            "https://example.test/repo.git",
            "relative-path",
            false,
            false);

        buildCommand.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void BuildCloneCommand_should_clone_without_checking_out_files()
    {
        GitModule source = CreateRepository(Path.Combine(_root, "source"));
        File.WriteAllText(Path.Combine(source.WorkingDir, "tracked.txt"), "content");
        source.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "tracked.txt" });
        Commit(source, "source commit");
        string destination = Path.Combine(_root, "no checkout");
        Directory.CreateDirectory(destination);
        GitModule module = new(_executorProvider, destination);

        ArgumentString command = CloneRepositoryWorkflow.BuildCloneCommand(
            module, source.WorkingDir, destination, false, false, null);
        module.GitExecutable.Execute(command, cancellationToken: TestContext.Current.CancellationToken)
            .ThrowIfErrorExit();

        command.Arguments.Should().Contain("--no-checkout");
        File.Exists(Path.Combine(destination, "tracked.txt")).Should().BeFalse();
        module.GitExecutable.GetOutput("rev-parse HEAD").Trim()
            .Should().Be(source.GitExecutable.GetOutput("rev-parse HEAD").Trim());
        module.GitExecutable.GetOutput("show HEAD:tracked.txt").Trim().Should().Be("content");
    }

    [Fact]
    public void BuildCloneCommand_should_include_bare_and_submodule_options()
    {
        GitModule module = new(_executorProvider, _root);

        ArgumentString command = CloneRepositoryWorkflow.BuildCloneCommand(
            module,
            "https://example.test/repo.git",
            Path.Combine(_root, "cloned"),
            true,
            true);

        command.Arguments.Should().Contain("--bare");
        command.Arguments.Should().Contain("--recurse-submodules");
    }

    [Fact]
    public void BuildCloneCommand_should_clone_selected_branch_with_shallow_history()
    {
        GitModule source = CreateRepository(Path.Combine(_root, "source with spaces"));
        for (int i = 0; i < 4; i++)
        {
            Commit(source, $"commit-{i}");
        }

        source.GitExecutable.RunCommand(new GitArgumentBuilder("branch") { "feature" });
        source.GitExecutable.RunCommand(new GitArgumentBuilder("branch") { "other", "HEAD~1" });
        string destination = Path.Combine(_root, "shallow clone");
        Directory.CreateDirectory(destination);
        GitModule module = new(_executorProvider, destination);
        string sourceUri = new Uri(source.WorkingDir).AbsoluteUri;
        ArgumentString command = CloneRepositoryWorkflow.BuildCloneCommand(
            module, sourceUri, destination, false, false,
            "feature", 2, true);

        module.GitExecutable.Execute(command, cancellationToken: TestContext.Current.CancellationToken)
            .ThrowIfErrorExit();
        module.GitExecutable.GetOutput("symbolic-ref --short HEAD").Trim().Should().Be("feature");
        module.GitExecutable.GetOutput("rev-parse --is-shallow-repository").Trim().Should().Be("true");
        module.GitExecutable.GetOutput("rev-list --count HEAD").Trim().Should().Be("2");
        module.GitExecutable.GetOutput("branch -r").Should().Contain("origin/feature").And.NotContain("origin/other");
    }

    [Fact]
    public void BuildCloneCommand_should_validate_depth_and_quote_branch()
    {
        GitModule module = new(_executorProvider, _root);
        string destination = Path.Combine(_root, "cloned");
        Action zero = () => CloneRepositoryWorkflow.BuildCloneCommand(
            module, "https://example.test/repo.git", destination, false, false, depth: 0);
        zero.Should().Throw<ArgumentOutOfRangeException>();
        ArgumentString arguments = CloneRepositoryWorkflow.BuildCloneCommand(
            module, "https://example.test/repo.git", destination, false, false,
            "feature --bare", 3, false);
        arguments.Arguments.Should().Contain("--branch \"feature --bare\"")
            .And.Contain("--depth 3").And.Contain("--no-single-branch");
    }

    [AvaloniaFact]
    public void CloneRepositoryWindow_should_validate_depth_and_dispatch_selected_options()
    {
        IGitModule module = Substitute.For<IGitModule>();
        module.WorkingDir.Returns(_root);
        module.GetPathForGitExecution(Arg.Any<string?>()).Returns(call => call.ArgAt<string?>(0));
        IGitUiCommands commands = Substitute.For<IGitUiCommands>();
        commands.Module.Returns(module);
        commands.WithWorkingDirectory(Arg.Any<string>()).Returns(commands);
        commands.StartGitCommandProcessDialog(Arg.Any<IWin32Window>(), Arg.Any<ArgumentString>()).Returns(false);
        IMessageBoxHost originalMessageBoxHost;
        try
        {
            originalMessageBoxHost = ShimHost.MessageBoxHost;
        }
        catch (InvalidOperationException)
        {
            originalMessageBoxHost = Substitute.For<IMessageBoxHost>();
        }

        IMessageBoxHost messageBoxHost = Substitute.For<IMessageBoxHost>();
        ShimHost.MessageBoxHost = messageBoxHost;
        CloneRepositoryWindow window = new(commands, "https://example.test/repo.git");
        window.Show();
        try
        {
            Visual[] controls = window.GetVisualDescendants().ToArray();
            TextBox destination =
                controls.OfType<TextBox>().Single(control => control.Name == "txtRepositoryDirectory");
            TextBox branch = controls.OfType<TextBox>().Single(control => control.Name == "txtCloneBranch");
            TextBox depth = controls.OfType<TextBox>().Single(control => control.Name == "txtCloneDepth");
            ComboBox scope = controls.OfType<ComboBox>().Single(control => control.Name == "cbxCloneBranchScope");
            Button clone = controls.OfType<Button>().Single(control => control.Name == "btnClone");
            string path = Path.Combine(_root, "destination");
            destination.Text = path;
            branch.Text = "feature";
            depth.Text = "0";
            scope.SelectedIndex = 2;
            clone.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Directory.Exists(path).Should().BeFalse();
            messageBoxHost.Received(1).Show(window, TranslatedStrings.CloneDepthInvalid, TranslatedStrings.Error,
                MessageBoxButtons.OK, MessageBoxIcon.Error, MessageBoxDefaultButton.Button1);
            commands.DidNotReceive().WithWorkingDirectory(Arg.Any<string>());

            depth.Text = "2";
            clone.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            commands.Received(1).StartGitCommandProcessDialog(window, Arg.Is<ArgumentString>(arguments =>
                arguments.ToString().Contains("--branch \"feature\"")
                && arguments.ToString().Contains("--depth 2")
                && arguments.ToString().Contains("--no-single-branch")));
        }
        finally
        {
            window.Close();
            ShimHost.MessageBoxHost = originalMessageBoxHost;
        }
    }

    [AvaloniaFact]
    public void CloneRepositoryWindow_should_dispatch_no_checkout_without_branch_or_submodules()
    {
        bool originalInitializeSubmodules = AppSettings.CloneInitializeAllSubmodules;
        IGitModule module = Substitute.For<IGitModule>();
        module.WorkingDir.Returns(_root);
        module.GetPathForGitExecution(Arg.Any<string?>()).Returns(call => call.ArgAt<string?>(0));
        IGitUiCommands commands = Substitute.For<IGitUiCommands>();
        commands.Module.Returns(module);
        commands.WithWorkingDirectory(Arg.Any<string>()).Returns(commands);
        commands.StartGitCommandProcessDialog(Arg.Any<IWin32Window>(), Arg.Any<ArgumentString>()).Returns(false);
        AppSettings.CloneInitializeAllSubmodules = true;
        CloneRepositoryWindow window = new(commands, "https://example.test/repo.git");
        try
        {
            window.Show();
            Visual[] controls = window.GetVisualDescendants().ToArray();
            TextBox destination =
                controls.OfType<TextBox>().Single(control => control.Name == "txtRepositoryDirectory");
            TextBox branch = controls.OfType<TextBox>().Single(control => control.Name == "txtCloneBranch");
            CheckBox noCheckout = controls.OfType<CheckBox>().Single(control => control.Name == "chkCloneNoCheckout");
            CheckBox submodules = controls.OfType<CheckBox>()
                .Single(control => control.Name == "chkInitializeSubmodules");
            Button clone = controls.OfType<Button>().Single(control => control.Name == "btnClone");
            destination.Text = Path.Combine(_root, "destination");
            branch.Text = "feature";
            noCheckout.IsChecked = true;
            branch.IsEnabled.Should().BeFalse();
            submodules.IsEnabled.Should().BeFalse();
            submodules.IsChecked.Should().BeTrue();
            clone.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            commands.Received(1).StartGitCommandProcessDialog(window, Arg.Is<ArgumentString>(arguments =>
                arguments.ToString().Contains("--no-checkout")
                && !arguments.ToString().Contains("--branch")
                && !arguments.ToString().Contains("--recurse-submodules")));
            AppSettings.CloneInitializeAllSubmodules.Should().BeTrue();
            noCheckout.IsChecked = false;
            branch.IsEnabled.Should().BeTrue();
            branch.Text.Should().Be("feature");
            submodules.IsEnabled.Should().BeTrue();
            submodules.IsChecked.Should().BeTrue();
        }
        finally
        {
            window.Close();
            AppSettings.CloneInitializeAllSubmodules = originalInitializeSubmodules;
        }
    }

    private GitModule CreateRepository(string path)
    {
        Directory.CreateDirectory(path);
        GitModule module = new(_executorProvider, path);
        module.Init(false, false);
        module.SetSetting("user.name", "Avalonia Test");
        module.SetSetting("user.email", "avalonia@example.com");
        module.SetSetting("core.safecrlf", "false");
        return module;
    }

    private static void Commit(GitModule module, string message)
    {
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit")
        {
            "--quiet", "--allow-empty", "-m", message.Quote()
        });
    }
}
