using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using GitExtensions.Extensibility.Git;
using GitUI.CommandsDialogs;
using NSubstitute;

namespace GitUI.AvaloniaTests;

public sealed class RebaseWorkflowTests
{
    private const string _gitSequenceEditor = "GIT_SEQUENCE_EDITOR";
    private const string _noOpSequenceEditor = ":";

    [Fact]
    public void Validate_should_reject_detached_head_and_empty_target()
    {
        IGitModule module = Substitute.For<IGitModule>();
        module.GetSelectedBranch(true).Returns(string.Empty);

        RebaseWorkflow.Validate(module, "main").Should().Be(TranslatedStrings.RebaseDetachedHeadError);

        module.GetSelectedBranch(true).Returns("feature");
        RebaseWorkflow.Validate(module, null).Should().Be(TranslatedStrings.RebaseTargetRequired);
    }

    [Fact]
    public void Validate_should_reject_current_branch_and_running_operations()
    {
        IGitModule module = Substitute.For<IGitModule>();
        module.GetSelectedBranch(true).Returns("feature");

        RebaseWorkflow.Validate(module, "feature").Should().Be(TranslatedStrings.RebaseSameBranchError);

        module.InTheMiddleOfRebase().Returns(true);
        RebaseWorkflow.Validate(module, "main").Should().Be(TranslatedStrings.RebaseOperationInProgressError);
    }

    [Fact]
    public void BuildRebase_should_set_target_and_optional_auto_stash()
    {
        RebaseWorkflow.BuildRebase(" main ", false).ToString()
            .Should().Contain("rebase").And.Contain("\"main\"").And.NotContain("--autostash");
        RebaseWorkflow.BuildRebase("main", true).ToString()
            .Should().Contain("--autostash").And.Contain("\"main\"");
    }

    [Fact]
    public void BuildRebase_should_support_interactive_range_and_autosquash()
    {
        RebaseWorkflow.BuildRebase(new RebaseConfiguration(
                "main",
                true,
                true,
                true,
                "base")).ToString()
            .Should().Contain("-i").And.Contain("--autosquash").And.Contain("--autostash")
            .And.Contain("--onto main \"base\" \"HEAD\"");
    }

    [Fact]
    public void BuildRebase_should_map_merge_and_date_options_and_reject_incompatible_combinations()
    {
        RebaseConfiguration configuration = new("main", false, false, false, null);
        RebaseWorkflow.BuildRebase(configuration with { PreserveMerges = true }).ToString()
            .Should().Contain("--rebase-merges");
        RebaseWorkflow.BuildRebase(configuration with { PreserveMerges = true, SupportRebaseMerges = false }).ToString()
            .Should().Contain("--preserve-merges");
        RebaseWorkflow.BuildRebase(configuration with { IgnoreDate = true }).ToString().Should()
            .Contain("--ignore-date");
        RebaseWorkflow.BuildRebase(configuration with { CommitterDateIsAuthorDate = true }).ToString()
            .Should().Contain("--committer-date-is-author-date");

        Action conflictingDates = () => RebaseWorkflow.BuildRebase(
            configuration with { IgnoreDate = true, CommitterDateIsAuthorDate = true });
        Action interactiveDates = () => RebaseWorkflow.BuildRebase(
            configuration with { Interactive = true, IgnoreDate = true });
        Action interactiveMerges = () => RebaseWorkflow.BuildRebase(
            configuration with { Interactive = true, PreserveMerges = true });
        Action mergesDates = () => RebaseWorkflow.BuildRebase(
            configuration with { PreserveMerges = true, CommitterDateIsAuthorDate = true });
        conflictingDates.Should().Throw<ArgumentException>();
        interactiveDates.Should().Throw<ArgumentException>();
        interactiveMerges.Should().Throw<ArgumentException>();
        mergesDates.Should().Throw<ArgumentException>();
    }

