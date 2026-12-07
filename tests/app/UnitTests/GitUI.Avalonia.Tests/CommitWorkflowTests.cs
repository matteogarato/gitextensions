using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using GitCommands;
using GitExtensions.Extensibility.Git;
using GitUI.CommandsDialogs;
using GitUI.UserControls;
using NSubstitute;

namespace GitUI.AvaloniaTests;

public sealed class CommitWorkflowTests
{
    private static readonly CommitRequest _request = new("message", false, false, false);

    [Fact]
    public void CreateAutosquashMessage_should_preserve_subject_and_full_amend_message()
    {
        GitRevision revision = new(ObjectId.Parse("0123456789012345678901234567890123456789"))
        {
            Subject = "feature", Body = "feature\n\nbody", HasMultiLineMessage = true
        };

        CommitWorkflow.CreateAutosquashMessage(revision, AutosquashCommitKind.Fixup).Should().Be("fixup! feature");
        CommitWorkflow.CreateAutosquashMessage(revision, AutosquashCommitKind.Squash).Should().Be("squash! feature");
        CommitWorkflow.CreateAutosquashMessage(revision, AutosquashCommitKind.Amend)
            .Should().Be($"amend! feature{Environment.NewLine}{Environment.NewLine}feature\n\nbody");
        revision.Subject = "fixup! feature";
        CommitWorkflow.CreateAutosquashMessage(revision, AutosquashCommitKind.Fixup).Should().Be("fixup! feature");
        revision.Body = null;
        Action build = () => CommitWorkflow.CreateAutosquashMessage(revision, AutosquashCommitKind.Amend);
        build.Should().Throw<InvalidOperationException>();
    }

    [AvaloniaFact]
    public void PrepareAutosquashCommit_should_clear_head_amend_and_template_selection()
    {
        WorkingTreePanel panel = new();
        CheckBox amend = panel.FindControl<CheckBox>("chkAmend")
                         ?? throw new InvalidOperationException("Amend option was not created.");
        panel.SetCommitTemplates([new CommitTemplateItem("template", "template text", null, false)]);
        ComboBox templates = panel.FindControl<ComboBox>("cbxCommitTemplates")
                             ?? throw new InvalidOperationException("Template selector was not created.");
        templates.SelectedIndex = 0;
        amend.IsChecked = true;

        panel.PrepareAutosquashCommit("fixup! selected");

        CommitRequest request = panel.GetCommitRequest();
        request.Message.Should().Be("fixup! selected");
        request.Amend.Should().BeFalse();
        request.UsingCommitTemplate.Should().BeFalse();
        templates.SelectedItem.Should().BeNull();
        panel.IsAutosquashCommitPrepared.Should().BeTrue();
        panel.SetCommitMessage("ordinary message");
        panel.IsAutosquashCommitPrepared.Should().BeFalse();
    }

    [Fact]
    public void AddCommitTemplate_and_RemoveCommitTemplate_should_share_registered_templates_across_command_instances()
    {
        IGitModule module = Substitute.For<IGitModule>();
        IServiceProvider serviceProvider = Substitute.For<IServiceProvider>();
        GitUiCommands commands = new(serviceProvider, module);
        IGitUiCommands otherCommands = commands.WithGitModule(Substitute.For<IGitModule>());
        CommitTemplateManager manager = new(() => module);
        string key = $"test-{Guid.NewGuid():N}";
        string text = "first";

        try
        {
            commands.AddCommitTemplate(key, () => text, null, isRegex: true);
            otherCommands.AddCommitTemplate(key, () => "duplicate", null);
            text = "updated";

            CommitTemplateItem template = manager.RegisteredTemplates.Single(item => item.Name == key);
            template.Text.Should().Be("updated");
            template.IsRegex.Should().BeTrue();

            otherCommands.RemoveCommitTemplate(key);
            manager.RegisteredTemplates.Should().NotContain(item => item.Name == key);
        }
        finally
        {
            commands.RemoveCommitTemplate(key);
        }
    }

    [Theory]
    [InlineData("{{feature/(\\w+)}}", "feature/ABC", "ABC")]
    [InlineData("{{(feature)/(\\w+)}}[0] {{(feature)/(\\w+)}}[2]", "feature/ABC", "feature/ABC ABC")]
    [InlineData("{{(missing)}} {{(feature)}}[3]", "feature/ABC", " ")]
    [InlineData("{{(feature)}} {{(feature)}}", "feature/ABC", "feature feature")]
    [InlineData("{{feature}}", "feature/ABC", "")]
    public void ExpandTemplate_should_expand_regex_groups(string text, string branch, string expected)
    {
        CommitTemplateItem template = new("test", text, null, true);

        CommitWorkflow.ExpandTemplate(template, branch).Should().Be(expected);
    }

