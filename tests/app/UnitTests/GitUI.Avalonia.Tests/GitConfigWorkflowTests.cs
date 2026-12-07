using System.ComponentModel.Design;
using System.Diagnostics;
using System.IO.Abstractions;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using GitCommands;
using GitCommands.Git;
using GitExtensions.Extensibility.Git;
using GitExtUtils;
using GitUI.CommandsDialogs;
using GitUI.UserControls;
using Microsoft.VisualStudio.Threading;

namespace GitUI.AvaloniaTests;

public sealed class GitConfigWorkflowTests
{
    public GitConfigWorkflowTests()
    {
        AvaloniaSynchronizationContext.InstallIfNeeded();
        ThreadHelper.JoinableTaskContext = new JoinableTaskContext();
    }

    [Fact]
    public void BuildGet_and_BuildSet_should_target_the_requested_level()
    {
        GitConfigWorkflow.BuildGet(GitConfigScope.Global, "user.name").ToString().Should()
            .Be("config --global --get user.name");
        GitConfigWorkflow.BuildSet(GitConfigScope.Local, "user.name", "A B").ToString().Should()
            .Be("config --local user.name \"A B\"");
        GitConfigWorkflow.BuildSet(GitConfigScope.Local, "user.name", "").ToString().Should()
            .Be("config --local --unset user.name");
    }

    [Fact]
    public void Write_should_store_read_and_remove_local_values_in_real_repository()
    {
        using RepositoryFixture repository = new();

        GitConfigWorkflow.Write(repository.Module, GitConfigScope.Local, "merge.tool", "meld").Should().BeNull();
        GitConfigWorkflow.Read(repository.Module, GitConfigScope.Local, "merge.tool").Should().Be("meld");

        GitConfigWorkflow.Write(repository.Module, GitConfigScope.Local, "merge.tool", "").Should().BeNull();
        GitConfigWorkflow.Read(repository.Module, GitConfigScope.Local, "merge.tool").Should().BeEmpty();
        GitConfigWorkflow.Write(repository.Module, GitConfigScope.Local, "merge.tool", "").Should().BeNull();
    }

    [AvaloniaFact]
    public void SettingsWindow_should_show_application_and_git_tabs_with_stored_values()
    {
        using RepositoryFixture repository = new();
        GitConfigWorkflow.Write(repository.Module, GitConfigScope.Local, "user.name", "Local Tester");

        SettingsWindow dialog = new(repository.Module);
        dialog.Show();
        StackPanel content = (StackPanel)dialog.Content!;
        TabControl tabs = content.Children.OfType<TabControl>().Single();
        ((IEnumerable<TabItem>)tabs.ItemsSource!).Should().HaveCount(5);

        ComboBox scope =
            ((StackPanel)((ScrollViewer)((IEnumerable<TabItem>)tabs.ItemsSource!).ElementAt(3).Content!).Content!)
            .Children
            .OfType<ComboBox>().First();
        scope.SelectedIndex = 1;
        StackPanel gitPage =
            (StackPanel)((ScrollViewer)((IEnumerable<TabItem>)tabs.ItemsSource!).ElementAt(3).Content!).Content!;
        gitPage.Children.OfType<TextBox>().First().Text.Should().Be("Local Tester");
        dialog.Close();
    }

