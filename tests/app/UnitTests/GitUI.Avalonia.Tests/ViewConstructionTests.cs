using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AvaloniaEdit;
using AvaloniaEdit.Search;
using GitCommands;
using GitCommands.Logging;
using GitExtensions.Extensibility;
using GitExtensions.Extensibility.Git;
using GitExtensions.Extensibility.Translations;
using GitExtensions.Shims.WinForms;
using GitExtUtils.GitUI.Theming;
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
using Application = Avalonia.Application;
using CheckBox = Avalonia.Controls.CheckBox;
using ComboBox = Avalonia.Controls.ComboBox;
using IClipboard = Avalonia.Input.Platform.IClipboard;
using ListBox = Avalonia.Controls.ListBox;
using TextBox = Avalonia.Controls.TextBox;

namespace GitUI.AvaloniaTests;

public sealed class ViewConstructionTests
{
    [Fact]
    public void Translator_should_find_the_shared_translations()
    {
        Translator.GetAllTranslations().Should().NotBeEmpty();
    }

    [AvaloniaFact]
    public void FormBrowse_should_construct()
    {
        FormBrowse form = new();
        form.Should().NotBeNull();
    }

    [AvaloniaFact]
    public void AddFilesWindow_should_submit_selected_pathspecs_and_force_option()
    {
        IGitUiCommands commands = Substitute.For<IGitUiCommands>();
        commands.StartCommandLineProcessDialog(Arg.Any<IWin32Window>(), Arg.Any<IGitCommand>()).Returns(false);
        AddFilesWindow window = new(commands);
        window.Show();
        try
        {
            TextBox input = window.GetVisualDescendants().OfType<TextBox>()
                .Single(control => control.Name == "pathspecs");
            CheckBox force = window.GetVisualDescendants().OfType<CheckBox>()
                .Single(control => control.Name == "force");
            Button add = window.GetVisualDescendants().OfType<Button>().Single(control => control.Name == "add");
            input.Text = "file with spaces.txt\n*.ignored";
            force.IsChecked = true;
            add.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            commands.Received(1).StartCommandLineProcessDialog(window, Arg.Is<IGitCommand>(command =>
                command.ChangesRepoState && command.Arguments.ToString().Contains("--force")
                                         && command.Arguments.ToString().Contains("\"file with spaces.txt\"")
                                         && command.Arguments.ToString().Contains("\"*.ignored\"")));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void FormBrowse_add_files_menu_should_open_the_dialog()
    {
        IGitModule module = Substitute.For<IGitModule>();
        module.WorkingDir.Returns(Path.GetTempPath());
        IGitUiCommands commands = Substitute.For<IGitUiCommands>();
        commands.Module.Returns(module);
        IAppTitleGenerator appTitleGenerator = Substitute.For<IAppTitleGenerator>();
        appTitleGenerator.Generate(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<string>()).Returns("Git Extensions");
        commands.GetService(typeof(IAppTitleGenerator)).Returns(appTitleGenerator);
        AddHotkeySettingsLoader(commands);
        FormBrowse form = new(commands);
        try
        {
            MenuItem menu = form.FindControl<MenuItem>("addFilesMenuItem")
                            ?? throw new InvalidOperationException("Add files menu was not created.");
            menu.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            commands.Received(1).StartAddFilesDialog(form);
        }
        finally
        {
            form.Close();
        }
    }

    [AvaloniaFact]
    public void CommandLogWindow_should_show_command_entries_and_details()
    {
        ThreadHelper.JoinableTaskContext = new JoinableTaskContext();
        string arguments = $"status {Guid.NewGuid():N}";
        string expectedCommandLine = $"git {arguments}";
        ProcessOperation operation = CommandLog.LogProcessStart("git", arguments, Path.GetTempPath());
        operation.LogProcessEnd(0);

        CommandLogWindow window = new();
        try
        {
            Grid content = window.Content as Grid
                           ?? throw new InvalidOperationException("Command log content was not created.");
            ListBox entries = content.Children.OfType<ListBox>().Single();
            CommandLogEntry entry = entries.Items
                .OfType<CommandLogEntry>()
                .Single(command => command.CommandLine == expectedCommandLine);
            entries.SelectedItem = entry;
            TextBox details = content.Children.OfType<TextBox>().Single();

            details.Text.Should().Contain($"Arguments:   {arguments}");
            details.Text.Should().Contain(Path.GetTempPath());
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void CommandLogWindow_BuildReport_should_include_command_line_and_details_per_entry()
    {
        string arguments = $"log {Guid.NewGuid():N}";
        ProcessOperation operation = CommandLog.LogProcessStart("git", arguments, Path.GetTempPath());
        operation.LogProcessEnd(0);
        CommandLogEntry entry = CommandLog.Commands.Single(command => command.CommandLine == $"git {arguments}");

        string report = CommandLogWindow.BuildReport([entry, entry]);

        report.Should().Contain(entry.ColumnLine);
        report.Should().Contain($"Arguments:   {arguments}");
        report.Split(entry.ColumnLine).Should().HaveCount(3);
    }

    [AvaloniaFact]
    public void FormBrowse_refresh_should_notify_repository_changed()
    {
        IGitModule module = Substitute.For<IGitModule>();
        module.WorkingDir.Returns(Path.GetTempPath());
        module.IsValidGitWorkingDir().Returns(false);

        ILockableNotifier notifier = Substitute.For<ILockableNotifier>();
        IAppTitleGenerator appTitleGenerator = Substitute.For<IAppTitleGenerator>();
        appTitleGenerator.Generate(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<string>()).Returns("Git Extensions");

        IGitUiCommands commands = Substitute.For<IGitUiCommands>();
        commands.Module.Returns(module);
        commands.RepoChangedNotifier.Returns(notifier);
        commands.GetService(typeof(IAppTitleGenerator)).Returns(appTitleGenerator);
        AddHotkeySettingsLoader(commands);

        FormBrowse form = new(commands);
        MenuItem refresh = form.FindControl<MenuItem>("refreshToolStripMenuItem")
                           ?? throw new InvalidOperationException("Refresh menu item was not created.");
        refresh.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

        notifier.Received(1).Notify();
    }

    [AvaloniaFact]
    public void FormBrowse_should_use_existing_translation_keys_for_menu_headers()
    {
        FormBrowse form = new();
        ITranslation translation = Substitute.For<ITranslation>();
        translation.TranslateItem(
                nameof(FormBrowse),
                "fetchAllToolStripMenuItem",
                "Text",
                Arg.Any<Func<string?>>())
            .Returns("&Fetch translated");

        form.AddTranslationItems(translation);
        form.TranslateItems(translation);

        translation.Received(1).AddTranslationItem(
            nameof(FormBrowse),
            "fetchAllToolStripMenuItem",
            "Text",
            "Fetch &all");
        MenuItem fetchAll = form.FindControl<MenuItem>("fetchAllToolStripMenuItem")
                            ?? throw new InvalidOperationException("Fetch-all menu item was not created.");
        fetchAll.Header.Should().Be("_Fetch translated");

        MenuItem commandLog = form.FindControl<MenuItem>("commandLogMenuItem")
                              ?? throw new InvalidOperationException("Command-log menu item was not created.");
        commandLog.Header.Should().Be(TranslatedStrings.CommandLogTitle);
    }

    [AvaloniaFact]
    public void FormBrowse_should_expose_remote_management_menu()
    {
        ThreadHelper.JoinableTaskContext = new JoinableTaskContext();
        IGitModule module = Substitute.For<IGitModule>();
        module.WorkingDir.Returns(Path.GetTempPath());
        module.IsValidGitWorkingDir().Returns(false);

        IAppTitleGenerator appTitleGenerator = Substitute.For<IAppTitleGenerator>();
        appTitleGenerator.Generate(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<string>()).Returns("Git Extensions");

        IGitUiCommands commands = Substitute.For<IGitUiCommands>();
        commands.Module.Returns(module);
        commands.GetService(typeof(IAppTitleGenerator)).Returns(appTitleGenerator);
        AddHotkeySettingsLoader(commands);

        FormBrowse form = new(commands);
        MenuItem remotes = form.FindControl<MenuItem>("remoteManagementMenuItem")
                           ?? throw new InvalidOperationException("Remote management menu item was not created.");
        MenuItem initializeRepository = form.FindControl<MenuItem>("initializeRepositoryMenuItem")
                                        ?? throw new InvalidOperationException(
                                            "Initialize repository menu item was not created.");
        MenuItem cleanupRepository = form.FindControl<MenuItem>("cleanupRepositoryMenuItem")
                                     ?? throw new InvalidOperationException(
                                         "Cleanup repository menu item was not created.");
        MenuItem verifyRepository = form.FindControl<MenuItem>("verifyRepositoryMenuItem")
                                    ?? throw new InvalidOperationException(
                                        "Verify repository menu item was not created.");
        MenuItem plugins = form.FindControl<MenuItem>("pluginsMenuItem")
                           ?? throw new InvalidOperationException("Plugins menu item was not created.");
        MenuItem reflog = form.FindControl<MenuItem>("reflogMenuItem")
                          ?? throw new InvalidOperationException("Reflog menu item was not created.");
        MenuItem submodules = form.FindControl<MenuItem>("submoduleManagementMenuItem")
                              ?? throw new InvalidOperationException("Submodule management menu item was not created.");
        MenuItem applyPatch = form.FindControl<MenuItem>("applyPatchMenuItem")
                              ?? throw new InvalidOperationException("Apply patch menu item was not created.");
        MenuItem viewPatch = form.FindControl<MenuItem>("viewPatchMenuItem")
                             ?? throw new InvalidOperationException("View patch menu item was not created.");
        MenuItem formatPatch = form.FindControl<MenuItem>("formatPatchMenuItem")
                               ?? throw new InvalidOperationException("Format patch menu item was not created.");
        MenuItem viewMenu = form.FindControl<MenuItem>("viewToolStripMenuItem")
                            ?? throw new InvalidOperationException("View menu item was not created.");
        MenuItem pullMerge = form.FindControl<MenuItem>("pullMergeMenuItem")
                             ?? throw new InvalidOperationException("Pull-merge menu item was not created.");
        MenuItem pullRebase = form.FindControl<MenuItem>("pullRebaseMenuItem")
                              ?? throw new InvalidOperationException("Pull-rebase menu item was not created.");
        MenuItem push = form.FindControl<MenuItem>("pushMenuItem")
                        ?? throw new InvalidOperationException("Push menu item was not created.");
        MenuItem forcePush = form.FindControl<MenuItem>("forcePushMenuItem")
                             ?? throw new InvalidOperationException("Force-push menu item was not created.");
        MenuItem stashChanges = form.FindControl<MenuItem>("stashChangesMenuItem")
                                ?? throw new InvalidOperationException("Stash-changes menu item was not created.");
        MenuItem resetAll = form.FindControl<MenuItem>("resetAllMenuItem")
                            ?? throw new InvalidOperationException("Reset-all menu item was not created.");
        MenuItem undoLastCommit = form.FindControl<MenuItem>("undoLastCommitMenuItem")
                                  ?? throw new InvalidOperationException("Undo-last-commit menu item was not created.");
        MenuItem commitMenu = form.FindControl<MenuItem>("commitMenuItem")
                              ?? throw new InvalidOperationException("Commit menu item was not created.");
        commitMenu.Header.Should().Be(TranslatedStrings.CommitMenu);
        MenuItem goToCommit = form.FindControl<MenuItem>("goToCommitMenuItem")
                              ?? throw new InvalidOperationException("Go-to-commit menu item was not created.");
        MenuItem goToSuperproject = form.FindControl<MenuItem>("goToSuperprojectMenuItem")
                                    ?? throw new InvalidOperationException("Go-to-parent menu item was not created.");
        goToCommit.Header.Should().Be(TranslatedStrings.GoToCommitMenu);
        goToSuperproject.Header.Should().Be(TranslatedStrings.GoToSuperprojectMenu);
        formatPatch.Header.Should().Be(TranslatedStrings.FormatPatchMenu);
        viewMenu.Header.Should().Be("_View");
        pullMerge.Header.Should().Be("_Pull (merge)");
        pullRebase.Header.Should().Be("Pull (_rebase)");
        push.Header.Should().Be("Pu_sh");
        forcePush.Header.Should().Be("Force push (with _lease)");
        stashChanges.Header.Should().Be("_Stash changes...");
        resetAll.Header.Should().Be("_Reset all changes...");
        undoLastCommit.Header.Should().Be("_Undo last commit...");
        RepoObjectsTree repoObjectsTree = form.FindControl<RepoObjectsTree>("repoObjectsTree")
                                          ?? throw new InvalidOperationException(
                                              "Repository objects tree was not created.");
        ContextMenu branchContextMenu = repoObjectsTree.ContextMenu
                                        ?? throw new InvalidOperationException("Branch context menu was not created.");
        IEnumerable<MenuItem> branchMenuItems = branchContextMenu.ItemsSource as IEnumerable<MenuItem>
                                                ?? throw new InvalidOperationException(
                                                    "Branch context menu items were not created.");
        RevisionGridControl revisionGrid = form.FindControl<RevisionGridControl>("RevisionGrid")
                                           ?? throw new InvalidOperationException("Revision grid was not created.");
        ContextMenu revisionContextMenu = revisionGrid.ContextMenu
                                          ?? throw new InvalidOperationException(
                                              "Revision context menu was not created.");
        IEnumerable<MenuItem> revisionMenuItems = revisionContextMenu.ItemsSource as IEnumerable<MenuItem>
                                                  ?? throw new InvalidOperationException(
                                                      "Revision context menu items were not created.");
        MenuItem forceDelete =
            branchMenuItems.First(item => Equals(item.Header, TranslatedStrings.ForceDeleteBranchMenu));

        remotes.Header.Should().Be(TranslatedStrings.RemoteManagementMenu);
        initializeRepository.Header.Should().Be(TranslatedStrings.InitializeRepository);
        cleanupRepository.Header.Should().Be(TranslatedStrings.CleanupRepositoryMenu);
        cleanupRepository.IsEnabled.Should().BeFalse();
        verifyRepository.Header.Should().Be(TranslatedStrings.VerifyRepositoryMenu);
        verifyRepository.IsEnabled.Should().BeFalse();
        plugins.Header.Should().Be("_Plugins");
        reflog.Header.Should().Be("Show reflo_g...");
        reflog.IsEnabled.Should().BeFalse();
        submodules.Header.Should().Be(TranslatedStrings.Submodules);
        applyPatch.Header.Should().Be(TranslatedStrings.ApplyPatchMenu);
        applyPatch.IsEnabled.Should().BeFalse();
        viewPatch.Header.Should().Be(TranslatedStrings.ViewPatchMenu);
        viewPatch.IsEnabled.Should().BeFalse();
        branchMenuItems.Should().Contain(item => Equals(item.Header, TranslatedStrings.RenameBranchMenu));
        branchMenuItems.Should().Contain(item => Equals(item.Header, TranslatedStrings.CheckoutBranchMergeChangesMenu));
        branchMenuItems.Should().Contain(item => Equals(item.Header, TranslatedStrings.CheckoutBranchStashChangesMenu));
        branchMenuItems.Should()
            .Contain(item => Equals(item.Header, TranslatedStrings.CheckoutBranchDiscardChangesMenu));
        branchMenuItems.Should().Contain(item => Equals(item.Header, "Create _branch here..."));
        branchMenuItems.Should().Contain(item => Equals(item.Header, "_Merge into current branch"));
        branchMenuItems.Should().Contain(item => Equals(item.Header, "_Apply stash"));
        branchMenuItems.Should().Contain(item => Equals(item.Header, "_Pop stash"));
        branchMenuItems.Should().Contain(item => Equals(item.Header, "_Drop stash"));
        branchMenuItems.Should()
            .Contain(item => Equals(item.Header, TranslatedStrings.CreateBranchWithoutCheckoutMenu));
        branchMenuItems.Should().Contain(item => Equals(item.Header, TranslatedStrings.CreateOrphanBranchMenu));
        forceDelete.Header.Should().Be(TranslatedStrings.ForceDeleteBranchMenu);
        revisionMenuItems.Should().Contain(item => Equals(item.Header, TranslatedStrings.CheckoutRevisionMenu));
        MenuItem resetToRevision = revisionMenuItems.First(item =>
            Equals(item.Header, TranslatedStrings.ResetCurrentBranchToRevisionMenu));
        revisionMenuItems.Should().Contain(item => Equals(item.Header, TranslatedStrings.ArchiveRevisionMenu));
        IEnumerable<MenuItem> resetModes = resetToRevision.ItemsSource as IEnumerable<MenuItem>
                                           ?? throw new InvalidOperationException(
                                               "Reset-to-revision mode items were not created.");
        resetModes.Select(item => item.Header).Should().Contain(new[]
        {
            TranslatedStrings.ResetSoftToRevisionMenu, TranslatedStrings.ResetMixedToRevisionMenu,
            TranslatedStrings.ResetKeepToRevisionMenu, TranslatedStrings.ResetMergeToRevisionMenu,
            TranslatedStrings.ResetHardToRevisionMenu
        });
    }

    [AvaloniaFact]
    public void RemoteManagementWindow_should_construct_for_empty_remote_list()
    {
        IGitModule module = Substitute.For<IGitModule>();
        module.GetRemoteNames().Returns([]);
        module.GetAllLocalSettings().Returns([]);

        RemoteManagementWindow window = new(module);

        window.Content.Should().NotBeNull();
        window.Title.Should().Be(TranslatedStrings.RemoteManagementTitle);
    }

    [AvaloniaFact]
    public void SubmoduleManagementWindow_should_construct_for_empty_submodule_list()
    {
        IGitModule module = Substitute.For<IGitModule>();
        module.WorkingDir.Returns("/repo");
        module.GetSubmodulesInfo().Returns([]);

        SubmoduleManagementWindow window = new(module, Substitute.For<IGitUiCommands>(), _ => false);

        window.Content.Should().NotBeNull();
        window.Title.Should().Be(TranslatedStrings.Submodules);
        window.FindControl<TextBlock>("lblNoSubmodules")!.IsVisible.Should().BeTrue();
        window.FindControl<Button>("btnAddSubmodule")!.IsEnabled.Should().BeTrue();
    }

    [AvaloniaFact]
    public void CleanupRepositoryWindow_should_construct_with_default_clean_options()
    {
        CleanupRepositoryWindow window = new(Substitute.For<IGitUiCommands>());

        window.Content.Should().NotBeNull();
        window.Title.Should().Be(TranslatedStrings.CleanupRepositoryTitle);
    }

    [AvaloniaFact]
    public void VerifyRepositoryWindow_should_construct()
    {
        VerifyRepositoryWindow window = new(Substitute.For<IGitUiCommands>());

        window.Content.Should().NotBeNull();
        window.Title.Should().Be(TranslatedStrings.VerifyRepositoryTitle);
    }

    [AvaloniaFact]
    public void AddSubmoduleWindow_should_enable_add_after_required_fields_are_entered()
    {
        IGitUiCommands commands = Substitute.For<IGitUiCommands>();
        commands.StartGitCommandProcessDialog(
            Arg.Any<IWin32Window>(),
            Arg.Any<ArgumentString>()).Returns(true);

        AddSubmoduleWindow window = new(commands);
        window.Show();
        Button add = window.FindControl<Button>("btnAddSubmodule")!;
        TextBox remotePath = window.FindControl<TextBox>("txtSubmoduleUrl")!;
        TextBox localPath = window.FindControl<TextBox>("txtSubmoduleLocalPath")!;
        TextBox branch = window.FindControl<TextBox>("txtSubmoduleBranch")!;
        CheckBox force = window.FindControl<CheckBox>("chkSubmoduleForce")!;

        add.IsEnabled.Should().BeFalse();
        remotePath.Text = "https://example.org/team/child.git";
        localPath.Text.Should().Be("child");
        add.IsEnabled.Should().BeTrue();
        branch.Text = "main";
        force.IsChecked = true;
        add.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        commands.Received(1).StartGitCommandProcessDialog(
            Arg.Any<IWin32Window>(),
            Arg.Is<ArgumentString>(arguments =>
                arguments.ToString().Contains("add", StringComparison.Ordinal)
                && arguments.ToString().Contains("-f", StringComparison.Ordinal)
                && arguments.ToString().Contains("-b", StringComparison.Ordinal)
                && arguments.ToString().Contains("main", StringComparison.Ordinal)));
        window.IsVisible.Should().BeFalse();
    }

    [AvaloniaFact]
    public void ReflogWindow_should_construct_for_a_repository()
    {
        IGitModule module = Substitute.For<IGitModule>();

        ReflogWindow window = new(module);

        window.Content.Should().NotBeNull();
        window.Title.Should().Be(TranslatedStrings.ReflogWindowTitle);
    }

    [AvaloniaFact]
    public void SubmoduleManagementWindow_should_update_and_sync_the_selected_submodule()
    {
        IGitSubmoduleInfo submodule = Substitute.For<IGitSubmoduleInfo>();
        submodule.LocalPath.Returns("components/nested");
        submodule.IsInitialized.Returns(false);
        submodule.IsUpToDate.Returns(false);
        IGitSubmoduleInfo modifiedSubmodule = Substitute.For<IGitSubmoduleInfo>();
        modifiedSubmodule.LocalPath.Returns("components/modified");
        modifiedSubmodule.IsInitialized.Returns(true);
        modifiedSubmodule.IsUpToDate.Returns(false);

        IGitModule module = Substitute.For<IGitModule>();
        module.WorkingDir.Returns("/repo");
        module.GetSubmodulesInfo().Returns([submodule, modifiedSubmodule]);
        module.GetSubmoduleFullPath("components/modified").Returns("/repo/components/modified");

        IGitModule submoduleModule = Substitute.For<IGitModule>();
        submoduleModule.WorkingDir.Returns("/repo/components/modified");
        submoduleModule.GetSubmodulesInfo().Returns([]);
        submoduleModule.GetCurrentRemote().Returns("origin");
        submoduleModule.GetRemoteNames().Returns(["origin"]);
        submoduleModule.PullCmd("origin", null, false).Returns((ArgumentString)"pull origin");
        submoduleModule.PullCmd("origin", null, true).Returns((ArgumentString)"pull --rebase origin");
        IGitUiCommands submoduleCommands = Substitute.For<IGitUiCommands>();
        submoduleCommands.StartGitCommandProcessDialog(Arg.Any<IWin32Window>(), Arg.Any<ArgumentString>())
            .Returns(true);
        IGitUiCommands moduleCommands = Substitute.For<IGitUiCommands>();
        moduleCommands.StartGitCommandProcessDialog(Arg.Any<IWin32Window>(), Arg.Any<ArgumentString>()).Returns(true);

        IGitUiCommands commands = Substitute.For<IGitUiCommands>();
        commands.WithGitModule(module).Returns(moduleCommands);
        commands.WithGitModule(submoduleModule).Returns(submoduleCommands);
        module.GetSubmodule("components/modified").Returns(submoduleModule);
        List<string> openedRepositories = [];

        SubmoduleManagementWindow window = new(module, commands, path =>
        {
            openedRepositories.Add(path);
            return true;
        });
        window.Show();
        ListBox list = window.FindControl<ListBox>("lstSubmodules")!;
        list.Items.OfType<string>().Should().BeEquivalentTo(
            "components/nested (Not initialized)",
            "components/modified (Modified)");
        list.SelectedIndex = 0;

        Button update = window.FindControl<Button>("btnUpdateSubmodule")!;
        Button pullMerge = window.FindControl<Button>("btnPullSubmoduleMerge")!;
        Button pullRebase = window.FindControl<Button>("btnPullSubmoduleRebase")!;
        Button remove = window.FindControl<Button>("btnRemoveSubmodule")!;
        Button open = window.FindControl<Button>("btnOpenSubmodule")!;
        open.IsEnabled.Should().BeFalse();
        pullMerge.IsEnabled.Should().BeFalse();
        pullRebase.IsEnabled.Should().BeFalse();
        update.IsEnabled.Should().BeTrue();
        remove.IsEnabled.Should().BeTrue();
        update.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        open.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        openedRepositories.Should().BeEmpty();

        moduleCommands.Received(1).StartGitCommandProcessDialog(
            Arg.Any<IWin32Window>(),
            Arg.Is<ArgumentString>(arguments =>
                arguments.ToString().Contains("submodule update", StringComparison.Ordinal)
                && arguments.ToString().Contains("components/nested", StringComparison.Ordinal)));

        Button sync = window.FindControl<Button>("btnSyncSubmodule")!;
        sync.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        moduleCommands.Received(1).StartGitCommandProcessDialog(
            Arg.Any<IWin32Window>(),
            Arg.Is<ArgumentString>(arguments =>
                arguments.ToString().Contains("submodule sync", StringComparison.Ordinal)
                && arguments.ToString().Contains("components/nested", StringComparison.Ordinal)));

        list.SelectedIndex = 1;
        open.IsEnabled.Should().BeTrue();
        pullMerge.IsEnabled.Should().BeTrue();
        pullRebase.IsEnabled.Should().BeTrue();
        pullMerge.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        submoduleCommands.Received(1).StartGitCommandProcessDialog(
            Arg.Any<IWin32Window>(),
            Arg.Is<ArgumentString>(arguments => arguments.ToString() == "pull origin"));
        pullRebase.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        submoduleCommands.Received(1).StartGitCommandProcessDialog(
            Arg.Any<IWin32Window>(),
            Arg.Is<ArgumentString>(arguments => arguments.ToString() == "pull --rebase origin"));

        open.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        openedRepositories.Should().ContainSingle().Which.Should().Be("/repo/components/modified");
        window.IsVisible.Should().BeFalse();
        window.HasChanges.Should().BeTrue();
    }

    [AvaloniaFact]
    public void SubmoduleManagementWindow_should_show_and_update_nested_submodules()
    {
        IGitSubmoduleInfo submodule = Substitute.For<IGitSubmoduleInfo>();
        submodule.LocalPath.Returns("components/child");
        submodule.IsInitialized.Returns(true);
        submodule.IsUpToDate.Returns(true);
        IGitSubmoduleInfo nestedSubmodule = Substitute.For<IGitSubmoduleInfo>();
        nestedSubmodule.LocalPath.Returns("dependencies/nested");
        nestedSubmodule.IsInitialized.Returns(false);
        nestedSubmodule.IsUpToDate.Returns(false);

        IGitModule module = Substitute.For<IGitModule>();
        module.WorkingDir.Returns("/repo");
        module.GetSubmodulesInfo().Returns([submodule]);
        module.GetSubmoduleFullPath("components/child").Returns("/repo/components/child");

        IGitModule childModule = Substitute.For<IGitModule>();
        childModule.WorkingDir.Returns("/repo/components/child");
        childModule.GetSubmodulesInfo().Returns([nestedSubmodule]);
        module.GetSubmodule("components/child").Returns(childModule);

        IGitUiCommands childCommands = Substitute.For<IGitUiCommands>();
        childCommands.StartGitCommandProcessDialog(Arg.Any<IWin32Window>(), Arg.Any<ArgumentString>()).Returns(true);
        IGitUiCommands commands = Substitute.For<IGitUiCommands>();
        commands.WithGitModule(childModule).Returns(childCommands);

        SubmoduleManagementWindow window = new(module, commands, _ => false);
        window.Show();
        ListBox list = window.FindControl<ListBox>("lstSubmodules")!;
        list.Items.OfType<string>().Should().BeEquivalentTo(
            $"components/child ({TranslatedStrings.SubmoduleUpToDate})",
            "components/child/dependencies/nested (Not initialized)");

        list.SelectedIndex = 1;
        window.FindControl<Button>("btnUpdateSubmodule")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        childCommands.Received(1).StartGitCommandProcessDialog(
            Arg.Any<IWin32Window>(),
            Arg.Is<ArgumentString>(arguments =>
                arguments.ToString().Contains("submodule update", StringComparison.Ordinal)
                && arguments.ToString().Contains("dependencies/nested", StringComparison.Ordinal)));
        window.HasChanges.Should().BeTrue();
    }

    [AvaloniaFact]
    public void HotkeySettingsWindow_should_construct()
    {
        HotkeySettingsWindow window = new(new AvaloniaHotkeySettingsManager());

        window.Content.Should().NotBeNull();
        window.Title.Should().Be(ResourceManager.TranslatedStrings.KeyboardShortcutsTitle);
    }

    [AvaloniaFact]
    public void FormBrowse_theme_menu_should_apply_and_store_the_selected_theme()
    {
        ThemeId originalTheme = AppSettings.ThemeId;

        try
        {
            IGitModule module = Substitute.For<IGitModule>();
            module.WorkingDir.Returns(Path.GetTempPath());
            module.IsValidGitWorkingDir().Returns(false);

            IAppTitleGenerator appTitleGenerator = Substitute.For<IAppTitleGenerator>();
            appTitleGenerator.Generate(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<string>()).Returns("Git Extensions");

            IGitUiCommands commands = Substitute.For<IGitUiCommands>();
            commands.Module.Returns(module);
            commands.GetService(typeof(IAppTitleGenerator)).Returns(appTitleGenerator);
            AddHotkeySettingsLoader(commands);

            FormBrowse form = new(commands);
            MenuItem darkTheme = form.FindControl<MenuItem>("darkThemeMenuItem")
                                 ?? throw new InvalidOperationException("Dark theme menu item was not created.");

            darkTheme.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

            AppSettings.ThemeId.Should().Be(ThemeId.DefaultDark);
            Application.Current?.RequestedThemeVariant.Should().Be(ThemeVariant.Dark);
            GitExtensions.Shims.WinForms.Application.SystemColorMode.Should().Be(SystemColorMode.Dark);
            darkTheme.IsChecked.Should().BeTrue();
        }
        finally
        {
            AppSettings.ThemeId = originalTheme;
            ThemePreference.Apply(originalTheme);
        }
    }

    [AvaloniaFact]
    public void ThemePreference_Apply_should_let_Avalonia_follow_the_system_for_the_system_theme()
    {
        ThemeId originalTheme = AppSettings.ThemeId;
        try
        {
            ThemePreference.Apply(ThemeId.WindowsAppColorModeId);

            Application.Current?.RequestedThemeVariant.Should().Be(ThemeVariant.Default);
        }
        finally
        {
            ThemePreference.Apply(originalTheme);
        }
    }

    [AvaloniaFact]
    public void RevisionGridControl_should_construct()
    {
        RevisionGridControl control = new();
        control.Should().NotBeNull();
    }

    [AvaloniaFact]
    public void FileStatusList_should_construct()
    {
        FileStatusList control = new();
        control.Should().NotBeNull();
    }

    [AvaloniaFact]
    public void FileViewer_should_construct_and_view_a_patch()
    {
        FileViewer control = new();
        control.ViewPatch("@@ -1,1 +1,1 @@\n-old\n+new\n");
        control.Should().NotBeNull();
    }

    [AvaloniaFact]
    public void FileViewer_Find_should_search_the_current_read_only_patch()
    {
        FileViewer control = new();
        Window window = new() { Content = control };
        try
        {
            window.Show();
            window.UpdateLayout();
            const string patch = "@@ -1 +1 @@\n-foo\n+foo\n";
            control.ViewPatch(patch);
            TextEditor editor = control.FindControl<TextEditor>("TextEditor")
                                ?? throw new InvalidOperationException("The file viewer editor was not created.");
            Button find = control.FindControl<Button>("btnFind")
                          ?? throw new InvalidOperationException("The find button was not created.");

            editor.Select(patch.IndexOf("foo", StringComparison.Ordinal), 3);
            find.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            SearchPanel panel = editor.SearchPanel;
            panel.IsOpened.Should().BeTrue();
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            TextBox searchBox = panel.GetVisualDescendants().OfType<TextBox>()
                .Single(box => box.Name == "PART_searchTextBox");
            searchBox.IsFocused.Should().BeTrue();
            panel.SearchPattern.Should().Be("foo");
            panel.FindNext();
            control.SelectionPosition.Should().Be(patch.LastIndexOf("foo", StringComparison.Ordinal));
            control.SelectionLength.Should().Be(3);
            panel.FindPrevious();
            control.SelectionPosition.Should().Be(patch.IndexOf("foo", StringComparison.Ordinal));

            panel.SearchPattern = "missing";
            control.SelectionLength.Should().Be(0);
            panel.FindNext();
            control.SelectionLength.Should().Be(0);

            panel.SearchPattern = "foo";
            control.ViewPatch("@@ -1 +1 @@\n-foo\n+bar\n");
            panel.FindNext();
            control.SelectionPosition.Should().Be(control.Text.IndexOf("foo", StringComparison.Ordinal));
            panel.IsReplaceMode = true;
            panel.IsReplaceMode.Should().BeFalse();
            panel.ReplacePattern = "changed";
            panel.ReplaceAll();
            control.Text.Should().Be("@@ -1 +1 @@\n-foo\n+bar\n");

            control.ViewPatch("@@ -1 +1 @@\n-old\n+new\n");
            panel.FindNext();
            control.SelectionLength.Should().Be(0);

            panel.Close();
            editor.Select(0, control.Text.Length);
            find.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            control.SelectionPosition.Should().Be(0);
            control.SelectionLength.Should().Be(control.Text.Length);
            panel.SearchPattern.Should().Be("foo");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void FileViewer_should_expose_whitespace_options_only_when_enabled()
    {
        FileViewer control = new();
        ComboBox options = control.FindControl<ComboBox>("cbxDiffWhitespace")
                           ?? throw new InvalidOperationException("The diff options were not created.");
        StackPanel container = control.FindControl<StackPanel>("diffOptions")
                               ?? throw new InvalidOperationException("The diff options container was not created.");
        container.IsVisible.Should().BeFalse();
        control.SetDiffOptionsEnabled(true);
        container.IsVisible.Should().BeTrue();
        string[] expected = [string.Empty, "--ignore-space-at-eol", "--ignore-space-change", "--ignore-all-space"];
        int changes = 0;
        control.DiffOptionsChanged += (_, _) => changes++;
        for (int i = 0; i < expected.Length; i++)
        {
            options.SelectedIndex = i;
            control.ExtraDiffArguments.Should().Be(expected[i]);
        }

        changes.Should().Be(3);
        control.SetDiffOptionsEnabled(false);
        container.IsVisible.Should().BeFalse();
    }

    [AvaloniaFact]
    public void FileViewer_should_validate_and_apply_context_without_losing_whitespace_options()
    {
        FileViewer control = new();
        ComboBox whitespace = control.FindControl<ComboBox>("cbxDiffWhitespace")
                              ?? throw new InvalidOperationException("The whitespace selector was not created.");
        TextBox context = control.FindControl<TextBox>("txtDiffContext")
                          ?? throw new InvalidOperationException("The context editor was not created.");
        Button apply = control.FindControl<Button>("btnApplyDiffContext")
                       ?? throw new InvalidOperationException("The context apply button was not created.");
        TextBlock error = control.FindControl<TextBlock>("lblDiffContextError")
                          ?? throw new InvalidOperationException("The context error was not created.");
        int changes = 0;
        control.DiffOptionsChanged += (_, _) => changes++;
        whitespace.SelectedIndex = 1;
        context.Text = "0";
        apply.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        control.ExtraDiffArguments.Should().Be("--ignore-space-at-eol --unified=0");
        changes.Should().Be(2);
        foreach (string invalid in new[] { "-1", "abc", "2147483648" })
        {
            context.Text = invalid;
            apply.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            error.IsVisible.Should().BeTrue();
            error.Text.Should().Be(TranslatedStrings.DiffContextInvalid);
            control.ExtraDiffArguments.Should().Be("--ignore-space-at-eol --unified=0");
            changes.Should().Be(2);
        }

        context.Text = " ";
        context.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
        error.IsVisible.Should().BeFalse();
        control.ExtraDiffArguments.Should().Be("--ignore-space-at-eol");
        changes.Should().Be(3);
    }

    [AvaloniaFact]
    public async Task FileViewer_should_copy_selected_or_complete_patch()
    {
        AvaloniaSynchronizationContext.InstallIfNeeded();
        ThreadHelper.JoinableTaskContext = new JoinableTaskContext();
        FileViewer control = new();
        Window window = new() { Content = control };
        try
        {
            window.Show();
            IClipboard clipboard =
                window.Clipboard ?? throw new InvalidOperationException("The clipboard was not created.");
            Button button = control.FindControl<Button>("btnCopyPatch")
                            ?? throw new InvalidOperationException("The copy patch button was not created.");
            TextEditor editor = control.FindControl<TextEditor>("TextEditor")
                                ?? throw new InvalidOperationException("The editor was not created.");
            const string patch = "diff --git a/a b/a\n@@ -1 +1 @@\n-old\n+new\n";
            control.ViewPatch(patch);
            button.IsVisible.Should().BeTrue();
            await clipboard.SetTextAsync(string.Empty);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            for (int i = 0; i < 500 && await clipboard.TryGetTextAsync() != patch; i++)
            {
                await Task.Delay(10);
            }

            (await clipboard.TryGetTextAsync()).Should().Be(patch);
            editor.Select(patch.IndexOf("-old", StringComparison.Ordinal), 4);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            for (int i = 0; i < 500 && await clipboard.TryGetTextAsync() != "-old"; i++)
            {
                await Task.Delay(10);
            }

            (await clipboard.TryGetTextAsync()).Should().Be("-old");
            control.ViewPatch("ordinary file contents");
            button.IsVisible.Should().BeFalse();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void FileViewer_should_report_unavailable_clipboard()
    {
        AvaloniaSynchronizationContext.InstallIfNeeded();
        ThreadHelper.JoinableTaskContext = new JoinableTaskContext();
        FileViewer control = new();
        control.ViewPatch("diff --git a/a b/a\n");
        Button button = control.FindControl<Button>("btnCopyPatch")
                        ?? throw new InvalidOperationException("The copy patch button was not created.");
        TextBlock error = control.FindControl<TextBlock>("lblCopyPatchError")
                          ?? throw new InvalidOperationException("The copy patch error was not created.");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        error.IsVisible.Should().BeTrue();
        error.Text.Should().Be(TranslatedStrings.AboutClipboardUnavailable);
    }

    [AvaloniaFact]
    public void FileViewer_should_navigate_hunks_and_reset_navigation_for_new_content()
    {
        FileViewer control = new();
        Window window = new() { Content = control };
        try
        {
            window.Show();
            const string patch =
                "diff --git a/a b/a\n@@ -1 +1 @@\n-old\n+new\n@@ -10,2 +10,2 @@ section\n-old2\n+new2\n";
            control.ViewPatch(patch);
            TextEditor editor = control.FindControl<TextEditor>("TextEditor")
                                ?? throw new InvalidOperationException("The file viewer editor was not created.");
            Button next = control.FindControl<Button>("btnNextHunk")
                          ?? throw new InvalidOperationException("The next hunk button was not created.");
            Button previous = control.FindControl<Button>("btnPreviousHunk")
                              ?? throw new InvalidOperationException("The previous hunk button was not created.");
            previous.IsEnabled.Should().BeFalse();
            next.IsEnabled.Should().BeTrue();
            next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            editor.CaretOffset.Should().Be(patch.IndexOf("@@ -1", StringComparison.Ordinal));
            previous.IsEnabled.Should().BeFalse();
            next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            editor.CaretOffset.Should().Be(patch.IndexOf("@@ -10", StringComparison.Ordinal));
            next.IsEnabled.Should().BeFalse();
            previous.IsEnabled.Should().BeTrue();
            previous.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            editor.CaretOffset.Should().Be(patch.IndexOf("@@ -1", StringComparison.Ordinal));
            control.SelectionLength.Should().Be(0);
            control.Text.Should().Be(patch);

            control.ViewPatch("ordinary text\n@@ -not a patch\n");
            next.IsEnabled.Should().BeFalse();
            previous.IsEnabled.Should().BeFalse();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void CommitInfo_should_construct()
    {
        CommitInfo.CommitInfo control = new();
        control.Revision.Should().BeNull();
    }

    [AvaloniaFact]
    public void RepoObjectsTree_should_construct()
    {
        RepoObjectsTree control = new();
        control.SetRefs([]);
        control.SelectedRef.Should().BeNull();
    }

    [AvaloniaFact]
    public void RepoObjectsTree_SetRefs_should_add_worktree_nodes()
    {
        string worktreePath = Path.Combine(Path.GetTempPath(), "main-repository");
        GitWorktree worktree = new(worktreePath, GitWorktreeHeadType.Branch,
            new string('a', 40), "main", false) { IsMain = true };
        RepoObjectsTree control = new();

        control.SetRefs([], worktrees: [worktree], currentWorkingDir: worktreePath);

        TreeView tree = control.FindControl<TreeView>("treeMain")
                        ?? throw new InvalidOperationException("The repository tree was not created.");
        IEnumerable<TreeViewItem> roots = (IEnumerable<TreeViewItem>)tree.ItemsSource!;
        TreeViewItem worktreesNode = roots.Single(node => Equals(node.Header, $"{TranslatedStrings.Worktrees} (1)"));
        worktreesNode.Header.Should().Be($"{TranslatedStrings.Worktrees} (1)");
        TreeViewItem worktreeNode = ((IEnumerable<TreeViewItem>)worktreesNode.ItemsSource!).Single();
        worktreeNode.Header.Should().Be("* main-repository (main)");
        worktreeNode.Tag.Should().Be(worktree);

        tree.SelectedItem = worktreeNode;
        control.SelectedWorktree.Should().Be(worktree);
    }

    [AvaloniaFact]
    public void RepoObjectsTree_should_filter_nodes_and_preserve_actions_and_expansion()
    {
        string worktreePath = Path.Combine(Path.GetTempPath(), "searchable-repo", "worktree");
        GitWorktree worktree = new(worktreePath, GitWorktreeHeadType.Branch, new string('a', 40), "topic", false);
        IGitRef branch = Substitute.For<IGitRef>();
        branch.Name.Returns("feature/alpha");
        branch.IsHead.Returns(true);
        RepoObjectsTree control = new();
        Window window = new() { Content = control };
        try
        {
            window.Show();
            control.SetRefs([branch], worktrees: [worktree]);
            TreeView tree = control.FindControl<TreeView>("treeMain")
                            ?? throw new InvalidOperationException("The repository tree was not created.");
            TextBox search = control.FindControl<TextBox>("txtTreeSearch")
                             ?? throw new InvalidOperationException("The tree filter was not created.");
            TreeViewItem[] groups = [.. (IEnumerable<TreeViewItem>)tree.ItemsSource!];
            TreeViewItem branchGroup = groups[0];
            TreeViewItem branchNode = ((IEnumerable<TreeViewItem>)branchGroup.ItemsSource!).Single();
            TreeViewItem worktreeGroup = groups[3];
            TreeViewItem worktreeNode = ((IEnumerable<TreeViewItem>)worktreeGroup.ItemsSource!).Single();
            branchGroup.IsExpanded = false;
            tree.SelectedItem = branchNode;
            search.Text = "ALPHA";
            Dispatcher.UIThread.RunJobs();
            branchGroup.IsVisible.Should().BeTrue();
            branchGroup.IsExpanded.Should().BeTrue();
            worktreeGroup.IsVisible.Should().BeFalse();
            control.SelectedRef.Should().Be(branch);
            search.Text = "searchable-repo";
            Dispatcher.UIThread.RunJobs();
            control.SelectedRef.Should().BeNull();
            branchGroup.IsVisible.Should().BeFalse();
            worktreeNode.IsVisible.Should().BeTrue();
            string? copiedPath = null;
            control.CopyWorktreePathRequested += (_, path) => copiedPath = path;
            ContextMenu menu = worktreeNode.ContextMenu
                               ?? throw new InvalidOperationException("The worktree context menu was not created.");
            MenuItem copyPath = ((IEnumerable<MenuItem>)menu.ItemsSource!)
                .Single(item => Equals(item.Header, TranslatedStrings.CopyFullPathMenu));
            copyPath.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            copiedPath.Should().Be(worktreePath);
            tree.SelectedItem = worktreeGroup;
            search.Text = "no matches";
            Dispatcher.UIThread.RunJobs();
            tree.SelectedItem.Should().BeNull();
            groups.Should().OnlyContain(group => !group.IsVisible);
            search.Text = "searchable-repo";
            Dispatcher.UIThread.RunJobs();
            control.SetRefs([branch], worktrees: [worktree]);
            groups = [.. (IEnumerable<TreeViewItem>)tree.ItemsSource!];
            groups[0].IsVisible.Should().BeFalse();
            groups[3].IsVisible.Should().BeTrue();
            search.Text = string.Empty;
            Dispatcher.UIThread.RunJobs();
            groups.Should().OnlyContain(group => group.IsVisible);

            branchGroup = groups[0];
            branchGroup.IsExpanded = false;
            search.Text = "alpha";
            Dispatcher.UIThread.RunJobs();
            search.Text = string.Empty;
            Dispatcher.UIThread.RunJobs();
            branchGroup.IsExpanded.Should().BeFalse();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void RepoObjectsTree_worktree_context_menu_should_raise_copy_path_request()
    {
        string worktreePath = Path.Combine(Path.GetTempPath(), "feature-worktree");
        GitWorktree worktree = new(worktreePath, GitWorktreeHeadType.Branch,
            new string('a', 40), "feature", false);
        RepoObjectsTree control = new();
        Window window = new() { Content = control };
        window.Show();
        control.SetRefs([], worktrees: [worktree]);
        string? requestedPath = null;
        control.CopyWorktreePathRequested += (_, path) => requestedPath = path;

        TreeView tree = control.FindControl<TreeView>("treeMain")
                        ?? throw new InvalidOperationException("The repository tree was not created.");
        TreeViewItem worktreesNode = ((IEnumerable<TreeViewItem>)tree.ItemsSource!)
            .Single(node => Equals(node.Header, $"{TranslatedStrings.Worktrees} (1)"));
        TreeViewItem worktreeNode = ((IEnumerable<TreeViewItem>)worktreesNode.ItemsSource!).Single();
        ContextMenu menu = worktreeNode.ContextMenu
                           ?? throw new InvalidOperationException("The worktree context menu was not created.");
        MenuItem copyPathItem = ((IEnumerable<MenuItem>)menu.ItemsSource!)
            .Single(item => Equals(item.Header, TranslatedStrings.CopyFullPathMenu));
        copyPathItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

        requestedPath.Should().Be(worktreePath);
        window.Close();
    }

    [AvaloniaFact]
    public void RepoObjectsTree_worktree_context_menu_should_raise_show_in_folder_request()
    {
        string worktreePath = Path.GetTempPath();
        GitWorktree worktree = new(worktreePath, GitWorktreeHeadType.Branch,
            new string('a', 40), "feature", false);
        RepoObjectsTree control = new();
        Window window = new() { Content = control };
        window.Show();
        control.SetRefs([], worktrees: [worktree]);
        string? requestedPath = null;
        control.ShowWorktreeInFolderRequested += (_, path) => requestedPath = path;

        TreeView tree = control.FindControl<TreeView>("treeMain")
                        ?? throw new InvalidOperationException("The repository tree was not created.");
        TreeViewItem worktreesNode = ((IEnumerable<TreeViewItem>)tree.ItemsSource!)
            .Single(node => Equals(node.Header, $"{TranslatedStrings.Worktrees} (1)"));
        TreeViewItem worktreeNode = ((IEnumerable<TreeViewItem>)worktreesNode.ItemsSource!).Single();
        ContextMenu menu = worktreeNode.ContextMenu
                           ?? throw new InvalidOperationException("The worktree context menu was not created.");
        MenuItem showInFolderItem = ((IEnumerable<MenuItem>)menu.ItemsSource!)
            .Single(item => Equals(item.Header, TranslatedStrings.ShowInFolderMenu));
        showInFolderItem.IsEnabled.Should().BeTrue();
        showInFolderItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

        requestedPath.Should().Be(worktreePath);
        window.Close();
    }

    [AvaloniaFact]
    public void RepoObjectsTree_worktree_context_menu_should_disable_show_in_folder_for_missing_path()
    {
        string worktreePath = Path.Combine(Path.GetTempPath(), $"missing-worktree-{Guid.NewGuid():N}");
        GitWorktree worktree = new(worktreePath, GitWorktreeHeadType.Branch,
            new string('a', 40), "feature", false);
        RepoObjectsTree control = new();
        control.SetRefs([], worktrees: [worktree]);

        TreeView tree = control.FindControl<TreeView>("treeMain")
                        ?? throw new InvalidOperationException("The repository tree was not created.");
        TreeViewItem worktreesNode = ((IEnumerable<TreeViewItem>)tree.ItemsSource!)
            .Single(node => Equals(node.Header, $"{TranslatedStrings.Worktrees} (1)"));
        TreeViewItem worktreeNode = ((IEnumerable<TreeViewItem>)worktreesNode.ItemsSource!).Single();
        ContextMenu menu = worktreeNode.ContextMenu
                           ?? throw new InvalidOperationException("The worktree context menu was not created.");
        MenuItem showInFolderItem = ((IEnumerable<MenuItem>)menu.ItemsSource!)
            .Single(item => Equals(item.Header, TranslatedStrings.ShowInFolderMenu));

        showInFolderItem.IsEnabled.Should().BeFalse();
    }

    [AvaloniaFact]
    public void RepoObjectsTree_worktree_context_menu_should_disable_open_for_current_deleted_or_missing_worktrees()
    {
        string currentPath = Path.GetTempPath();
        string missingPath = Path.Combine(currentPath, $"missing-worktree-{Guid.NewGuid():N}");
        GitWorktree current = new(currentPath, GitWorktreeHeadType.Branch, new string('a', 40), "main", false);
        string deletedPath = Directory.GetParent(currentPath)?.FullName
                             ?? throw new InvalidOperationException("The temporary directory has no parent.");
        GitWorktree deleted = new(deletedPath, GitWorktreeHeadType.Branch, new string('b', 40), "deleted", true);
        GitWorktree missing = new(missingPath, GitWorktreeHeadType.Branch, new string('c', 40), "missing", false);
        RepoObjectsTree control = new();
        control.SetRefs([], worktrees: [current, deleted, missing], currentWorkingDir: currentPath);
        TreeView tree = control.FindControl<TreeView>("treeMain")
                        ?? throw new InvalidOperationException("The repository tree was not created.");
        TreeViewItem group = ((IEnumerable<TreeViewItem>)tree.ItemsSource!)
            .Single(node => Equals(node.Header, $"{TranslatedStrings.Worktrees} (3)"));
        foreach (TreeViewItem node in (IEnumerable<TreeViewItem>)group.ItemsSource!)
        {
            ContextMenu menu = node.ContextMenu
                               ?? throw new InvalidOperationException("The worktree context menu was not created.");
            ((IEnumerable<MenuItem>)menu.ItemsSource!)
                .Single(item => Equals(item.Header, TranslatedStrings.SwitchWorktreeCaption))
                .IsEnabled.Should().BeFalse();
        }
    }

    [AvaloniaFact]
    public void RepoObjectsTree_worktree_context_menu_should_not_delete_the_main_worktree()
    {
        string mainPath = Path.GetTempPath();
        string currentPath = Directory.GetParent(mainPath)?.FullName
                             ?? throw new InvalidOperationException("The temporary directory has no parent.");
        GitWorktree main =
            new(mainPath, GitWorktreeHeadType.Branch, new string('a', 40), "main", false) { IsMain = true };
        RepoObjectsTree control = new();
        control.SetRefs([], worktrees: [main], currentWorkingDir: currentPath);
        TreeView tree = control.FindControl<TreeView>("treeMain")
                        ?? throw new InvalidOperationException("The repository tree was not created.");
        TreeViewItem group = ((IEnumerable<TreeViewItem>)tree.ItemsSource!)
            .Single(node => Equals(node.Header, $"{TranslatedStrings.Worktrees} (1)"));
        TreeViewItem node = ((IEnumerable<TreeViewItem>)group.ItemsSource!).Single();
        ContextMenu menu = node.ContextMenu
                           ?? throw new InvalidOperationException("The worktree context menu was not created.");
        ((IEnumerable<MenuItem>)menu.ItemsSource!)
            .Single(item => Equals(item.Header, TranslatedStrings.DeleteWorktreeMenu))
            .IsEnabled.Should().BeFalse();
    }

    [AvaloniaFact]
    public void RepoObjectsTree_worktree_should_open_on_double_click()
    {
        string worktreePath = Path.GetTempPath();
        GitWorktree worktree = new(worktreePath, GitWorktreeHeadType.Branch, new string('a', 40), "feature", false);
        RepoObjectsTree control = new();
        Window window = new() { Content = control, Width = 600, Height = 500 };
        try
        {
            control.SetRefs([], worktrees: [worktree]);
            string? requestedPath = null;
            control.OpenWorktreeRequested += (_, path) => requestedPath = path;
            window.Show();
            window.UpdateLayout();
            TreeView tree = control.FindControl<TreeView>("treeMain")
                            ?? throw new InvalidOperationException("The repository tree was not created.");
            TreeViewItem group = ((IEnumerable<TreeViewItem>)tree.ItemsSource!)
                .Single(node => Equals(node.Header, $"{TranslatedStrings.Worktrees} (1)"));
            TreeViewItem node = ((IEnumerable<TreeViewItem>)group.ItemsSource!).Single();
            Point position = node.TranslatePoint(new Point(node.Bounds.Width / 2, node.Bounds.Height / 2), window)
                             ?? throw new InvalidOperationException("The worktree node is not visible.");
            window.MouseDown(position, MouseButton.Left);
            window.MouseUp(position, MouseButton.Left);
            window.MouseDown(position, MouseButton.Left);
            window.MouseUp(position, MouseButton.Left);

            requestedPath.Should().Be(worktreePath);
        }
        finally
        {
            window.Close();
        }
    }

    private static void AddHotkeySettingsLoader(IGitUiCommands commands)
    {
        commands.GetService(typeof(IHotkeySettingsLoader)).Returns(new AvaloniaHotkeySettingsManager());
        IScriptsManager scriptsManager = Substitute.For<IScriptsManager>();
        scriptsManager.GetScripts().Returns([]);
        commands.GetService(typeof(IScriptsManager)).Returns(scriptsManager);
    }
}
