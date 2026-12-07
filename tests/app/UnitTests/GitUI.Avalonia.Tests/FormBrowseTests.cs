using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Diagnostics;
using System.IO.Abstractions;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using AvaloniaEdit;
using GitCommands;
using GitCommands.Git;
using GitCommands.Remotes;
using GitCommands.UserRepositoryHistory;
using GitExtensions.Extensibility;
using GitExtensions.Extensibility.Git;
using GitExtUtils;
using GitUI.CommandsDialogs;
using GitUI.Editor;
using GitUI.Hotkey;
using GitUI.LeftPanel;
using GitUI.ScriptsEngine;
using GitUI.UserControls;
using GitUI.UserControls.RevisionGrid;
using Microsoft.VisualStudio.Threading;
using NSubstitute;
using ResourceManager;
using DialogResult = GitExtensions.Shims.WinForms.DialogResult;
using IMessageBoxHost = GitExtensions.Shims.WinForms.IMessageBoxHost;
using IWin32Window = GitExtensions.Shims.WinForms.IWin32Window;
using Keys = GitExtensions.Shims.WinForms.Keys;
using MessageBoxButtons = GitExtensions.Shims.WinForms.MessageBoxButtons;
using MessageBoxDefaultButton = GitExtensions.Shims.WinForms.MessageBoxDefaultButton;
using MessageBoxIcon = GitExtensions.Shims.WinForms.MessageBoxIcon;
using ShimHost = GitExtensions.Shims.WinForms.ShimHost;

namespace GitUI.AvaloniaTests;

public sealed class FormBrowseTests : IDisposable
{
    private readonly ServiceContainer _serviceContainer = null!;
    private readonly string _workingDirectory = null!;

    public FormBrowseTests()
    {
        AvaloniaSynchronizationContext.InstallIfNeeded();
        ThreadHelper.JoinableTaskContext = new JoinableTaskContext();

        _serviceContainer = new ServiceContainer();
        GitExtUtils.ServiceContainerRegistry.RegisterServices(_serviceContainer);

        FileSystem fileSystem = new();
        GitDirectoryResolver gitDirectoryResolver = new(fileSystem);
        RepositoryDescriptionProvider repositoryDescriptionProvider = new(gitDirectoryResolver);
        _serviceContainer.AddService<IFileSystem>(fileSystem);
        _serviceContainer.AddService<IGitDirectoryResolver>(gitDirectoryResolver);
        _serviceContainer.AddService<IRepositoryDescriptionProvider>(repositoryDescriptionProvider);
        _serviceContainer.AddService<IAppTitleGenerator>(new AppTitleGenerator(repositoryDescriptionProvider));
        _serviceContainer.AddService<ILinkFactory>(new LinkFactory());
        GitCommands.ServiceContainerRegistry.RegisterServices(_serviceContainer);
        ServiceContainerRegistry.RegisterServices(_serviceContainer);

        _workingDirectory = Path.Combine(Path.GetTempPath(), $"GitExtensions.Avalonia.Tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_workingDirectory);
    }

    public void Dispose()
    {
        _serviceContainer.Dispose();
        Directory.Delete(_workingDirectory, true);
    }

    [Fact]
    public void InitRepositoryWorkflow_Initialize_should_create_a_working_repository()
    {
        string repositoryPath = Path.Combine(_workingDirectory, "new repository");

        GitModule repository = InitRepositoryWorkflow.Initialize(
            _serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            repositoryPath,
            false);

        repository.IsValidGitWorkingDir().Should().BeTrue();
        ((string?)GitModule.TryFindGitWorkingDir(repositoryPath)).Should().NotBeNull();
        File.Exists(Path.Combine(repositoryPath, ".git", "HEAD")).Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_load_and_select_a_registered_commit_template()
    {
        GitModule module = CreateRepositoryWithRemote();
        GitUiCommands commands = new(_serviceContainer, module);
        string key = $"template-{Guid.NewGuid():N}";
        string secondKey = $"template-{Guid.NewGuid():N}";
        string regexKey = $"template-{Guid.NewGuid():N}";
        string invalidKey = $"template-{Guid.NewGuid():N}";
        commands.AddCommitTemplate(key, () => "registered message", null);
        commands.AddCommitTemplate(regexKey, () => "branch: {{(.*)}}[1]", null, isRegex: true);
        commands.AddCommitTemplate(invalidKey, () => "{{(}}", null, isRegex: true);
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
        FormBrowse form = new(commands);
        try
        {
            form.Show();
            TabControl fileListTabs = form.FindControl<TabControl>("fileListTabs")
                                      ?? throw new InvalidOperationException("File list tabs were not created.");
            fileListTabs.SelectedItem = form.FindControl<TabItem>("workingTreeTab")
                                        ?? throw new InvalidOperationException("Working tree tab was not created.");
            WorkingTreePanel panel = form.FindControl<WorkingTreePanel>("workingTreePanel")
                                     ?? throw new InvalidOperationException("Working tree panel was not created.");
            ComboBox selector = panel.FindControl<ComboBox>("cbxCommitTemplates")
                                ?? throw new InvalidOperationException("Template selector was not created.");

            await WaitUntilAsync(() => selector.Items.OfType<CommitTemplateItem>().Any(item => item.Name == key));
            selector.SelectedItem = selector.Items.OfType<CommitTemplateItem>().Single(item => item.Name == key);

            panel.CommitMessage.Should().Be("registered message");
            TextBox message = panel.FindControl<TextBox>("txtCommitMessage")
                              ?? throw new InvalidOperationException("Commit message editor was not created.");
            message.Text = "edited message";
            commands.AddCommitTemplate(secondKey, () => "second template", null);
            selector.IsDropDownOpen = true;
            await WaitUntilAsync(() => selector.Items.OfType<CommitTemplateItem>().Any(item => item.Name == secondKey));
            panel.CommitMessage.Should().Be("edited message");
            selector.SelectedItem.Should().BeOfType<CommitTemplateItem>().Which.Name.Should().Be(key);

            commands.RemoveCommitTemplate(key);
            selector.IsDropDownOpen = false;
            selector.IsDropDownOpen = true;
            await WaitUntilAsync(() => selector.Items.OfType<CommitTemplateItem>().All(item => item.Name != key));
            panel.CommitMessage.Should().Be("edited message");
            selector.SelectedItem = selector.Items.OfType<CommitTemplateItem>().Single(item => item.Name == regexKey);
            panel.CommitMessage.Should().Be($"branch: {module.GetSelectedBranch()}");
            selector.SelectedItem = selector.Items.OfType<CommitTemplateItem>().Single(item => item.Name == invalidKey);
            panel.CommitMessage.Should().Be($"branch: {module.GetSelectedBranch()}");
            selector.SelectedItem.Should().BeNull();
            messageBoxHost.Received(1).Show(
                form,
                Arg.Is<string>(text => text.Contains("RegexParseException", StringComparison.Ordinal)),
                TranslatedStrings.Error,
                MessageBoxButtons.OK,
                MessageBoxIcon.Error,
                MessageBoxDefaultButton.Button1);
        }
        finally
        {
            form.Close();
            commands.RemoveCommitTemplate(key);
            commands.RemoveCommitTemplate(secondKey);
            commands.RemoveCommitTemplate(regexKey);
            commands.RemoveCommitTemplate(invalidKey);
            ShimHost.MessageBoxHost = originalMessageBoxHost;
        }
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_refresh_saved_commit_templates_without_showing_empty_slots()
    {
        string originalTemplates = AppSettings.CommitTemplates;
        GitModule module = CreateRepositoryWithRemote();
        GitUiCommands commands = new(_serviceContainer, module);
        CommitTemplateItem.SaveToSettings(
            [new CommitTemplateItem("saved", "initial", null, false), new CommitTemplateItem("", "", null, false)]);
        FormBrowse form = new(commands);
        try
        {
            form.Show();
            TabControl fileListTabs = form.FindControl<TabControl>("fileListTabs")
                                      ?? throw new InvalidOperationException("File list tabs were not created.");
            fileListTabs.SelectedItem = form.FindControl<TabItem>("workingTreeTab")
                                        ?? throw new InvalidOperationException("Working tree tab was not created.");
            WorkingTreePanel panel = form.FindControl<WorkingTreePanel>("workingTreePanel")
                                     ?? throw new InvalidOperationException("Working tree panel was not created.");
            ComboBox selector = panel.FindControl<ComboBox>("cbxCommitTemplates")
                                ?? throw new InvalidOperationException("Template selector was not created.");
            await WaitUntilAsync(() => selector.Items.OfType<CommitTemplateItem>().Any(item => item.Name == "saved"));
            selector.Items.OfType<CommitTemplateItem>().Should().NotContain(item => string.IsNullOrEmpty(item.Name));
            selector.SelectedItem = selector.Items.OfType<CommitTemplateItem>().Single(item => item.Name == "saved");
            panel.CommitMessage.Should().Be("initial");
            CommitTemplateItem.SaveToSettings(
            [
                new CommitTemplateItem("updated", "branch {{(.*)}}", null, true),
                new CommitTemplateItem("", "", null, false)
            ]);
            selector.IsDropDownOpen = true;
            await WaitUntilAsync(() => selector.Items.OfType<CommitTemplateItem>().Any(item => item.Name == "updated"));
            panel.CommitMessage.Should().Be("initial");
            selector.Items.OfType<CommitTemplateItem>().Should().NotContain(item => string.IsNullOrEmpty(item.Name));
            selector.SelectedItem = selector.Items.OfType<CommitTemplateItem>().Single(item => item.Name == "updated");
            panel.CommitMessage.Should().Be($"branch {module.GetSelectedBranch()}");
        }
        finally
        {
            form.Close();
            AppSettings.CommitTemplates = originalTemplates;
        }
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task FormBrowse_OpenUserManualAsync_should_launch_or_report_failure(int outcome)
    {
        ILauncher launcher = Substitute.For<ILauncher>();
        Uri uri = new("https://example.test/manual/");
        launcher.LaunchUriAsync(uri).Returns(outcome switch
        {
            0 => Task.FromResult(true),
            1 => Task.FromResult(false),
            _ => Task.FromException<bool>(new IOException("Launcher unavailable"))
        });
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
        FormBrowse form = new(CreateCommands(CreateRepositoryWithRemote(), true));
        try
        {
            MenuItem help = form.FindControl<MenuItem>("helpMenuItem")
                            ?? throw new InvalidOperationException("The help menu was not created.");
            MenuItem manual = form.FindControl<MenuItem>("userManualMenuItem")
                              ?? throw new InvalidOperationException("The manual menu item was not created.");
            help.IsEnabled.Should().BeTrue();
            manual.IsEnabled.Should().BeTrue();
            await form.OpenUserManualAsync(launcher, uri);
            await launcher.Received(1).LaunchUriAsync(uri);
            messageBoxHost.Received(outcome == 0 ? 0 : 1).Show(
                form,
                Arg.Is<string>(text => text.Contains(uri.ToString(), StringComparison.Ordinal)),
                TranslatedStrings.Error,
                MessageBoxButtons.OK,
                MessageBoxIcon.Error,
                MessageBoxDefaultButton.Button1);
        }
        finally
        {
            form.Close();
            ShimHost.MessageBoxHost = originalMessageBoxHost;
        }
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_open_bundled_change_log()
    {
        FormBrowse form = new(CreateCommands(CreateRepositoryWithRemote(), true));
        try
        {
            form.Show();
            MenuItem menu = form.FindControl<MenuItem>("changeLogMenuItem")
                            ?? throw new InvalidOperationException("The change log menu was not created.");
            menu.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<ChangeLogWindow>().Any());
            ChangeLogWindow window = form.OwnedWindows.OfType<ChangeLogWindow>().Single();
            TextBox text = (TextBox)window.Content!;
            text.IsReadOnly.Should().BeTrue();
            text.Text.Should().StartWith("Changelog").And.Contain("### Version");
            window.Close();
        }
        finally
        {
            form.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task FormBrowse_OpenDonationPageAsync_should_launch_or_report_failure(int outcome)
    {
        ILauncher launcher = Substitute.For<ILauncher>();
        Uri uri = new("https://opencollective.com/gitextensions");
        launcher.LaunchUriAsync(uri).Returns(outcome switch
        {
            0 => Task.FromResult(true),
            1 => Task.FromResult(false),
            _ => Task.FromException<bool>(new IOException("Launcher unavailable"))
        });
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
        FormBrowse form = new(CreateCommands(CreateRepositoryWithRemote(), true));
        try
        {
            MenuItem menu = form.FindControl<MenuItem>("donateMenuItem")
                            ?? throw new InvalidOperationException("The donate menu was not created.");
            menu.IsEnabled.Should().BeTrue();
            await form.OpenDonationPageAsync(launcher);
            await launcher.Received(1).LaunchUriAsync(uri);
            messageBoxHost.Received(outcome == 0 ? 0 : 1).Show(
                form,
                Arg.Is<string>(text => text.Contains(uri.ToString(), StringComparison.Ordinal)),
                TranslatedStrings.Error,
                MessageBoxButtons.OK,
                MessageBoxIcon.Error,
                MessageBoxDefaultButton.Button1);
        }
        finally
        {
            form.Close();
            ShimHost.MessageBoxHost = originalMessageBoxHost;
        }
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_open_about_and_copy_environment_information()
    {
        GitModule module = CreateRepositoryWithRemote();
        string gitVersion = module.GitExecutable.Execute(new GitArgumentBuilder("--version")).StandardOutput.Trim();
        FormBrowse form = new(CreateCommands(module, true));
        try
        {
            form.Show();
            MenuItem about = form.FindControl<MenuItem>("aboutMenuItem")
                             ?? throw new InvalidOperationException("The About menu was not created.");
            about.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<AboutWindow>().Any());
            AboutWindow dialog = form.OwnedWindows.OfType<AboutWindow>().Single();
            StackPanel content = (StackPanel)dialog.Content!;
            TextBox information = content.Children.OfType<TextBox>().Single();
            await WaitUntilAsync(() => information.Text?.Contains(gitVersion, StringComparison.Ordinal) == true);
            information.Text.Should().Contain(AppSettings.ProductVersion);
            information.Text.Should().Contain(RuntimeInformation.FrameworkDescription);
            information.Text.Should().Contain(RuntimeInformation.OSDescription);

            Button[] buttons = content.Children.OfType<StackPanel>().Single().Children.OfType<Button>().ToArray();
            buttons[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            TextBlock status = content.Children.OfType<TextBlock>().Last();
            await WaitUntilAsync(() => status.Text == TranslatedStrings.AboutCopied);
            IClipboard clipboard =
                dialog.Clipboard ?? throw new InvalidOperationException("Clipboard is not available.");
            (await clipboard.TryGetTextAsync()).Should().Be(information.Text);
            buttons[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => !form.OwnedWindows.OfType<AboutWindow>().Any());
        }
        finally
        {
            form.Close();
        }
    }

    [AvaloniaFact]
    public async Task AboutWindow_should_report_git_version_failure()
    {
        IGitModule module = Substitute.For<IGitModule>();
        module.GitExecutable.Returns(_ => throw new InvalidOperationException("Git is unavailable"));
        AboutWindow window = new(module);
        try
        {
            window.Show();
            TextBox information = ((StackPanel)window.Content!).Children.OfType<TextBox>().Single();
            await WaitUntilAsync(() =>
                information.Text?.Contains("Git is unavailable", StringComparison.Ordinal) == true);
            information.Text.Should()
                .Contain(string.Format(TranslatedStrings.AboutGitVersionFailed, "Git is unavailable"));
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void SetSparseCheckout_should_reject_missing_or_unrepresentable_directories()
    {
        Action empty = () => Commands.SetSparseCheckout([]);
        Action whitespace = () => Commands.SetSparseCheckout([" "]);
        Action newline = () => Commands.SetSparseCheckout(["a\nb"]);
        Action nul = () => Commands.SetSparseCheckout(["a\0b"]);
        empty.Should().Throw<ArgumentException>();
        whitespace.Should().Throw<ArgumentException>();
        newline.Should().Throw<ArgumentException>();
        nul.Should().Throw<ArgumentException>();
    }

    [AvaloniaFact]
    public async Task SparseCheckout_should_apply_and_disable_cone_mode_without_losing_local_files()
    {
        GitModule module = CreateRepositoryWithRemote();
        foreach (string directory in new[] { "keep space", "-dash", "excluded", "dirty" })
        {
            Directory.CreateDirectory(Path.Combine(_workingDirectory, directory));
            File.WriteAllText(Path.Combine(_workingDirectory, directory, "file.txt"), "committed\n");
        }

        module.GitExecutable.Execute(new GitArgumentBuilder("add") { "--all" }).ThrowIfErrorExit();
        module.GitExecutable.Execute(new GitArgumentBuilder("-c")
        {
            "commit.gpgsign=false",
            "commit",
            "--quiet",
            "-m",
            "directories"
        }).ThrowIfErrorExit();
        File.WriteAllText(Path.Combine(_workingDirectory, "dirty", "file.txt"), "modified\n");
        File.WriteAllText(Path.Combine(_workingDirectory, "excluded", "untracked.txt"), "untracked\n");
        (await SparseCheckoutWorkflow.IsEnabledAsync(module, TestContext.Current.CancellationToken)).Should().BeFalse();
        IGitCommand enable = Commands.SetSparseCheckout(["keep space", "-dash"]);
        enable.ChangesRepoState.Should().BeTrue();
        enable.AccessesRemote.Should().BeFalse();
        module.GitExecutable.Execute(enable.Arguments).ThrowIfErrorExit();
        (await SparseCheckoutWorkflow.IsEnabledAsync(module, TestContext.Current.CancellationToken)).Should().BeTrue();
        File.Exists(Path.Combine(_workingDirectory, "keep space", "file.txt")).Should().BeTrue();
        File.Exists(Path.Combine(_workingDirectory, "-dash", "file.txt")).Should().BeTrue();
        File.Exists(Path.Combine(_workingDirectory, "excluded", "file.txt")).Should().BeFalse();
        File.ReadAllText(Path.Combine(_workingDirectory, "excluded", "untracked.txt")).Should().Be("untracked\n");
        File.ReadAllText(Path.Combine(_workingDirectory, "dirty", "file.txt")).Should().Be("modified\n");
        File.Exists(Path.Combine(_workingDirectory, "tracked.txt")).Should().BeTrue();

        IGitCommand disable = Commands.DisableSparseCheckout();
        disable.ChangesRepoState.Should().BeTrue();
        disable.AccessesRemote.Should().BeFalse();
        module.GitExecutable.Execute(disable.Arguments).ThrowIfErrorExit();
        (await SparseCheckoutWorkflow.IsEnabledAsync(module, TestContext.Current.CancellationToken)).Should().BeFalse();
        File.Exists(Path.Combine(_workingDirectory, "excluded", "file.txt")).Should().BeTrue();
        File.ReadAllText(Path.Combine(_workingDirectory, "dirty", "file.txt")).Should().Be("modified\n");
        File.ReadAllText(Path.Combine(_workingDirectory, "excluded", "untracked.txt")).Should().Be("untracked\n");
    }

    [AvaloniaFact]
    public async Task SparseCheckout_should_apply_to_the_linked_worktree_without_sparsifying_the_main_worktree()
    {
        GitModule module = CreateRepositoryWithRemote();
        Directory.CreateDirectory(Path.Combine(_workingDirectory, "included"));
        Directory.CreateDirectory(Path.Combine(_workingDirectory, "excluded"));
        File.WriteAllText(Path.Combine(_workingDirectory, "included", "file.txt"), "included\n");
        File.WriteAllText(Path.Combine(_workingDirectory, "excluded", "file.txt"), "excluded\n");
        module.GitExecutable.Execute(new GitArgumentBuilder("add") { "--all" }).ThrowIfErrorExit();
        module.GitExecutable.Execute(new GitArgumentBuilder("-c")
        {
            "commit.gpgsign=false",
            "commit",
            "--quiet",
            "-m",
            "directories"
        }).ThrowIfErrorExit();
        string worktreePath = Path.Combine(_workingDirectory, "linked worktree");
        module.GitExecutable.Execute(new GitArgumentBuilder("worktree")
        {
            "add", "--quiet", "--detach", worktreePath.Quote()
        }).ThrowIfErrorExit();
        GitModule linked = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            worktreePath);
        linked.GitExecutable.Execute(Commands.SetSparseCheckout(["included"]).Arguments).ThrowIfErrorExit();

        (await SparseCheckoutWorkflow.IsEnabledAsync(linked, TestContext.Current.CancellationToken)).Should().BeTrue();
        (await SparseCheckoutWorkflow.IsEnabledAsync(module, TestContext.Current.CancellationToken)).Should().BeFalse();
        File.Exists(Path.Combine(worktreePath, "included", "file.txt")).Should().BeTrue();
        File.Exists(Path.Combine(worktreePath, "excluded", "file.txt")).Should().BeFalse();
        File.Exists(Path.Combine(_workingDirectory, "excluded", "file.txt")).Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task SparseCheckoutWindow_should_confirm_and_recheck_state_before_enabling()
    {
        GitModule module = CreateRepositoryWithRemote();
        IGitUiCommands commands = CreateCommands(module, true);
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
        messageBoxHost.Show(Arg.Any<IWin32Window>(), TranslatedStrings.SparseEnableConfirm,
                TranslatedStrings.SparseTitle,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2)
            .Returns(DialogResult.No, DialogResult.Yes, DialogResult.Yes);
        ShimHost.MessageBoxHost = messageBoxHost;
        FormBrowse form = new(commands);
        try
        {
            form.Show();
            MenuItem menu = form.FindControl<MenuItem>("sparseCheckoutMenuItem")
                            ?? throw new InvalidOperationException("The sparse checkout menu was not created.");
            await WaitUntilAsync(() => menu.IsEnabled);
            menu.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<SparseCheckoutWindow>().Any());
            SparseCheckoutWindow dialog = form.OwnedWindows.OfType<SparseCheckoutWindow>().Single();
            StackPanel panel = (StackPanel)dialog.Content!;
            TextBox directories = panel.Children.OfType<TextBox>().Single();
            TextBlock state = panel.Children.OfType<TextBlock>().Single(item => item.Name == "lblSparseState");
            TextBlock status = panel.Children.OfType<TextBlock>().Single(item => item.Name == "lblSparseStatus");
            Button[] buttons = panel.Children.OfType<StackPanel>().Single().Children.OfType<Button>().ToArray();
            await WaitUntilAsync(() => state.Text == TranslatedStrings.SparseDisabled);
            directories.Text = "keep space\n-dash";
            buttons[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            commands.DidNotReceive().StartCommandLineProcessDialog(Arg.Any<IWin32Window>(), Arg.Any<IGitCommand>());

            module.GitExecutable.Execute(new GitArgumentBuilder("config") { "--local", "core.sparseCheckout", "true" })
                .ThrowIfErrorExit();
            buttons[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => status.Text == TranslatedStrings.SparseStateChanged);
            state.Text.Should().Be(TranslatedStrings.SparseEnabled);
            buttons[1].IsEnabled.Should().BeFalse();
            buttons[2].IsEnabled.Should().BeTrue();
            commands.DidNotReceive().StartCommandLineProcessDialog(Arg.Any<IWin32Window>(), Arg.Any<IGitCommand>());

            module.GitExecutable.Execute(new GitArgumentBuilder("config") { "--local", "core.sparseCheckout", "false" })
                .ThrowIfErrorExit();
            buttons[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => state.Text == TranslatedStrings.SparseDisabled);
            buttons[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => !form.OwnedWindows.OfType<SparseCheckoutWindow>().Any());
            commands.Received(1).StartCommandLineProcessDialog(dialog,
                Arg.Is<IGitCommand>(command =>
                    command.Arguments == "sparse-checkout set --cone -- \"keep space\" \"-dash\""
                    && command.ChangesRepoState && !command.AccessesRemote));
        }
        finally
        {
            form.Close();
            ShimHost.MessageBoxHost = originalMessageBoxHost;
        }
    }

    [AvaloniaFact]
    public async Task SparseCheckoutWindow_should_protect_existing_non_cone_rules_and_confirm_disabling()
    {
        GitModule module = CreateRepositoryWithRemote();
        module.GitExecutable.Execute(new GitArgumentBuilder("sparse-checkout")
        {
            "set", "--no-cone", "--", "\"/tracked.txt\""
        }).ThrowIfErrorExit();
        IGitUiCommands commands = CreateCommands(module, true);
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
        messageBoxHost.Show(Arg.Any<IWin32Window>(), TranslatedStrings.SparseDisableConfirm,
                TranslatedStrings.SparseTitle,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2)
            .Returns(DialogResult.No, DialogResult.Yes);
        ShimHost.MessageBoxHost = messageBoxHost;
        SparseCheckoutWindow window = new(commands);
        try
        {
            window.Show();
            StackPanel panel = (StackPanel)window.Content!;
            TextBlock state = panel.Children.OfType<TextBlock>().Single(item => item.Name == "lblSparseState");
            TextBox directories = panel.Children.OfType<TextBox>().Single();
            Button[] buttons = panel.Children.OfType<StackPanel>().Single().Children.OfType<Button>().ToArray();
            await WaitUntilAsync(() => state.Text == TranslatedStrings.SparseEnabled);
            directories.IsEnabled.Should().BeFalse();
            buttons[1].IsEnabled.Should().BeFalse();
            buttons[2].IsEnabled.Should().BeTrue();
            buttons[2].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            commands.DidNotReceive().StartCommandLineProcessDialog(Arg.Any<IWin32Window>(), Arg.Any<IGitCommand>());
            buttons[2].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => !window.IsVisible);
            commands.Received(1).StartCommandLineProcessDialog(window,
                Arg.Is<IGitCommand>(command =>
                    command.Arguments == "sparse-checkout disable" && command.ChangesRepoState));
        }
        finally
        {
            window.Close();
            ShimHost.MessageBoxHost = originalMessageBoxHost;
        }
    }

    [AvaloniaFact]
    public async Task SparseCheckoutWindow_should_require_refresh_after_a_failed_operation()
    {
        GitModule module = CreateRepositoryWithRemote();
        IGitUiCommands commands = CreateCommands(module, false);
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
        messageBoxHost.Show(Arg.Any<IWin32Window>(), TranslatedStrings.SparseEnableConfirm,
                TranslatedStrings.SparseTitle,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2)
            .Returns(DialogResult.Yes);
        ShimHost.MessageBoxHost = messageBoxHost;
        SparseCheckoutWindow window = new(commands);
        try
        {
            window.Show();
            StackPanel panel = (StackPanel)window.Content!;
            TextBlock state = panel.Children.OfType<TextBlock>().Single(item => item.Name == "lblSparseState");
            TextBlock status = panel.Children.OfType<TextBlock>().Single(item => item.Name == "lblSparseStatus");
            Button[] buttons = panel.Children.OfType<StackPanel>().Single().Children.OfType<Button>().ToArray();
            await WaitUntilAsync(() => state.Text == TranslatedStrings.SparseDisabled);
            panel.Children.OfType<TextBox>().Single().Text = "directory";
            buttons[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => status.Text == TranslatedStrings.SparseRefreshAfterFailure);
            state.Text.Should().Be(TranslatedStrings.SparseUnknown);
            buttons[1].IsEnabled.Should().BeFalse();
            buttons[2].IsEnabled.Should().BeFalse();
            commands.RepoChangedNotifier.Received(1).Notify();
            buttons[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => state.Text == TranslatedStrings.SparseDisabled);
            buttons[1].IsEnabled.Should().BeTrue();
        }
        finally
        {
            window.Close();
            ShimHost.MessageBoxHost = originalMessageBoxHost;
        }
    }

    [AvaloniaFact]
    public async Task SparseCheckoutWorkflow_should_report_invalid_configuration()
    {
        GitModule module = CreateRepositoryWithRemote();
        module.GitExecutable.Execute(new GitArgumentBuilder("config") { "--local", "core.sparseCheckout", "invalid" })
            .ThrowIfErrorExit();
        Func<Task> load = async () =>
            await SparseCheckoutWorkflow.IsEnabledAsync(module, TestContext.Current.CancellationToken);
        await load.Should().ThrowAsync<ExternalOperationException>();
    }

    [Fact]
    public void InitRepositoryWorkflow_Initialize_should_create_a_bare_repository()
    {
        string repositoryPath = Path.Combine(_workingDirectory, "bare repository");

        GitModule repository = InitRepositoryWorkflow.Initialize(
            _serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            repositoryPath,
            true);

        repository.IsValidGitWorkingDir().Should().BeTrue();
        ((string?)GitModule.TryFindGitWorkingDir(repositoryPath)).Should().NotBeNull();
        File.Exists(Path.Combine(repositoryPath, "HEAD")).Should().BeTrue();
        Directory.Exists(Path.Combine(repositoryPath, ".git")).Should().BeFalse();
    }

    [Fact]
    public void ReflogWorkflow_should_build_reset_and_branch_commands_for_an_entry()
    {
        const string sha = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        ReflogEntry entry = new(ObjectId.Parse(sha), "HEAD@{3}", "commit: lost work");

        ReflogWorkflow.BuildResetTo(entry, ResetMode.Hard).ToString().Should().Contain("reset --hard").And.Contain(sha);
        ReflogWorkflow.BuildCreateBranch("rescued", entry).ToString().Should().Contain("rescued").And.Contain(sha);
    }

    [Fact]
    public void ReflogWorkflow_Parse_should_preserve_action_colons_and_skip_invalid_lines()
    {
        ObjectId sha = ObjectId.Parse(new string('a', 40));
        string output = $"{sha} HEAD@{{0}}: commit: initial: message{Environment.NewLine}invalid line";

        IReadOnlyList<ReflogEntry> entries = ReflogWorkflow.Parse(output);

        entries.Should().ContainSingle();
        entries[0].Sha.Should().Be(sha);
        entries[0].Reference.Should().Be("HEAD@{0}");
        entries[0].Action.Should().Be("commit: initial: message");
    }

    [Fact]
    public void ReflogWorkflow_Read_should_return_entries_from_a_real_repository()
    {
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Avalonia Test");
        module.SetSetting("user.email", "avalonia@example.com");
        File.WriteAllText(Path.Combine(_workingDirectory, "tracked.txt"), "content");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", "tracked.txt" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "initial" });
        ObjectId head = module.GetCurrentCheckout();

        IReadOnlyList<ReflogEntry> entries = ReflogWorkflow.Read(module, "HEAD");

        entries.Select(entry => entry.Sha).Should().Contain(head);
        entries.Any(entry =>
                entry.Reference == "HEAD@{0}" && entry.Action.Contains("initial", StringComparison.Ordinal))
            .Should().BeTrue();
    }

    [Fact]
    public void PatchWorkflow_should_create_a_patch_for_a_selected_revision()
    {
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Avalonia Test");
        module.SetSetting("user.email", "avalonia@example.com");
        const string fileName = "patch-target.txt";
        string filePath = Path.Combine(_workingDirectory, fileName);
        File.WriteAllText(filePath, "base\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", fileName });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "base" });
        ObjectId parent = module.GetCurrentCheckout();

        File.WriteAllText(filePath, "patched\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", fileName });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "patch-source" });
        ObjectId revision = module.GetCurrentCheckout();
        string outputDirectory = Path.Combine(_workingDirectory, "patch output");
        Directory.CreateDirectory(outputDirectory);

        string output = module.GitExecutable.GetOutput(PatchWorkflow.BuildFormatPatch(
            module,
            parent.ToString(),
            revision.ToString(),
            outputDirectory));

        string[] patchFiles = Directory.GetFiles(outputDirectory, "*.patch");
        patchFiles.Should().ContainSingle();
        output.Should().Contain(Path.GetFileName(patchFiles[0]));
        File.ReadAllText(patchFiles[0]).Should().Contain("Subject: [PATCH] patch-source");
        module.GetCurrentCheckout().Should().Be(revision);

        string rootOutputDirectory = Path.Combine(_workingDirectory, "root patch output");
        Directory.CreateDirectory(rootOutputDirectory);
        string rootOutput = module.GitExecutable.GetOutput(PatchWorkflow.BuildFormatPatch(
            module,
            string.Empty,
            parent.ToString(),
            rootOutputDirectory));

        string[] rootPatchFiles = Directory.GetFiles(rootOutputDirectory, "*.patch");
        rootPatchFiles.Should().ContainSingle();
        rootOutput.Should().Contain(Path.GetFileName(rootPatchFiles[0]));
        File.ReadAllText(rootPatchFiles[0]).Should().Contain("Subject: [PATCH] base");
        module.GetCurrentCheckout().Should().Be(revision);

        ObjectId[] selectedRevisions = [];
        for (int commitNumber = 1; commitNumber <= 3; commitNumber++)
        {
            File.AppendAllText(filePath, $"change-{commitNumber}\n");
            module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", fileName });
            module.GitExecutable.RunCommand(new GitArgumentBuilder("commit")
            {
                "--quiet", "-m", $"patch-{commitNumber}"
            });
            selectedRevisions = [.. selectedRevisions, module.GetCurrentCheckout()];
        }

        ObjectId[] selectedRevisionsOldestFirst = [.. selectedRevisions];
        GitRevision[] revisions = selectedRevisionsOldestFirst
            .Select((objectId, index) => new GitRevision(objectId)
            {
                ParentIds = [index == 0 ? revision : selectedRevisionsOldestFirst[index - 1]]
            })
            .ToArray();
        string multiPatchOutputDirectory = Path.Combine(_workingDirectory, "multi patch output");
        Directory.CreateDirectory(multiPatchOutputDirectory);

        IReadOnlyList<ArgumentString> multiPatchCommands =
            PatchWorkflow.BuildFormatPatches(module, revisions, multiPatchOutputDirectory);
        string multiPatchOutput = string.Join(
            Environment.NewLine,
            multiPatchCommands.Select<ArgumentString, string>(command => module.GitExecutable.GetOutput(command)));

        string[] multiPatchFiles = Directory.GetFiles(multiPatchOutputDirectory, "*.patch")
            .OrderBy(file => file, StringComparer.Ordinal)
            .ToArray();
        multiPatchFiles.Should().HaveCount(3);
        multiPatchOutput.Should().Contain(Path.GetFileName(multiPatchFiles[0]));
        Path.GetFileName(multiPatchFiles[0]).Should().StartWith("0001-");
        Path.GetFileName(multiPatchFiles[1]).Should().StartWith("0002-");
        Path.GetFileName(multiPatchFiles[2]).Should().StartWith("0003-");
        string[] patchContents = multiPatchFiles.Select(File.ReadAllText).ToArray();
        patchContents.Should().Contain(file => file.Contains("Subject: [PATCH] patch-1", StringComparison.Ordinal));
        patchContents.Should().Contain(file => file.Contains("Subject: [PATCH] patch-2", StringComparison.Ordinal));
        patchContents.Should().Contain(file => file.Contains("Subject: [PATCH] patch-3", StringComparison.Ordinal));
        module.GetCurrentCheckout().Should().Be(selectedRevisions[^1]);
    }

    [AvaloniaFact]
    public void FormBrowse_should_display_and_run_enabled_user_menu_scripts()
    {
        ScriptInfo expectedScript = new()
        {
            Enabled = true, Name = "&Run helper", Command = "helper", OnEvent = ScriptEvent.ShowInUserMenuBar
        };
        BindingList<ScriptInfo> scripts =
        [
            expectedScript,
            new() { Enabled = false, Name = "Disabled", Command = "disabled", OnEvent = ScriptEvent.ShowInUserMenuBar },
            new() { Enabled = true, Name = "Lifecycle", Command = "lifecycle", OnEvent = ScriptEvent.AfterPull }
        ];
        IScriptsManager scriptsManager = Substitute.For<IScriptsManager>();
        scriptsManager.GetScripts().Returns(scripts);
        _serviceContainer.RemoveService(typeof(IScriptsManager));
        _serviceContainer.AddService(scriptsManager);

        IScriptsRunner scriptsRunner = Substitute.For<IScriptsRunner>();
        _serviceContainer.RemoveService(typeof(IScriptsRunner));
        _serviceContainer.AddService(scriptsRunner);

        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        FormBrowse form = new(new GitUiCommands(_serviceContainer, module));
        try
        {
            MenuItem undoLastCommit = form.FindControl<MenuItem>("undoLastCommitMenuItem")
                                      ?? throw new InvalidOperationException(
                                          "Undo-last-commit menu item was not created.");
            undoLastCommit.Header.Should().Be("_Undo last commit...");

            MenuItem scriptsMenu = form.FindControl<MenuItem>("userScriptsMenuItem")
                                   ?? throw new InvalidOperationException("User scripts menu was not created.");
            scriptsMenu.Items.Should().HaveCount(1);
            MenuItem scriptMenuItem = (MenuItem)scriptsMenu.Items[0]!;
            scriptMenuItem.Header.Should().Be("Run helper");

            scriptMenuItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

            scriptsRunner.Received(1).RunScript(
                expectedScript,
                form,
                Arg.Any<IGitUiCommands>(),
                Arg.Any<IScriptOptionsProvider>());
        }
        finally
        {
            form.Close();
        }
    }

    [AvaloniaFact]
    public void FormBrowse_force_push_should_default_to_no_and_not_run_when_cancelled()
    {
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet", "-b", "main" });
        module.GitExecutable.RunCommand(
            new GitArgumentBuilder("remote") { "add", "origin", "https://example.test/repository.git" });

        IGitUiCommands commands = Substitute.For<IGitUiCommands>();
        commands.Module.Returns(module);
        commands.GetService(Arg.Any<Type>()).Returns(call => _serviceContainer.GetService((Type)call[0]));
        commands.RepoChangedNotifier.Returns(Substitute.For<ILockableNotifier>());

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
        messageBoxHost.Show(
                Arg.Any<IWin32Window>(),
                string.Format(TranslatedStrings.ConfirmForcePush, "main", "origin"),
                TranslatedStrings.ForcePushMenu,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2)
            .Returns(DialogResult.No);
        ShimHost.MessageBoxHost = messageBoxHost;

        FormBrowse form = new(commands);
        try
        {
            MenuItem forcePush = form.FindControl<MenuItem>("forcePushMenuItem")
                                 ?? throw new InvalidOperationException("The force-push menu item was not created.");

            forcePush.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

            messageBoxHost.Received(1).Show(
                form,
                string.Format(TranslatedStrings.ConfirmForcePush, "main", "origin"),
                TranslatedStrings.ForcePushMenu,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);
            commands.DidNotReceive().StartGitCommandProcessDialog(Arg.Any<IWin32Window>(), Arg.Any<ArgumentString>());
        }
        finally
        {
            form.Close();
            ShimHost.MessageBoxHost = originalMessageBoxHost;
        }
    }

    [AvaloniaFact]
    public void FormBrowse_should_expose_database_maintenance_commands()
    {
        GitModule module = CreateRepositoryWithRemote();
        IGitUiCommands commands = CreateCommands(module, true);
        FormBrowse form = new(commands);
        try
        {
            MenuItem maintenanceMenu = form.FindControl<MenuItem>("gitMaintenanceToolStripMenuItem")
                                       ?? throw new InvalidOperationException(
                                           "The Git maintenance menu was not created.");
            MenuItem compressDatabase = form.FindControl<MenuItem>("compressGitDatabaseToolStripMenuItem")
                                        ?? throw new InvalidOperationException(
                                            "The database compression menu item was not created.");
            MenuItem verifyRepository = form.FindControl<MenuItem>("verifyRepositoryMenuItem")
                                        ?? throw new InvalidOperationException(
                                            "The repository verification menu item was not created.");
            MenuItem deleteIndexLock = form.FindControl<MenuItem>("deleteIndexLockToolStripMenuItem")
                                       ?? throw new InvalidOperationException(
                                           "The index-lock menu item was not created.");

            maintenanceMenu.Header.Should().Be(TranslatedStrings.GitMaintenanceMenu);
            compressDatabase.Header.Should().Be(TranslatedStrings.CompressGitDatabaseMenu);
            verifyRepository.Header.Should().Be(TranslatedStrings.VerifyRepositoryMenu);
            deleteIndexLock.Header.Should().Be(TranslatedStrings.DeleteIndexLockMenu);

            compressDatabase.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

            commands.Received(1).StartCommandLineProcessDialog(
                form,
                Arg.Is<IGitCommand>(command =>
                    command.Arguments == "gc"
                    && !command.AccessesRemote
                    && command.ChangesRepoState));

            string indexLockPath = module.ResolveGitInternalPath("index.lock");
            File.WriteAllText(indexLockPath, string.Empty);
            deleteIndexLock.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

            File.Exists(indexLockPath).Should().BeFalse();
        }
        finally
        {
            form.Close();
        }
    }

    [Fact]
    public void Bisect_commands_should_find_a_range_skip_and_restore_the_original_checkout()
    {
        GitModule module = CreateRepositoryWithRemote();
        ObjectId good = module.GetCurrentCheckout();
        for (int i = 0; i < 5; i++)
        {
            module.GitExecutable.Execute(
                new GitArgumentBuilder("commit") { "--quiet", "--allow-empty", "-m", $"commit-{i}" },
                cancellationToken: TestContext.Current.CancellationToken).ThrowIfErrorExit();
        }

        ObjectId original = module.GetCurrentCheckout();
        IGitCommand start = Commands.BeginBisect();
        IGitCommand bad = Commands.MarkBisect(GitBisectOption.Bad);
        IGitCommand goodCommand = Commands.MarkBisect(GitBisectOption.Good, good);
        IGitCommand skip = Commands.MarkBisect(GitBisectOption.Skip);
        IGitCommand stop = Commands.EndBisect();
        foreach (IGitCommand command in new[] { start, bad, goodCommand, skip, stop })
        {
            command.AccessesRemote.Should().BeFalse();
            command.ChangesRepoState.Should().BeTrue();
        }

        module.GitExecutable.Execute(start.Arguments, cancellationToken: TestContext.Current.CancellationToken)
            .ThrowIfErrorExit();
        module.InTheMiddleOfBisect().Should().BeTrue();
        module.GitExecutable.Execute(bad.Arguments, cancellationToken: TestContext.Current.CancellationToken)
            .ThrowIfErrorExit();
        module.GitExecutable.Execute(goodCommand.Arguments, cancellationToken: TestContext.Current.CancellationToken)
            .ThrowIfErrorExit();
        module.GetCurrentCheckout().Should().NotBe(original);
        module.GitExecutable.Execute(skip.Arguments, cancellationToken: TestContext.Current.CancellationToken)
            .ThrowIfErrorExit();
        module.GitExecutable.Execute(stop.Arguments, cancellationToken: TestContext.Current.CancellationToken)
            .ThrowIfErrorExit();
        module.InTheMiddleOfBisect().Should().BeFalse();
        module.GetCurrentCheckout().Should().Be(original);
        IGitCommand range = Commands.BeginBisect(original, good);
        range.AccessesRemote.Should().BeFalse();
        range.ChangesRepoState.Should().BeTrue();
        module.GitExecutable.Execute(range.Arguments, cancellationToken: TestContext.Current.CancellationToken)
            .ThrowIfErrorExit();
        module.InTheMiddleOfBisect().Should().BeTrue();
        module.GetCurrentCheckout().Should().NotBe(original);
        module.GitExecutable.Execute(stop.Arguments, cancellationToken: TestContext.Current.CancellationToken)
            .ThrowIfErrorExit();
        module.GetCurrentCheckout().Should().Be(original);
        Action invalidRevision = () => Commands.MarkBisect(GitBisectOption.Good, ObjectId.WorkTreeId);
        invalidRevision.Should().Throw<ArgumentException>();
        Action invalidRange = () => Commands.BeginBisect(ObjectId.WorkTreeId, good);
        invalidRange.Should().Throw<ArgumentException>();
        Action identicalRange = () => Commands.BeginBisect(good, good);
        identicalRange.Should().Throw<ArgumentException>();
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_compare_selected_revision_with_current_branch_tip()
    {
        GitModule module = CreateRepositoryWithRemote();
        ObjectId oldRevision = module.GetCurrentCheckout();
        module.GitExecutable.RunCommand(new GitArgumentBuilder("branch") { "feature" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "--allow-empty", "-m", "next" });
        ObjectId newRevision = module.GetCurrentCheckout();
        FormBrowse form = new(new GitUiCommands(_serviceContainer, module));
        try
        {
            form.Show();
            RevisionGridControl grid = form.FindControl<RevisionGridControl>("RevisionGrid")
                                       ?? throw new InvalidOperationException("Revision grid was not created.");
            await WaitUntilAsync(() => grid.FindControl<TextBlock>("lblLoadingStatus")?.Text == "2 revisions");
            grid.SelectRevision(oldRevision);
            ContextMenu context =
                grid.ContextMenu ?? throw new InvalidOperationException("Revision menu was not created.");
            IEnumerable<MenuItem> items = context.ItemsSource as IEnumerable<MenuItem>
                                          ?? throw new InvalidOperationException(
                                              "Revision menu items were not created.");
            MenuItem action = items.Single(item => Equals(item.Header, TranslatedStrings.CompareToBranchMenu));
            action.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<CompareBranchWindow>().Any());
            CompareBranchWindow dialog = form.OwnedWindows.OfType<CompareBranchWindow>().Single();
            StackPanel panel = dialog.Content as StackPanel
                               ?? throw new InvalidOperationException("Branch comparison content was not created.");
            ComboBox branches = panel.Children.OfType<ComboBox>().Single();
            branches.SelectedItem = branches.Items.OfType<IGitRef>().Single(branch => branch.Name == "feature");
            module.GitExecutable.RunCommand(new GitArgumentBuilder("branch") { "--force", "feature", newRevision });
            panel.Children.OfType<StackPanel>().Single().Children.OfType<Button>().First()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            await WaitUntilAsync(() => form.OwnedWindows.OfType<CompareRevisionsWindow>().Any());
            CompareRevisionsWindow comparison = form.OwnedWindows.OfType<CompareRevisionsWindow>().Single();
            comparison.Title.Should().Be(string.Format(TranslatedStrings.CompareRevisionsWindowTitle,
                newRevision.ToShortString(), oldRevision.ToShortString()));
            comparison.Close();

            MenuItem workingTree =
                items.Single(item => Equals(item.Header, TranslatedStrings.CompareToWorkingTreeMenu));
            workingTree.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<CompareRevisionsWindow>().Any());
            comparison = form.OwnedWindows.OfType<CompareRevisionsWindow>().Single();
            comparison.Title.Should().Be(string.Format(TranslatedStrings.CompareRevisionsWindowTitle,
                oldRevision.ToShortString(), TranslatedStrings.WorkingDirectory));
            comparison.Close();
        }
        finally
        {
            form.Close();
        }
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_confirm_and_dispatch_reset_of_another_branch()
    {
        GitModule module = CreateRepositoryWithRemote();
        ObjectId oldRevision = module.GetCurrentCheckout();
        module.GitExecutable.RunCommand(new GitArgumentBuilder("branch") { "feature" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "--allow-empty", "-m", "next" });
        ObjectId destination = module.GetCurrentCheckout();
        IGitUiCommands commands = CreateCommands(module, true);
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
        messageBoxHost.Show(Arg.Any<IWin32Window>(), Arg.Any<string>(), TranslatedStrings.ResetOtherBranchMenu,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2)
            .Returns(DialogResult.No, DialogResult.Yes, DialogResult.Yes);
        ShimHost.MessageBoxHost = messageBoxHost;
        FormBrowse form = new(commands);
        try
        {
            form.Show();
            RevisionGridControl grid = form.FindControl<RevisionGridControl>("RevisionGrid")
                                       ?? throw new InvalidOperationException("The revision grid was not created.");
            TextBlock loading = grid.FindControl<TextBlock>("lblLoadingStatus")
                                ?? throw new InvalidOperationException("The loading status was not created.");
            await WaitUntilAsync(() => loading.Text == "2 revisions");
            grid.SelectRevision(destination);
            ContextMenu context =
                grid.ContextMenu ?? throw new InvalidOperationException("Revision menu was not created.");
            MenuItem action = ((IEnumerable<MenuItem>)context.ItemsSource!)
                .Single(item => Equals(item.Header, TranslatedStrings.ResetOtherBranchMenu));
            grid.RaiseEvent(new ContextRequestedEventArgs { RoutedEvent = InputElement.ContextRequestedEvent });
            Dispatcher.UIThread.RunJobs();
            action.IsEnabled.Should().BeTrue();
            context.Close();

            for (int attempt = 0; attempt < 2; attempt++)
            {
                action.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                await WaitUntilAsync(() => form.OwnedWindows.OfType<ResetOtherBranchWindow>().Any());
                ResetOtherBranchWindow dialog = form.OwnedWindows.OfType<ResetOtherBranchWindow>().Single();
                StackPanel panel = (StackPanel)dialog.Content!;
                ComboBox branches = panel.Children.OfType<ComboBox>().Single();
                branches.Items.OfType<IGitRef>().Select(branch => branch.Name).Should().Equal("feature");
                StackPanel buttons = panel.Children.OfType<StackPanel>().Single();
                buttons.Children.OfType<Button>().First().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                await WaitUntilAsync(() => !form.OwnedWindows.OfType<ResetOtherBranchWindow>().Any());
                await WaitUntilAsync(() => messageBoxHost.ReceivedCalls().Count() == attempt + 1);
            }

            messageBoxHost.Received(2).Show(form,
                Arg.Is<string>(text => text.Contains("feature") && text.Contains(oldRevision.ToString())
                                                                && text.Contains(destination.ToString())),
                TranslatedStrings.ResetOtherBranchMenu, MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);
            commands.Received(1).StartCommandLineProcessDialog(form,
                Arg.Is<IGitCommand>(command => command.Arguments == $"branch --force -- \"feature\" {destination}"
                                               && command.ChangesRepoState && !command.AccessesRemote));

            action.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<ResetOtherBranchWindow>().Any());
            ResetOtherBranchWindow staleDialog = form.OwnedWindows.OfType<ResetOtherBranchWindow>().Single();
            module.GitExecutable.Execute(Commands.ResetOtherBranch("feature", destination).Arguments,
                cancellationToken: TestContext.Current.CancellationToken).ThrowIfErrorExit();
            StackPanel stalePanel = (StackPanel)staleDialog.Content!;
            stalePanel.Children.OfType<StackPanel>().Single().Children.OfType<Button>().First()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => messageBoxHost.ReceivedCalls()
                .Any(call =>
                    call.GetArguments().Any(value => Equals(value, TranslatedStrings.ResetOtherBranchChanged))));
            commands.Received(1).StartCommandLineProcessDialog(form, Arg.Any<IGitCommand>());
        }
        finally
        {
            form.Close();
            ShimHost.MessageBoxHost = originalMessageBoxHost;
        }
    }