    [AvaloniaFact]
    public async Task SettingsWindow_should_save_and_cancel_shared_workflow_preferences()
    {
        bool originalHistogram = AppSettings.UseHistogramDiffAlgorithm;
        bool originalExactRenames = AppSettings.FollowRenamesInFileHistoryExactOnly;
        bool originalUntracked = AppSettings.IncludeUntrackedFilesInAutoStash;
        using RepositoryFixture repository = new();
        Window owner = new();
        SettingsWindow? dialog = null;
        try
        {
            AppSettings.UseHistogramDiffAlgorithm = false;
            AppSettings.FollowRenamesInFileHistoryExactOnly = false;
            AppSettings.IncludeUntrackedFilesInAutoStash = false;
            owner.Show();
            dialog = new SettingsWindow(repository.Module);
            Task<bool> cancelled = dialog.ShowDialog<bool>(owner);
            StackPanel content = (StackPanel)dialog.Content!;
            TabItem[] pages = ((IEnumerable<TabItem>)((TabControl)content.Children[0]).ItemsSource!).ToArray();
            StackPanel appPage = (StackPanel)((ScrollViewer)pages[0].Content!).Content!;
            CheckBox[] options =
            [
                .. appPage.Children.OfType<CheckBox>().Where(box =>
                    box.Name is "chkHistogramDiff" or "chkExactHistoryRenames" or "chkAutoStashUntracked")
            ];
            options.Should().HaveCount(3);
            options.Should().OnlyContain(box => box.IsChecked == false);
            foreach (CheckBox option in options)
            {
                option.IsChecked = true;
            }

            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().Last()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            (await cancelled).Should().BeFalse();
            AppSettings.UseHistogramDiffAlgorithm.Should().BeFalse();
            AppSettings.FollowRenamesInFileHistoryExactOnly.Should().BeFalse();
            AppSettings.IncludeUntrackedFilesInAutoStash.Should().BeFalse();

            dialog = new SettingsWindow(repository.Module);
            Task<bool> saved = dialog.ShowDialog<bool>(owner);
            content = (StackPanel)dialog.Content!;
            pages = [.. (IEnumerable<TabItem>)((TabControl)content.Children[0]).ItemsSource!];
            appPage = (StackPanel)((ScrollViewer)pages[0].Content!).Content!;
            foreach (CheckBox option in appPage.Children.OfType<CheckBox>().Where(box =>
                         box.Name is "chkHistogramDiff" or "chkExactHistoryRenames" or "chkAutoStashUntracked"))
            {
                option.IsChecked = true;
            }

            StackPanel gitPage = (StackPanel)((ScrollViewer)pages[3].Content!).Content!;
            gitPage.Children.OfType<ComboBox>().First().SelectedIndex = 1;
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().First()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            (await saved).Should().BeTrue();
            AppSettings.UseHistogramDiffAlgorithm.Should().BeTrue();
            AppSettings.FollowRenamesInFileHistoryExactOnly.Should().BeTrue();
            AppSettings.IncludeUntrackedFilesInAutoStash.Should().BeTrue();
        }
        finally
        {
            dialog?.Close();
            owner.Close();
            AppSettings.UseHistogramDiffAlgorithm = originalHistogram;
            AppSettings.FollowRenamesInFileHistoryExactOnly = originalExactRenames;
            AppSettings.IncludeUntrackedFilesInAutoStash = originalUntracked;
        }
    }

    [AvaloniaFact]
    public async Task SettingsWindow_should_save_commit_preferences_and_apply_them_to_the_panel()
    {
        bool originalCompose = AppSettings.UseFormCommitMessage;
        bool originalSecondLine = AppSettings.EnsureCommitMessageSecondLineEmpty;
        bool originalPush = AppSettings.ShowCommitAndPush;
        string originalTemplates = AppSettings.CommitTemplates;
        using RepositoryFixture repository = new();
        Window owner = new();
        SettingsWindow? dialog = null;
        try
        {
            AppSettings.UseFormCommitMessage = true;
            AppSettings.EnsureCommitMessageSecondLineEmpty = false;
            AppSettings.ShowCommitAndPush = false;
            dialog = new SettingsWindow(repository.Module);
            WorkingTreePanel panel = new();
            TextBox message = panel.FindControl<TextBox>("txtCommitMessage")
                              ?? throw new InvalidOperationException("The commit message editor was not created.");
            Button push = panel.FindControl<Button>("btnCommitAndPush")
                          ?? throw new InvalidOperationException("The commit and push button was not created.");
            message.Text = "draft";
            owner.Show();
            Task<bool> result = dialog.ShowDialog<bool>(owner);
            StackPanel content = (StackPanel)dialog.Content!;
            TabControl tabs = (TabControl)content.Children[0];
            TabItem[] pages = ((IEnumerable<TabItem>)tabs.ItemsSource!).ToArray();
            StackPanel commitPage = (StackPanel)((ScrollViewer)pages[1].Content!).Content!;
            CheckBox[] options = commitPage.Children.OfType<CheckBox>().ToArray();
            options[0].IsChecked.Should().BeTrue();
            options[1].IsChecked.Should().BeFalse();
            options[2].IsChecked.Should().BeFalse();
            options[0].IsChecked = false;
            options[1].IsChecked = true;
            options[2].IsChecked = true;
            StackPanel gitPage = (StackPanel)((ScrollViewer)pages[3].Content!).Content!;
            gitPage.Children.OfType<ComboBox>().First().SelectedIndex = 1;
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().First()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            (await result).Should().BeTrue();
            AppSettings.UseFormCommitMessage.Should().BeFalse();
            AppSettings.EnsureCommitMessageSecondLineEmpty.Should().BeTrue();
            AppSettings.ShowCommitAndPush.Should().BeTrue();
            AppSettings.CommitTemplates.Should().Be(originalTemplates);
            panel.ApplyCommitSettings();
            message.IsEnabled.Should().BeFalse();
            message.Text.Should().Be("draft");
            push.IsVisible.Should().BeTrue();
        }
        finally
        {
            dialog?.Close();
            owner.Close();
            AppSettings.UseFormCommitMessage = originalCompose;
            AppSettings.EnsureCommitMessageSecondLineEmpty = originalSecondLine;
            AppSettings.ShowCommitAndPush = originalPush;
        }
    }