    [Fact]
    public void ExpandTemplate_should_preserve_literal_templates_and_report_invalid_patterns()
    {
        CommitTemplateItem template = new("test", "{{(}}", null, false);
        CommitWorkflow.ExpandTemplate(template, "branch").Should().Be("{{(}}");

        template.IsRegex = true;
        Action expand = () => CommitWorkflow.ExpandTemplate(template, "branch");
        expand.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Validate_should_accept_message_with_staged_files()
    {
        CommitWorkflow.Validate(_request, 1, false, false)
            .Should().BeNull();
    }

    [Fact]
    public void Validate_should_reject_unresolved_conflicts()
    {
        CommitWorkflow.Validate(_request, 1, true, true)
            .Should().Be(TranslatedStrings.UnresolvedConflicts);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \n ")]
    public void Validate_should_reject_blank_message(string message)
    {
        CommitWorkflow.Validate(_request with { Message = message }, 1, false, false)
            .Should().Be(TranslatedStrings.EnterCommitMessageError);
    }

    [Fact]
    public void Validate_should_reject_an_unchanged_commit_template()
    {
        CommitWorkflow.Validate(
                _request with { Message = "template", UsingCommitTemplate = true, TemplateText = "template" },
                1,
                false,
                false)
            .Should().Be(TranslatedStrings.EnterCommitMessageError);
    }

    [Fact]
    public void BuildMessageHistory_should_put_last_message_first_and_remove_duplicates()
    {
        IReadOnlyList<CommitMessageHistoryItem> messages = CommitWorkflow.BuildMessageHistory(
            ["first\n", "second\n", "first\n"],
            "second",
            3);

        messages.Select(item => item.Message).Should().Equal("second", "first");
        messages.Select(item => item.Preview).Should().Equal("second", "first");
    }

    [Fact]
    public void Validate_should_reject_empty_index_for_plain_commit()
    {
        CommitWorkflow.Validate(_request, 0, false, false)
            .Should().Be(TranslatedStrings.NoStagedChangesError);
    }

    [Fact]
    public void Validate_should_allow_empty_index_for_amend()
    {
        CommitWorkflow.Validate(_request with { Amend = true }, 0, false, false)
            .Should().BeNull();
    }

    [Fact]
    public void Validate_should_allow_empty_index_for_merge_commit()
    {
        CommitWorkflow.Validate(_request, 0, true, false)
            .Should().BeNull();
    }

    [Fact]
    public void BuildCommand_should_map_all_options()
    {
        string arguments = CommitWorkflow.BuildCommand(
            new CommitRequest("m", true, true, true),
            0,
            "/tmp/COMMITMESSAGE",
            path => path).ToString();

        arguments.Should().Be("commit --amend --no-verify --signoff -F \"/tmp/COMMITMESSAGE\" --allow-empty");
    }

    [Fact]
    public void BuildCommand_should_map_author_signing_and_reset_author()
    {
        string arguments = CommitWorkflow.BuildCommand(
            new CommitRequest(
                "m",
                true,
                false,
                false,
                "Name <email@example.com>",
                true,
                "ABC123",
                true),
            1,
            "/tmp/COMMITMESSAGE",
            path => path).ToString();

        arguments.Should()
            .Be(
                "commit --amend --author=\"Name <email@example.com>\" --gpg-sign=ABC123 -F \"/tmp/COMMITMESSAGE\" --reset-author");
    }

    [Fact]
    public void BuildCommand_should_not_allow_empty_when_files_are_staged()
    {
        string arguments = CommitWorkflow.BuildCommand(_request, 2, "/tmp/COMMITMESSAGE", path => path).ToString();

        arguments.Should().Be("commit -F \"/tmp/COMMITMESSAGE\"");
    }

    [Fact]
    public void BuildCommand_should_leave_message_to_git_when_explicit_message_is_disabled()
    {
        string arguments = CommitWorkflow.BuildCommand(
            _request with { UseExplicitCommitMessage = false },
            1,
            string.Empty,
            path => path).ToString();

        arguments.Should().Be("commit");
    }

    [Fact]
    public void BuildCommand_should_create_commit_in_real_repository()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"ge-commit-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            RunGit(directory, "init -q");
            File.WriteAllText(Path.Combine(directory, "a.txt"), "a");
            RunGit(directory, "add a.txt");
            string messagePath = Path.Combine(directory, ".git", "COMMITMESSAGE");
            File.WriteAllText(messagePath, "first commit\n");

            string arguments = CommitWorkflow.BuildCommand(_request, 1, messagePath, path => path).ToString();

            RunGit(directory, $"-c user.name=t -c user.email=t@example.com {arguments}");
            RunGit(directory, "log -1 --format=%s").Should().Be("first commit");
        }
        finally
        {
            foreach (string file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(directory, true);
        }

        return;

        static string RunGit(string workingDirectory, string arguments)
        {
            using Process process = Process.Start(new ProcessStartInfo("git", arguments)
            {
                WorkingDirectory = workingDirectory, RedirectStandardOutput = true, RedirectStandardError = true
            })!;
            string output = process.StandardOutput.ReadToEnd().Trim();
            process.WaitForExit();
            process.ExitCode.Should().Be(0, process.StandardError.ReadToEnd());
            return output;
        }
    }

    [AvaloniaFact]
    public void WorkingTreePanel_commit_button_should_raise_request_with_options()
    {
        string originalLastCommitMessage = AppSettings.LastCommitMessage;
        bool originalUseFormCommitMessage = AppSettings.UseFormCommitMessage;
        AppSettings.LastCommitMessage = "previous commit";
        AppSettings.UseFormCommitMessage = true;
        try
        {
            WorkingTreePanel panel = new();
            Window window = new() { Content = panel };
            window.Show();
            CommitRequest? received = null;
            panel.CommitRequested += (_, request) => received = request;

            panel.FindControl<TextBox>("txtCommitMessage")!.Text.Should().Be("previous commit");
            panel.FindControl<TextBox>("txtCommitMessage")!.Text = "hello";
            panel.FindControl<CheckBox>("chkAmend")!.IsChecked = true;
            panel.FindControl<CheckBox>("chkSignOff")!.IsChecked = true;
            panel.FindControl<TextBox>("txtCommitAuthor")!.Text = "Name <email@example.com>";
            panel.FindControl<ComboBox>("cbxCommitGpgSigning")!.SelectedIndex = 3;
            panel.FindControl<TextBox>("txtCommitGpgKeyId")!.Text = "ABC123";
            panel.FindControl<Button>("btnCommit")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            received.Should().Be(new CommitRequest(
                "hello",
                true,
                true,
                false,
                "Name <email@example.com>",
                true,
                "ABC123",
                UseExplicitCommitMessage: true));
        }
        finally
        {
            AppSettings.LastCommitMessage = originalLastCommitMessage;
            AppSettings.UseFormCommitMessage = originalUseFormCommitMessage;
        }
    }

    [AvaloniaFact]
    public void WorkingTreePanel_should_validate_against_the_expanded_template_and_preserve_message_on_error()
    {
        WorkingTreePanel panel = new();
        Window window = new() { Content = panel };
        try
        {
            window.Show();
            CommitTemplateItem template = new("regex", "{{(feature)}}", null, true);
            CommitTemplateItem invalid = new("invalid", "{{(}}", null, true);
            panel.CommitTemplateResolver = item => item == template ? "feature" : null;
            panel.SetCommitTemplates([template, invalid]);
            ComboBox selector = panel.FindControl<ComboBox>("cbxCommitTemplates")
                                ?? throw new InvalidOperationException("Template selector was not created.");
            Button button = panel.FindControl<Button>("btnCommit")
                            ?? throw new InvalidOperationException("Commit button was not created.");
            CommitRequest? received = null;
            panel.CommitRequested += (_, request) => received = request;

            selector.SelectedItem = template;
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            CommitRequest request = received ?? throw new InvalidOperationException("Commit was not requested.");
            request.Message.Should().Be("feature");
            request.TemplateText.Should().Be("feature");
            CommitWorkflow.Validate(request, 1, false, false).Should().Be(TranslatedStrings.EnterCommitMessageError);

            panel.SetCommitMessage("edited message");
            selector.SelectedItem = invalid;
            panel.CommitMessage.Should().Be("edited message");
            selector.SelectedItem.Should().BeNull();
        }
        finally
        {
            window.Close();
        }
    }
}