    [Fact]
    public void ResetOtherBranch_should_preserve_checked_out_worktrees_and_move_only_the_selected_branch()
    {
        GitModule module = CreateRepositoryWithRemote();
        ObjectId original = module.GetCurrentCheckout();
        module.GitExecutable.RunCommand(new GitArgumentBuilder("branch") { "feature" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("branch") { "linked" });
        string worktreePath = Path.Combine(_workingDirectory, "linked-worktree");
        module.GitExecutable.RunCommand(
            new GitArgumentBuilder("worktree") { "add", "--quiet", worktreePath.Quote(), "linked" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "--allow-empty", "-m", "next" });
        ObjectId destination = module.GetCurrentCheckout();

        IReadOnlyList<IGitRef> branches = BranchWorkflow.GetResettableBranches(
            module.GetRefs(RefsFilter.Heads), module.GetWorktrees(), destination);
        branches.Select(branch => branch.Name).Should().Equal("feature");
        BranchWorkflow.GetResettableBranches(module.GetRefs(RefsFilter.Heads), module.GetWorktrees(), original)
            .Should().NotContain(branch => branch.IsSelected);
        IGitCommand command = Commands.ResetOtherBranch("feature", destination);
        command.ChangesRepoState.Should().BeTrue();
        command.AccessesRemote.Should().BeFalse();
        module.GitExecutable.Execute(command.Arguments, cancellationToken: TestContext.Current.CancellationToken)
            .ThrowIfErrorExit();
        module.GetRefs(RefsFilter.Heads).Single(branch => branch.Name == "feature").ObjectId.Should().Be(destination);
        module.GetRefs(RefsFilter.Heads).Single(branch => branch.Name == "linked").ObjectId.Should().Be(original);
        ExecutionResult blocked = module.GitExecutable.Execute(
            Commands.ResetOtherBranch("linked", destination).Arguments,
            throwOnErrorExit: false, cancellationToken: TestContext.Current.CancellationToken);
        blocked.ExitedSuccessfully.Should().BeFalse();
        module.GetRefs(RefsFilter.Heads).Single(branch => branch.Name == "linked").ObjectId.Should().Be(original);
        module.GetCurrentCheckout().Should().Be(destination);
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_confirm_bisect_range_before_starting_it()
    {
        GitModule module = CreateRepositoryWithRemote();
        ObjectId good = module.GetCurrentCheckout();
        module.GitExecutable.Execute(new GitArgumentBuilder("commit") { "--quiet", "--allow-empty", "-m", "second" })
            .ThrowIfErrorExit();
        ObjectId bad = module.GetCurrentCheckout();
        IGitUiCommands commands = CreateCommands(module, true);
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
        messageBoxHost.Show(Arg.Any<IWin32Window>(), Arg.Any<string>(), TranslatedStrings.BisectStartMenu,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2)
            .Returns(DialogResult.No, DialogResult.Yes);
        ShimHost.MessageBoxHost = messageBoxHost;
        FormBrowse form = new(commands);
        try
        {
            form.Show();
            RevisionGridControl grid = form.FindControl<RevisionGridControl>("RevisionGrid")
                                       ?? throw new InvalidOperationException("The revision grid was not created.");
            TextBlock loading = grid.FindControl<TextBlock>("lblLoadingStatus")
                                ?? throw new InvalidOperationException("The revision loading status was not created.");
            await WaitUntilAsync(() => loading.Text == "2 revisions");
            ListBox revisions = grid.FindControl<ListBox>("lstRevisions")
                                ?? throw new InvalidOperationException("The revision list was not created.");
            revisions.SelectedIndex = 0;
            ContextMenu context = grid.ContextMenu
                                  ?? throw new InvalidOperationException("The revision context menu was not created.");
            MenuItem range = ((IEnumerable<MenuItem>)context.ItemsSource!)
                .Single(item => Equals(item.Header, TranslatedStrings.BisectStartRangeMenu));
            grid.RaiseEvent(new ContextRequestedEventArgs { RoutedEvent = InputElement.ContextRequestedEvent });
            Dispatcher.UIThread.RunJobs();
            range.IsEnabled.Should().BeFalse();
            context.Close();

            revisions.SelectedItems?.Add(revisions.Items.OfType<GitRevision>().ElementAt(1));
            grid.RaiseEvent(new ContextRequestedEventArgs { RoutedEvent = InputElement.ContextRequestedEvent });
            Dispatcher.UIThread.RunJobs();
            range.IsEnabled.Should().BeTrue();
            range.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            commands.DidNotReceive().StartCommandLineProcessDialog(form, Arg.Any<IGitCommand>());
            range.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            messageBoxHost.Received(2).Show(form,
                Arg.Is<string>(text => text.Contains($"Bad: {bad}") && text.Contains($"Good: {good}")),
                TranslatedStrings.BisectStartMenu, MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);
            commands.Received(1).StartCommandLineProcessDialog(form,
                Arg.Is<IGitCommand>(command => command.Arguments == $"bisect start {bad} {good}"
                                               && command.ChangesRepoState));
            context.Close();
            module.GitExecutable.Execute(Commands.BeginBisect().Arguments).ThrowIfErrorExit();
            grid.RaiseEvent(new ContextRequestedEventArgs { RoutedEvent = InputElement.ContextRequestedEvent });
            Dispatcher.UIThread.RunJobs();
            range.IsEnabled.Should().BeFalse();
            range.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            commands.Received(1).StartCommandLineProcessDialog(form, Arg.Any<IGitCommand>());
            context.Close();
        }
        finally
        {
            if (module.InTheMiddleOfBisect())
            {
                module.GitExecutable.Execute(Commands.EndBisect().Arguments).ThrowIfErrorExit();
            }

            form.Close();
            ShimHost.MessageBoxHost = originalMessageBoxHost;
        }
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_expose_bisect_actions_for_current_and_selected_revisions()
    {
        GitModule module = CreateRepositoryWithRemote();
        module.GitExecutable.Execute(new GitArgumentBuilder("commit") { "--quiet", "--allow-empty", "-m", "second" })
            .ThrowIfErrorExit();
        IGitUiCommands commands = CreateCommands(module, true);
        FormBrowse form = new(commands);
        try
        {
            form.Show();
            MenuItem menu = form.FindControl<MenuItem>("bisectMenuItem")
                            ?? throw new InvalidOperationException("The bisect menu was not created.");
            MenuItem start = form.FindControl<MenuItem>("bisectStartMenuItem")
                             ?? throw new InvalidOperationException("The bisect start item was not created.");
            MenuItem good = form.FindControl<MenuItem>("bisectGoodMenuItem")
                            ?? throw new InvalidOperationException("The bisect good item was not created.");
            MenuItem bad = form.FindControl<MenuItem>("bisectBadMenuItem")
                           ?? throw new InvalidOperationException("The bisect bad item was not created.");
            MenuItem skip = form.FindControl<MenuItem>("bisectSkipMenuItem")
                            ?? throw new InvalidOperationException("The bisect skip item was not created.");
            MenuItem stop = form.FindControl<MenuItem>("bisectStopMenuItem")
                            ?? throw new InvalidOperationException("The bisect stop item was not created.");

            menu.RaiseEvent(new RoutedEventArgs(MenuItem.SubmenuOpenedEvent));
            start.IsEnabled.Should().BeTrue();
            good.IsEnabled.Should().BeFalse();
            start.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            commands.Received(1).StartCommandLineProcessDialog(form,
                Arg.Is<IGitCommand>(command => command.Arguments == "bisect start" && command.ChangesRepoState));

            module.GitExecutable.Execute(Commands.BeginBisect().Arguments).ThrowIfErrorExit();
            menu.RaiseEvent(new RoutedEventArgs(MenuItem.SubmenuOpenedEvent));
            start.IsEnabled.Should().BeFalse();
            good.IsEnabled.Should().BeTrue();
            stop.IsEnabled.Should().BeTrue();
            good.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            commands.Received(1).StartCommandLineProcessDialog(form,
                Arg.Is<IGitCommand>(command => command.Arguments == "bisect good" && command.ChangesRepoState));
            bad.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            skip.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            commands.Received(1).StartCommandLineProcessDialog(form,
                Arg.Is<IGitCommand>(command => command.Arguments == "bisect bad"));
            commands.Received(1).StartCommandLineProcessDialog(form,
                Arg.Is<IGitCommand>(command => command.Arguments == "bisect skip"));
            commands.StartCommandLineProcessDialog(form,
                    Arg.Is<IGitCommand>(command => command.Arguments == "bisect reset"))
                .Returns(false);
            stop.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            commands.RepoChangedNotifier.Received(1).Notify();

            RevisionGridControl grid = form.FindControl<RevisionGridControl>("RevisionGrid")
                                       ?? throw new InvalidOperationException("The revision grid was not created.");
            TextBlock loading = grid.FindControl<TextBlock>("lblLoadingStatus")
                                ?? throw new InvalidOperationException("The revision loading status was not created.");
            await WaitUntilAsync(() => loading.Text == "2 revisions");
            ListBox revisions = grid.FindControl<ListBox>("lstRevisions")
                                ?? throw new InvalidOperationException("The revision list was not created.");
            revisions.SelectedIndex = 0;
            ContextMenu context = grid.ContextMenu
                                  ?? throw new InvalidOperationException("The revision context menu was not created.");
            int openings = 0;
            context.Opening += (_, _) => openings++;
            grid.RaiseEvent(new ContextRequestedEventArgs { RoutedEvent = InputElement.ContextRequestedEvent });
            Dispatcher.UIThread.RunJobs();
            openings.Should().Be(1);
            MenuItem selectedBad = ((IEnumerable<MenuItem>)context.ItemsSource!)
                .Single(item => Equals(item.Header, TranslatedStrings.BisectBadSelectedMenu));
            selectedBad.IsEnabled.Should().BeTrue();
            selectedBad.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            string expected = $"bisect bad {module.GetCurrentCheckout()}";
            commands.Received(1).StartCommandLineProcessDialog(form,
                Arg.Is<IGitCommand>(command => command.Arguments == expected && command.ChangesRepoState));
            context.Close();
            Dispatcher.UIThread.RunJobs();
            revisions.SelectedItems?.Add(revisions.Items.OfType<GitRevision>().ElementAt(1));
            form.GetSelectedRevisions().Should().HaveCount(2);
            grid.RaiseEvent(new ContextRequestedEventArgs { RoutedEvent = InputElement.ContextRequestedEvent });
            Dispatcher.UIThread.RunJobs();
            openings.Should().Be(2);
            selectedBad.IsEnabled.Should().BeFalse();
            context.Close();
        }
        finally
        {
            if (module.InTheMiddleOfBisect())
            {
                module.GitExecutable.Execute(Commands.EndBisect().Arguments).ThrowIfErrorExit();
            }

            form.Close();
        }
    }

    [AvaloniaFact]
    public void FormBrowse_undo_last_commit_should_run_soft_reset_and_notify()
    {
        bool originalDontConfirm = AppSettings.DontConfirmUndoLastCommit.Value;
        IMessageBoxHost originalMessageBoxHost;
        try
        {
            originalMessageBoxHost = ShimHost.MessageBoxHost;
        }
        catch (InvalidOperationException)
        {
            originalMessageBoxHost = Substitute.For<IMessageBoxHost>();
        }

        try
        {
            AppSettings.DontConfirmUndoLastCommit.Value = false;
            IMessageBoxHost messageBoxHost = Substitute.For<IMessageBoxHost>();
            messageBoxHost.Show(
                    Arg.Any<IWin32Window>(),
                    TranslatedStrings.UndoLastCommitConfirmation,
                    TranslatedStrings.UndoLastCommitCaption,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2)
                .Returns(DialogResult.Yes);
            ShimHost.MessageBoxHost = messageBoxHost;

            IGitModule module = Substitute.For<IGitModule>();
            module.WorkingDir.Returns(_workingDirectory);
            module.IsValidGitWorkingDir().Returns(false);
            ILockableNotifier notifier = Substitute.For<ILockableNotifier>();
            IAppTitleGenerator appTitleGenerator = Substitute.For<IAppTitleGenerator>();
            appTitleGenerator.Generate(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<string>()).Returns("Git Extensions");
            AvaloniaHotkeySettingsManager hotkeySettingsManager = new();
            IScriptsManager scriptsManager = Substitute.For<IScriptsManager>();
            scriptsManager.GetScripts().Returns([]);

            IGitUiCommands commands = Substitute.For<IGitUiCommands>();
            commands.Module.Returns(module);
            commands.RepoChangedNotifier.Returns(notifier);
            commands.GetService(typeof(IAppTitleGenerator)).Returns(appTitleGenerator);
            commands.GetService(typeof(IHotkeySettingsLoader)).Returns(hotkeySettingsManager);
            commands.GetService(typeof(IScriptsManager)).Returns(scriptsManager);
            commands.StartGitCommandProcessDialog(Arg.Any<IWin32Window>(), Arg.Any<ArgumentString>()).Returns(true);

            FormBrowse form = new(commands);
            try
            {
                MenuItem undoLastCommit = form.FindControl<MenuItem>("undoLastCommitMenuItem")
                                          ?? throw new InvalidOperationException(
                                              "Undo-last-commit menu item was not created.");
                undoLastCommit.IsEnabled = true;
                undoLastCommit.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

                commands.Received(1).StartGitCommandProcessDialog(
                    form,
                    Arg.Is<ArgumentString>(arguments =>
                        arguments.ToString() == ResetWorkflow.BuildUndoLastCommit().ToString()));
                notifier.Received(1).Notify();
                messageBoxHost.Received(1).Show(
                    form,
                    TranslatedStrings.UndoLastCommitConfirmation,
                    TranslatedStrings.UndoLastCommitCaption,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2);
            }
            finally
            {
                form.Close();
            }
        }
        finally
        {
            AppSettings.DontConfirmUndoLastCommit.Value = originalDontConfirm;
            ShimHost.MessageBoxHost = originalMessageBoxHost;
        }
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_reload_after_repository_changed_notification()
    {
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Avalonia Test");
        module.SetSetting("user.email", "avalonia@example.com");
        File.WriteAllText(Path.Combine(_workingDirectory, "tracked.txt"), "content");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", "tracked.txt" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "initial" });

        GitUiCommands commands = new(_serviceContainer, module);
        FormBrowse form = new(commands);
        try
        {
            form.Show();
            RevisionGridControl revisionGrid = form.FindControl<RevisionGridControl>("RevisionGrid")
                                               ?? throw new InvalidOperationException("Revision grid was not created.");
            TextBlock loadingStatus = revisionGrid.FindControl<TextBlock>("lblLoadingStatus")
                                      ?? throw new InvalidOperationException(
                                          "Revision loading status was not created.");

            await WaitUntilAsync(() => loadingStatus.Text == "1 revisions");

            File.AppendAllText(Path.Combine(_workingDirectory, "tracked.txt"), "updated");
            module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-am", "second" });
            ObjectId remoteCommit = module.GetCurrentCheckout();
            module.GitExecutable.RunCommand(new GitArgumentBuilder("reset") { "--quiet", "--hard", "HEAD~" });
            module.GitExecutable.RunCommand(
                new GitArgumentBuilder("update-ref") { "refs/remotes/origin/main", remoteCommit });

            bool reloadStarted = false;
            loadingStatus.PropertyChanged += (_, e) =>
                reloadStarted |= e.Property == TextBlock.TextProperty && loadingStatus.Text == "Loading…";
            commands.RepoChangedNotifier.Notify();

            await WaitUntilAsync(() => reloadStarted && loadingStatus.Text == "2 revisions");
        }
        finally
        {
            form.Close();
        }
    }

    [AvaloniaFact]
    public void CommitWorkflow_should_create_real_autosquash_commits_without_amending_head()
    {
        GitModule module = CreateRepositoryWithRemote();
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit")
        {
            "--quiet",
            "--allow-empty",
            "-m",
            "topic",
            "-m",
            "body-line"
        });
        GitRevision target = module.GetRevision(module.GetCurrentCheckout());
        string file = Path.Combine(_workingDirectory, "tracked.txt");
        string messagePath = Path.Combine(module.WorkingDirGitDir, "autosquash-test-message");

        foreach (AutosquashCommitKind kind in new[]
                 {
                     AutosquashCommitKind.Fixup, AutosquashCommitKind.Squash, AutosquashCommitKind.Amend
                 })
        {
            ObjectId previousHead = module.GetCurrentCheckout();
            File.AppendAllText(file, $"\n{kind}");
            module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", "tracked.txt" });
            string message = CommitWorkflow.CreateAutosquashMessage(target, kind);
            File.WriteAllText(messagePath, message);
            CommitRequest request = new(message, false, false, false);
            module.GitExecutable.RunCommand(CommitWorkflow.BuildCommand(request, 1, messagePath,
                module.GetPathForGitExecution));

            GitRevision created = module.GetRevision(module.GetCurrentCheckout());
            created.FirstParentId.Should().Be(previousHead);
            created.Subject.Should().Be(message.Split('\r', '\n')[0]);
            if (kind == AutosquashCommitKind.Amend)
            {
                created.Body.Should().Contain("body-line");
            }
        }
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_prepare_autosquash_commits_without_losing_a_cancelled_message()
    {
        string originalLastMessage = AppSettings.LastCommitMessage;
        bool originalUseFormMessage = AppSettings.UseFormCommitMessage;
        IMessageBoxHost originalMessageBoxHost;
        try
        {
            originalMessageBoxHost = ShimHost.MessageBoxHost;
        }
        catch (InvalidOperationException)
        {
            originalMessageBoxHost = Substitute.For<IMessageBoxHost>();
        }

        GitModule module = CreateRepositoryWithRemote();
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit")
        {
            "--quiet",
            "--allow-empty",
            "-m",
            "topic",
            "-m",
            "body-line"
        });
        ObjectId target = module.GetCurrentCheckout();
        IMessageBoxHost host = Substitute.For<IMessageBoxHost>();
        host.Show(Arg.Any<IWin32Window>(), TranslatedStrings.AutosquashReplaceMessage,
                TranslatedStrings.CommitButton, MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2)
            .Returns(DialogResult.No, DialogResult.Yes, DialogResult.Yes, DialogResult.Yes);
        ShimHost.MessageBoxHost = host;
        AppSettings.LastCommitMessage = "draft";
        AppSettings.UseFormCommitMessage = true;
        FormBrowse form = new(new GitUiCommands(_serviceContainer, module));
        try
        {
            form.Show();
            RevisionGridControl grid = form.FindControl<RevisionGridControl>("RevisionGrid")
                                       ?? throw new InvalidOperationException("Revision grid was not created.");
            await WaitUntilAsync(() => grid.FindControl<TextBlock>("lblLoadingStatus")?.Text == "2 revisions");
            grid.SelectRevision(target);
            WorkingTreePanel panel = form.FindControl<WorkingTreePanel>("workingTreePanel")
                                     ?? throw new InvalidOperationException("Working tree was not created.");
            panel.SetCommitMessage("draft");
            CheckBox amend = panel.FindControl<CheckBox>("chkAmend")
                             ?? throw new InvalidOperationException("Amend option was not created.");
            amend.IsChecked = true;
            ContextMenu context =
                grid.ContextMenu ?? throw new InvalidOperationException("Revision menu was not created.");
            IEnumerable<MenuItem> actions = context.ItemsSource as IEnumerable<MenuItem>
                                            ?? throw new InvalidOperationException(
                                                "Revision menu items were not created.");
            MenuItem fixup = actions.Single(item => Equals(item.Header, TranslatedStrings.CreateFixupCommitMenu));
            MenuItem squash = actions.Single(item => Equals(item.Header, TranslatedStrings.CreateSquashCommitMenu));
            MenuItem amendCommit = actions.Single(item => Equals(item.Header, TranslatedStrings.CreateAmendCommitMenu));
            fixup.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            await WaitUntilAsync(() => host.ReceivedCalls()
                .Any(call =>
                    call.GetArguments().Any(value => Equals(value, TranslatedStrings.AutosquashReplaceMessage))));
            panel.CommitMessage.Should().Be("draft");
            amend.IsChecked.Should().BeTrue();

            fixup.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            await WaitUntilAsync(() => panel.CommitMessage == "fixup! topic");
            panel.GetCommitRequest().Amend.Should().BeFalse();
            squash.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            await WaitUntilAsync(() => panel.CommitMessage == "squash! topic");
            amendCommit.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            await WaitUntilAsync(() => panel.CommitMessage.StartsWith("amend! topic", StringComparison.Ordinal));
            panel.CommitMessage.Should().Contain("body-line");
            panel.GetCommitRequest().Amend.Should().BeFalse();
            amend.IsChecked = true;
            Button commit = panel.FindControl<Button>("btnCommit")
                            ?? throw new InvalidOperationException("Commit button was not created.");
            commit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            host.ReceivedCalls().Should().Contain(call =>
                call.GetArguments().Any(value => Equals(value, TranslatedStrings.AutosquashConflictingAmend)));
            module.GetCurrentCheckout().Should().Be(target);
            amend.IsChecked = false;
            AppSettings.UseFormCommitMessage = false;
            panel.ApplyCommitSettings();
            commit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            host.ReceivedCalls().Should().Contain(call =>
                call.GetArguments().Any(value => Equals(value, TranslatedStrings.AutosquashRequiresEditor)));
            module.GetCurrentCheckout().Should().Be(target);
        }
        finally
        {
            form.Close();
            AppSettings.LastCommitMessage = originalLastMessage;
            AppSettings.UseFormCommitMessage = originalUseFormMessage;
            ShimHost.MessageBoxHost = originalMessageBoxHost;
        }
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_cancel_commit_when_before_commit_script_cancels()
    {
        string originalLastCommitMessage = AppSettings.LastCommitMessage;
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Avalonia Test");
        module.SetSetting("user.email", "avalonia@example.com");
        File.WriteAllText(Path.Combine(_workingDirectory, "tracked.txt"), "initial");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", "tracked.txt" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "initial" });
        ObjectId initialHead = module.GetCurrentCheckout();
        File.AppendAllText(Path.Combine(_workingDirectory, "tracked.txt"), " staged");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", "tracked.txt" });

        IScriptsRunner scriptsRunner = Substitute.For<IScriptsRunner>();
        scriptsRunner.RunEventScripts(ScriptEvent.BeforeCommit, Arg.Any<FormBrowse>()).Returns(false);
        _serviceContainer.RemoveService(typeof(IScriptsRunner));
        _serviceContainer.AddService(scriptsRunner);

        FormBrowse form = new(new GitUiCommands(_serviceContainer, module));
        try
        {
            form.Show();
            WorkingTreePanel panel = form.FindControl<WorkingTreePanel>("workingTreePanel")
                                     ?? throw new InvalidOperationException("The working-tree panel was not created.");
            await WaitUntilAsync(() => panel.StagedCount == 1);

            TextBox commitMessage = panel.FindControl<TextBox>("txtCommitMessage")
                                    ?? throw new InvalidOperationException("The commit message field was not created.");
            Button commitButton = panel.FindControl<Button>("btnCommit")
                                  ?? throw new InvalidOperationException("The commit button was not created.");
            commitMessage.Text = "cancelled commit";
            commitButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            scriptsRunner.Received(1).RunEventScripts(ScriptEvent.BeforeCommit, form);
            scriptsRunner.DidNotReceive().RunEventScripts(ScriptEvent.AfterCommit, Arg.Any<FormBrowse>());
            AppSettings.LastCommitMessage.Should().Be("cancelled commit");
            module.GetCurrentCheckout().Should().Be(initialHead);
            ((string)module.GitExecutable.GetOutput(new GitArgumentBuilder("log") { "-1", "--format=%s" }).Trim())
                .Should().Be("initial");
        }
        finally
        {
            form.Close();
            AppSettings.LastCommitMessage = originalLastCommitMessage;
        }
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_run_after_commit_script_after_successful_commit()
    {
        string originalLastCommitMessage = AppSettings.LastCommitMessage;
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Avalonia Test");
        module.SetSetting("user.email", "avalonia@example.com");
        File.WriteAllText(Path.Combine(_workingDirectory, "tracked.txt"), "initial");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", "tracked.txt" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "initial" });
        File.AppendAllText(Path.Combine(_workingDirectory, "tracked.txt"), " staged");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", "tracked.txt" });

        IScriptsRunner scriptsRunner = Substitute.For<IScriptsRunner>();
        scriptsRunner.RunEventScripts(ScriptEvent.BeforeCommit, Arg.Any<FormBrowse>()).Returns(true);
        scriptsRunner.RunEventScripts(ScriptEvent.AfterCommit, Arg.Any<FormBrowse>()).Returns(true);
        _serviceContainer.RemoveService(typeof(IScriptsRunner));
        _serviceContainer.AddService(scriptsRunner);

        IGitUiCommands commands = Substitute.For<IGitUiCommands>();
        commands.Module.Returns(module);
        commands.GetService(Arg.Any<Type>()).Returns(call => _serviceContainer.GetService((Type)call[0]));
        commands.RepoChangedNotifier.Returns(Substitute.For<ILockableNotifier>());
        commands.StartGitCommandProcessDialog(Arg.Any<IWin32Window>(), Arg.Any<ArgumentString>())
            .Returns(true);

        FormBrowse form = new(commands);
        try
        {
            form.Show();
            WorkingTreePanel panel = form.FindControl<WorkingTreePanel>("workingTreePanel")
                                     ?? throw new InvalidOperationException("The working-tree panel was not created.");
            await WaitUntilAsync(() => panel.StagedCount == 1);

            TextBox commitMessage = panel.FindControl<TextBox>("txtCommitMessage")
                                    ?? throw new InvalidOperationException("The commit message field was not created.");
            Button commitButton = panel.FindControl<Button>("btnCommit")
                                  ?? throw new InvalidOperationException("The commit button was not created.");
            commitMessage.Text = "hooked commit";
            commitButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            Received.InOrder(() =>
            {
                scriptsRunner.RunEventScripts(ScriptEvent.BeforeCommit, form);
                commands.StartGitCommandProcessDialog(form, Arg.Any<ArgumentString>());
                scriptsRunner.RunEventScripts(ScriptEvent.AfterCommit, form);
            });
        }
        finally
        {
            form.Close();
            AppSettings.LastCommitMessage = originalLastCommitMessage;
        }
    }

    [AvaloniaTheory]
    [InlineData("pullMergeMenuItem", ScriptEvent.BeforePull, ScriptEvent.AfterPull)]
    [InlineData("pushMenuItem", ScriptEvent.BeforePush, ScriptEvent.AfterPush)]
    public void FormBrowse_should_run_remote_lifecycle_scripts_around_the_command(string menuItemName,
        ScriptEvent beforeEvent, ScriptEvent afterEvent)
    {
        GitModule module = CreateRepositoryWithRemote();
        IScriptsRunner scriptsRunner = Substitute.For<IScriptsRunner>();
        scriptsRunner.RunEventScripts(Arg.Any<ScriptEvent>(), Arg.Any<FormBrowse>()).Returns(true);
        _serviceContainer.RemoveService(typeof(IScriptsRunner));
        _serviceContainer.AddService(scriptsRunner);
        IGitUiCommands commands = CreateCommands(module, true);

        FormBrowse form = new(commands);
        try
        {
            form.Show();
            form.FindControl<MenuItem>(menuItemName)!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

            Received.InOrder(() =>
            {
                scriptsRunner.RunEventScripts(beforeEvent, form);
                commands.StartGitCommandProcessDialog(form, Arg.Any<ArgumentString>());
                scriptsRunner.RunEventScripts(afterEvent, form);
            });
        }
        finally
        {
            form.Close();
        }
    }

    [AvaloniaFact]
    public void FormBrowse_should_toggle_layout_and_restore_split_view_for_commit()
    {
        bool originalSplitView = AppSettings.ShowSplitViewLayout;
        AppSettings.ShowSplitViewLayout = true;
        GitModule module = CreateRepositoryWithRemote();
        FormBrowse form = new(CreateCommands(module, true));
        try
        {
            form.Show();
            MenuItem leftToggle = form.FindControl<MenuItem>("showLeftPanelMenuItem")
                                  ?? throw new InvalidOperationException("The left panel toggle was not created.");
            MenuItem splitToggle = form.FindControl<MenuItem>("showSplitViewMenuItem")
                                   ?? throw new InvalidOperationException("The split view toggle was not created.");
            MenuItem viewMenu = form.FindControl<MenuItem>("viewToolStripMenuItem")
                                ?? throw new InvalidOperationException("The view menu was not created.");
            Grid workspace = form.FindControl<Grid>("repositoryWorkspace")
                             ?? throw new InvalidOperationException("The repository workspace was not created.");
            Grid revisionWorkspace = form.FindControl<Grid>("revisionWorkspace")
                                     ?? throw new InvalidOperationException("The revision workspace was not created.");
            RepoObjectsTree leftPanel = form.FindControl<RepoObjectsTree>("repoObjectsTree")
                                        ?? throw new InvalidOperationException("The left panel was not created.");
            Grid details = form.FindControl<Grid>("detailsPanel")
                           ?? throw new InvalidOperationException("The details panel was not created.");

            GridLength leftWidth = new(310);
            GridLength detailsHeight = new(3, GridUnitType.Star);
            workspace.ColumnDefinitions[0].Width = leftWidth;
            revisionWorkspace.RowDefinitions[2].Height = detailsHeight;
            MenuItem commit = form.FindControl<MenuItem>("commitMenuItem")
                              ?? throw new InvalidOperationException("The commit menu was not created.");
            commit.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            revisionWorkspace.RowDefinitions[2].Height.Should().Be(detailsHeight);
            viewMenu.Open();
            Dispatcher.UIThread.RunJobs();
            leftToggle.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
            leftPanel.IsVisible.Should().BeFalse();
            workspace.ColumnDefinitions[0].Width.Value.Should().Be(0);
            workspace.ColumnDefinitions[1].Width.Value.Should().Be(0);
            viewMenu.Open();
            Dispatcher.UIThread.RunJobs();
            leftToggle.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
            leftPanel.IsVisible.Should().BeTrue();
            workspace.ColumnDefinitions[0].Width.Should().Be(leftWidth);

            viewMenu.Open();
            Dispatcher.UIThread.RunJobs();
            splitToggle.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
            details.IsVisible.Should().BeFalse();
            revisionWorkspace.RowDefinitions[1].Height.Value.Should().Be(0);
            revisionWorkspace.RowDefinitions[2].Height.Value.Should().Be(0);
            AppSettings.ShowSplitViewLayout.Should().BeFalse();

            commit.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            details.IsVisible.Should().BeTrue();
            splitToggle.IsChecked.Should().BeTrue();
            revisionWorkspace.RowDefinitions[2].Height.Should().Be(detailsHeight);
            AppSettings.ShowSplitViewLayout.Should().BeTrue();
        }
        finally
        {
            form.Close();
            AppSettings.ShowSplitViewLayout = originalSplitView;
        }
    }

    [AvaloniaFact]
    public void FormBrowse_should_restore_hidden_split_view_from_settings()
    {
        bool originalSplitView = AppSettings.ShowSplitViewLayout;
        AppSettings.ShowSplitViewLayout = false;
        FormBrowse form = new(CreateCommands(CreateRepositoryWithRemote(), true));
        try
        {
            form.Show();
            MenuItem splitToggle = form.FindControl<MenuItem>("showSplitViewMenuItem")
                                   ?? throw new InvalidOperationException("The split view toggle was not created.");
            Grid details = form.FindControl<Grid>("detailsPanel")
                           ?? throw new InvalidOperationException("The details panel was not created.");
            MenuItem viewMenu = form.FindControl<MenuItem>("viewToolStripMenuItem")
                                ?? throw new InvalidOperationException("The view menu was not created.");
            splitToggle.IsChecked.Should().BeFalse();
            details.IsVisible.Should().BeFalse();
            viewMenu.Open();
            Dispatcher.UIThread.RunJobs();
            splitToggle.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
            details.IsVisible.Should().BeTrue();
            AppSettings.ShowSplitViewLayout.Should().BeTrue();
        }
        finally
        {
            form.Close();
            AppSettings.ShowSplitViewLayout = originalSplitView;
        }
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_show_ignored_files_when_toggle_is_enabled()
    {
        const string ignoreFileName = ".gitignore";
        const string ignoredFileName = "ignored.txt";
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Avalonia Test");
        module.SetSetting("user.email", "avalonia@example.com");
        File.WriteAllText(Path.Combine(_workingDirectory, ignoreFileName), $"{ignoredFileName}\n");
        File.WriteAllText(Path.Combine(_workingDirectory, "tracked.txt"), "tracked");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", ignoreFileName, "tracked.txt" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "initial" });
        File.WriteAllText(Path.Combine(_workingDirectory, ignoredFileName), "ignored");

        FormBrowse form = new(new GitUiCommands(_serviceContainer, module));
        try
        {
            form.Show();
            WorkingTreePanel panel = form.FindControl<WorkingTreePanel>("workingTreePanel")
                                     ?? throw new InvalidOperationException("The working-tree panel was not created.");
            CheckBox showIgnoredFiles = panel.FindControl<CheckBox>("chkShowIgnoredFiles")
                                        ?? throw new InvalidOperationException(
                                            "The ignored-files toggle was not created.");
            ListBox unstagedList = panel.FindControl<ListBox>("lstUnstaged")
                                   ?? throw new InvalidOperationException("The unstaged file list was not created.");

            panel.ShowIgnoredFiles.Should().BeFalse();
            showIgnoredFiles.IsChecked = true;
            await WaitUntilAsync(() => unstagedList.Items.OfType<GitItemStatus>()
                .Any(item => item is { Name: ignoredFileName, IsIgnored: true }));

            showIgnoredFiles.IsChecked = false;
            await WaitUntilAsync(() =>
                unstagedList.Items.OfType<GitItemStatus>().All(item => item.Name != ignoredFileName));
        }
        finally
        {
            form.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("pullMergeMenuItem", ScriptEvent.BeforePull, ScriptEvent.AfterPull)]
    [InlineData("pushMenuItem", ScriptEvent.BeforePush, ScriptEvent.AfterPush)]
    public void FormBrowse_should_not_run_remote_command_when_before_script_cancels(string menuItemName,
        ScriptEvent beforeEvent, ScriptEvent afterEvent)
    {
        GitModule module = CreateRepositoryWithRemote();
        IScriptsRunner scriptsRunner = Substitute.For<IScriptsRunner>();
        scriptsRunner.RunEventScripts(beforeEvent, Arg.Any<FormBrowse>()).Returns(false);
        _serviceContainer.RemoveService(typeof(IScriptsRunner));
        _serviceContainer.AddService(scriptsRunner);
        IGitUiCommands commands = CreateCommands(module, true);

        FormBrowse form = new(commands);
        try
        {
            form.Show();
            form.FindControl<MenuItem>(menuItemName)!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

            commands.DidNotReceive().StartGitCommandProcessDialog(Arg.Any<IWin32Window>(), Arg.Any<ArgumentString>());
            scriptsRunner.DidNotReceive().RunEventScripts(afterEvent, Arg.Any<FormBrowse>());
        }
        finally
        {
            form.Close();
        }
    }

    private GitModule CreateRepositoryWithRemote()
    {
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Avalonia Test");
        module.SetSetting("user.email", "avalonia@example.com");
        File.WriteAllText(Path.Combine(_workingDirectory, "tracked.txt"), "initial");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", "tracked.txt" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "initial" });
        module.GitExecutable.RunCommand(
            new GitArgumentBuilder("remote") { "add", "origin", "https://example.invalid/repo.git" });

        return module;
    }

    private IGitUiCommands CreateCommands(GitModule module, bool startSucceeds)
    {
        IGitUiCommands commands = Substitute.For<IGitUiCommands>();
        commands.Module.Returns(module);
        commands.GetService(Arg.Any<Type>()).Returns(call => _serviceContainer.GetService((Type)call[0]));
        commands.RepoChangedNotifier.Returns(Substitute.For<ILockableNotifier>());
        commands.StartCommandLineProcessDialog(Arg.Any<IWin32Window>(), Arg.Any<IGitCommand>())
            .Returns(startSucceeds);
        commands.StartGitCommandProcessDialog(Arg.Any<IWin32Window>(), Arg.Any<ArgumentString>())
            .Returns(startSucceeds);

        return commands;
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_show_and_open_a_recent_repository_from_the_dashboard()
    {
        string repositoryPath = Path.Combine(_workingDirectory, "recent repository");
        Directory.CreateDirectory(repositoryPath);
        GitModule repositoryModule =
            new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(), repositoryPath);
        repositoryModule.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        repositoryModule.SetSetting("user.name", "Avalonia Test");
        repositoryModule.SetSetting("user.email", "avalonia@example.com");
        repositoryModule.GitExecutable.RunCommand(
            new GitArgumentBuilder("commit") { "--quiet", "--allow-empty", "-m", "initial" });
        IList<Repository> recentRepositories =
            await RepositoryHistoryManager.Locals.AddAsMostRecentAsync(repositoryPath);
        string recordedPath = recentRepositories[0].Path;

        GitModule emptyModule =
            new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(), _workingDirectory);
        FormBrowse form = new(new GitUiCommands(_serviceContainer, emptyModule));
        try
        {
            form.Show();
            ListBox recentRepositoriesList = form.FindControl<ListBox>("lstRecentRepositories")
                                             ?? throw new InvalidOperationException(
                                                 "The recent repositories list was not created.");
            Button openSelectedButton = form.FindControl<Button>("btnDashboardOpen")
                                        ?? throw new InvalidOperationException(
                                            "The dashboard open button was not created.");
            TextBlock repositoryPathLabel = form.FindControl<TextBlock>("lblRepoPath")
                                            ?? throw new InvalidOperationException(
                                                "The repository path label was not created.");
            Border dashboardPanel = form.FindControl<Border>("dashboardPanel")
                                    ?? throw new InvalidOperationException("The dashboard was not created.");

            await WaitUntilAsync(() =>
                dashboardPanel.IsVisible
                && recentRepositoriesList.Items.OfType<Repository>()
                    .Any(repository => repository.Path == recordedPath));

            recentRepositoriesList.SelectedItem = recentRepositoriesList.Items
                .OfType<Repository>()
                .Single(repository => repository.Path == recordedPath);
            openSelectedButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            await WaitUntilAsync(() =>
                !dashboardPanel.IsVisible
                && repositoryPathLabel.Text?.Contains(repositoryPath, StringComparison.Ordinal) is true);
        }
        finally
        {
            form.Close();
            await RepositoryHistoryManager.Locals.RemoveRecentAsync(recordedPath);
        }
    }

    [AvaloniaFact]
    public void FormBrowse_should_dispatch_a_configured_refresh_hotkey()
    {
        string originalSerializedHotkeys = AppSettings.SerializedHotkeys ?? string.Empty;
        try
        {
            AppSettings.SerializedHotkeys = string.Empty;
            AvaloniaHotkeySettingsManager settingsManager = new();
            HotkeyCommand[] hotkeys =
                [.. settingsManager.LoadHotkeys(AvaloniaHotkeySettingsManager.BrowseSettingsName)];
            hotkeys.Single(command => command.CommandCode == (int)AvaloniaBrowseHotkeyCommand.Refresh).KeyData =
                Keys.F6;
            AvaloniaHotkeySettingsManager.SaveBrowseHotkeys(hotkeys);

            IGitModule module = Substitute.For<IGitModule>();
            module.WorkingDir.Returns(_workingDirectory);
            module.IsValidGitWorkingDir().Returns(false);
            ILockableNotifier notifier = Substitute.For<ILockableNotifier>();
            IAppTitleGenerator appTitleGenerator = Substitute.For<IAppTitleGenerator>();
            appTitleGenerator.Generate(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<string>()).Returns("Git Extensions");

            IGitUiCommands commands = Substitute.For<IGitUiCommands>();
            commands.Module.Returns(module);
            commands.RepoChangedNotifier.Returns(notifier);
            commands.GetService(typeof(IAppTitleGenerator)).Returns(appTitleGenerator);
            commands.GetService(typeof(IHotkeySettingsLoader)).Returns(settingsManager);
            IScriptsManager scriptsManager = Substitute.For<IScriptsManager>();
            scriptsManager.GetScripts().Returns([]);
            commands.GetService(typeof(IScriptsManager)).Returns(scriptsManager);

            FormBrowse form = new(commands);
            KeyEventArgs keyEvent = new()
            {
                RoutedEvent = InputElement.KeyDownEvent, Key = Key.F6, KeyModifiers = KeyModifiers.None
            };
            form.RaiseEvent(keyEvent);

            keyEvent.Handled.Should().BeTrue();
            notifier.Received(1).Notify();
        }
        finally
        {
            AppSettings.SerializedHotkeys = originalSerializedHotkeys;
        }
    }

    [AvaloniaFact]
    public async Task PartialStageWorkflow_should_stage_only_selected_changed_lines()
    {
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Avalonia Test");
        module.SetSetting("user.email", "avalonia@example.com");
        const string fileName = "partial-stage.txt";
        File.WriteAllText(Path.Combine(_workingDirectory, fileName), "first original\nkeep\nsecond original\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", fileName });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "initial" });
        File.WriteAllText(Path.Combine(_workingDirectory, fileName), "first updated\nkeep\nsecond updated\n");

        (Patch? diff, string? errorMessage) = await module.GetSingleDiffAsync(
            ObjectId.IndexId,
            ObjectId.WorkTreeId,
            fileName,
            oldFileName: null,
            extraDiffArguments: "",
            module.FilesEncoding,
            cacheResult: false,
            isTracked: true,
            useGitColoring: false,
            GitCommandConfiguration.Default,
            CancellationToken.None);
        errorMessage.Should().BeNull();
        string diffText = diff?.Text ?? throw new InvalidOperationException("The working-tree diff was not created.");
        int selectionStart = diffText.IndexOf("-first original", StringComparison.Ordinal);
        int selectionEnd = diffText.IndexOf("+first updated", StringComparison.Ordinal) + "+first updated".Length;
        selectionStart.Should().BeGreaterThanOrEqualTo(0);
        selectionEnd.Should().BeGreaterThan(selectionStart);
        GitItemStatus item = Enumerable
            .Single<GitItemStatus>(module.GetAllChangedFilesWithSubmodulesStatus(CancellationToken.None),
                status => status.Name == fileName);

        PartialStageWorkflow.CanStage(item).Should().BeTrue();
        byte[] patch = PartialStageWorkflow.CreatePatch(
                           module,
                           item,
                           diffText,
                           selectionStart,
                           selectionEnd - selectionStart)
                       ?? throw new InvalidOperationException("The selected changes did not produce a patch.");

        ExecutionResult applyResult = PartialStageWorkflow.ApplyPatch(module, patch);
        applyResult.ExitedSuccessfully.Should().BeTrue(applyResult.AllOutput);

        (Patch? stagedDiff, _) = await module.GetSingleDiffAsync(
            module.GetCurrentCheckout(),
            ObjectId.IndexId,
            fileName,
            oldFileName: null,
            extraDiffArguments: "",
            module.FilesEncoding,
            cacheResult: false,
            isTracked: true,
            useGitColoring: false,
            GitCommandConfiguration.Default,
            CancellationToken.None);
        (Patch? unstagedDiff, _) = await module.GetSingleDiffAsync(
            ObjectId.IndexId,
            ObjectId.WorkTreeId,
            fileName,
            oldFileName: null,
            extraDiffArguments: "",
            module.FilesEncoding,
            cacheResult: false,
            isTracked: true,
            useGitColoring: false,
            GitCommandConfiguration.Default,
            CancellationToken.None);

        (stagedDiff?.Text).Should().Contain("\n+first updated");
        ((string?)stagedDiff?.Text).Should().NotContain("\n+second updated");
        ((string?)unstagedDiff?.Text).Should().Contain("\n+second updated");
        ((string?)unstagedDiff?.Text).Should().NotContain("\n+first updated");
    }

    [Fact]
    public void BuildApply_should_apply_raw_diff_to_the_working_tree_without_committing()
    {
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Avalonia Test");
        module.SetSetting("user.email", "avalonia@example.com");
        const string fileName = "patch-target.txt";
        string filePath = Path.Combine(_workingDirectory, fileName);
        File.WriteAllText(filePath, "base\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", fileName });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "base" });
        string baseCommit = module.GitExecutable.GetOutput(new GitArgumentBuilder("rev-parse") { "HEAD" }).Trim();

        File.WriteAllText(filePath, "patched\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", fileName });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "patch-source" });
        string patch =
            module.GitExecutable.GetOutput(new GitArgumentBuilder("show") { "--format=", "--binary", "HEAD" });
        string patchFile = Path.Combine(_workingDirectory, "change.diff");
        File.WriteAllText(patchFile, (string?)patch);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("reset") { "--quiet", "--hard", "HEAD~" });

        ExecutionResult result = module.GitExecutable.Execute(
            PatchWorkflow.BuildApply(module, patchFile),
            throwOnErrorExit: false,
            cancellationToken: TestContext.Current.CancellationToken);
        File.Delete(patchFile);

        result.ExitedSuccessfully.Should().BeTrue(result.AllOutput);
        File.ReadAllText(filePath).Should().Be("patched\n");
        ((string)module.GitExecutable.GetOutput(new GitArgumentBuilder("rev-parse") { "HEAD" }).Trim()).Should()
            .Be(baseCommit);
        module.GitExecutable.GetOutput(new GitArgumentBuilder("diff") { "--name-only" }).Trim().Should()
            .Be(fileName);
        module.GitExecutable.GetOutput(new GitArgumentBuilder("diff") { "--cached", "--name-only" }).Trim()
            .Should().BeEmpty();
    }

    [Fact]
    public void BuildApply_should_apply_mailbox_patch_as_a_commit()
    {
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Avalonia Test");
        module.SetSetting("user.email", "avalonia@example.com");
        const string fileName = "patch-target.txt";
        string filePath = Path.Combine(_workingDirectory, fileName);
        File.WriteAllText(filePath, "base\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", fileName });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "base" });

        File.WriteAllText(filePath, "patched\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", fileName });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "patch-source" });
        string patch = module.GitExecutable.GetOutput(new GitArgumentBuilder("format-patch") { "--stdout", "-1" });
        string patchFile = Path.Combine(_workingDirectory, "change.patch");
        File.WriteAllText(patchFile, (string?)patch);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("reset") { "--quiet", "--hard", "HEAD~" });

        ExecutionResult result = module.GitExecutable.Execute(
            PatchWorkflow.BuildApply(module, patchFile),
            throwOnErrorExit: false,
            cancellationToken: TestContext.Current.CancellationToken);
        File.Delete(patchFile);

        result.ExitedSuccessfully.Should().BeTrue(result.AllOutput);
        File.ReadAllText(filePath).Should().Be("patched\n");
        ((string)module.GitExecutable.GetOutput(new GitArgumentBuilder("log") { "-1", "--format=%s" }).Trim()).Should()
            .Be("patch-source");
        module.GitExecutable.GetOutput(new GitArgumentBuilder("status") { "--porcelain=v1" }).Trim().Should()
            .BeEmpty();
    }

    [Fact]
    public void BuildApply_should_sign_off_mailbox_patch_and_report_the_patch_kind()
    {
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Avalonia Test");
        module.SetSetting("user.email", "avalonia@example.com");
        const string fileName = "patch-target.txt";
        string filePath = Path.Combine(_workingDirectory, fileName);
        File.WriteAllText(filePath, "base\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", fileName });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "base" });
        File.WriteAllText(filePath, "patched\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", fileName });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "patch-source" });
        string patchFile = Path.Combine(_workingDirectory, "signoff.patch");
        File.WriteAllText(patchFile,
            (string?)module.GitExecutable.GetOutput(new GitArgumentBuilder("format-patch") { "--stdout", "-1" }));
        module.GitExecutable.RunCommand(new GitArgumentBuilder("reset") { "--quiet", "--hard", "HEAD~" });

        PatchWorkflow.IsDiffPatch(patchFile).Should().BeFalse();
        ExecutionResult result = module.GitExecutable.Execute(
            PatchWorkflow.BuildApply(module, patchFile, new PatchApplyOptions(true, true)),
            throwOnErrorExit: false,
            cancellationToken: TestContext.Current.CancellationToken);
        File.Delete(patchFile);

        result.ExitedSuccessfully.Should().BeTrue(result.AllOutput);
        ((string)module.GitExecutable.GetOutput(new GitArgumentBuilder("log") { "-1", "--format=%B" })).Should()
            .Contain("Signed-off-by: Avalonia Test");
    }

    [AvaloniaFact]
    public async Task PartialStageWorkflow_should_unstage_only_selected_changed_lines()
    {
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Avalonia Test");
        module.SetSetting("user.email", "avalonia@example.com");
        const string fileName = "partial-unstage.txt";
        string filePath = Path.Combine(_workingDirectory, fileName);
        File.WriteAllText(filePath, "first original\nkeep\nsecond original\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", fileName });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "initial" });
        File.WriteAllText(filePath, "first updated\nkeep\nsecond updated\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", fileName });

        (Patch? diff, string? errorMessage) = await module.GetSingleDiffAsync(
            module.GetCurrentCheckout(),
            ObjectId.IndexId,
            fileName,
            oldFileName: null,
            extraDiffArguments: "",
            module.FilesEncoding,
            cacheResult: false,
            isTracked: true,
            useGitColoring: false,
            GitCommandConfiguration.Default,
            CancellationToken.None);
        errorMessage.Should().BeNull();
        string diffText = diff?.Text ?? throw new InvalidOperationException("The staged diff was not created.");
        int selectionStart = diffText.IndexOf("-first original", StringComparison.Ordinal);
        int selectionEnd = diffText.IndexOf("+first updated", StringComparison.Ordinal) + "+first updated".Length;
        GitItemStatus item = Enumerable
            .Single<GitItemStatus>(module.GetAllChangedFilesWithSubmodulesStatus(CancellationToken.None),
                status => status is { Name: fileName, Staged: StagedStatus.Index });

        PartialStageWorkflow.CanUnstage(item).Should().BeTrue();
        PartialStageWorkflow.CanStage(item).Should().BeFalse();
        byte[] patch =
            PartialStageWorkflow.CreatePatch(module, item, diffText, selectionStart, selectionEnd - selectionStart)
            ?? throw new InvalidOperationException("The selected changes did not produce a patch.");
        ExecutionResult result = PartialStageWorkflow.ApplyPatch(module, patch, true);

        result.ExitedSuccessfully.Should().BeTrue(result.AllOutput);
        string staged = module.GitExecutable.GetOutput(new GitArgumentBuilder("diff") { "--cached" });
        staged.Should().Contain("+second updated").And.NotContain("+first updated");
        File.ReadAllText(filePath).Should().Be("first updated\nkeep\nsecond updated\n");
        ((string)module.GitExecutable.GetOutput(new GitArgumentBuilder("diff"))).Should().Contain("+first updated");
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PartialStageWorkflow_should_discard_only_selected_changed_lines(bool staged)
    {
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Avalonia Test");
        module.SetSetting("user.email", "avalonia@example.com");
        const string fileName = "partial-discard.txt";
        string filePath = Path.Combine(_workingDirectory, fileName);
        File.WriteAllText(filePath, "first original\nkeep\nsecond original\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", fileName });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "initial" });
        File.WriteAllText(filePath, "first updated\nkeep\nsecond updated\n");
        if (staged)
        {
            module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", fileName });
        }

        (Patch? diff, string? errorMessage) = await module.GetSingleDiffAsync(
            staged ? module.GetCurrentCheckout() : ObjectId.IndexId,
            staged ? ObjectId.IndexId : ObjectId.WorkTreeId,
            fileName,
            oldFileName: null,
            extraDiffArguments: "",
            module.FilesEncoding,
            cacheResult: false,
            isTracked: true,
            useGitColoring: false,
            GitCommandConfiguration.Default,
            CancellationToken.None);
        errorMessage.Should().BeNull();
        string diffText = diff?.Text ?? throw new InvalidOperationException("The diff was not created.");
        int selectionStart = diffText.IndexOf("-first original", StringComparison.Ordinal);
        int selectionEnd = diffText.IndexOf("+first updated", StringComparison.Ordinal) + "+first updated".Length;
        GitItemStatus item = Enumerable
            .Single<GitItemStatus>(module.GetAllChangedFilesWithSubmodulesStatus(CancellationToken.None),
                status => status.Name == fileName &&
                          status.Staged == (staged ? StagedStatus.Index : StagedStatus.WorkTree));

        byte[] patch =
            PartialStageWorkflow.CreateDiscardPatch(module, item, diffText, selectionStart,
                selectionEnd - selectionStart)
            ?? throw new InvalidOperationException("The selected changes did not produce a patch.");
        ExecutionResult result = PartialStageWorkflow.ApplyDiscardPatch(module, patch, staged);

        result.ExitedSuccessfully.Should().BeTrue(result.AllOutput);
        File.ReadAllText(filePath).Should().Be("first original\nkeep\nsecond updated\n");
    }

    [AvaloniaFact]
    public void PartialStageWorkflow_should_reject_unsupported_working_tree_items()
    {
        GitItemStatus[] unsupportedItems =
        [
            new("new.txt") { Staged = StagedStatus.WorkTree, IsNew = true },
            new("deleted.txt") { Staged = StagedStatus.WorkTree, IsTracked = true, IsChanged = true, IsDeleted = true },
            new("copied.txt") { Staged = StagedStatus.WorkTree, IsTracked = true, IsChanged = true, IsCopied = true },
            new("conflict.txt")
            {
                Staged = StagedStatus.WorkTree, IsTracked = true, IsChanged = true, IsUnmerged = true
            },
            new("submodule") { Staged = StagedStatus.WorkTree, IsTracked = true, IsChanged = true, IsSubmodule = true },
            new("staged.txt") { Staged = StagedStatus.Index, IsTracked = true, IsChanged = true }
        ];

        unsupportedItems.Should().OnlyContain(item => !PartialStageWorkflow.CanStage(item));
    }

    [AvaloniaFact]
    public async Task RevisionGridControl_should_filter_by_message_author_committer_and_clear()
    {
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Search Author");
        module.SetSetting("user.email", "search@example.com");
        module.GitExecutable.RunCommand(
            new GitArgumentBuilder("commit") { "--quiet", "--allow-empty", "-m", "needle-result" });
        module.SetSetting("user.name", "Other Author");
        module.SetSetting("user.email", "other@example.com");
        module.GitExecutable.RunCommand(
            new GitArgumentBuilder("commit") { "--quiet", "--allow-empty", "-m", "ordinary-result" });

        FormBrowse form = new(new GitUiCommands(_serviceContainer, module));
        try
        {
            form.Show();
            RevisionGridControl revisionGrid = form.FindControl<RevisionGridControl>("RevisionGrid")
                                               ?? throw new InvalidOperationException("Revision grid was not created.");
            TextBox searchBox = revisionGrid.FindControl<TextBox>("txtRevisionFilter")
                                ?? throw new InvalidOperationException("Revision search box was not created.");
            ComboBox fieldPicker = revisionGrid.FindControl<ComboBox>("cbxRevisionFilterField")
                                   ?? throw new InvalidOperationException(
                                       "Revision search field picker was not created.");
            Button applyButton = revisionGrid.FindControl<Button>("btnApplyRevisionFilter")
                                 ?? throw new InvalidOperationException("Revision filter button was not created.");
            Button clearButton = revisionGrid.FindControl<Button>("btnClearRevisionFilter")
                                 ?? throw new InvalidOperationException(
                                     "Clear revision filter button was not created.");
            TextBlock loadingStatus = revisionGrid.FindControl<TextBlock>("lblLoadingStatus")
                                      ?? throw new InvalidOperationException(
                                          "Revision loading status was not created.");

            await WaitUntilAsync(() => loadingStatus.Text == "2 revisions");

            ListBox revisionList = revisionGrid.FindControl<ListBox>("lstRevisions")
                                   ?? throw new InvalidOperationException("Revision list was not created.");
            revisionList.SelectedIndex = 0;
            revisionList.SelectedItems?.Add(revisionList.Items.OfType<GitRevision>()
                .ElementAt(1));
            form.GetSelectedRevisions()
                .Select<GitRevision, string>(revision => revision.Subject)
                .Should().Equal("ordinary-result", "needle-result");

            searchBox.Text = "needle";
            applyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => loadingStatus.Text == "1 revisions");
            (revisionGrid.SelectedRevision?.Subject).Should().Be("needle-result");

            fieldPicker.SelectedItem = fieldPicker.Items
                .OfType<ComboBoxItem>()
                .Single(item => item.Content?.ToString() == TranslatedStrings.RevisionFilterAuthor);
            searchBox.Text = "Search Author";
            applyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => loadingStatus.Text == "1 revisions");
            (revisionGrid.SelectedRevision?.Subject).Should().Be("needle-result");

            fieldPicker.SelectedItem = fieldPicker.Items
                .OfType<ComboBoxItem>()
                .Single(item => item.Content?.ToString() == TranslatedStrings.RevisionFilterCommitter);
            searchBox.Text = "Other Author";
            applyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => loadingStatus.Text == "1 revisions");
            (revisionGrid.SelectedRevision?.Subject).Should().Be("ordinary-result");

            clearButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => loadingStatus.Text == "2 revisions");
        }
        finally
        {
            form.Close();
        }
    }

    [AvaloniaFact]
    public async Task RevisionGridControl_should_filter_diff_content_and_clear()
    {
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Search Author");
        module.SetSetting("user.email", "search@example.com");
        string filePath = Path.Combine(_workingDirectory, "search.txt");
        File.WriteAllText(filePath, "original\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", "search.txt" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "initial" });
        File.AppendAllText(filePath, "target \"quoted\" phrase\nliteral path\\\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-am", "matching-change" });
        File.AppendAllText(filePath, "another line\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-am", "unrelated-change" });

        FormBrowse form = new(new GitUiCommands(_serviceContainer, module));
        try
        {
            form.Show();
            RevisionGridControl revisionGrid = form.FindControl<RevisionGridControl>("RevisionGrid")
                                               ?? throw new InvalidOperationException("Revision grid was not created.");
            TextBox searchBox = revisionGrid.FindControl<TextBox>("txtRevisionFilter")
                                ?? throw new InvalidOperationException("Revision search box was not created.");
            ComboBox fieldPicker = revisionGrid.FindControl<ComboBox>("cbxRevisionFilterField")
                                   ?? throw new InvalidOperationException(
                                       "Revision search field picker was not created.");
            Button applyButton = revisionGrid.FindControl<Button>("btnApplyRevisionFilter")
                                 ?? throw new InvalidOperationException("Revision filter button was not created.");
            Button clearButton = revisionGrid.FindControl<Button>("btnClearRevisionFilter")
                                 ?? throw new InvalidOperationException(
                                     "Clear revision filter button was not created.");
            TextBlock loadingStatus = revisionGrid.FindControl<TextBlock>("lblLoadingStatus")
                                      ?? throw new InvalidOperationException(
                                          "Revision loading status was not created.");
            await WaitUntilAsync(() => loadingStatus.Text == "3 revisions");

            fieldPicker.SelectedItem = fieldPicker.Items.OfType<ComboBoxItem>()
                .Single(item => item.Content?.ToString() == TranslatedStrings.DiffContent);
            searchBox.Text = "\"quoted\" phrase";
            applyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => loadingStatus.Text == "1 revisions");
            (revisionGrid.SelectedRevision?.Subject).Should().Be("matching-change");

            searchBox.Text = @"target \Wquoted\W phrase";
            applyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => loadingStatus.Text == "1 revisions");
            (revisionGrid.SelectedRevision?.Subject).Should().Be("matching-change");

            searchBox.Text = "target \\\"quoted\\\" phrase";
            applyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => loadingStatus.Text == "1 revisions");
            (revisionGrid.SelectedRevision?.Subject).Should().Be("matching-change");

            searchBox.Text = @"path\\";
            applyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => loadingStatus.Text == "1 revisions");
            (revisionGrid.SelectedRevision?.Subject).Should().Be("matching-change");

            fieldPicker.SelectedItem = fieldPicker.Items.OfType<ComboBoxItem>()
                .Single(item => item.Content?.ToString() == TranslatedStrings.RevisionFilterMessage);
            searchBox.Text = "unrelated-change";
            applyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => loadingStatus.Text == "1 revisions");
            (revisionGrid.SelectedRevision?.Subject).Should().Be("unrelated-change");

            clearButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => loadingStatus.Text == "3 revisions");
        }
        finally
        {
            form.Close();
        }
    }

    [AvaloniaFact]
    public async Task RevisionGridControl_should_apply_cancel_and_reset_case_sensitivity()
    {
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Search Author");
        module.SetSetting("user.email", "search@example.com");
        module.GitExecutable.RunCommand(
            new GitArgumentBuilder("commit") { "--quiet", "--allow-empty", "-m", "needle-result" });
        module.GitExecutable.RunCommand(
            new GitArgumentBuilder("commit") { "--quiet", "--allow-empty", "-m", "ordinary-result" });

        bool previousBranchFilter = AppSettings.BranchFilterEnabled;
        bool previousCurrentBranch = AppSettings.ShowCurrentBranchOnly;
        bool previousReflog = AppSettings.ShowReflogReferences;
        FormBrowse? form = null;
        try
        {
            AppSettings.BranchFilterEnabled.Value = false;
            AppSettings.ShowCurrentBranchOnly.Value = false;
            AppSettings.ShowReflogReferences.Value = false;
            form = new FormBrowse(new GitUiCommands(_serviceContainer, module));
            form.Show();
            RevisionGridControl grid = form.FindControl<RevisionGridControl>("RevisionGrid")
                                       ?? throw new InvalidOperationException("Revision grid was not created.");
            TextBox search = grid.FindControl<TextBox>("txtRevisionFilter")
                             ?? throw new InvalidOperationException("Revision search box was not created.");
            Button apply = grid.FindControl<Button>("btnApplyRevisionFilter")
                           ?? throw new InvalidOperationException("Revision filter button was not created.");
            Button more = grid.FindControl<Button>("btnMoreRevisionFilters")
                          ?? throw new InvalidOperationException("More filters button was not created.");
            TextBlock status = grid.FindControl<TextBlock>("lblLoadingStatus")
                               ?? throw new InvalidOperationException("Revision loading status was not created.");
            await WaitUntilAsync(() => status.Text == "2 revisions");

            search.Text = "NEEDLE";
            apply.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => status.Text == "1 revisions");
            (grid.SelectedRevision?.Subject).Should().Be("needle-result");

            more.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<RevisionFilterWindow>().Any());
            RevisionFilterWindow dialog = form.OwnedWindows.OfType<RevisionFilterWindow>().Single();
            StackPanel content = dialog.Content as StackPanel
                                 ?? throw new InvalidOperationException("Revision filter content was not created.");
            CheckBox ignoreCase =
                content.Children.OfType<CheckBox>().Single(item => item.Name == "chkFilterIgnoreCase");
            ignoreCase.IsChecked.Should().BeTrue();
            ignoreCase.IsChecked = false;
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().First()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => status.Text == "0 revisions");

            more.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<RevisionFilterWindow>().Any());
            dialog = form.OwnedWindows.OfType<RevisionFilterWindow>().Single();
            content = dialog.Content as StackPanel
                      ?? throw new InvalidOperationException("Revision filter content was not created.");
            ignoreCase = content.Children.OfType<CheckBox>().Single(item => item.Name == "chkFilterIgnoreCase");
            ignoreCase.IsChecked.Should().BeFalse();
            ignoreCase.IsChecked = true;
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().Last()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => more.IsEnabled);
            status.Text.Should().Be("0 revisions");

            more.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<RevisionFilterWindow>().Any());
            dialog = form.OwnedWindows.OfType<RevisionFilterWindow>().Single();
            content = dialog.Content as StackPanel
                      ?? throw new InvalidOperationException("Revision filter content was not created.");
            ignoreCase = content.Children.OfType<CheckBox>().Single(item => item.Name == "chkFilterIgnoreCase");
            ignoreCase.IsChecked.Should().BeFalse();
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().Skip(1).First()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => status.Text == "1 revisions");
            (grid.SelectedRevision?.Subject).Should().Be("needle-result");
        }
        finally
        {
            form?.Close();
            AppSettings.BranchFilterEnabled.Value = previousBranchFilter;
            AppSettings.ShowCurrentBranchOnly.Value = previousCurrentBranch;
            AppSettings.ShowReflogReferences.Value = previousReflog;
        }
    }

    [AvaloniaFact]
    public async Task RevisionGridControl_should_apply_validate_and_clear_commit_limit()
    {
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Limit Author");
        module.SetSetting("user.email", "limit@example.com");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "--allow-empty", "-m", "first" });
        module.GitExecutable.RunCommand(
            new GitArgumentBuilder("commit") { "--quiet", "--allow-empty", "-m", "second" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "--allow-empty", "-m", "third" });

        int previousLimit = AppSettings.MaxRevisionGraphCommits;
        bool previousBranchFilter = AppSettings.BranchFilterEnabled;
        bool previousCurrentBranch = AppSettings.ShowCurrentBranchOnly;
        bool previousReflog = AppSettings.ShowReflogReferences;
        FormBrowse? form = null;
        try
        {
            AppSettings.MaxRevisionGraphCommits = 2;
            AppSettings.BranchFilterEnabled.Value = false;
            AppSettings.ShowCurrentBranchOnly.Value = false;
            AppSettings.ShowReflogReferences.Value = false;
            form = new FormBrowse(new GitUiCommands(_serviceContainer, module));
            form.Show();
            RevisionGridControl grid = form.FindControl<RevisionGridControl>("RevisionGrid")
                                       ?? throw new InvalidOperationException("Revision grid was not created.");
            Button more = grid.FindControl<Button>("btnMoreRevisionFilters")
                          ?? throw new InvalidOperationException("More filters button was not created.");
            TextBlock status = grid.FindControl<TextBlock>("lblLoadingStatus")
                               ?? throw new InvalidOperationException("Revision loading status was not created.");
            await WaitUntilAsync(() => status.Text == "2 revisions");

            more.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<RevisionFilterWindow>().Any());
            RevisionFilterWindow dialog = form.OwnedWindows.OfType<RevisionFilterWindow>().Single();
            StackPanel content = dialog.Content as StackPanel
                                 ?? throw new InvalidOperationException("Revision filter content was not created.");
            StackPanel limitPanel = content.Children.OfType<StackPanel>()
                .Single(panel => panel.Children.OfType<CheckBox>().Any(item => item.Name == "chkFilterCommitLimit"));
            CheckBox enabled = limitPanel.Children.OfType<CheckBox>().Single();
            TextBox limit = limitPanel.Children.OfType<TextBox>().Single();
            TextBlock error = content.Children.OfType<TextBlock>()
                .Single(item => item.Name == "lblFilterCommitLimitError");
            enabled.IsChecked.Should().BeFalse();
            limit.IsEnabled.Should().BeFalse();
            limit.Text.Should().Be("2");
            enabled.IsChecked = true;
            limit.IsEnabled.Should().BeTrue();
            Button[] buttons = content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().ToArray();
            foreach (string invalid in new[] { "", "-1", "1.5", "2147483648" })
            {
                limit.Text = invalid;
                buttons[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                dialog.IsVisible.Should().BeTrue();
                error.IsVisible.Should().BeTrue();
                status.Text.Should().Be("2 revisions");
            }

            limit.Text = "1";
            buttons[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => status.Text == "1 revisions");

            more.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<RevisionFilterWindow>().Any());
            dialog = form.OwnedWindows.OfType<RevisionFilterWindow>().Single();
            content = dialog.Content as StackPanel
                      ?? throw new InvalidOperationException("Revision filter content was not created.");
            limitPanel = content.Children.OfType<StackPanel>()
                .Single(panel => panel.Children.OfType<CheckBox>().Any(item => item.Name == "chkFilterCommitLimit"));
            enabled = limitPanel.Children.OfType<CheckBox>().Single();
            limit = limitPanel.Children.OfType<TextBox>().Single();
            enabled.IsChecked.Should().BeTrue();
            limit.Text.Should().Be("1");
            limit.Text = "0";
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().Last()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => more.IsEnabled);
            status.Text.Should().Be("1 revisions");

            more.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<RevisionFilterWindow>().Any());
            dialog = form.OwnedWindows.OfType<RevisionFilterWindow>().Single();
            content = dialog.Content as StackPanel
                      ?? throw new InvalidOperationException("Revision filter content was not created.");
            limitPanel = content.Children.OfType<StackPanel>()
                .Single(panel => panel.Children.OfType<CheckBox>().Any(item => item.Name == "chkFilterCommitLimit"));
            limit = limitPanel.Children.OfType<TextBox>().Single();
            limit.Text.Should().Be("1");
            limit.Text = "0";
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().First()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => status.Text == "3 revisions");

            more.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<RevisionFilterWindow>().Any());
            dialog = form.OwnedWindows.OfType<RevisionFilterWindow>().Single();
            content = dialog.Content as StackPanel
                      ?? throw new InvalidOperationException("Revision filter content was not created.");
            limitPanel = content.Children.OfType<StackPanel>()
                .Single(panel => panel.Children.OfType<CheckBox>().Any(item => item.Name == "chkFilterCommitLimit"));
            enabled = limitPanel.Children.OfType<CheckBox>().Single();
            limit = limitPanel.Children.OfType<TextBox>().Single();
            limit.Text.Should().Be("0");
            enabled.IsChecked = false;
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().First()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => status.Text == "2 revisions");

            more.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<RevisionFilterWindow>().Any());
            dialog = form.OwnedWindows.OfType<RevisionFilterWindow>().Single();
            content = dialog.Content as StackPanel
                      ?? throw new InvalidOperationException("Revision filter content was not created.");
            limitPanel = content.Children.OfType<StackPanel>()
                .Single(panel => panel.Children.OfType<CheckBox>().Any(item => item.Name == "chkFilterCommitLimit"));
            enabled = limitPanel.Children.OfType<CheckBox>().Single();
            limit = limitPanel.Children.OfType<TextBox>().Single();
            enabled.IsChecked.Should().BeFalse();
            enabled.IsChecked = true;
            limit.Text = "1";
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().First()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => status.Text == "1 revisions");

            more.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<RevisionFilterWindow>().Any());
            dialog = form.OwnedWindows.OfType<RevisionFilterWindow>().Single();
            content = dialog.Content as StackPanel
                      ?? throw new InvalidOperationException("Revision filter content was not created.");
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().Skip(1).First()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => status.Text == "2 revisions");
        }
        finally
        {
            form?.Close();
            AppSettings.MaxRevisionGraphCommits = previousLimit;
            AppSettings.BranchFilterEnabled.Value = previousBranchFilter;
            AppSettings.ShowCurrentBranchOnly.Value = previousCurrentBranch;
            AppSettings.ShowReflogReferences.Value = previousReflog;
        }
    }

    [AvaloniaFact]
    public async Task RevisionGridControl_should_filter_branch_wildcards_and_revision_ranges()
    {
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet", "-b", "main" });
        module.SetSetting("user.name", "Branch Tester");
        module.SetSetting("user.email", "branch@example.com");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "--allow-empty", "-m", "root" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("checkout") { "--quiet", "-b", "feature/alpha" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "--allow-empty", "-m", "alpha" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("checkout") { "--quiet", "main" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("checkout") { "--quiet", "-b", "feature/beta" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "--allow-empty", "-m", "beta" });

        int previousLimit = AppSettings.MaxRevisionGraphCommits;
        bool previousBranchFilter = AppSettings.BranchFilterEnabled;
        bool previousCurrentBranch = AppSettings.ShowCurrentBranchOnly;
        bool previousReflog = AppSettings.ShowReflogReferences;
        FormBrowse? form = null;
        try
        {
            AppSettings.MaxRevisionGraphCommits = 0;
            AppSettings.BranchFilterEnabled.Value = false;
            AppSettings.ShowCurrentBranchOnly.Value = false;
            AppSettings.ShowReflogReferences.Value = false;
            form = new FormBrowse(new GitUiCommands(_serviceContainer, module));
            form.Show();
            RevisionGridControl grid = form.FindControl<RevisionGridControl>("RevisionGrid")
                                       ?? throw new InvalidOperationException("Revision grid was not created.");
            Button more = grid.FindControl<Button>("btnMoreRevisionFilters")
                          ?? throw new InvalidOperationException("More filters button was not created.");
            TextBlock status = grid.FindControl<TextBlock>("lblLoadingStatus")
                               ?? throw new InvalidOperationException("Revision loading status was not created.");
            ListBox revisions = grid.FindControl<ListBox>("lstRevisions")
                                ?? throw new InvalidOperationException("Revision list was not created.");
            await WaitUntilAsync(() => status.Text == "3 revisions");

            more.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<RevisionFilterWindow>().Any());
            RevisionFilterWindow dialog = form.OwnedWindows.OfType<RevisionFilterWindow>().Single();
            StackPanel content = dialog.Content as StackPanel
                                 ?? throw new InvalidOperationException("Revision filter content was not created.");
            ListBox branches = content.Children.OfType<ListBox>().Single();
            IList selection = branches.SelectedItems
                              ?? throw new InvalidOperationException("Branch selection was not created.");
            selection.Add("refs/heads/feature/alpha");
            CheckBox manual = content.Children.OfType<CheckBox>()
                .Single(item => item.Name == "chkFilterBranchExpressions");
            TextBox expressions = content.Children.OfType<TextBox>()
                .Single(item => item.Name == "txtFilterBranchExpressions");
            manual.IsChecked = true;
            branches.IsEnabled.Should().BeFalse();
            expressions.IsEnabled.Should().BeTrue();
            expressions.Text.Should().Be("refs/heads/feature/alpha");
            expressions.Text = "feature/a*";
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().First()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => status.Text == "2 revisions");
            revisions.Items.OfType<GitRevision>().Select(revision => revision.Subject)
                .Should().BeEquivalentTo("root", "alpha");

            more.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<RevisionFilterWindow>().Any());
            dialog = form.OwnedWindows.OfType<RevisionFilterWindow>().Single();
            content = dialog.Content as StackPanel
                      ?? throw new InvalidOperationException("Revision filter content was not created.");
            manual = content.Children.OfType<CheckBox>().Single(item => item.Name == "chkFilterBranchExpressions");
            expressions = content.Children.OfType<TextBox>().Single(item => item.Name == "txtFilterBranchExpressions");
            manual.IsChecked.Should().BeTrue();
            expressions.Text.Should().Be("feature/a*");
            expressions.Text = "feature/alpha..feature/beta";
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().Last()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => more.IsEnabled);

            more.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<RevisionFilterWindow>().Any());
            dialog = form.OwnedWindows.OfType<RevisionFilterWindow>().Single();
            content = dialog.Content as StackPanel
                      ?? throw new InvalidOperationException("Revision filter content was not created.");
            manual = content.Children.OfType<CheckBox>().Single(item => item.Name == "chkFilterBranchExpressions");
            expressions = content.Children.OfType<TextBox>().Single(item => item.Name == "txtFilterBranchExpressions");
            expressions.Text.Should().Be("feature/a*");
            CheckBox currentBranch = content.Children.OfType<CheckBox>()
                .Single(item => item.Name == "chkFilterCurrentBranch");
            currentBranch.IsChecked = true;
            manual.IsEnabled.Should().BeFalse();
            expressions.IsEnabled.Should().BeFalse();
            currentBranch.IsChecked = false;
            manual.IsEnabled.Should().BeTrue();
            expressions.Text = "feature/alpha..feature/beta";
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().First()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => status.Text == "1 revisions");
            revisions.Items.OfType<GitRevision>().Select(revision => revision.Subject).Should().Equal("beta");

            more.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<RevisionFilterWindow>().Any());
            dialog = form.OwnedWindows.OfType<RevisionFilterWindow>().Single();
            content = dialog.Content as StackPanel
                      ?? throw new InvalidOperationException("Revision filter content was not created.");
            expressions = content.Children.OfType<TextBox>().Single(item => item.Name == "txtFilterBranchExpressions");
            expressions.Text.Should().Be("feature/alpha..feature/beta");
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().Skip(1).First()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => status.Text == "3 revisions");
        }
        finally
        {
            form?.Close();
            AppSettings.MaxRevisionGraphCommits = previousLimit;
            AppSettings.BranchFilterEnabled.Value = previousBranchFilter;
            AppSettings.ShowCurrentBranchOnly.Value = previousCurrentBranch;
            AppSettings.ShowReflogReferences.Value = previousReflog;
        }
    }

    [AvaloniaFact]
    public async Task RevisionGridControl_should_filter_selected_branches_and_restore_all()
    {
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet", "-b", "first" });
        module.SetSetting("user.name", "Branch Tester");
        module.SetSetting("user.email", "branch@example.com");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "--allow-empty", "-m", "root" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("branch") { "second" });
        module.GitExecutable.RunCommand(
            new GitArgumentBuilder("commit") { "--quiet", "--allow-empty", "-m", "first-only" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("checkout") { "--quiet", "second" });
        module.GitExecutable.RunCommand(
            new GitArgumentBuilder("commit") { "--quiet", "--allow-empty", "-m", "second-only" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("update-ref") { "refs/remotes/origin/first", "second" });

        bool previousBranchFilter = AppSettings.BranchFilterEnabled;
        bool previousCurrentBranch = AppSettings.ShowCurrentBranchOnly;
        bool previousReflog = AppSettings.ShowReflogReferences;
        FormBrowse? form = null;
        try
        {
            AppSettings.BranchFilterEnabled.Value = false;
            AppSettings.ShowCurrentBranchOnly.Value = false;
            AppSettings.ShowReflogReferences.Value = false;
            form = new FormBrowse(new GitUiCommands(_serviceContainer, module));
            form.Show();
            RevisionGridControl revisionGrid = form.FindControl<RevisionGridControl>("RevisionGrid")
                                               ?? throw new InvalidOperationException("Revision grid was not created.");
            TextBlock loadingStatus = revisionGrid.FindControl<TextBlock>("lblLoadingStatus")
                                      ?? throw new InvalidOperationException(
                                          "Revision loading status was not created.");
            Button moreFilters = revisionGrid.FindControl<Button>("btnMoreRevisionFilters")
                                 ?? throw new InvalidOperationException("More filters button was not created.");
            ListBox revisions = revisionGrid.FindControl<ListBox>("lstRevisions")
                                ?? throw new InvalidOperationException("Revision list was not created.");
            await WaitUntilAsync(() => loadingStatus.Text == "3 revisions");

            moreFilters.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<RevisionFilterWindow>().Any());
            RevisionFilterWindow dialog = form.OwnedWindows.OfType<RevisionFilterWindow>().Single();
            StackPanel content = dialog.Content as StackPanel
                                 ?? throw new InvalidOperationException("Revision filter content was not created.");
            ListBox branches = content.Children.OfType<ListBox>().Single();
            branches.Items.OfType<string>().Should()
                .Contain(["refs/heads/first", "refs/heads/second", "refs/remotes/origin/first"]);
            IList selectedBranches = branches.SelectedItems
                                     ?? throw new InvalidOperationException("Branch selection was not created.");
            selectedBranches.Add("refs/heads/first");
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().First()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => loadingStatus.Text == "2 revisions");
            revisions.Items.OfType<GitRevision>().Select(revision => revision.Subject)
                .Should().Equal("first-only", "root");

            moreFilters.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<RevisionFilterWindow>().Any());
            dialog = form.OwnedWindows.OfType<RevisionFilterWindow>().Single();
            content = dialog.Content as StackPanel
                      ?? throw new InvalidOperationException("Revision filter content was not created.");
            branches = content.Children.OfType<ListBox>().Single();
            selectedBranches = branches.SelectedItems
                               ?? throw new InvalidOperationException("Branch selection was not created.");
            selectedBranches.OfType<string>().Should().Equal("refs/heads/first");
            selectedBranches.Add("refs/remotes/origin/first");
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().Last()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            await WaitUntilAsync(() => moreFilters.IsEnabled);
            moreFilters.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<RevisionFilterWindow>().Any());
            dialog = form.OwnedWindows.OfType<RevisionFilterWindow>().Single();
            content = dialog.Content as StackPanel
                      ?? throw new InvalidOperationException("Revision filter content was not created.");
            branches = content.Children.OfType<ListBox>().Single();
            selectedBranches = branches.SelectedItems
                               ?? throw new InvalidOperationException("Branch selection was not created.");
            selectedBranches.OfType<string>().Should().Equal("refs/heads/first");
            selectedBranches.Add("refs/remotes/origin/first");
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().First()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => loadingStatus.Text == "3 revisions");

            moreFilters.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<RevisionFilterWindow>().Any());
            dialog = form.OwnedWindows.OfType<RevisionFilterWindow>().Single();
            content = dialog.Content as StackPanel
                      ?? throw new InvalidOperationException("Revision filter content was not created.");
            branches = content.Children.OfType<ListBox>().Single();
            CheckBox currentBranch = content.Children.OfType<CheckBox>()
                .Single(item => item.Name == "chkFilterCurrentBranch");
            CheckBox reflog = content.Children.OfType<CheckBox>().Single(item => item.Name == "chkFilterReflog");
            currentBranch.IsChecked = true;
            branches.IsEnabled.Should().BeFalse();
            currentBranch.IsChecked = false;
            reflog.IsChecked = true;
            branches.IsEnabled.Should().BeFalse();
            reflog.IsChecked = false;
            branches.IsEnabled.Should().BeTrue();
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().Skip(1).First()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => !AppSettings.BranchFilterEnabled.Value && loadingStatus.Text == "3 revisions");
        }
        finally
        {
            form?.Close();
            AppSettings.BranchFilterEnabled.Value = previousBranchFilter;
            AppSettings.ShowCurrentBranchOnly.Value = previousCurrentBranch;
            AppSettings.ShowReflogReferences.Value = previousReflog;
        }
    }

    [AvaloniaFact]
    public async Task FileHistoryWindow_should_apply_exact_rename_preference_to_history_and_details()
    {
        bool originalExact = AppSettings.FollowRenamesInFileHistoryExactOnly;
        GitModule module = CreateRepositoryWithRemote();
        FileHistoryWindow? window = null;
        try
        {
            string originalPath = Path.Combine(_workingDirectory, "tracked.txt");
            string renamedPath = Path.Combine(_workingDirectory, "renamed.txt");
            File.WriteAllText(originalPath, "line 1\nline 2\nline 3\nline 4\nline 5\nline 6\nline 7\nline 8\n");
            module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-am", "base-content" });
            module.GitExecutable.RunCommand(new GitArgumentBuilder("mv") { "tracked.txt", "renamed.txt" });
            File.AppendAllText(renamedPath, "additional line\n");
            module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-am", "modified-rename" });
            module.GitExecutable.RunCommand(new GitArgumentBuilder("mv") { "renamed.txt", "final.txt" });
            module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "exact-rename" });

            AppSettings.FollowRenamesInFileHistoryExactOnly = false;
            window = new FileHistoryWindow(module, "final.txt");
            window.Show();
            Grid content = window.Content as Grid
                           ?? throw new InvalidOperationException("File history content was not created.");
            ListBox history = content.Children[0] as ListBox
                              ?? throw new InvalidOperationException("File history list was not created.");
            TextBlock status = content.Children[1] as TextBlock
                               ?? throw new InvalidOperationException("File history status was not created.");
            await WaitUntilAsync(() => status.Text == TranslatedStrings.FileHistoryLoaded);
            history.Items.OfType<GitRevision>().Select(revision => revision.Subject).Should().Contain("base-content");
            window.Close();

            AppSettings.FollowRenamesInFileHistoryExactOnly = true;
            window = new FileHistoryWindow(module, "final.txt");
            AppSettings.FollowRenamesInFileHistoryExactOnly = false;
            window.Show();
            content = window.Content as Grid
                      ?? throw new InvalidOperationException("File history content was not created.");
            history = content.Children[0] as ListBox
                      ?? throw new InvalidOperationException("File history list was not created.");
            status = content.Children[1] as TextBlock
                     ?? throw new InvalidOperationException("File history status was not created.");
            await WaitUntilAsync(() => status.Text == TranslatedStrings.FileHistoryLoaded);
            history.Items.OfType<GitRevision>().Select(revision => revision.Subject).Should()
                .Equal("exact-rename", "modified-rename");
            history.SelectedIndex = 1;
            StackPanel actions = content.Children[3] as StackPanel
                                 ?? throw new InvalidOperationException("File history actions were not created.");
            actions.Children.OfType<Button>().ElementAt(1).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => status.Text == TranslatedStrings.DiffLoaded
                                       || (status.Text != TranslatedStrings.LoadingData
                                           && status.Text != TranslatedStrings.FileHistoryLoaded));
            status.Text.Should().Be(TranslatedStrings.DiffLoaded);
            TextBox details = content.Children[2] as TextBox
                              ?? throw new InvalidOperationException("File history details view was not created.");
            details.Text.Should().Contain("+additional line");
        }
        finally
        {
            window?.Close();
            AppSettings.FollowRenamesInFileHistoryExactOnly = originalExact;
        }
    }

    [AvaloniaFact]
    public async Task FileHistoryWindow_should_follow_renames_and_blame_the_selected_revision()
    {
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Original Author");
        module.SetSetting("user.email", "original@example.com");
        File.WriteAllText(Path.Combine(_workingDirectory, "history.txt"), "original line\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", "history.txt" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "initial-file" });

        module.GitExecutable.RunCommand(new GitArgumentBuilder("mv") { "history.txt", "renamed.txt" });
        File.AppendAllText(Path.Combine(_workingDirectory, "renamed.txt"), "new line\n");
        module.SetSetting("user.name", "Recent Author");
        module.SetSetting("user.email", "recent@example.com");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-am", "rename-update" });

        FileHistoryWindow window = new(module, "renamed.txt", module.GetCurrentCheckout());
        try
        {
            window.Show();
            Grid content = window.Content as Grid
                           ?? throw new InvalidOperationException("File history content was not created.");
            ListBox history = content.Children[0] as ListBox
                              ?? throw new InvalidOperationException("File history list was not created.");
            TextBlock status = content.Children[1] as TextBlock
                               ?? throw new InvalidOperationException("File history status was not created.");
            TextBox details = content.Children[2] as TextBox
                              ?? throw new InvalidOperationException("File history details view was not created.");
            StackPanel actions = content.Children[3] as StackPanel
                                 ?? throw new InvalidOperationException("File history actions were not created.");
            Button showBlame = actions.Children[0] as Button
                               ?? throw new InvalidOperationException("File blame button was not created.");
            Button showDiff = actions.Children[1] as Button
                              ?? throw new InvalidOperationException("File history diff button was not created.");

            await WaitUntilAsync(() => status.Text == TranslatedStrings.FileHistoryLoaded);
            history.Items.Count.Should().Be(2);
            showBlame.IsEnabled.Should().BeTrue();
            showDiff.IsEnabled.Should().BeTrue();

            showDiff.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => status.Text == TranslatedStrings.DiffLoaded);
            details.Text.Should().Contain("rename from history.txt");
            details.Text.Should().Contain("rename to renamed.txt");
            details.Text.Should().Contain("+new line");

            showBlame.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => status.Text == TranslatedStrings.BlameLoaded);

            string[] blameLines = details.Text.Split(Environment.NewLine);
            blameLines.Should().Contain(line =>
                line.Contains("Original Author", StringComparison.Ordinal) &&
                line.Contains("original line", StringComparison.Ordinal));
            blameLines.Should().Contain(line =>
                line.Contains("Recent Author", StringComparison.Ordinal) &&
                line.Contains("new line", StringComparison.Ordinal));

            history.SelectedIndex = history.Items
                .OfType<GitRevision>()
                .Select((revision, index) => (revision, index))
                .Single(item => item.revision.Subject == "initial-file")
                .index;
            details.Text.Should().BeEmpty();
            status.Text.Should().Be(TranslatedStrings.FileHistoryLoaded);

            showDiff.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => status.Text == TranslatedStrings.DiffLoaded
                                       || (status.Text != TranslatedStrings.LoadingData &&
                                           status.Text != TranslatedStrings.FileHistoryLoaded));
            status.Text.Should().Be(TranslatedStrings.DiffLoaded);
            details.Text.Should().Contain("+original line");
            details.Text.Should().NotContain("+new line");

            showBlame.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => status.Text == TranslatedStrings.BlameLoaded
                                       || (status.Text != TranslatedStrings.LoadingData &&
                                           status.Text != TranslatedStrings.FileHistoryLoaded));
            status.Text.Should().Be(TranslatedStrings.BlameLoaded);
            details.Text.Split(Environment.NewLine).Should().ContainSingle(line =>
                line.Contains("Original Author", StringComparison.Ordinal) &&
                line.Contains("original line", StringComparison.Ordinal));

            int currentRevisionIndex = history.Items
                .OfType<GitRevision>()
                .Select((revision, index) => (revision, index))
                .Single(item => item.revision.Subject == "rename-update")
                .index;
            showDiff.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            status.Text.Should().Be(TranslatedStrings.LoadingData);
            history.SelectedIndex = currentRevisionIndex;
            await WaitUntilAsync(() => status.Text == TranslatedStrings.FileHistoryLoaded);
            details.Text.Should().BeEmpty();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_verify_only_the_selected_commit_when_the_signature_tab_is_open()
    {
        GitModule module = CreateRepositoryWithRemote();
        ObjectId first = module.GetCurrentCheckout();
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "--allow-empty", "-m", "next" });
        ObjectId second = module.GetCurrentCheckout();
        bool showGpg = AppSettings.ShowGpgInformation.Value;
        AppSettings.ShowGpgInformation.Value = true;
        FormBrowse form = new(new GitUiCommands(_serviceContainer, module));
        try
        {
            form.Show();
            RevisionGridControl grid = form.FindControl<RevisionGridControl>("RevisionGrid")
                                       ?? throw new InvalidOperationException("The revision grid was not created.");
            TextBlock loading = grid.FindControl<TextBlock>("lblLoadingStatus")
                                ?? throw new InvalidOperationException("The loading status was not created.");
            await WaitUntilAsync(() => loading.Text == "2 revisions");
            TabControl tabs = form.FindControl<TabControl>("fileListTabs")
                              ?? throw new InvalidOperationException("The file tabs were not created.");
            TabItem signature = form.FindControl<TabItem>("signatureTab")
                                ?? throw new InvalidOperationException("The signature tab was not created.");
            TextBlock status = form.FindControl<TextBlock>("lblSignatureStatus")
                               ?? throw new InvalidOperationException("The signature status was not created.");
            TextBox details = form.FindControl<TextBox>("txtSignatureDetails")
                              ?? throw new InvalidOperationException("The signature details were not created.");
            grid.SelectRevision(first);
            await WaitUntilAsync(() => signature.IsVisible);
            status.Text.Should().BeEmpty();
            tabs.SelectedItem = signature;
            await WaitUntilAsync(() => status.Text == TranslatedStrings.SignatureNone);
            details.Text.Should().BeEmpty();
            grid.SelectRevision(second);
            status.Text.Should().BeEmpty();
            await WaitUntilAsync(() => status.Text == TranslatedStrings.SignatureNone);

            AppSettings.ShowGpgInformation.Value = false;
            grid.SelectRevision(first);
            tabs.SelectedItem = form.FindControl<TabItem>("commitFilesTab")
                                ?? throw new InvalidOperationException("The commit files tab was not created.");
            await WaitUntilAsync(() => !signature.IsVisible);
            status.Text.Should().BeEmpty();

            AppSettings.ShowGpgInformation.Value = true;
            grid.SelectRevision(second);
            await WaitUntilAsync(() => signature.IsVisible);
            tabs.SelectedItem = signature;
            await WaitUntilAsync(() => status.Text == TranslatedStrings.SignatureNone);

            ListBox revisions = grid.FindControl<ListBox>("lstRevisions")
                                ?? throw new InvalidOperationException("The revision list was not created.");
            revisions.SelectedItems?.Add(revisions.Items.OfType<GitRevision>().Single(item => item.ObjectId == first));
            await WaitUntilAsync(() => !signature.IsVisible);
            status.Text.Should().BeEmpty();
            tabs.SelectedItem.Should().NotBe(signature);
        }
        finally
        {
            form.Close();
            AppSettings.ShowGpgInformation.Value = showGpg;
        }
    }

    [AvaloniaFact]
    public async Task CommitSignatureWorkflow_should_report_git_failure_instead_of_claiming_no_signature()
    {
        GitModule module = CreateRepositoryWithRemote();
        Func<Task> load = () => CommitSignatureWorkflow.LoadAsync(module,
            ObjectId.Parse("0123456789012345678901234567890123456789"),
            TestContext.Current.CancellationToken);
        await load.Should().ThrowAsync<ExternalOperationException>();
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_preview_images_from_the_selected_revision_and_restore_text_view()
    {
        GitModule module = CreateRepositoryWithRemote();
        File.WriteAllBytes(Path.Combine(_workingDirectory, "image.png"),
            Convert.FromBase64String(
                "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4z8DwHwAFAAH/iZk9HQAAAABJRU5ErkJggg=="));
        File.WriteAllText(Path.Combine(_workingDirectory, "broken.png"), "not an image");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", "image.png", "broken.png" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "images" });
        File.WriteAllText(Path.Combine(_workingDirectory, "image.png"), "modified working tree");
        FormBrowse form = new(new GitUiCommands(_serviceContainer, module));
        try
        {
            form.Show();
            RevisionGridControl grid = form.FindControl<RevisionGridControl>("RevisionGrid")
                                       ?? throw new InvalidOperationException("Revision grid was not created.");
            TextBlock loading = grid.FindControl<TextBlock>("lblLoadingStatus")
                                ?? throw new InvalidOperationException("Revision loading status was not created.");
            await WaitUntilAsync(() => loading.Text == "2 revisions");
            TabControl tabs = form.FindControl<TabControl>("fileListTabs")
                              ?? throw new InvalidOperationException("File list tabs were not created.");
            tabs.SelectedItem = form.FindControl<TabItem>("revisionTreeTab")
                                ?? throw new InvalidOperationException("Revision tree tab was not created.");
            RevisionFileTreePanel panel = form.FindControl<RevisionFileTreePanel>("revisionFileTree")
                                          ?? throw new InvalidOperationException("Revision tree was not created.");
            ListBox tree = ((DockPanel)panel.Content!).Children.OfType<ListBox>().Single();
            FileViewer viewer = form.FindControl<FileViewer>("fileViewer")
                                ?? throw new InvalidOperationException("File viewer was not created.");
            Image image = viewer.FindControl<Image>("imagePreview")
                          ?? throw new InvalidOperationException("Image preview was not created.");
            ScrollViewer imageScroll = viewer.FindControl<ScrollViewer>("imageScrollViewer")
                                       ?? throw new InvalidOperationException("Image scroll viewer was not created.");
            grid.SelectRevision(module.GetCurrentCheckout());
            await WaitUntilAsync(() => tree.Items.OfType<RevisionTreeEntry>().Any(item => item.Path == "image.png"));
            tree.SelectedItem = tree.Items.OfType<RevisionTreeEntry>().Single(item => item.Path == "image.png");
            await WaitUntilAsync(() => image.Source is not null || viewer.Text.Length > 0);
            viewer.Text.Should().BeEmpty();
            imageScroll.IsVisible.Should().BeTrue();
            tabs.SelectedItem = form.FindControl<TabItem>("commitFilesTab")
                                ?? throw new InvalidOperationException("Commit files tab was not created.");
            image.Source.Should().BeNull();
            imageScroll.IsVisible.Should().BeFalse();
            tabs.SelectedItem = form.FindControl<TabItem>("revisionTreeTab")
                                ?? throw new InvalidOperationException("Revision tree tab was not created.");
            await WaitUntilAsync(() => tree.Items.OfType<RevisionTreeEntry>().Any(item => item.Path == "tracked.txt"));

            tree.SelectedItem = tree.Items.OfType<RevisionTreeEntry>().Single(item => item.Path == "tracked.txt");
            await WaitUntilAsync(() => viewer.Text.Contains("initial", StringComparison.Ordinal));
            image.Source.Should().BeNull();
            imageScroll.IsVisible.Should().BeFalse();

            tree.SelectedItem = tree.Items.OfType<RevisionTreeEntry>().Single(item => item.Path == "broken.png");
            await WaitUntilAsync(() => viewer.Text.StartsWith("Could not display the file:", StringComparison.Ordinal));
            image.Source.Should().BeNull();
            imageScroll.IsVisible.Should().BeFalse();
        }
        finally
        {
            form.Close();
        }
    }

    [AvaloniaFact]
    public async Task CompareRevisionsWindow_and_StashManagerWindow_should_show_searchable_git_diffs()
    {
        GitModule module = CreateRepositoryWithRemote();
        ObjectId firstId = module.GetCurrentCheckout();
        File.WriteAllText(Path.Combine(_workingDirectory, "tracked.txt"), "committed change\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", "tracked.txt" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "change" });
        ObjectId secondId = module.GetCurrentCheckout();
        File.WriteAllText(Path.Combine(_workingDirectory, "tracked.txt"), "stashed change\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("stash") { "push", "--quiet" });
        IReadOnlyList<GitStash> stashes = module.GetStashes(false);
        stashes.Should().HaveCount(1);
        GitRevision first = new(firstId);
        GitRevision second = new(secondId) { ParentIds = [firstId] };
        CompareRevisionsWindow compare = new(module, first, second);
        StashManagerWindow stash = new(module, stashes);
        try
        {
            compare.Show();
            stash.Show();
            FileViewer compareViewer = ((Grid)compare.Content!).Children.OfType<FileViewer>().Single();
            FileViewer stashViewer = ((Grid)stash.Content!).Children.OfType<FileViewer>().Single();
            await WaitUntilAsync(() => compareViewer.Text.Contains("+committed change", StringComparison.Ordinal));
            await WaitUntilAsync(() => stashViewer.Text.Contains("+stashed change", StringComparison.Ordinal));
            foreach (FileViewer viewer in new[] { compareViewer, stashViewer })
            {
                TextEditor editor = viewer.FindControl<TextEditor>("TextEditor")
                                    ?? throw new InvalidOperationException("The viewer editor was not created.");
                Button find = viewer.FindControl<Button>("btnFind")
                              ?? throw new InvalidOperationException("The viewer search button was not created.");
                editor.IsReadOnly.Should().BeTrue();
                find.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                editor.SearchPanel.IsOpened.Should().BeTrue();
                viewer.FindControl<Button>("btnNextHunk")!.IsEnabled.Should().BeTrue();
            }
        }
        finally
        {
            stash.Close();
            compare.Close();
        }
    }

    [AvaloniaFact]
    public async Task Diff_viewers_should_reload_with_whitespace_options_without_altering_working_tree_staging()
    {
        GitModule module = CreateRepositoryWithRemote();
        string path = Path.Combine(_workingDirectory, "tracked.txt");
        module.SetSetting("diff.context", "1");
        File.WriteAllText(path, "before-1\nbefore-2\nbefore-3\nsame line\nold value\nafter-1\nafter-2\nafter-3\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", "tracked.txt" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "baseline" });
        ObjectId firstId = module.GetCurrentCheckout();
        File.WriteAllText(path, "before-1\nbefore-2\nbefore-3\nsame   line\nnew value\nafter-1\nafter-2\nafter-3\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", "tracked.txt" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "change" });
        ObjectId secondId = module.GetCurrentCheckout();
        File.WriteAllText(path, "before-1\nbefore-2\nbefore-3\nsame    line\nstash value\nafter-1\nafter-2\nafter-3\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("stash") { "push", "--quiet" });
        File.WriteAllText(path,
            "before-1\nbefore-2\nbefore-3\nsame      line\nworking value\nafter-1\nafter-2\nafter-3\n");
        GitRevision first = new(firstId);
        GitRevision second = new(secondId) { ParentIds = [firstId] };
        CompareRevisionsWindow compare = new(module, first, second);
        StashManagerWindow stash = new(module, module.GetStashes(false));
        FormBrowse form = new(new GitUiCommands(_serviceContainer, module));
        try
        {
            compare.Show();
            stash.Show();
            form.Show();
            FileViewer compareViewer = ((Grid)compare.Content!).Children.OfType<FileViewer>().Single();
            FileViewer stashViewer = ((Grid)stash.Content!).Children.OfType<FileViewer>().Single();
            FileViewer browseViewer = form.FindControl<FileViewer>("fileViewer")
                                      ?? throw new InvalidOperationException("The diff viewer was not created.");
            RevisionGridControl revisionGrid = form.FindControl<RevisionGridControl>("RevisionGrid")
                                               ?? throw new InvalidOperationException(
                                                   "The revision grid was not created.");
            ListBox revisions = revisionGrid.FindControl<ListBox>("lstRevisions")
                                ?? throw new InvalidOperationException("The revision list was not created.");
            await WaitUntilAsync(() =>
                revisions.Items.OfType<GitRevision>().Any(revision => revision.ObjectId == secondId));
            revisionGrid.SelectRevision(secondId);
            await WaitUntilAsync(() => compareViewer.Text.Contains("+same   line", StringComparison.Ordinal));
            compareViewer.Text.Should().Contain("\n before-3\n").And.NotContain("\n before-2\n");
            await WaitUntilAsync(() => stashViewer.Text.Contains("+same    line", StringComparison.Ordinal));
            await WaitUntilAsync(() => browseViewer.Text.Contains("+same   line", StringComparison.Ordinal));
            foreach (FileViewer viewer in new[] { compareViewer, stashViewer, browseViewer })
            {
                Button copy = viewer.FindControl<Button>("btnCopyPatch")
                              ?? throw new InvalidOperationException("The copy patch button was not created.");
                copy.IsVisible.Should().BeTrue();
                ComboBox options = viewer.FindControl<ComboBox>("cbxDiffWhitespace")
                                   ?? throw new InvalidOperationException("Diff options were not created.");
                options.SelectedIndex = 2;
            }

            await WaitUntilAsync(() => compareViewer.Text.Contains("+new value", StringComparison.Ordinal)
                                       && !compareViewer.Text.Contains("+same   line", StringComparison.Ordinal));
            await WaitUntilAsync(() => stashViewer.Text.Contains("+stash value", StringComparison.Ordinal)
                                       && !stashViewer.Text.Contains("+same    line", StringComparison.Ordinal));
            await WaitUntilAsync(() => browseViewer.Text.Contains("+new value", StringComparison.Ordinal)
                                       && !browseViewer.Text.Contains("+same   line", StringComparison.Ordinal));
            foreach (FileViewer viewer in new[] { compareViewer, stashViewer, browseViewer })
            {
                TextBox context = viewer.FindControl<TextBox>("txtDiffContext")
                                  ?? throw new InvalidOperationException("The context editor was not created.");
                Button apply = viewer.FindControl<Button>("btnApplyDiffContext")
                               ?? throw new InvalidOperationException("The context apply button was not created.");
                context.Text = "0";
                apply.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }

            await WaitUntilAsync(() => compareViewer.Text.Contains("@@ -5 +5 @@", StringComparison.Ordinal));
            await WaitUntilAsync(() => stashViewer.Text.Contains("@@ -5 +5 @@", StringComparison.Ordinal));
            await WaitUntilAsync(() => browseViewer.Text.Contains("@@ -5 +5 @@", StringComparison.Ordinal));
            TextBox compareContext = compareViewer.FindControl<TextBox>("txtDiffContext")
                                     ?? throw new InvalidOperationException("The context editor was not created.");
            Button applyContext = compareViewer.FindControl<Button>("btnApplyDiffContext")
                                  ?? throw new InvalidOperationException("The context apply button was not created.");
            compareContext.Text = string.Empty;
            applyContext.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => compareViewer.Text.Contains("\n same   line\n", StringComparison.Ordinal));
            compareViewer.Text.Should().NotContain("\n before-3\n");
            ComboBox compareOptions = compareViewer.FindControl<ComboBox>("cbxDiffWhitespace")
                                      ?? throw new InvalidOperationException("Diff options were not created.");
            compareOptions.SelectedIndex = 0;
            await WaitUntilAsync(() => compareViewer.Text.Contains("+same   line", StringComparison.Ordinal));
            TabControl tabs = form.FindControl<TabControl>("fileListTabs")
                              ?? throw new InvalidOperationException("The file tabs were not created.");
            tabs.SelectedItem = form.FindControl<TabItem>("workingTreeTab");
            StackPanel diffOptions = browseViewer.FindControl<StackPanel>("diffOptions")
                                     ?? throw new InvalidOperationException("Diff options were not created.");
            diffOptions.IsVisible.Should().BeFalse();
            WorkingTreePanel workingTree = form.FindControl<WorkingTreePanel>("workingTreePanel")
                                           ?? throw new InvalidOperationException("The working tree was not created.");
            ListBox unstaged = workingTree.FindControl<ListBox>("lstUnstaged")
                               ?? throw new InvalidOperationException("The unstaged list was not created.");
            await WaitUntilAsync(() => unstaged.Items.OfType<GitItemStatus>().Any(item => item.Name == "tracked.txt"));
            unstaged.SelectedItem = unstaged.Items.OfType<GitItemStatus>().Single(item => item.Name == "tracked.txt");
            await WaitUntilAsync(() => browseViewer.Text.Contains("+same      line", StringComparison.Ordinal));
            browseViewer.Text.Should().Contain("+working value");
        }
        finally
        {
            form.Close();
            stash.Close();
            compare.Close();
        }
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_copy_relative_and_full_paths_from_the_revision_tree()
    {
        GitModule module = CreateRepositoryWithRemote();
        FormBrowse form = new(new GitUiCommands(_serviceContainer, module));
        try
        {
            form.Show();
            RevisionGridControl grid = form.FindControl<RevisionGridControl>("RevisionGrid")
                                       ?? throw new InvalidOperationException("The revision grid was not created.");
            await WaitUntilAsync(() => grid.FindControl<TextBlock>("lblLoadingStatus")?.Text == "1 revisions");
            TabControl tabs = form.FindControl<TabControl>("fileListTabs")
                              ?? throw new InvalidOperationException("The file tabs were not created.");
            tabs.SelectedItem = form.FindControl<TabItem>("revisionTreeTab");
            RevisionFileTreePanel panel = form.FindControl<RevisionFileTreePanel>("revisionFileTree")
                                          ?? throw new InvalidOperationException("The revision tree was not created.");
            ListBox list = ((DockPanel)panel.Content!).Children.OfType<ListBox>().Single();
            grid.SelectRevision(module.GetCurrentCheckout());
            await WaitUntilAsync(() =>
                list.Items.OfType<RevisionTreeEntry>().Any(entry => entry.Path == "tracked.txt"));
            list.SelectedItem = list.Items.OfType<RevisionTreeEntry>().Single(entry => entry.Path == "tracked.txt");
            ContextMenu menu =
                list.ContextMenu ?? throw new InvalidOperationException("The tree menu was not created.");
            MenuItem[] actions = [.. (IEnumerable<MenuItem>)menu.ItemsSource!];
            IClipboard clipboard =
                form.Clipboard ?? throw new InvalidOperationException("The clipboard was not created.");
            await clipboard.SetTextAsync(string.Empty);
            actions.Single(item => item.Name == "mnuTreeCopyPath").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            for (int i = 0; i < 500 && await clipboard.TryGetTextAsync() != "tracked.txt"; i++)
            {
                await Task.Delay(10);
            }

            (await clipboard.TryGetTextAsync()).Should().Be("tracked.txt");
            string fullPath = Path.GetFullPath(Path.Combine(_workingDirectory, "tracked.txt"));
            actions.Single(item => item.Name == "mnuTreeCopyFullPath")
                .RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            for (int i = 0; i < 500 && await clipboard.TryGetTextAsync() != fullPath; i++)
            {
                await Task.Delay(10);
            }

            (await clipboard.TryGetTextAsync()).Should().Be(fullPath);
        }
        finally
        {
            form.Close();
        }
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_open_blame_for_the_revision_tree_file()
    {
        GitModule module = CreateRepositoryWithRemote();
        FormBrowse form = new(new GitUiCommands(_serviceContainer, module));
        try
        {
            form.Show();
            RevisionGridControl revisionGrid = form.FindControl<RevisionGridControl>("RevisionGrid")
                                               ?? throw new InvalidOperationException("Revision grid was not created.");
            TextBlock loadingStatus = revisionGrid.FindControl<TextBlock>("lblLoadingStatus")
                                      ?? throw new InvalidOperationException(
                                          "Revision loading status was not created.");
            await WaitUntilAsync(() => loadingStatus.Text == "1 revisions");
            TabControl fileListTabs = form.FindControl<TabControl>("fileListTabs")
                                      ?? throw new InvalidOperationException("File list tabs were not created.");
            fileListTabs.SelectedItem = form.FindControl<TabItem>("revisionTreeTab")
                                        ?? throw new InvalidOperationException("Revision tree tab was not created.");
            RevisionFileTreePanel panel = form.FindControl<RevisionFileTreePanel>("revisionFileTree")
                                          ?? throw new InvalidOperationException("Revision tree was not created.");
            ListBox tree = ((DockPanel)panel.Content!).Children.OfType<ListBox>().Single();
            revisionGrid.SelectRevision(module.GetCurrentCheckout());
            await WaitUntilAsync(() => tree.Items.OfType<RevisionTreeEntry>().Any(item => item.Path == "tracked.txt"));
            tree.SelectedItem = tree.Items.OfType<RevisionTreeEntry>().Single(item => item.Path == "tracked.txt");
            ContextMenu menu = tree.ContextMenu ?? throw new InvalidOperationException("Tree menu was not created.");
            MenuItem blame = ((IEnumerable<MenuItem>)menu.ItemsSource!)
                .Single(item => Equals(item.Header, TranslatedStrings.BlameFile));
            panel.SelectedFile?.Path.Should().Be("tracked.txt");
            menu.Open(tree);
            blame.IsEnabled.Should().BeTrue();
            blame.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            await WaitUntilAsync(() => form.OwnedWindows.OfType<FileHistoryWindow>().Any());
            FileHistoryWindow window = form.OwnedWindows.OfType<FileHistoryWindow>().Single();
            Grid content = (Grid)window.Content!;
            TextBlock status = (TextBlock)content.Children[1];
            TextBox details = (TextBox)content.Children[2];
            await WaitUntilAsync(() => status.Text == TranslatedStrings.BlameLoaded);
            details.Text.Should().Contain("initial");
            window.Close();
        }
        finally
        {
            form.Close();
        }
    }

    [AvaloniaFact]
    public async Task FileHistoryWindow_should_use_file_history_for_blame_of_an_artificial_revision()
    {
        GitModule module = CreateRepositoryWithRemote();
        FileHistoryWindow window = new(module, "tracked.txt", ObjectId.IndexId, true);
        try
        {
            window.Show();
            Grid content = (Grid)window.Content!;
            ListBox history = (ListBox)content.Children[0];
            TextBlock status = (TextBlock)content.Children[1];
            TextBox details = (TextBox)content.Children[2];
            await WaitUntilAsync(() => status.Text == TranslatedStrings.BlameLoaded);
            history.SelectedIndex.Should().Be(0);
            details.Text.Should().Contain("initial");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task FileHistoryWindow_should_blame_literal_paths_and_report_files_absent_at_the_initial_revision()
    {
        GitModule module = CreateRepositoryWithRemote();
        ObjectId beforeFile = module.GetCurrentCheckout();
        const string fileName = "[literal].txt";
        File.WriteAllText(Path.Combine(_workingDirectory, fileName), "literal content\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", ":(literal)" + fileName });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "add-literal-file" });
        FileHistoryWindow window = new(module, fileName, module.GetCurrentCheckout(), true);
        FileHistoryWindow missingWindow = new(module, fileName, beforeFile, true);
        try
        {
            window.Show();
            Grid content = (Grid)window.Content!;
            TextBlock status = (TextBlock)content.Children[1];
            TextBox details = (TextBox)content.Children[2];
            await WaitUntilAsync(() => status.Text == TranslatedStrings.BlameLoaded
                                       || status.Text?.Contains("Could not find", StringComparison.Ordinal) is true);
            status.Text.Should().Be(TranslatedStrings.BlameLoaded);
            details.Text.Should().Contain("literal content");

            missingWindow.Show();
            Grid missingContent = (Grid)missingWindow.Content!;
            TextBlock missingStatus = (TextBlock)missingContent.Children[1];
            await WaitUntilAsync(() =>
                missingStatus.Text?.Contains("Could not find", StringComparison.Ordinal) is true);
            missingStatus.Text.Should().Contain(fileName);
        }
        finally
        {
            missingWindow.Close();
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task FileHistoryWindow_should_blame_the_exact_initial_revision_even_when_it_did_not_change_the_file()
    {
        GitModule module = CreateRepositoryWithRemote();
        module.GitExecutable.RunCommand(new GitArgumentBuilder("branch") { "other" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("checkout") { "--quiet", "other" });
        File.WriteAllText(Path.Combine(_workingDirectory, "tracked.txt"), "other branch\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-am", "other-change" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("checkout") { "--quiet", "-" });
        File.WriteAllText(Path.Combine(_workingDirectory, "unrelated.txt"), "new\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", "unrelated.txt" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "unrelated" });
        FileHistoryWindow window = new(module, "tracked.txt", module.GetCurrentCheckout(), true);
        try
        {
            window.Show();
            Grid content = (Grid)window.Content!;
            ListBox history = (ListBox)content.Children[0];
            TextBlock status = (TextBlock)content.Children[1];
            TextBox details = (TextBox)content.Children[2];
            await WaitUntilAsync(() => status.Text == TranslatedStrings.BlameLoaded);
            history.SelectedIndex.Should().Be(-1);
            details.Text.Should().Contain("initial").And.NotContain("other branch");
            history.SelectedIndex = 0;
            details.Text.Should().BeEmpty();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_detach_repository_notifications_when_closed()
    {
        IGitModule module = Substitute.For<IGitModule>();
        module.WorkingDir.Returns(_workingDirectory);
        module.IsValidGitWorkingDir().Returns(false);
        GitUiCommands commands = new(_serviceContainer, module);
        FormBrowse form = new(commands);

        form.Show();
        form.Close();
        commands.RepoChangedNotifier.Notify();

        await Task.Delay(100);
        Dispatcher.UIThread.RunJobs();
        module.Received(1).IsValidGitWorkingDir();
    }

    [Fact]
    public void RemoteConfiguration_should_add_rename_toggle_and_remove_remotes_in_a_real_repository()
    {
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        ConfigFileRemoteSettingsManager manager = new(() => module);

        ConfigFileRemoteSaveResult createResult = manager.SaveRemote(
            remote: null,
            remoteName: "origin",
            remoteUrl: "https://example.test/repository.git",
            remotePushUrl: null,
            remotePuttySshKey: string.Empty,
            remoteColor: null,
            remotePrefix: null);
        createResult.UserMessage.Should().BeNullOrEmpty();
        createResult.ShouldUpdateRemote.Should().BeTrue();

        ConfigFileRemote existing = manager.LoadRemotes(loadDisabled: true).Single();
        ConfigFileRemoteSaveResult renameResult = manager.SaveRemote(
            existing,
            remoteName: "upstream",
            remoteUrl: "ssh://example.test/repository.git",
            remotePushUrl: null,
            remotePuttySshKey: existing.PuttySshKey ?? string.Empty,
            remoteColor: existing.Color,
            remotePrefix: existing.Prefix);
        renameResult.UserMessage.Should().BeNullOrEmpty();
        renameResult.ShouldUpdateRemote.Should().BeTrue();

        manager.ToggleRemoteState("upstream", disabled: true);
        manager.LoadRemotes(loadDisabled: true).Single().Disabled.Should().BeTrue();

        manager.ToggleRemoteState("upstream", disabled: false);
        ConfigFileRemote activeRemote = manager.LoadRemotes(loadDisabled: true).Single();
        manager.RemoveRemote(activeRemote).Should().BeEmpty();
        module.GetRemoteNames().Should().BeEmpty();
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_offer_conflict_resolution_after_stash_apply_conflicts()
    {
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Avalonia Test");
        module.SetSetting("user.email", "avalonia@example.com");
        File.WriteAllText(Path.Combine(_workingDirectory, "conflict.txt"), "base\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", "conflict.txt" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "base" });

        File.WriteAllText(Path.Combine(_workingDirectory, "conflict.txt"), "stashed change\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("stash") { "push", "--quiet", "-m", "conflict" });
        File.WriteAllText(Path.Combine(_workingDirectory, "conflict.txt"), "committed change\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-am", "head" });

        IGitUiCommands commands = Substitute.For<IGitUiCommands>();
        commands.Module.Returns(module);
        commands.GetService(Arg.Any<Type>()).Returns(call => _serviceContainer.GetService((Type)call[0]));
        commands.RepoChangedNotifier.Returns(Substitute.For<ILockableNotifier>());
        commands.StartGitCommandProcessDialog(Arg.Any<IWin32Window>(), Arg.Any<ArgumentString>())
            .Returns(call => module.GitExecutable.RunCommand((ArgumentString)call[1], throwOnErrorExit: false));

        FormBrowse form = new(commands);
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
        messageBoxHost.Show(
                Arg.Any<IWin32Window>(),
                TranslatedStrings.OfferResolveStashConflicts,
                TranslatedStrings.ResolveMergeConflicts,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button1)
            .Returns(DialogResult.Yes);
        ShimHost.MessageBoxHost = messageBoxHost;

        try
        {
            form.Show();
            RepoObjectsTree repoObjectsTree = form.FindControl<RepoObjectsTree>("repoObjectsTree")
                                              ?? throw new InvalidOperationException(
                                                  "The repository objects tree was not created.");
            TreeView tree = repoObjectsTree.FindControl<TreeView>("treeMain")
                            ?? throw new InvalidOperationException("The repository tree was not created.");
            await WaitUntilAsync(() => tree.ItemsSource is IEnumerable<TreeViewItem> roots
                                       && roots.Last().ItemsSource is IEnumerable<TreeViewItem> stashItems
                                       && stashItems.Any());

            TreeViewItem stashesNode = ((IEnumerable<TreeViewItem>)tree.ItemsSource!).Last();
            TreeViewItem stashItem = ((IEnumerable<TreeViewItem>)stashesNode.ItemsSource!).Single();
            tree.SelectedItem = stashItem;
            MenuItem applyStash = ((IEnumerable<MenuItem>)repoObjectsTree.ContextMenu!.ItemsSource!)
                .Single(item => Equals(item.Header, "_Apply stash"));
            applyStash.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

            module.InTheMiddleOfConflictedMerge().Should().BeTrue();
            IReadOnlyList<ConflictData> conflicts = await module.GetConflictsAsync();
            conflicts.Select(conflict => conflict.Filename).Should().ContainSingle().Which.Should().Be("conflict.txt");
            messageBoxHost.Received(1).Show(
                form,
                TranslatedStrings.OfferResolveStashConflicts,
                TranslatedStrings.ResolveMergeConflicts,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button1);
            commands.Received(1).StartResolveConflictsDialog(form, false);
        }
        finally
        {
            form.Close();
            ShimHost.MessageBoxHost = originalMessageBoxHost;
        }
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_offer_patch_recovery_after_mailbox_conflict()
    {
        string repositoryPath = Path.Combine(_workingDirectory, "repo");
        Directory.CreateDirectory(repositoryPath);
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            repositoryPath);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Avalonia Test");
        module.SetSetting("user.email", "avalonia@example.com");
        const string fileName = "conflict.txt";
        string filePath = Path.Combine(repositoryPath, fileName);
        File.WriteAllText(filePath, "base\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", fileName });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "base" });

        File.WriteAllText(filePath, "patch change\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-am", "patch-change" });
        string patch = module.GitExecutable.GetOutput(new GitArgumentBuilder("format-patch") { "--stdout", "-1" });
        string patchFile = Path.Combine(_workingDirectory, "conflict.patch");
        File.WriteAllText(patchFile, (string?)patch);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("reset") { "--quiet", "--hard", "HEAD~" });

        File.WriteAllText(filePath, "local change\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-am", "local-change" });
        string localCommit = module.GitExecutable.GetOutput(new GitArgumentBuilder("rev-parse") { "HEAD" }).Trim();
        ExecutionResult applyResult = module.GitExecutable.Execute(
            PatchWorkflow.BuildApply(module, patchFile),
            throwOnErrorExit: false,
            cancellationToken: TestContext.Current.CancellationToken);

        applyResult.ExitedSuccessfully.Should().BeFalse();
        module.InTheMiddleOfPatch().Should().BeTrue();
        module.InTheMiddleOfConflictedMerge().Should().BeTrue();

        IGitUiCommands commands = Substitute.For<IGitUiCommands>();
        commands.Module.Returns(module);
        commands.GetService(Arg.Any<Type>()).Returns(call => _serviceContainer.GetService((Type)call[0]));
        commands.RepoChangedNotifier.Returns(Substitute.For<ILockableNotifier>());
        commands.StartGitCommandProcessDialog(Arg.Any<IWin32Window>(), Arg.Any<ArgumentString>())
            .Returns(call => module.GitExecutable.RunCommand((ArgumentString)call[1], throwOnErrorExit: false));

        FormBrowse form = new(commands);
        try
        {
            form.Show();
            Border operationStatusPanel = form.FindControl<Border>("operationStatusPanel")
                                          ?? throw new InvalidOperationException("Operation status was not created.");
            TextBlock operationStatus = form.FindControl<TextBlock>("lblOperationStatus")
                                        ?? throw new InvalidOperationException(
                                            "Operation status text was not created.");
            Button abortPatchButton = form.FindControl<Button>("btnAbortPatch")
                                      ?? throw new InvalidOperationException("Patch recovery action was not created.");
            await WaitUntilAsync(() => operationStatusPanel.IsVisible && abortPatchButton.IsVisible);

            operationStatus.Text.Should().Contain(TranslatedStrings.PatchInProgress);
            operationStatus.Text.Should().Contain(TranslatedStrings.UnresolvedConflicts);
            abortPatchButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            commands.Received(1).StartGitCommandProcessDialog(form, Commands.Abort());
            module.InTheMiddleOfPatch().Should().BeFalse();
            module.InTheMiddleOfConflictedMerge().Should().BeFalse();
            ((string)module.GitExecutable.GetOutput(new GitArgumentBuilder("rev-parse") { "HEAD" }).Trim()).Should()
                .Be(localCommit);
            File.ReadAllText(filePath).Should().Be("local change\n");
        }
        finally
        {
            form.Close();
        }
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_continue_mailbox_after_staging_conflict_resolution()
    {
        string repositoryPath = Path.Combine(_workingDirectory, "repo");
        Directory.CreateDirectory(repositoryPath);
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            repositoryPath);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Avalonia Test");
        module.SetSetting("user.email", "avalonia@example.com");
        const string fileName = "conflict.txt";
        string filePath = Path.Combine(repositoryPath, fileName);
        File.WriteAllText(filePath, "base\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", fileName });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "base" });

        File.WriteAllText(filePath, "patch change\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-am", "patch-change" });
        string patch = module.GitExecutable.GetOutput(new GitArgumentBuilder("format-patch") { "--stdout", "-1" });
        string patchFile = Path.Combine(_workingDirectory, "conflict.patch");
        File.WriteAllText(patchFile, (string?)patch);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("reset") { "--quiet", "--hard", "HEAD~" });

        File.WriteAllText(filePath, "local change\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-am", "local-change" });
        string localCommit = module.GitExecutable.GetOutput(new GitArgumentBuilder("rev-parse") { "HEAD" }).Trim();
        ExecutionResult applyResult = module.GitExecutable.Execute(
            PatchWorkflow.BuildApply(module, patchFile),
            throwOnErrorExit: false,
            cancellationToken: TestContext.Current.CancellationToken);
        applyResult.ExitedSuccessfully.Should().BeFalse();

        IGitUiCommands commands = Substitute.For<IGitUiCommands>();
        commands.Module.Returns(module);
        commands.GetService(Arg.Any<Type>()).Returns(call => _serviceContainer.GetService((Type)call[0]));
        commands.RepoChangedNotifier.Returns(Substitute.For<ILockableNotifier>());
        commands.StartGitCommandProcessDialog(Arg.Any<IWin32Window>(), Arg.Any<ArgumentString>())
            .Returns(call => module.GitExecutable.RunCommand((ArgumentString)call[1], throwOnErrorExit: false));

        FormBrowse form = new(commands);
        try
        {
            form.Show();
            Button resolveConflictsButton = form.FindControl<Button>("btnResolveConflicts")
                                            ?? throw new InvalidOperationException(
                                                "Conflict resolution action was not created.");
            Button continuePatchButton = form.FindControl<Button>("btnContinuePatch")
                                         ?? throw new InvalidOperationException(
                                             "Patch continue action was not created.");
            await WaitUntilAsync(() => resolveConflictsButton.IsVisible);
            continuePatchButton.IsVisible.Should().BeFalse();

            File.WriteAllText(filePath, "resolved change\n");
            module.StageFile(fileName);
            commands.PostRepositoryChanged += Raise.Event<EventHandler<GitUiEventArgs>>(
                commands,
                new GitUiEventArgs(null, commands));
            await WaitUntilAsync(() => continuePatchButton.IsVisible);

            resolveConflictsButton.IsVisible.Should().BeFalse();
            continuePatchButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            commands.Received(1).StartGitCommandProcessDialog(form, Commands.Resolved());
            module.InTheMiddleOfPatch().Should().BeFalse();
            module.InTheMiddleOfConflictedMerge().Should().BeFalse();
            ((string)module.GitExecutable.GetOutput(new GitArgumentBuilder("log") { "-1", "--format=%s" }).Trim())
                .Should().Be("patch-change");
            module.GitExecutable.GetOutput(new GitArgumentBuilder("rev-parse") { "HEAD^" }).Trim().Should()
                .Be(localCommit);
            File.ReadAllText(filePath).Should().Be("resolved change\n");
            module.GitExecutable.GetOutput(new GitArgumentBuilder("status") { "--porcelain=v1" }).Trim()
                .Should().BeEmpty();
        }
        finally
        {
            form.Close();
        }
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_continue_a_conflicted_cherry_pick_after_staging_resolution()
    {
        string repositoryPath = Path.Combine(_workingDirectory, "cherry-pick-repository");
        Directory.CreateDirectory(repositoryPath);
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            repositoryPath);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet", "--initial-branch=main" });
        module.SetSetting("user.name", "Avalonia Test");
        module.SetSetting("user.email", "avalonia@example.com");
        module.SetSetting("core.editor", "true");

        const string fileName = "conflict.txt";
        string filePath = Path.Combine(repositoryPath, fileName);
        File.WriteAllText(filePath, "base\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", fileName });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "base" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("checkout") { "-b", "topic" });
        File.WriteAllText(filePath, "topic\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-am", "topic-change" });
        ObjectId topicCommit = module.GetCurrentCheckout();
        module.GitExecutable.RunCommand(new GitArgumentBuilder("checkout") { "main" });
        File.WriteAllText(filePath, "main\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-am", "main-change" });
        ObjectId mainCommit = module.GetCurrentCheckout();

        ExecutionResult cherryPickResult = module.GitExecutable.Execute(
            CommitPickWorkflow.BuildCherryPick(module, new GitRevision(topicCommit)),
            throwOnErrorExit: false,
            cancellationToken: TestContext.Current.CancellationToken);
        cherryPickResult.ExitedSuccessfully.Should().BeFalse();
        File.Exists(module.ResolveGitInternalPath("CHERRY_PICK_HEAD")).Should().BeTrue();

        IGitUiCommands commands = Substitute.For<IGitUiCommands>();
        commands.Module.Returns(module);
        commands.GetService(Arg.Any<Type>()).Returns(call => _serviceContainer.GetService((Type)call[0]));
        commands.RepoChangedNotifier.Returns(Substitute.For<ILockableNotifier>());
        commands.StartGitCommandProcessDialog(Arg.Any<IWin32Window>(), Arg.Any<ArgumentString>())
            .Returns(call => module.GitExecutable.RunCommand((ArgumentString)call[1], throwOnErrorExit: false));

        FormBrowse form = new(commands);
        try
        {
            form.Show();
            TextBlock operationStatus = form.FindControl<TextBlock>("lblOperationStatus")
                                        ?? throw new InvalidOperationException(
                                            "Operation status text was not created.");
            Button resolveConflictsButton = form.FindControl<Button>("btnResolveConflicts")
                                            ?? throw new InvalidOperationException(
                                                "Conflict resolution action was not created.");
            Button continueButton = form.FindControl<Button>("btnContinueCommitPick")
                                    ?? throw new InvalidOperationException(
                                        "Commit-pick continue action was not created.");
            Button abortButton = form.FindControl<Button>("btnAbortCommitPick")
                                 ?? throw new InvalidOperationException("Commit-pick abort action was not created.");
            await WaitUntilAsync(() => resolveConflictsButton.IsVisible && abortButton.IsVisible);

            operationStatus.Text.Should().Contain(TranslatedStrings.CherryPickInProgress);
            continueButton.IsVisible.Should().BeFalse();

            File.WriteAllText(filePath, "resolved\n");
            module.StageFile(fileName);
            commands.PostRepositoryChanged += Raise.Event<EventHandler<GitUiEventArgs>>(
                commands,
                new GitUiEventArgs(null, commands));
            await WaitUntilAsync(() => continueButton.IsVisible);

            continueButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            File.Exists(module.ResolveGitInternalPath("CHERRY_PICK_HEAD")).Should().BeFalse();
            module.GetCurrentCheckout().Should().NotBe(topicCommit);
            module.GitExecutable.GetOutput(new GitArgumentBuilder("rev-parse") { "HEAD^" }).Trim().Should()
                .Be(mainCommit.ToString());
            File.ReadAllText(filePath).Should().Be("resolved\n");
            commands.Received(1).StartGitCommandProcessDialog(form, Commands.ContinueCherryPick());
        }
        finally
        {
            form.Close();
        }
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_abort_a_conflicted_revert_without_changing_head()
    {
        string repositoryPath = Path.Combine(_workingDirectory, "revert-repository");
        Directory.CreateDirectory(repositoryPath);
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            repositoryPath);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Avalonia Test");
        module.SetSetting("user.email", "avalonia@example.com");
        const string fileName = "conflict.txt";
        string filePath = Path.Combine(repositoryPath, fileName);
        File.WriteAllText(filePath, "base\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", fileName });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "base" });
        File.WriteAllText(filePath, "target\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-am", "target-change" });
        ObjectId targetCommit = module.GetCurrentCheckout();
        File.WriteAllText(filePath, "newer\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-am", "newer-change" });
        ObjectId currentCommit = module.GetCurrentCheckout();

        ExecutionResult revertResult = module.GitExecutable.Execute(
            CommitPickWorkflow.BuildRevert(module, new GitRevision(targetCommit)),
            throwOnErrorExit: false,
            cancellationToken: TestContext.Current.CancellationToken);
        revertResult.ExitedSuccessfully.Should().BeFalse();
        File.Exists(module.ResolveGitInternalPath("REVERT_HEAD")).Should().BeTrue();

        IGitUiCommands commands = Substitute.For<IGitUiCommands>();
        commands.Module.Returns(module);
        commands.GetService(Arg.Any<Type>()).Returns(call => _serviceContainer.GetService((Type)call[0]));
        commands.RepoChangedNotifier.Returns(Substitute.For<ILockableNotifier>());
        commands.StartGitCommandProcessDialog(Arg.Any<IWin32Window>(), Arg.Any<ArgumentString>())
            .Returns(call => module.GitExecutable.RunCommand((ArgumentString)call[1], throwOnErrorExit: false));

        FormBrowse form = new(commands);
        try
        {
            form.Show();
            TextBlock operationStatus = form.FindControl<TextBlock>("lblOperationStatus")
                                        ?? throw new InvalidOperationException(
                                            "Operation status text was not created.");
            Button abortButton = form.FindControl<Button>("btnAbortCommitPick")
                                 ?? throw new InvalidOperationException("Commit-pick abort action was not created.");
            await WaitUntilAsync(() => abortButton.IsVisible);

            operationStatus.Text.Should().Contain(TranslatedStrings.RevertInProgress);
            abortButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            File.Exists(module.ResolveGitInternalPath("REVERT_HEAD")).Should().BeFalse();
            module.GetCurrentCheckout().Should().Be(currentCommit);
            File.ReadAllText(filePath).Should().Be("newer\n");
            commands.Received(1).StartGitCommandProcessDialog(form, Commands.AbortRevert());
        }
        finally
        {
            form.Close();
        }
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_continue_a_conflicted_merge_after_staging_resolution()
    {
        (GitModule module, string filePath, ObjectId mainCommit, ObjectId sideCommit) =
            CreateConflictedMerge("merge-continue");
        File.Exists(module.ResolveGitInternalPath("MERGE_HEAD")).Should().BeTrue();

        IGitUiCommands commands = CreateRecoveryCommands(module);
        FormBrowse form = new(commands);
        try
        {
            form.Show();
            TextBlock operationStatus = form.FindControl<TextBlock>("lblOperationStatus")
                                        ?? throw new InvalidOperationException(
                                            "Operation status text was not created.");
            Button continueButton = form.FindControl<Button>("btnContinueMerge")
                                    ?? throw new InvalidOperationException("Merge continue action was not created.");
            Button abortButton = form.FindControl<Button>("btnAbortMerge")
                                 ?? throw new InvalidOperationException("Merge abort action was not created.");
            await WaitUntilAsync(() =>
                operationStatus.Text?.Contains(TranslatedStrings.MergeInProgress, StringComparison.Ordinal) is true
                && abortButton.IsVisible);

            continueButton.IsVisible.Should().BeFalse();
            File.WriteAllText(filePath, "resolved\n");
            module.StageFile(Path.GetFileName(filePath));
            commands.PostRepositoryChanged += Raise.Event<EventHandler<GitUiEventArgs>>(
                commands,
                new GitUiEventArgs(null, commands));
            await WaitUntilAsync(() => continueButton.IsVisible);

            continueButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            File.Exists(module.ResolveGitInternalPath("MERGE_HEAD")).Should().BeFalse();
            module.GetCurrentCheckout().Should().NotBe(mainCommit);
            string[] parents = module.GitExecutable
                .GetOutput(new GitArgumentBuilder("rev-list") { "--parents", "-n", "1", "HEAD" })
                .Trim()
                .Split(' ');
            parents.Should().HaveCount(3);
            parents.Should().Contain(mainCommit.ToString());
            parents.Should().Contain(sideCommit.ToString());
            File.ReadAllText(filePath).Should().Be("resolved\n");
            commands.Received(1).StartGitCommandProcessDialog(form, Commands.ContinueMerge());
        }
        finally
        {
            form.Close();
        }
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_abort_a_conflicted_merge_without_changing_head_or_worktree()
    {
        (GitModule module, string filePath, ObjectId mainCommit, _) = CreateConflictedMerge("merge-abort");
        File.Exists(module.ResolveGitInternalPath("MERGE_HEAD")).Should().BeTrue();

        IGitUiCommands commands = CreateRecoveryCommands(module);
        FormBrowse form = new(commands);
        try
        {
            form.Show();
            Button abortButton = form.FindControl<Button>("btnAbortMerge")
                                 ?? throw new InvalidOperationException("Merge abort action was not created.");
            await WaitUntilAsync(() => abortButton.IsVisible);

            abortButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            File.Exists(module.ResolveGitInternalPath("MERGE_HEAD")).Should().BeFalse();
            module.GetCurrentCheckout().Should().Be(mainCommit);
            File.ReadAllText(filePath).Should().Be("main\n");
            module.GitExecutable.GetOutput(new GitArgumentBuilder("status") { "--porcelain=v1" }).Trim()
                .Should().BeEmpty();
            commands.Received(1).StartGitCommandProcessDialog(form, Commands.AbortMerge());
        }
        finally
        {
            form.Close();
        }
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_continue_a_conflicted_rebase_after_staging_resolution()
    {
        (GitModule module, string filePath, ObjectId mainCommit, ObjectId topicCommit) =
            CreateConflictedRebase("rebase-continue");
        module.InTheMiddleOfRebase().Should().BeTrue();

        IGitUiCommands commands = CreateRecoveryCommands(module);
        FormBrowse form = new(commands);
        try
        {
            form.Show();
            TextBlock operationStatus = form.FindControl<TextBlock>("lblOperationStatus")
                                        ?? throw new InvalidOperationException(
                                            "Operation status text was not created.");
            Button continueButton = form.FindControl<Button>("btnContinueRebase")
                                    ?? throw new InvalidOperationException("Rebase continue action was not created.");
            Button skipButton = form.FindControl<Button>("btnSkipRebase")
                                ?? throw new InvalidOperationException("Rebase skip action was not created.");
            Button abortButton = form.FindControl<Button>("btnAbortRebase")
                                 ?? throw new InvalidOperationException("Rebase abort action was not created.");
            await WaitUntilAsync(() =>
                operationStatus.Text?.Contains(TranslatedStrings.RebaseInProgress, StringComparison.Ordinal) is true
                && skipButton.IsVisible
                && abortButton.IsVisible);

            continueButton.IsVisible.Should().BeFalse();
            File.WriteAllText(filePath, "resolved\n");
            module.StageFile(Path.GetFileName(filePath));
            commands.PostRepositoryChanged += Raise.Event<EventHandler<GitUiEventArgs>>(
                commands,
                new GitUiEventArgs(null, commands));
            await WaitUntilAsync(() => continueButton.IsVisible);

            continueButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            module.InTheMiddleOfRebase().Should().BeFalse();
            string currentCommit =
                module.GitExecutable.GetOutput(new GitArgumentBuilder("rev-parse") { "HEAD" }).Trim();
            currentCommit.Should().NotBe(topicCommit.ToString());
            ((string)module.GitExecutable.GetOutput(new GitArgumentBuilder("rev-parse") { "HEAD^" }).Trim()).Should()
                .Be(mainCommit.ToString());
            File.ReadAllText(filePath).Should().Be("resolved\n");
            commands.Received(1).StartGitCommandProcessDialog(form, Commands.ContinueRebase());
        }
        finally
        {
            form.Close();
        }
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_skip_a_conflicted_rebase_commit()
    {
        (GitModule module, string filePath, ObjectId mainCommit, _) = CreateConflictedRebase("rebase-skip");
        module.InTheMiddleOfRebase().Should().BeTrue();

        IGitUiCommands commands = CreateRecoveryCommands(module);
        FormBrowse form = new(commands);
        try
        {
            form.Show();
            Button skipButton = form.FindControl<Button>("btnSkipRebase")
                                ?? throw new InvalidOperationException("Rebase skip action was not created.");
            await WaitUntilAsync(() => skipButton.IsVisible);

            skipButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            module.InTheMiddleOfRebase().Should().BeFalse();
            module.InTheMiddleOfRebase().Should().BeFalse();
            ((string)module.GitExecutable.GetOutput(new GitArgumentBuilder("rev-parse") { "HEAD" }).Trim()).Should()
                .Be(mainCommit.ToString());
            module.GitExecutable.GetOutput(new GitArgumentBuilder("status") { "--porcelain=v1" }).Trim()
                .Should().BeEmpty();
            File.ReadAllText(filePath).Should().Be("main\n");
            module.GitExecutable.GetOutput(new GitArgumentBuilder("log") { "--format=%s", $"{mainCommit}..HEAD" })
                .Should().BeEmpty();
            commands.Received(1).StartGitCommandProcessDialog(form, Commands.SkipRebase());
        }
        finally
        {
            form.Close();
        }
    }

    [AvaloniaFact]
    public void WorktreeDelete_should_protect_worktrees_and_remove_only_clean_unlocked_linked_worktrees()
    {
        string repositoryPath = Path.Combine(_workingDirectory, "repository");
        string worktreePath = Path.Combine(_workingDirectory, "linked worktree");
        Directory.CreateDirectory(repositoryPath);
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            repositoryPath);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet", "-b", "main" });
        module.SetSetting("user.name", "Worktree Tester");
        module.SetSetting("user.email", "worktree@example.com");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "--allow-empty", "-m", "root" });
        module.GitExecutable.Execute(new GitArgumentBuilder("worktree")
        {
            "add",
            "--quiet",
            "-b",
            "feature",
            worktreePath.Quote()
        }).ThrowIfErrorExit();

        IMessageBoxHost originalMessageBoxHost;
        try
        {
            originalMessageBoxHost = ShimHost.MessageBoxHost;
        }
        catch (InvalidOperationException)
        {
            originalMessageBoxHost = Substitute.For<IMessageBoxHost>();
        }

        FormBrowse? form = null;
        try
        {
            IMessageBoxHost messageBoxHost = Substitute.For<IMessageBoxHost>();
            messageBoxHost.Show(Arg.Any<IWin32Window>(), Arg.Any<string>(), TranslatedStrings.DeleteWorktreeCaption,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2)
                .Returns(DialogResult.No);
            ShimHost.MessageBoxHost = messageBoxHost;
            GitUiCommands commands = new(_serviceContainer, module);
            form = new FormBrowse(commands);
            form.Show();
            commands.WorktreeDelete(form, repositoryPath).Should().BeFalse();
            commands.WorktreeDelete(form, Path.Combine(_workingDirectory, "missing")).Should().BeFalse();
            GitModule linkedModule = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
                worktreePath);
            GitUiCommands linkedCommands = new(_serviceContainer, linkedModule);
            linkedCommands.WorktreeDelete(form, worktreePath).Should().BeFalse();
            if (!OperatingSystem.IsWindows())
            {
                string aliasPath = Path.Combine(_workingDirectory, "worktree-alias");
                Directory.CreateSymbolicLink(aliasPath, worktreePath);
                GitModule aliasModule = new(
                    _serviceContainer.GetRequiredService<IGitExecutorProvider>(),
                    aliasPath);
                GitUiCommands aliasCommands = new(_serviceContainer, aliasModule);
                aliasCommands.WorktreeDelete(form, worktreePath).Should().BeFalse();
                messageBoxHost.DidNotReceive().Show(form, Arg.Any<string>(), TranslatedStrings.DeleteWorktreeCaption,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            }

            RepoObjectsTree treeControl = form.FindControl<RepoObjectsTree>("repoObjectsTree")
                                          ?? throw new InvalidOperationException(
                                              "The repository tree was not created.");
            treeControl.SetRefs([], worktrees: module.GetWorktrees(), currentWorkingDir: repositoryPath);
            TreeView tree = treeControl.FindControl<TreeView>("treeMain")
                            ?? throw new InvalidOperationException("The tree view was not created.");
            TreeViewItem worktreeNode = ((IEnumerable<TreeViewItem>)tree.ItemsSource!)
                .SelectMany(root => root.ItemsSource as IEnumerable<TreeViewItem> ?? [])
                .Single(child => child.Tag is GitWorktree worktree && worktree.Path == worktreePath);
            ContextMenu menu = worktreeNode.ContextMenu
                               ?? throw new InvalidOperationException("The worktree context menu was not created.");
            MenuItem delete = ((IEnumerable<MenuItem>)menu.ItemsSource!)
                .Single(item => Equals(item.Header, TranslatedStrings.DeleteWorktreeMenu));
            delete.IsEnabled.Should().BeTrue();
            delete.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            messageBoxHost.Received(1).Show(form, Arg.Any<string>(), TranslatedStrings.DeleteWorktreeCaption,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            Directory.Exists(worktreePath).Should().BeTrue();

            IGitCommand remove = Commands.RemoveWorktree(worktreePath);
            remove.AccessesRemote.Should().BeFalse();
            remove.ChangesRepoState.Should().BeTrue();
            string untrackedFile = Path.Combine(worktreePath, "untracked.txt");
            File.WriteAllText(untrackedFile, "preserve");
            module.GitExecutable.Execute(remove.Arguments, throwOnErrorExit: false).ExitedSuccessfully.Should()
                .BeFalse();
            File.Exists(untrackedFile).Should().BeTrue();
            File.Delete(untrackedFile);
            module.GitExecutable.Execute(new GitArgumentBuilder("worktree") { "lock", worktreePath.Quote() })
                .ThrowIfErrorExit();
            module.GitExecutable.Execute(remove.Arguments, throwOnErrorExit: false).ExitedSuccessfully.Should()
                .BeFalse();
            Directory.Exists(worktreePath).Should().BeTrue();
            module.GitExecutable.Execute(new GitArgumentBuilder("worktree") { "unlock", worktreePath.Quote() })
                .ThrowIfErrorExit();
            module.GitExecutable.Execute(remove.Arguments).ThrowIfErrorExit();
            Directory.Exists(worktreePath).Should().BeFalse();
            module.GetWorktrees().Should().NotContain(worktree => worktree.Path == worktreePath);
            Directory.Exists(Path.Combine(repositoryPath, ".git")).Should().BeTrue();
        }
        finally
        {
            form?.Close();
            ShimHost.MessageBoxHost = originalMessageBoxHost;
        }
    }

    [AvaloniaFact]
    public async Task FormBrowse_should_confirm_and_open_selected_worktree()
    {
        string repositoryPath = Path.Combine(_workingDirectory, "repository");
        string worktreePath = Path.Combine(_workingDirectory, "linked worktree");
        Directory.CreateDirectory(repositoryPath);
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            repositoryPath);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet", "-b", "main" });
        module.SetSetting("user.name", "Worktree Tester");
        module.SetSetting("user.email", "worktree@example.com");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "--allow-empty", "-m", "root" });
        module.GitExecutable.Execute(new GitArgumentBuilder("worktree")
        {
            "add",
            "--quiet",
            "-b",
            "feature",
            worktreePath.Quote()
        }).ThrowIfErrorExit();

        bool originalConfirm = AppSettings.DontConfirmSwitchWorktree.Value;
        string? originalRecent = AppSettings.RecentWorkingDir;
        Repository[] originalHistory = (await RepositoryHistoryManager.Locals.LoadRecentHistoryAsync()).ToArray();
        IMessageBoxHost originalMessageBoxHost;
        try
        {
            originalMessageBoxHost = ShimHost.MessageBoxHost;
        }
        catch (InvalidOperationException)
        {
            originalMessageBoxHost = Substitute.For<IMessageBoxHost>();
        }

        FormBrowse? form = null;
        try
        {
            AppSettings.DontConfirmSwitchWorktree.Value = false;
            IMessageBoxHost messageBoxHost = Substitute.For<IMessageBoxHost>();
            messageBoxHost.Show(Arg.Any<IWin32Window>(),
                    string.Format(TranslatedStrings.SwitchWorktreeConfirmation, worktreePath),
                    TranslatedStrings.SwitchWorktreeCaption, MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2)
                .Returns(DialogResult.No, DialogResult.Yes);
            ShimHost.MessageBoxHost = messageBoxHost;

            GitUiCommands commands = new(_serviceContainer, module);
            form = new FormBrowse(commands);
            form.Show();
            RepoObjectsTree treeControl = form.FindControl<RepoObjectsTree>("repoObjectsTree")
                                          ?? throw new InvalidOperationException(
                                              "The repository tree was not created.");
            TreeView tree = treeControl.FindControl<TreeView>("treeMain")
                            ?? throw new InvalidOperationException("The tree view was not created.");
            await WaitUntilAsync(() => tree.ItemsSource is IEnumerable<TreeViewItem> roots
                                       && roots.Any(root => root.ItemsSource is IEnumerable<TreeViewItem> children
                                                            && children.Any(child =>
                                                                child.Tag is GitWorktree worktree &&
                                                                worktree.Path == worktreePath)));
            TreeViewItem worktreeNode = ((IEnumerable<TreeViewItem>)tree.ItemsSource!)
                .SelectMany(root => root.ItemsSource as IEnumerable<TreeViewItem> ?? [])
                .Single(child => child.Tag is GitWorktree worktree && worktree.Path == worktreePath);
            ContextMenu menu = worktreeNode.ContextMenu
                               ?? throw new InvalidOperationException("The worktree context menu was not created.");
            MenuItem open = ((IEnumerable<MenuItem>)menu.ItemsSource!)
                .Single(item => Equals(item.Header, TranslatedStrings.SwitchWorktreeCaption));
            open.IsEnabled.Should().BeTrue();
            open.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            form.Module.WorkingDir.TrimEnd(Path.DirectorySeparatorChar).Should().Be(repositoryPath);
            open.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            form.Module.WorkingDir.TrimEnd(Path.DirectorySeparatorChar).Should().Be(worktreePath);
            messageBoxHost.Received(2).Show(form,
                string.Format(TranslatedStrings.SwitchWorktreeConfirmation, worktreePath),
                TranslatedStrings.SwitchWorktreeCaption, MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

            await WaitUntilAsync(() => tree.ItemsSource is IEnumerable<TreeViewItem> roots
                                       && roots.SelectMany(root => root.ItemsSource as IEnumerable<TreeViewItem> ?? [])
                                           .Any(child => child.Tag is GitWorktree worktree &&
                                                         worktree.Path == repositoryPath
                                                         && child.Header?.ToString()
                                                             ?.StartsWith("* ", StringComparison.Ordinal) == false));
            TreeViewItem mainNode = ((IEnumerable<TreeViewItem>)tree.ItemsSource!)
                .SelectMany(root => root.ItemsSource as IEnumerable<TreeViewItem> ?? [])
                .Single(child => child.Tag is GitWorktree worktree && worktree.Path == repositoryPath);
            menu = mainNode.ContextMenu
                   ?? throw new InvalidOperationException("The worktree context menu was not created.");
            open = ((IEnumerable<MenuItem>)menu.ItemsSource!)
                .Single(item => Equals(item.Header, TranslatedStrings.SwitchWorktreeCaption));
            open.IsEnabled.Should().BeTrue();
            AppSettings.DontConfirmSwitchWorktree.Value = true;
            open.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            form.Module.WorkingDir.TrimEnd(Path.DirectorySeparatorChar).Should().Be(repositoryPath);
            messageBoxHost.Received(2).Show(Arg.Any<IWin32Window>(), Arg.Any<string>(), Arg.Any<string>(),
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            string unrelatedDirectory = Path.Combine(repositoryPath, "not a worktree");
            Directory.CreateDirectory(unrelatedDirectory);
            commands.WorktreeSwitch(form, unrelatedDirectory).Should().BeFalse();
            commands.WorktreeSwitch(form, Path.Combine(_workingDirectory, "missing")).Should().BeFalse();
            form.Module.WorkingDir.TrimEnd(Path.DirectorySeparatorChar).Should().Be(repositoryPath);
            messageBoxHost.Received(2).Show(form, TranslatedStrings.DirectoryInvalidRepository, Arg.Any<string>(),
                MessageBoxButtons.OK, MessageBoxIcon.Error, MessageBoxDefaultButton.Button1);
        }
        finally
        {
            form?.Close();
            AppSettings.DontConfirmSwitchWorktree.Value = originalConfirm;
            AppSettings.SettingsContainer.SetValue(nameof(AppSettings.RecentWorkingDir), originalRecent);
            await RepositoryHistoryManager.Locals.SaveRecentHistoryAsync(originalHistory);
            ShimHost.MessageBoxHost = originalMessageBoxHost;
        }
    }

    [AvaloniaFact]
    public async Task OpenRepository_should_switch_to_parent_repository_and_show_working_tree_status()
    {
        string repositoryPath = Path.Combine(_workingDirectory, "repo-ü");
        Directory.CreateDirectory(repositoryPath);
        Directory.CreateDirectory(Path.Combine(repositoryPath, "nested", "directory"));

        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            repositoryPath);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Avalonia Test");
        module.SetSetting("user.email", "avalonia@example.com");
        const string unicodeFileName = "tracked ü file.txt";
        File.WriteAllText(Path.Combine(repositoryPath, "tracked.txt"), "base");
        File.WriteAllText(Path.Combine(repositoryPath, "clean.txt"), "base");
        File.WriteAllText(Path.Combine(repositoryPath, unicodeFileName), "base");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", "." });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "initial" });

        string initialBranch = module.GetCurrentBranchName();
        module.GitExecutable.RunCommand(new GitArgumentBuilder("checkout") { "--quiet", "-b", "side" });
        File.WriteAllText(Path.Combine(repositoryPath, "tracked.txt"), "side");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-am", "side" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("checkout") { "--quiet", initialBranch });
        File.WriteAllText(Path.Combine(repositoryPath, "tracked.txt"), "main");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-am", "main" });

        ExecutionResult mergeResult = module.GitExecutable.Execute(
            new GitArgumentBuilder("merge") { "--no-edit", "side" },
            throwOnErrorExit: false);
        mergeResult.ExitedSuccessfully.Should().BeFalse();

        ObjectId headId = module.GetCurrentCheckout();
        File.WriteAllText(Path.Combine(repositoryPath, "staged.txt"), "staged");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", "staged.txt" });
        File.WriteAllText(Path.Combine(repositoryPath, "clean.txt"), "working tree change");
        File.WriteAllText(Path.Combine(repositoryPath, unicodeFileName), "unicode working tree change");
        File.WriteAllText(Path.Combine(repositoryPath, "untracked.txt"), "untracked");

        GitModule initialModule =
            new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(), _workingDirectory);
        GitUiCommands commands = new(_serviceContainer, initialModule);
        FormBrowse form = new(commands);
        try
        {
            form.Show();
            form.OpenRepository(Path.Combine(repositoryPath, "nested", "directory")).Should().BeTrue();

            TextBlock status = form.FindControl<TextBlock>("lblStatus")
                               ?? throw new InvalidOperationException("Repository status was not created.");
            RevisionGridControl revisionGrid = form.FindControl<RevisionGridControl>("RevisionGrid")
                                               ?? throw new InvalidOperationException("Revision grid was not created.");
            TextBlock loadingStatus = revisionGrid.FindControl<TextBlock>("lblLoadingStatus")
                                      ?? throw new InvalidOperationException(
                                          "Revision loading status was not created.");

            await WaitUntilAsync(() =>
                loadingStatus.Text == "3 revisions"
                && status.Text?.Contains("1 untracked", StringComparison.Ordinal) is true);
            status.Text.Should().NotContain("untracked.txt");

            Border operationStatusPanel = form.FindControl<Border>("operationStatusPanel")
                                          ?? throw new InvalidOperationException("Operation status was not created.");
            TextBlock operationStatus = form.FindControl<TextBlock>("lblOperationStatus")
                                        ?? throw new InvalidOperationException(
                                            "Operation status text was not created.");
            Button abortMergeButton = form.FindControl<Button>("btnAbortMerge")
                                      ?? throw new InvalidOperationException("Merge recovery action was not created.");
            await WaitUntilAsync(() => operationStatusPanel.IsVisible && abortMergeButton.IsVisible);
            operationStatus.Text.Should().Contain(TranslatedStrings.MergeInProgress);
            operationStatus.Text.Should().Contain(TranslatedStrings.UnresolvedConflicts);

            form.Module.WorkingDir.TrimEnd(Path.DirectorySeparatorChar).Should().Be(repositoryPath);
            revisionGrid.SelectRevision(headId);
            CommitInfo.CommitInfo commitInfo = form.FindControl<CommitInfo.CommitInfo>("CommitInfo")
                                               ?? throw new InvalidOperationException(
                                                   "Commit information was not created.");
            await WaitUntilAsync(() => commitInfo.Revision?.ObjectId == headId);

            FileStatusList fileStatusList = form.FindControl<FileStatusList>("fileStatusList")
                                            ?? throw new InvalidOperationException("Changed files were not created.");
            FileViewer fileViewer = form.FindControl<FileViewer>("fileViewer")
                                    ?? throw new InvalidOperationException("The diff viewer was not created.");
            TextEditor textEditor = fileViewer.FindControl<TextEditor>("TextEditor")
                                    ?? throw new InvalidOperationException("The diff text editor was not created.");
            await WaitUntilAsync(() =>
                fileStatusList.SelectedItem?.Name == "tracked.txt"
                && textEditor.Document.Text.Contains("+main", StringComparison.Ordinal));

            TabControl fileListTabs = form.FindControl<TabControl>("fileListTabs")
                                      ?? throw new InvalidOperationException("File list tabs were not created.");
            TabItem workingTreeTab = form.FindControl<TabItem>("workingTreeTab")
                                     ?? throw new InvalidOperationException("Working tree tab was not created.");
            fileListTabs.SelectedItem = workingTreeTab;

            WorkingTreePanel workingTreePanel = form.FindControl<WorkingTreePanel>("workingTreePanel")
                                                ?? throw new InvalidOperationException(
                                                    "Working tree changes were not created.");
            ListBox unstagedList = workingTreePanel.FindControl<ListBox>("lstUnstaged")
                                   ?? throw new InvalidOperationException("Unstaged files were not created.");
            GitItemStatus untrackedFile = unstagedList.Items
                .OfType<GitItemStatus>()
                .Single(item => item.Name == "untracked.txt");
            unstagedList.SelectedItems!.Add(untrackedFile);
            await WaitUntilAsync(() => textEditor.Document.Text.Contains("+untracked", StringComparison.Ordinal));
            unstagedList.SelectedItems.Clear();

            GitItemStatus unicodeFile = unstagedList.Items
                .OfType<GitItemStatus>()
                .Single(item => item.Name == unicodeFileName);
            unstagedList.SelectedItems!.Add(unicodeFile);
            await WaitUntilAsync(() =>
                textEditor.Document.Text.Contains("+unicode working tree change", StringComparison.Ordinal));
            workingTreePanel.SelectedItems.Select(item => item.Name).Should().Contain(unicodeFileName);
            string oldStatusText = status.Text ?? string.Empty;

            Button stageButton = workingTreePanel.FindControl<Button>("btnStageSelected")
                                 ?? throw new InvalidOperationException("Stage button was not created.");
            stageButton.IsEnabled.Should().BeTrue();
            workingTreePanel.StageSelectedFiles();
            stageButton.IsEnabled.Should().BeFalse();

            TabControl statusTabs = workingTreePanel.FindControl<TabControl>("statusTabs")
                                    ?? throw new InvalidOperationException(
                                        "Working tree status tabs were not created.");
            TabItem stagedTab = workingTreePanel.FindControl<TabItem>("stagedTab")
                                ?? throw new InvalidOperationException("Staged files tab was not created.");
            statusTabs.SelectedItem = stagedTab;

            await WaitUntilAsync(() =>
                module.GetAllChangedFiles().Any(item => item is { Name: unicodeFileName, Staged: StagedStatus.Index })
                || status.Text?.Contains("fatal:", StringComparison.Ordinal) is true);
            module.GetAllChangedFiles()
                .Should()
                .Contain(item => item.Name == unicodeFileName && item.Staged == StagedStatus.Index,
                    $"status was {status.Text}");

            ListBox stagedList = workingTreePanel.FindControl<ListBox>("lstStaged")
                                 ?? throw new InvalidOperationException("Staged files were not created.");
            await WaitUntilAsync(() =>
                stagedList.Items.OfType<GitItemStatus>().Any(item => item.Name == unicodeFileName)
                || !string.Equals(status.Text, oldStatusText, StringComparison.Ordinal));
            stagedList.Items
                .OfType<GitItemStatus>()
                .Should()
                .Contain(item => item.Name == unicodeFileName, $"working-tree status was {status.Text}");

            GitItemStatus stagedUnicodeFile = stagedList.Items
                .OfType<GitItemStatus>()
                .Single(item => item.Name == unicodeFileName);
            stagedList.SelectedItems!.Add(stagedUnicodeFile);
            workingTreePanel.UnstageSelectedFiles();

            TabItem unstagedTab = workingTreePanel.FindControl<TabItem>("unstagedTab")
                                  ?? throw new InvalidOperationException("Unstaged files tab was not created.");
            statusTabs.SelectedItem = unstagedTab;
            await WaitUntilAsync(() =>
                unstagedList.Items.OfType<GitItemStatus>().Any(item => item.Name == unicodeFileName)
                && module.GetAllChangedFiles().Any(item => item is { Name: "staged.txt", Staged: StagedStatus.Index }));
        }
        finally
        {
            form.Close();
        }
    }

    [AvaloniaFact]
    public async Task OpenRepository_should_show_rebase_recovery_actions_for_an_interrupted_rebase()
    {
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            _workingDirectory);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet" });
        module.SetSetting("user.name", "Avalonia Test");
        module.SetSetting("user.email", "avalonia@example.com");
        string sharedFile = Path.Combine(_workingDirectory, "shared.txt");
        File.WriteAllText(sharedFile, "base\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", "shared.txt" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "initial" });

        string mainBranch = module.GetCurrentBranchName();
        module.GitExecutable.RunCommand(new GitArgumentBuilder("checkout") { "--quiet", "-b", "topic" });
        File.WriteAllText(sharedFile, "topic\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", "shared.txt" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "topic" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("checkout") { "--quiet", mainBranch });
        File.WriteAllText(sharedFile, "main\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", "shared.txt" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "main" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("checkout") { "--quiet", "topic" });

        ExecutionResult rebaseResult = module.GitExecutable.Execute(
            new GitArgumentBuilder("rebase") { mainBranch },
            throwOnErrorExit: false);
        rebaseResult.ExitedSuccessfully.Should().BeFalse();
        module.InTheMiddleOfRebase().Should().BeTrue();

        FormBrowse form = new(new GitUiCommands(_serviceContainer, module));
        try
        {
            form.Show();

            Border operationStatusPanel = form.FindControl<Border>("operationStatusPanel")
                                          ?? throw new InvalidOperationException("Operation status was not created.");
            TextBlock operationStatus = form.FindControl<TextBlock>("lblOperationStatus")
                                        ?? throw new InvalidOperationException(
                                            "Operation status text was not created.");
            Button continueRebaseButton = form.FindControl<Button>("btnContinueRebase")
                                          ?? throw new InvalidOperationException(
                                              "Continue rebase action was not created.");
            Button skipRebaseButton = form.FindControl<Button>("btnSkipRebase")
                                      ?? throw new InvalidOperationException("Skip rebase action was not created.");
            Button abortRebaseButton = form.FindControl<Button>("btnAbortRebase")
                                       ?? throw new InvalidOperationException("Abort rebase action was not created.");

            await WaitUntilAsync(() =>
                operationStatusPanel.IsVisible && skipRebaseButton.IsVisible && abortRebaseButton.IsVisible);
            operationStatus.Text.Should().Contain(TranslatedStrings.RebaseInProgress);
            operationStatus.Text.Should().Contain(TranslatedStrings.UnresolvedConflicts);
            continueRebaseButton.IsVisible.Should().BeFalse();
        }
        finally
        {
            form.Close();
        }
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        while (!condition() && stopwatch.Elapsed < TimeSpan.FromSeconds(15))
        {
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(10);
        }

        condition().Should().BeTrue("the repository reload should complete before the timeout");
    }

    private (GitModule Module, string FilePath, ObjectId MainCommit, ObjectId SideCommit)
        CreateConflictedMerge(string name)
    {
        string repositoryPath = Path.Combine(_workingDirectory, name);
        Directory.CreateDirectory(repositoryPath);
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            repositoryPath);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet", "--initial-branch=main" });
        module.SetSetting("user.name", "Avalonia Test");
        module.SetSetting("user.email", "avalonia@example.com");
        module.SetSetting("core.editor", "true");

        string filePath = Path.Combine(repositoryPath, "conflict.txt");
        File.WriteAllText(filePath, "base\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", "conflict.txt" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "base" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("checkout") { "--quiet", "-b", "side" });
        File.WriteAllText(filePath, "side\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-am", "side-change" });
        ObjectId sideCommit = module.GetCurrentCheckout();
        module.GitExecutable.RunCommand(new GitArgumentBuilder("checkout") { "--quiet", "main" });
        File.WriteAllText(filePath, "main\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-am", "main-change" });
        ObjectId mainCommit = module.GetCurrentCheckout();

        ExecutionResult mergeResult = module.GitExecutable.Execute(
            new GitArgumentBuilder("merge") { "--no-edit", "side" },
            throwOnErrorExit: false,
            cancellationToken: TestContext.Current.CancellationToken);
        mergeResult.ExitedSuccessfully.Should().BeFalse();

        return (module, filePath, mainCommit, sideCommit);
    }

    private (GitModule Module, string FilePath, ObjectId MainCommit, ObjectId TopicCommit)
        CreateConflictedRebase(string name)
    {
        string repositoryPath = Path.Combine(_workingDirectory, name);
        Directory.CreateDirectory(repositoryPath);
        GitModule module = new(_serviceContainer.GetRequiredService<IGitExecutorProvider>(),
            repositoryPath);
        module.GitExecutable.RunCommand(new GitArgumentBuilder("init") { "--quiet", "--initial-branch=main" });
        module.SetSetting("user.name", "Avalonia Test");
        module.SetSetting("user.email", "avalonia@example.com");
        module.SetSetting("core.editor", "true");

        string filePath = Path.Combine(repositoryPath, "conflict.txt");
        File.WriteAllText(filePath, "base\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("add") { "--", "conflict.txt" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-m", "base" });
        module.GitExecutable.RunCommand(new GitArgumentBuilder("checkout") { "--quiet", "-b", "topic" });
        File.WriteAllText(filePath, "topic\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-am", "topic-change" });
        ObjectId topicCommit = module.GetCurrentCheckout();
        module.GitExecutable.RunCommand(new GitArgumentBuilder("checkout") { "--quiet", "main" });
        File.WriteAllText(filePath, "main\n");
        module.GitExecutable.RunCommand(new GitArgumentBuilder("commit") { "--quiet", "-am", "main-change" });
        ObjectId mainCommit = module.GetCurrentCheckout();
        module.GitExecutable.RunCommand(new GitArgumentBuilder("checkout") { "--quiet", "topic" });

        ExecutionResult rebaseResult = module.GitExecutable.Execute(
            RebaseWorkflow.BuildRebase("main", false),
            throwOnErrorExit: false,
            cancellationToken: TestContext.Current.CancellationToken);
        rebaseResult.ExitedSuccessfully.Should().BeFalse();

        return (module, filePath, mainCommit, topicCommit);
    }

    private IGitUiCommands CreateRecoveryCommands(GitModule module)
    {
        IGitUiCommands commands = Substitute.For<IGitUiCommands>();
        commands.Module.Returns(module);
        commands.GetService(Arg.Any<Type>()).Returns(call => _serviceContainer.GetService((Type)call[0]));
        commands.RepoChangedNotifier.Returns(Substitute.For<ILockableNotifier>());
        commands.StartGitCommandProcessDialog(Arg.Any<IWin32Window>(), Arg.Any<ArgumentString>())
            .Returns(call => module.GitExecutable.RunCommand((ArgumentString)call[1], throwOnErrorExit: false));
        return commands;
    }
}