    [AvaloniaFact]
    public async Task SettingsWindow_should_save_commit_validation_rules_and_reject_empty_limits()
    {
        int originalFirst = AppSettings.CommitValidationMaxCntCharsFirstLine;
        int originalLine = AppSettings.CommitValidationMaxCntCharsPerLine;
        bool originalEmpty = AppSettings.CommitValidationSecondLineMustBeEmpty;
        string originalRegex = AppSettings.CommitValidationRegEx;
        using RepositoryFixture repository = new();
        Window owner = new();
        SettingsWindow? dialog = null;
        try
        {
            AppSettings.CommitValidationMaxCntCharsFirstLine = 0;
            AppSettings.CommitValidationMaxCntCharsPerLine = 0;
            AppSettings.CommitValidationSecondLineMustBeEmpty = false;
            AppSettings.CommitValidationRegEx = string.Empty;
            owner.Show();
            dialog = new SettingsWindow(repository.Module);
            Task<bool> result = dialog.ShowDialog<bool>(owner);
            StackPanel content = (StackPanel)dialog.Content!;
            TabControl tabs = (TabControl)content.Children[0];
            TabItem[] pages = ((IEnumerable<TabItem>)tabs.ItemsSource!).ToArray();
            StackPanel commitPage = (StackPanel)((ScrollViewer)pages[1].Content!).Content!;
            StackPanel validation = (StackPanel)commitPage.Children.OfType<Expander>().Single().Content!;
            NumericUpDown[] limits = [.. validation.Children.OfType<NumericUpDown>()];
            CheckBox requireEmpty = validation.Children.OfType<CheckBox>().Single();
            TextBox validationRegex = validation.Children.OfType<TextBox>().Single();
            limits[0].Value.Should().Be(0);
            limits[1].Value.Should().Be(0);
            requireEmpty.IsChecked.Should().BeFalse();
            limits[0].Value = null;
            limits[1].Value = 7;
            requireEmpty.IsChecked = true;
            StackPanel gitPage = (StackPanel)((ScrollViewer)pages[3].Content!).Content!;
            gitPage.Children.OfType<ComboBox>().First().SelectedIndex = 1;
            gitPage.Children.OfType<TextBox>().First().Text = "not saved";
            Button save = content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().First();
            save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            content.Children.OfType<TextBlock>().Single().Text.Should()
                .Be(TranslatedStrings.SettingsCommitInvalidLineLimit);
            GitConfigWorkflow.Read(repository.Module, GitConfigScope.Local, "user.name").Should().BeEmpty();
            AppSettings.CommitValidationMaxCntCharsPerLine.Should().Be(0);

            limits[0].Value = 5;
            validationRegex.Text = "[";
            save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            content.Children.OfType<TextBlock>().Single().Text.Should()
                .StartWith("Invalid commit message regular expression:");
            GitConfigWorkflow.Read(repository.Module, GitConfigScope.Local, "user.name").Should().BeEmpty();
            AppSettings.CommitValidationRegEx.Should().BeEmpty();
            validationRegex.Text = "^ABC";
            save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            (await result).Should().BeTrue();
            AppSettings.CommitValidationMaxCntCharsFirstLine.Should().Be(5);
            AppSettings.CommitValidationMaxCntCharsPerLine.Should().Be(7);
            AppSettings.CommitValidationSecondLineMustBeEmpty.Should().BeTrue();
            AppSettings.CommitValidationRegEx.Should().Be("^ABC");
            IReadOnlyList<string> warnings = CommitWorkflow.GetMessageValidationWarnings("123456\nlong body\nlast");
            warnings.Should().Contain(TranslatedStrings.CommitMsgFirstLineInvalid);
            warnings.Should().Contain(TranslatedStrings.CommitMsgSecondLineNotEmpty);
            warnings.Should().Contain(TranslatedStrings.CommitMsgRegExNotMatched);
            warnings.Should().ContainSingle(warning => warning.Contains("long body"));
            AppSettings.CommitValidationRegEx = "^(a+)+$";
            Action validateSlowRegex = () => CommitWorkflow.GetMessageValidationWarnings(new string('a', 10000) + "!");
            validateSlowRegex.Should().Throw<RegexMatchTimeoutException>();
            AppSettings.CommitValidationRegEx = "^ABC";

            dialog = new SettingsWindow(repository.Module);
            Task<bool> cancelled = dialog.ShowDialog<bool>(owner);
            content = (StackPanel)dialog.Content!;
            tabs = (TabControl)content.Children[0];
            pages = [.. (IEnumerable<TabItem>)tabs.ItemsSource!];
            commitPage = (StackPanel)((ScrollViewer)pages[1].Content!).Content!;
            validation = (StackPanel)commitPage.Children.OfType<Expander>().Single().Content!;
            validation.Children.OfType<NumericUpDown>().First().Value = 0;
            validation.Children.OfType<CheckBox>().Single().IsChecked = false;
            validation.Children.OfType<TextBox>().Single().Text = string.Empty;
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().Last()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            (await cancelled).Should().BeFalse();
            AppSettings.CommitValidationMaxCntCharsFirstLine.Should().Be(5);
            AppSettings.CommitValidationSecondLineMustBeEmpty.Should().BeTrue();
            AppSettings.CommitValidationRegEx.Should().Be("^ABC");
        }
        finally
        {
            dialog?.Close();
            owner.Close();
            AppSettings.CommitValidationMaxCntCharsFirstLine = originalFirst;
            AppSettings.CommitValidationMaxCntCharsPerLine = originalLine;
            AppSettings.CommitValidationSecondLineMustBeEmpty = originalEmpty;
            AppSettings.CommitValidationRegEx = originalRegex;
        }
    }