    [AvaloniaFact]
    public async Task RebaseOptionsWindow_should_prevent_conflicting_options_and_return_selection()
    {
        Window owner = new();
        owner.Show();
        RebaseOptionsWindow dialog = new("main", false, false);
        try
        {
            Task<RebaseConfiguration?> result = dialog.ShowDialog<RebaseConfiguration?>(owner);
            Visual[] controls = dialog.GetVisualDescendants().ToArray();
            CheckBox interactive = controls.OfType<CheckBox>().Single(control => control.Name == "chkInteractive");
            CheckBox merges = controls.OfType<CheckBox>().Single(control => control.Name == "chkPreserveMerges");
            CheckBox ignoreDate = controls.OfType<CheckBox>().Single(control => control.Name == "chkIgnoreDate");
            CheckBox committerDate = controls.OfType<CheckBox>().Single(control => control.Name == "chkCommitterDate");
            Button rebase = controls.OfType<Button>()
                .Single(control => Equals(control.Content, TranslatedStrings.RebaseExecute));

            interactive.IsChecked = true;
            merges.IsEnabled.Should().BeFalse();
            ignoreDate.IsEnabled.Should().BeFalse();
            committerDate.IsEnabled.Should().BeFalse();
            interactive.IsChecked = false;
            merges.IsChecked = true;
            interactive.IsEnabled.Should().BeFalse();
            ignoreDate.IsEnabled.Should().BeFalse();
            merges.IsChecked = false;
            ignoreDate.IsChecked = true;
            interactive.IsEnabled.Should().BeFalse();
            merges.IsEnabled.Should().BeFalse();
            committerDate.IsEnabled.Should().BeFalse();
            ignoreDate.IsChecked = false;
            committerDate.IsChecked = true;
            ignoreDate.IsEnabled.Should().BeFalse();
            rebase.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            RebaseConfiguration selected = await result
                                           ?? throw new InvalidOperationException("Rebase options were not returned.");
            selected.CommitterDateIsAuthorDate.Should().BeTrue();
            selected.IgnoreDate.Should().BeFalse();
            selected.Interactive.Should().BeFalse();
            RebaseWorkflow.BuildRebase(selected).ToString().Should().Contain("--committer-date-is-author-date");
        }
        finally
        {
            dialog.Close();
            owner.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("chkIgnoreDate", true, "--ignore-date")]
    [InlineData("chkPreserveMerges", true, "--rebase-merges")]
    [InlineData("chkPreserveMerges", false, "--preserve-merges")]
    public async Task RebaseOptionsWindow_should_pass_selected_option_to_command(
        string optionName, bool supportsRebaseMerges, string expectedOption)
    {
        Window owner = new();
        owner.Show();
        RebaseOptionsWindow dialog = new("main", false, false, supportsRebaseMerges);
        try
        {
            Task<RebaseConfiguration?> result = dialog.ShowDialog<RebaseConfiguration?>(owner);
            Visual[] controls = dialog.GetVisualDescendants().ToArray();
            controls.OfType<CheckBox>().Single(control => control.Name == optionName).IsChecked = true;
            controls.OfType<Button>().Single(control => Equals(control.Content, TranslatedStrings.RebaseExecute))
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            RebaseConfiguration selected = await result
                                           ?? throw new InvalidOperationException("Rebase options were not returned.");
            RebaseWorkflow.BuildRebase(selected).ToString().Should().Contain(expectedOption);
        }
        finally
        {
            dialog.Close();
            owner.Close();
        }
    }

    [Fact]
    public void BuildRebase_should_preserve_merge_topology_with_real_git()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"ge-rebase-merges-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            Git(directory, "init -q -b main");
            Git(directory, "config user.name t");
            Git(directory, "config user.email t@example.com");
            Git(directory, "commit -q --allow-empty -m base");
            Git(directory, "branch feature");
            Git(directory, "checkout -q feature");
            Git(directory, "checkout -q -b side");
            Git(directory, "commit -q --allow-empty -m side");
            Git(directory, "checkout -q feature");
            Git(directory, "commit -q --allow-empty -m feature");
            Git(directory, "merge -q --no-ff side -m merge-side");
            Git(directory, "checkout -q main");
            Git(directory, "commit -q --allow-empty -m target");
            Git(directory, "checkout -q feature");

            RebaseConfiguration configuration = new("main", false, false, false, null, true);
            Git(directory, RebaseWorkflow.BuildRebase(configuration).ToString());

            Git(directory, "merge-base --is-ancestor main HEAD");
            Git(directory, "rev-list --count --merges main..HEAD").Should().Be("1");
            Git(directory, "log --format=%s main..HEAD").Should().Contain("side").And.Contain("feature");
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void BuildRebase_should_apply_date_options_with_real_git(bool ignoreDate)
    {
        string directory = Path.Combine(Path.GetTempPath(), $"ge-rebase-date-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            Git(directory, "init -q -b main");
            Git(directory, "config user.name t");
            Git(directory, "config user.email t@example.com");
            Git(directory, "commit -q --allow-empty -m base");
            Git(directory, "branch feature");
            Git(directory, "commit -q --allow-empty -m target");
            Git(directory, "checkout -q feature");
            Dictionary<string, string> originalDates = new()
            {
                ["GIT_AUTHOR_DATE"] = "2001-02-03T04:05:06+00:00",
                ["GIT_COMMITTER_DATE"] = "2002-03-04T05:06:07+00:00"
            };
            Git(directory, "commit -q --allow-empty -m feature", environmentVariables: originalDates);
            string originalAuthorDate = Git(directory, "show -s --format=%at HEAD");
            RebaseConfiguration configuration = new("main", false, false, false, null,
                IgnoreDate: ignoreDate, CommitterDateIsAuthorDate: !ignoreDate);

            Git(directory, RebaseWorkflow.BuildRebase(configuration).ToString());

            string authorDate = Git(directory, "show -s --format=%at HEAD");
            string committerDate = Git(directory, "show -s --format=%ct HEAD");
            if (ignoreDate)
            {
                authorDate.Should().NotBe(originalAuthorDate);
            }
            else
            {
                authorDate.Should().Be(originalAuthorDate);
                committerDate.Should().Be(originalAuthorDate);
            }
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public void BuildRebase_should_rebase_range_commits_onto_the_selected_branch()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"ge-rebase-range-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            Git(directory, "init -q -b main");
            Git(directory, "config user.name t");
            Git(directory, "config user.email t@example.com");
            File.WriteAllText(Path.Combine(directory, "base.txt"), "base\n");
            Git(directory, "add base.txt");
            Git(directory, "commit -q -m base");
            Git(directory, "branch upstream");
            Git(directory, "branch feature");
            Git(directory, "checkout -q feature");
            File.WriteAllText(Path.Combine(directory, "feature-one.txt"), "one\n");
            Git(directory, "add feature-one.txt");
            Git(directory, "commit -q -m feature-one");
            File.WriteAllText(Path.Combine(directory, "feature-two.txt"), "two\n");
            Git(directory, "add feature-two.txt");
            Git(directory, "commit -q -m feature-two");
            Git(directory, "checkout -q main");
            File.WriteAllText(Path.Combine(directory, "target.txt"), "target\n");
            Git(directory, "add target.txt");
            Git(directory, "commit -q -m target");
            Git(directory, "checkout -q feature");

            Dictionary<string, string> editorEnvironment = new() { [_gitSequenceEditor] = _noOpSequenceEditor };
            Git(directory, RebaseWorkflow.BuildRebase(new RebaseConfiguration(
                "main",
                false,
                true,
                false,
                "upstream")).ToString(), environmentVariables: editorEnvironment);

            Git(directory, "merge-base --is-ancestor main HEAD");
            Git(directory, "log --format=%s main..HEAD").Should().Contain("feature-one").And.Contain("feature-two");
            Git(directory, "status --porcelain").Should().BeEmpty();
        }
        finally
        {
            foreach (string file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public void BuildContinue_should_use_shared_continue_rebase_command()
    {
        RebaseWorkflow.BuildContinue().ToString().Should().EndWith("rebase --continue");
        RebaseWorkflow.BuildSkip().ToString().Should().EndWith("rebase --skip");
        RebaseWorkflow.BuildAbort().ToString().Should().EndWith("rebase --abort");
        RebaseWorkflow.BuildEditTodo().ToString().Should().EndWith("rebase --edit-todo");
    }

    [Fact]
    public void BuildRebase_and_BuildEditTodo_and_BuildAbort_should_rebase_and_restore_conflicted_repository()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"ge-rebase-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            Git(directory, "init -q -b main");
            Git(directory, "config user.name t");
            Git(directory, "config user.email t@example.com");
            File.WriteAllText(Path.Combine(directory, "conflict.txt"), "base\n");
            Git(directory, "add conflict.txt");
            Git(directory, "commit -q -m base");
            Git(directory, "branch feature");
            Git(directory, "checkout -q feature");
            File.WriteAllText(Path.Combine(directory, "conflict.txt"), "feature\n");
            Git(directory, "commit -q -am feature");
            string featureHead = Git(directory, "rev-parse HEAD");
            Git(directory, "checkout -q main");
            File.WriteAllText(Path.Combine(directory, "conflict.txt"), "main\n");
            Git(directory, "commit -q -am main-change");
            Git(directory, "checkout -q feature");

            Dictionary<string, string> editorEnvironment = new() { [_gitSequenceEditor] = _noOpSequenceEditor };
            Git(directory, RebaseWorkflow.BuildRebase(new RebaseConfiguration(
                "main",
                false,
                true,
                false,
                null)).ToString(), 1, editorEnvironment);
            Git(directory, "rev-parse --verify REBASE_HEAD").Should().NotBeEmpty();
            Git(directory, RebaseWorkflow.BuildEditTodo().ToString(), environmentVariables: editorEnvironment);
            Git(directory, "rev-parse --verify REBASE_HEAD").Should().NotBeEmpty();

            Git(directory, RebaseWorkflow.BuildAbort().ToString());

            Git(directory, "rev-parse HEAD").Should().Be(featureHead);
            Git(directory, "status --porcelain").Should().BeEmpty();
        }
        finally
        {
            foreach (string file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(directory, true);
        }
    }

    private static string Git(
        string workingDirectory,
        string arguments,
        int expectedExitCode = 0,
        IReadOnlyDictionary<string, string>? environmentVariables = null)
    {
        ProcessStartInfo startInfo = new("git", arguments)
        {
            WorkingDirectory = workingDirectory, RedirectStandardOutput = true, RedirectStandardError = true
        };
        if (environmentVariables is not null)
        {
            foreach ((string key, string value) in environmentVariables)
            {
                startInfo.Environment[key] = value;
            }
        }

        using Process process = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start git.");
        string output = process.StandardOutput.ReadToEnd().Trim();
        string error = process.StandardError.ReadToEnd().Trim();
        process.WaitForExit();
        process.ExitCode.Should().Be(expectedExitCode, error);
        return output;
    }
}