    [AvaloniaFact]
    public async Task SettingsWindow_should_edit_saved_templates_only_after_save()
    {
        string originalTemplates = AppSettings.CommitTemplates;
        using RepositoryFixture repository = new();
        Window owner = new();
        SettingsWindow? dialog = null;
        try
        {
            CommitTemplateItem.SaveToSettings(
            [
                .. Enumerable.Range(1, 11)
                    .Select(i => new CommitTemplateItem($"template {i}", $"text {i}", null, false))
            ]);
            owner.Show();
            dialog = new SettingsWindow(repository.Module);
            Task<bool> result = dialog.ShowDialog<bool>(owner);
            StackPanel content = (StackPanel)dialog.Content!;
            TabControl tabs = (TabControl)content.Children[0];
            TabItem[] pages = ((IEnumerable<TabItem>)tabs.ItemsSource!).ToArray();
            StackPanel editor = ((StackPanel)((ScrollViewer)pages[1].Content!).Content!).Children.OfType<StackPanel>()
                .Single();
            ComboBox selector = editor.Children.OfType<ComboBox>().Single();
            TextBox[] fields = editor.Children.OfType<TextBox>().ToArray();
            CheckBox regex = editor.Children.OfType<CheckBox>().Single();
            fields[0].Text = "cancelled";
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().Last()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            (await result).Should().BeFalse();
            (CommitTemplateItem.LoadFromSettings() ??
             throw new InvalidOperationException("Templates were not loaded."))[0]
                .Name.Should().Be("template 1");

            dialog = new SettingsWindow(repository.Module);
            result = dialog.ShowDialog<bool>(owner);
            content = (StackPanel)dialog.Content!;
            tabs = (TabControl)content.Children[0];
            pages = [.. (IEnumerable<TabItem>)tabs.ItemsSource!];
            editor = ((StackPanel)((ScrollViewer)pages[1].Content!).Content!).Children.OfType<StackPanel>().Single();
            selector = editor.Children.OfType<ComboBox>().Single();
            fields = [.. editor.Children.OfType<TextBox>()];
            regex = editor.Children.OfType<CheckBox>().Single();
            fields[0].Text = "renamed";
            fields[1].Text = "branch {{(.*)}}";
            regex.IsChecked = true;
            selector.SelectedIndex.Should().Be(0);
            selector.SelectedIndex = 1;
            fields[0].Text = string.Empty;
            selector.SelectedIndex = 0;
            fields[0].Text.Should().Be("renamed");
            fields[1].Text.Should().Be("branch {{(.*)}}");
            regex.IsChecked.Should().BeTrue();
            (CommitTemplateItem.LoadFromSettings() ??
             throw new InvalidOperationException("Templates were not loaded."))[0]
                .Name.Should().Be("template 1");
            StackPanel gitPage = (StackPanel)((ScrollViewer)pages[3].Content!).Content!;
            gitPage.Children.OfType<ComboBox>().First().SelectedIndex = 1;
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().First()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            (await result).Should().BeTrue();
            CommitTemplateItem[] saved = CommitTemplateItem.LoadFromSettings()
                                         ?? throw new InvalidOperationException("Templates were not saved.");
            saved.Should().HaveCount(11);
            saved[0].Name.Should().Be("renamed");
            saved[0].Text.Should().Be("branch {{(.*)}}");
            saved[0].IsRegex.Should().BeTrue();
            saved[1].Name.Should().BeEmpty();
            saved[10].Name.Should().Be("template 11");
        }
        finally
        {
            dialog?.Close();
            owner.Close();
            AppSettings.CommitTemplates = originalTemplates;
        }
    }

    [AvaloniaFact]
    public async Task SettingsWindow_should_not_apply_commit_preferences_when_git_save_fails()
    {
        bool originalCompose = AppSettings.UseFormCommitMessage;
        bool originalConfirmAmend = AppSettings.DontConfirmAmend.Value;
        bool originalBlameWhitespace = AppSettings.IgnoreWhitespaceOnBlame;
        bool originalHistogram = AppSettings.UseHistogramDiffAlgorithm;
        string originalTemplates = AppSettings.CommitTemplates;
        using RepositoryFixture repository = new();
        SettingsWindow dialog = new(repository.Module);
        try
        {
            dialog.Show();
            StackPanel content = (StackPanel)dialog.Content!;
            TabControl tabs = (TabControl)content.Children[0];
            TabItem[] pages = ((IEnumerable<TabItem>)tabs.ItemsSource!).ToArray();
            StackPanel appPage = (StackPanel)((ScrollViewer)pages[0].Content!).Content!;
            appPage.Children.OfType<CheckBox>().Single(box => box.Name == "chkHistogramDiff").IsChecked =
                !originalHistogram;
            StackPanel commitPage = (StackPanel)((ScrollViewer)pages[1].Content!).Content!;
            commitPage.Children.OfType<CheckBox>().First().IsChecked = !originalCompose;
            commitPage.Children.OfType<StackPanel>().Single().Children.OfType<TextBox>().First().Text = "unsaved";
            StackPanel confirmationPage = (StackPanel)pages[2].Content!;
            confirmationPage.Children.OfType<CheckBox>().First().IsChecked = originalConfirmAmend;
            StackPanel blamePage = (StackPanel)pages[4].Content!;
            blamePage.Children.OfType<CheckBox>().First().IsChecked = !originalBlameWhitespace;
            StackPanel gitPage = (StackPanel)((ScrollViewer)pages[3].Content!).Content!;
            gitPage.Children.OfType<ComboBox>().First().SelectedIndex = 1;
            gitPage.Children.OfType<TextBox>().First().Text = "Local Tester";
            File.WriteAllText(Path.Combine(repository.DirectoryPath, ".git", "config.lock"), string.Empty);
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().First()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            TextBlock status = content.Children.OfType<TextBlock>().Single();
            using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(10));
            while (string.IsNullOrEmpty(status.Text))
            {
                await Task.Delay(20, timeout.Token);
            }

            AppSettings.UseFormCommitMessage.Should().Be(originalCompose);
            AppSettings.DontConfirmAmend.Value.Should().Be(originalConfirmAmend);
            AppSettings.IgnoreWhitespaceOnBlame.Should().Be(originalBlameWhitespace);
            AppSettings.UseHistogramDiffAlgorithm.Should().Be(originalHistogram);
            AppSettings.CommitTemplates.Should().Be(originalTemplates);
        }
        finally
        {
            dialog.Close();
            AppSettings.UseFormCommitMessage = originalCompose;
            AppSettings.DontConfirmAmend.Value = originalConfirmAmend;
            AppSettings.CommitTemplates = originalTemplates;
        }
    }

    [AvaloniaFact]
    public async Task SettingsWindow_should_save_and_cancel_confirmation_preferences()
    {
        bool originalAmend = AppSettings.DontConfirmAmend.Value;
        bool originalUndo = AppSettings.DontConfirmUndoLastCommit.Value;
        bool originalDetached = AppSettings.DontConfirmCommitIfNoBranch;
        bool originalStash = AppSettings.DontConfirmStashDrop;
        bool originalWorktree = AppSettings.DontConfirmSwitchWorktree.Value;
        using RepositoryFixture repository = new();
        Window owner = new();
        SettingsWindow? dialog = null;
        try
        {
            AppSettings.DontConfirmAmend.Value = false;
            AppSettings.DontConfirmUndoLastCommit.Value = true;
            AppSettings.DontConfirmCommitIfNoBranch = false;
            AppSettings.DontConfirmStashDrop = true;
            AppSettings.DontConfirmSwitchWorktree.Value = false;
            owner.Show();
            dialog = new SettingsWindow(repository.Module);
            Task<bool> result = dialog.ShowDialog<bool>(owner);
            StackPanel content = (StackPanel)dialog.Content!;
            TabControl tabs = (TabControl)content.Children[0];
            TabItem[] pages = ((IEnumerable<TabItem>)tabs.ItemsSource!).ToArray();
            StackPanel confirmationPage = (StackPanel)pages[2].Content!;
            CheckBox[] options = confirmationPage.Children.OfType<CheckBox>().ToArray();
            options.Select(option => option.IsChecked).Should().Equal(true, false, true, false, true);
            options[0].IsChecked = false;
            options[1].IsChecked = true;
            options[2].IsChecked = false;
            options[3].IsChecked = true;
            options[4].IsChecked = false;
            StackPanel gitPage = (StackPanel)((ScrollViewer)pages[3].Content!).Content!;
            gitPage.Children.OfType<ComboBox>().First().SelectedIndex = 1;
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().First()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            (await result).Should().BeTrue();
            AppSettings.DontConfirmAmend.Value.Should().BeTrue();
            AppSettings.DontConfirmUndoLastCommit.Value.Should().BeFalse();
            AppSettings.DontConfirmCommitIfNoBranch.Should().BeTrue();
            AppSettings.DontConfirmStashDrop.Should().BeFalse();
            AppSettings.DontConfirmSwitchWorktree.Value.Should().BeTrue();

            dialog = new SettingsWindow(repository.Module);
            result = dialog.ShowDialog<bool>(owner);
            content = (StackPanel)dialog.Content!;
            tabs = (TabControl)content.Children[0];
            pages = [.. (IEnumerable<TabItem>)tabs.ItemsSource!];
            confirmationPage = (StackPanel)pages[2].Content!;
            options = [.. confirmationPage.Children.OfType<CheckBox>()];
            options.Select(option => option.IsChecked).Should().Equal(false, true, false, true, false);
            foreach (CheckBox option in options)
            {
                option.IsChecked = option.IsChecked != true;
            }

            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().Last()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            (await result).Should().BeFalse();
            AppSettings.DontConfirmAmend.Value.Should().BeTrue();
            AppSettings.DontConfirmUndoLastCommit.Value.Should().BeFalse();
            AppSettings.DontConfirmCommitIfNoBranch.Should().BeTrue();
            AppSettings.DontConfirmStashDrop.Should().BeFalse();
            AppSettings.DontConfirmSwitchWorktree.Value.Should().BeTrue();
        }
        finally
        {
            dialog?.Close();
            owner.Close();
            AppSettings.DontConfirmAmend.Value = originalAmend;
            AppSettings.DontConfirmUndoLastCommit.Value = originalUndo;
            AppSettings.DontConfirmCommitIfNoBranch = originalDetached;
            AppSettings.DontConfirmStashDrop = originalStash;
            AppSettings.DontConfirmSwitchWorktree.Value = originalWorktree;
        }
    }

    [AvaloniaFact]
    public async Task SettingsWindow_should_save_blame_preferences_only_on_confirmation()
    {
        bool originalWhitespace = AppSettings.IgnoreWhitespaceOnBlame;
        bool originalInFile = AppSettings.DetectCopyInFileOnBlame;
        bool originalInAll = AppSettings.DetectCopyInAllOnBlame;
        using RepositoryFixture repository = new();
        Window owner = new();
        SettingsWindow? dialog = null;
        try
        {
            AppSettings.IgnoreWhitespaceOnBlame = false;
            AppSettings.DetectCopyInFileOnBlame = false;
            AppSettings.DetectCopyInAllOnBlame = true;
            GitConfigWorkflow.Write(repository.Module, GitConfigScope.Local, "user.name", "Test User").Should()
                .BeNull();
            GitConfigWorkflow.Write(repository.Module, GitConfigScope.Local, "user.email", "test@example.invalid")
                .Should().BeNull();
            string path = Path.Combine(repository.DirectoryPath, "blame.txt");
            File.WriteAllText(path, "alpha beta\n");
            repository.Module.GitExecutable.Execute(new GitArgumentBuilder("add") { "blame.txt" }).ThrowIfErrorExit();
            repository.Module.GitExecutable.Execute(new GitArgumentBuilder("-c")
            {
                "commit.gpgsign=false",
                "commit",
                "-q",
                "-m",
                "original"
            }).ThrowIfErrorExit();
            ObjectId initial = repository.Module.GetCurrentCheckout();
            File.WriteAllText(path, "alpha    beta\n");
            repository.Module.GitExecutable.Execute(new GitArgumentBuilder("add") { "blame.txt" }).ThrowIfErrorExit();
            repository.Module.GitExecutable.Execute(new GitArgumentBuilder("-c")
            {
                "commit.gpgsign=false",
                "commit",
                "-q",
                "-m",
                "whitespace"
            }).ThrowIfErrorExit();
            ObjectId changed = repository.Module.GetCurrentCheckout();
            repository.Module.Blame("blame.txt", changed.ToString(), repository.Module.FilesEncoding, null,
                TestContext.Current.CancellationToken).Lines.Single().Commit.ObjectId.Should().Be(changed);
            owner.Show();
            dialog = new SettingsWindow(repository.Module);
            Task<bool> result = dialog.ShowDialog<bool>(owner);
            StackPanel content = (StackPanel)dialog.Content!;
            TabItem[] pages = ((IEnumerable<TabItem>)((TabControl)content.Children[0]).ItemsSource!).ToArray();
            CheckBox[] options = ((StackPanel)pages[4].Content!).Children.OfType<CheckBox>().ToArray();
            options.Select(option => option.IsChecked).Should().Equal(false, false, true);
            ToolTip.GetTip(options[1]).Should().Be(TranslatedStrings.BlameCopyWarning);
            ToolTip.GetTip(options[2]).Should().Be(TranslatedStrings.BlameCopyWarning);
            options[0].IsChecked = true;
            options[1].IsChecked = true;
            options[2].IsChecked = false;
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().Last()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            (await result).Should().BeFalse();
            AppSettings.IgnoreWhitespaceOnBlame.Should().BeFalse();
            AppSettings.DetectCopyInFileOnBlame.Should().BeFalse();
            AppSettings.DetectCopyInAllOnBlame.Should().BeTrue();

            dialog = new SettingsWindow(repository.Module);
            result = dialog.ShowDialog<bool>(owner);
            content = (StackPanel)dialog.Content!;
            pages = [.. (IEnumerable<TabItem>)((TabControl)content.Children[0]).ItemsSource!];
            options = [.. ((StackPanel)pages[4].Content!).Children.OfType<CheckBox>()];
            options.Select(option => option.IsChecked).Should().Equal(false, false, true);
            options[0].IsChecked = true;
            options[1].IsChecked = true;
            options[2].IsChecked = false;
            ((StackPanel)((ScrollViewer)pages[3].Content!).Content!).Children.OfType<ComboBox>().First().SelectedIndex =
                1;
            content.Children.OfType<StackPanel>().Last().Children.OfType<Button>().First()
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            (await result).Should().BeTrue();
            AppSettings.IgnoreWhitespaceOnBlame.Should().BeTrue();
            AppSettings.DetectCopyInFileOnBlame.Should().BeTrue();
            AppSettings.DetectCopyInAllOnBlame.Should().BeFalse();
            repository.Module.Blame("blame.txt", changed.ToString(), repository.Module.FilesEncoding, null,
                TestContext.Current.CancellationToken).Lines.Single().Commit.ObjectId.Should().Be(initial);

            dialog = new SettingsWindow(repository.Module);
            content = (StackPanel)dialog.Content!;
            pages = [.. (IEnumerable<TabItem>)((TabControl)content.Children[0]).ItemsSource!];
            options = [.. ((StackPanel)pages[4].Content!).Children.OfType<CheckBox>()];
            options.Select(option => option.IsChecked).Should().Equal(true, true, false);
        }
        finally
        {
            dialog?.Close();
            owner.Close();
            AppSettings.IgnoreWhitespaceOnBlame = originalWhitespace;
            AppSettings.DetectCopyInFileOnBlame = originalInFile;
            AppSettings.DetectCopyInAllOnBlame = originalInAll;
        }
    }

    [AvaloniaFact]
    public async Task PullOptionsWindow_and_PushOptionsWindow_should_return_chosen_options()
    {
        Window owner = new();
        owner.Show();

        PullOptionsWindow pull = new(["origin", "fork"], "fork", true);
        Task<PullOptions?> pullResult = pull.ShowDialog<PullOptions?>(owner);
        StackPanel pullContent = (StackPanel)pull.Content!;
        pullContent.Children.OfType<RadioButton>().Last().IsChecked = true;
        pullContent.Children.OfType<StackPanel>().Single().Children.OfType<Button>().First()
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        PullOptions? pullOptions = await pullResult;
        pullOptions.Should().NotBeNull();
        pullOptions!.Remote.Should().Be("fork");
        pullOptions.Mode.Should().Be(PullMode.FetchOnly);
        pullOptions.AutoStash.Should().BeFalse();

        PushOptionsWindow push = new(["origin"], "origin", "main", true);
        Task<PushOptions?> pushResult = push.ShowDialog<PushOptions?>(owner);
        StackPanel pushContent = (StackPanel)push.Content!;
        pushContent.Children.OfType<StackPanel>().Single().Children.OfType<Button>().First()
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        PushOptions? pushOptions = await pushResult;
        pushOptions.Should().NotBeNull();
        pushOptions!.Scope.Should().Be(PushScope.CurrentBranch);
        pushOptions.TrackUpstream.Should().BeTrue();
    }

    private sealed class RepositoryFixture : IDisposable
    {
        private readonly ServiceContainer _services = new();

        public RepositoryFixture()
        {
            Directory.CreateDirectory(DirectoryPath);
            GitExtUtils.ServiceContainerRegistry.RegisterServices(_services);
            FileSystem fileSystem = new();
            _services.AddService<IFileSystem>(fileSystem);
            _services.AddService<IGitDirectoryResolver>(new GitDirectoryResolver(fileSystem));
            GitCommands.ServiceContainerRegistry.RegisterServices(_services);
            ServiceContainerRegistry.RegisterServices(_services);
            using Process process =
                Process.Start(new ProcessStartInfo("git", "init -q -b main") { WorkingDirectory = DirectoryPath })!;
            process.WaitForExit();
            Module = new GitModule(_services.GetRequiredService<IGitExecutorProvider>(), DirectoryPath);
        }

        public GitModule Module { get; }
        public string DirectoryPath { get; } = Path.Combine(Path.GetTempPath(), $"ge-config-{Guid.NewGuid():N}");

        public void Dispose()
        {
            _services.Dispose();
            foreach (string file in Directory.EnumerateFiles(DirectoryPath, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(DirectoryPath, true);
        }
    }
}
