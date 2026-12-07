using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using GitCommands;
using GitExtensions.Extensibility.Git;

namespace GitUI.CommandsDialogs;

/// <summary>
///     Edits application preferences and Git configuration values in one dialog.
/// </summary>
public sealed class SettingsWindow : Window
{
    private const int _minimumTemplateCount = 10;
    private const int _maximumTemplateNameLength = 80;
    private readonly (string Label, Func<bool> Get, Action<bool> Set, CheckBox Box)[] _appSettings;
    private readonly (string Label, Func<bool> Get, Action<bool> Set, CheckBox Box)[] _blameSettings;
    private readonly (string Label, Func<bool> Get, Action<bool> Set, CheckBox Box)[] _commitSettings;
    private readonly List<CommitTemplateItem> _commitTemplates;
    private readonly (string Label, Func<bool> Get, Action<bool> Set, CheckBox Box)[] _confirmationSettings;

    private readonly NumericUpDown _firstLineLimit = new()
    {
        Name = "numCommitFirstLineLimit", Minimum = 0, Maximum = int.MaxValue, FormatString = "0"
    };

    private readonly NumericUpDown _lineLimit = new()
    {
        Name = "numCommitLineLimit", Minimum = 0, Maximum = int.MaxValue, FormatString = "0"
    };

    private readonly IGitModule _module;
    private readonly ComboBox _pullRebase = new() { HorizontalAlignment = HorizontalAlignment.Stretch };

    private readonly CheckBox _requireEmptySecondLine = new()
    {
        Name = "chkRequireEmptyCommitSecondLine", Content = TranslatedStrings.SettingsCommitRequireEmptySecondLine
    };

    private readonly ComboBox _scope = new() { SelectedIndex = 0 };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap };

    private readonly TextBox _templateName =
        new() { Name = "txtCommitTemplateName", MaxLength = _maximumTemplateNameLength };

    private readonly ObservableCollection<string> _templateNames = [];

    private readonly CheckBox _templateRegex =
        new() { Name = "chkCommitTemplateRegex", Content = TranslatedStrings.CommitTemplateRegex };

    private readonly ComboBox _templateSelector = new() { Name = "cbxCommitTemplate" };

    private readonly TextBox _templateText =
        new() { Name = "txtCommitTemplateText", AcceptsReturn = true, MinHeight = 100 };

    private readonly Dictionary<string, TextBox> _textBoxes = [];

    private readonly TextBox _validationRegex = new() { Name = "txtCommitValidationRegex" };
    private bool _commitTemplatesChanged;
    private bool _updatingTemplateEditor;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SettingsWindow" /> class.
    /// </summary>
    /// <param name="module">The repository used for the local configuration level.</param>
    public SettingsWindow(IGitModule module)
    {
        _module = module;
        Title = TranslatedStrings.SettingsTitle;
        Width = 520;
        SizeToContent = SizeToContent.Height;
        MinWidth = 440;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        _appSettings = CreateAppSettings();
        _blameSettings = CreateBlameSettings();
        _commitSettings = CreateCommitSettings();
        _confirmationSettings = CreateConfirmationSettings();
        _commitTemplates =
        [
            .. (CommitTemplateItem.LoadFromSettings() ?? [])
            .Select(item => new CommitTemplateItem(item.Name, item.Text, item.Icon, item.IsRegex))
        ];
        while (_commitTemplates.Count < _minimumTemplateCount)
        {
            _commitTemplates.Add(new CommitTemplateItem());
        }

        StackPanel appPage = CreateSettingsPage(_appSettings);
        StackPanel blamePage = CreateSettingsPage(_blameSettings);
        StackPanel commitPage = CreateSettingsPage(_commitSettings);
        commitPage.Children.Add(CreateCommitTemplateEditor());
        commitPage.Children.Add(CreateCommitValidationEditor());
        StackPanel confirmationPage = CreateSettingsPage(_confirmationSettings);

        _scope.ItemsSource = new[] { TranslatedStrings.SettingsScopeGlobal, TranslatedStrings.SettingsScopeLocal };
        _scope.SelectionChanged += (_, _) => LoadGitConfig();
        _pullRebase.ItemsSource = new[] { TranslatedStrings.SettingsUnset, "true", "false" };

        StackPanel gitPage = new() { Margin = new Thickness(12), Spacing = 8 };
        gitPage.Children.Add(new TextBlock { Text = TranslatedStrings.SettingsScopeLabel });
        gitPage.Children.Add(_scope);
        foreach (string key in GitConfigWorkflow.TextKeys)
        {
            TextBox box = new() { PlaceholderText = TranslatedStrings.SettingsUnset };
            _textBoxes[key] = box;
            gitPage.Children.Add(new TextBlock { Text = key });
            gitPage.Children.Add(box);
        }

        gitPage.Children.Add(new TextBlock { Text = GitConfigWorkflow.PullRebaseKey });
        gitPage.Children.Add(_pullRebase);

        Button save = new() { Content = TranslatedStrings.SettingsSave, IsDefault = true };
        save.Click += (_, _) => ThreadHelper.FileAndForget(SaveAsync);
        Button cancel = new() { Content = TranslatedStrings.Cancel, IsCancel = true };
        cancel.Click += (_, _) => Close(false);

        Content = new StackPanel
        {
            Margin = new Thickness(12),
            Spacing = 8,
            Children =
            {
                new TabControl
                {
                    ItemsSource = new[]
                    {
                        new TabItem
                        {
                            Header = TranslatedStrings.SettingsApplicationTab,
                            Content = new ScrollViewer { MaxHeight = 460, Content = appPage }
                        },
                        new TabItem
                        {
                            Header = TranslatedStrings.SettingsCommitTab,
                            Content = new ScrollViewer { MaxHeight = 460, Content = commitPage }
                        },
                        new TabItem
                        {
                            Header = TranslatedStrings.SettingsConfirmationsTab,
                            Content = confirmationPage
                        },
                        new TabItem
                        {
                            Header = TranslatedStrings.SettingsGitTab,
                            Content = new ScrollViewer { MaxHeight = 460, Content = gitPage }
                        },
                        new TabItem { Header = TranslatedStrings.BlameFile, Content = blamePage }
                    }
                },
                _status,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { save, cancel }
                }
            }
        };

        LoadGitConfig();
    }

    private GitConfigScope Scope
    {
        get => _scope.SelectedIndex == 1 ? GitConfigScope.Local : GitConfigScope.Global;
    }

    private static (string Label, Func<bool> Get, Action<bool> Set, CheckBox Box)[] CreateAppSettings()
    {
        return
        [
            (TranslatedStrings.SettingsRebaseAutoStash, () => AppSettings.RebaseAutoStash,
                value => AppSettings.RebaseAutoStash = value, new CheckBox()),
            (TranslatedStrings.SettingsCloseProcessDialog, () => AppSettings.CloseProcessDialog,
                value => AppSettings.CloseProcessDialog = value, new CheckBox()),
            (TranslatedStrings.SettingsNormaliseBranchName, () => AppSettings.AutoNormaliseBranchName,
                value => AppSettings.AutoNormaliseBranchName = value, new CheckBox()),
            (TranslatedStrings.SettingsShowAuthorDate, () => AppSettings.ShowAuthorDate,
                value => AppSettings.ShowAuthorDate = value, new CheckBox()),
            (TranslatedStrings.SettingsShowGitStatus, () => AppSettings.ShowGitStatusInBrowseToolbar,
                value => AppSettings.ShowGitStatusInBrowseToolbar = value, new CheckBox()),
            (TranslatedStrings.SettingsHistogramDiff, () => AppSettings.UseHistogramDiffAlgorithm,
                value => AppSettings.UseHistogramDiffAlgorithm = value, new CheckBox { Name = "chkHistogramDiff" }),
            (TranslatedStrings.SettingsExactHistoryRenames, () => AppSettings.FollowRenamesInFileHistoryExactOnly,
                value => AppSettings.FollowRenamesInFileHistoryExactOnly = value,
                new CheckBox { Name = "chkExactHistoryRenames" }),
            (TranslatedStrings.SettingsAutoStashUntracked, () => AppSettings.IncludeUntrackedFilesInAutoStash,
                value => AppSettings.IncludeUntrackedFilesInAutoStash = value,
                new CheckBox { Name = "chkAutoStashUntracked" })
        ];
    }

    private static (string Label, Func<bool> Get, Action<bool> Set, CheckBox Box)[] CreateCommitSettings()
    {
        return
        [
            (TranslatedStrings.SettingsComposeCommitMessage, () => AppSettings.UseFormCommitMessage,
                value => AppSettings.UseFormCommitMessage = value, new CheckBox { Name = "chkComposeCommitMessage" }),
            (TranslatedStrings.SettingsEnsureCommitMessageSecondLineEmpty,
                () => AppSettings.EnsureCommitMessageSecondLineEmpty,
                value => AppSettings.EnsureCommitMessageSecondLineEmpty = value,
                new CheckBox { Name = "chkEnsureCommitMessageSecondLineEmpty" }),
            (TranslatedStrings.SettingsCommitAndPush, () => AppSettings.ShowCommitAndPush,
                value => AppSettings.ShowCommitAndPush = value, new CheckBox { Name = "chkShowCommitAndPush" })
        ];
    }

    private static (string Label, Func<bool> Get, Action<bool> Set, CheckBox Box)[] CreateBlameSettings()
    {
        CheckBox detectInFile = new() { Name = "chkBlameDetectInFile" };
        CheckBox detectInAll = new() { Name = "chkBlameDetectInAll" };
        ToolTip.SetTip(detectInFile, TranslatedStrings.BlameCopyWarning);
        ToolTip.SetTip(detectInAll, TranslatedStrings.BlameCopyWarning);
        return
        [
            (TranslatedStrings.BlameIgnoreWhitespace, () => AppSettings.IgnoreWhitespaceOnBlame,
                value => AppSettings.IgnoreWhitespaceOnBlame = value,
                new CheckBox { Name = "chkBlameIgnoreWhitespace" }),
            (TranslatedStrings.BlameDetectInFile, () => AppSettings.DetectCopyInFileOnBlame,
                value => AppSettings.DetectCopyInFileOnBlame = value, detectInFile),
            (TranslatedStrings.BlameDetectInAll, () => AppSettings.DetectCopyInAllOnBlame,
                value => AppSettings.DetectCopyInAllOnBlame = value, detectInAll)
        ];
    }

    private static (string Label, Func<bool> Get, Action<bool> Set, CheckBox Box)[] CreateConfirmationSettings()
    {
        return
        [
            (TranslatedStrings.SettingsConfirmAmend, () => !AppSettings.DontConfirmAmend.Value,
                value => AppSettings.DontConfirmAmend.Value = !value, new CheckBox { Name = "chkConfirmAmend" }),
            (TranslatedStrings.SettingsConfirmUndoCommit, () => !AppSettings.DontConfirmUndoLastCommit.Value,
                value => AppSettings.DontConfirmUndoLastCommit.Value = !value,
                new CheckBox { Name = "chkConfirmUndoCommit" }),
            (TranslatedStrings.SettingsConfirmDetachedCommit, () => !AppSettings.DontConfirmCommitIfNoBranch,
                value => AppSettings.DontConfirmCommitIfNoBranch = !value,
                new CheckBox { Name = "chkConfirmDetachedCommit" }),
            (TranslatedStrings.SettingsConfirmStashDrop, () => !AppSettings.DontConfirmStashDrop,
                value => AppSettings.DontConfirmStashDrop = !value, new CheckBox { Name = "chkConfirmStashDrop" }),
            (TranslatedStrings.SettingsConfirmSwitchWorktree, () => !AppSettings.DontConfirmSwitchWorktree.Value,
                value => AppSettings.DontConfirmSwitchWorktree.Value = !value,
                new CheckBox { Name = "chkConfirmSwitchWorktree" })
        ];
    }

    private static StackPanel CreateSettingsPage(
        IEnumerable<(string Label, Func<bool> Get, Action<bool> Set, CheckBox Box)> settings)
    {
        StackPanel page = new() { Margin = new Thickness(12), Spacing = 8 };
        foreach ((string label, Func<bool> get, Action<bool> _, CheckBox box) in settings)
        {
            box.Content = label;
            box.IsChecked = get();
            page.Children.Add(box);
        }

        return page;
    }

    private StackPanel CreateCommitTemplateEditor()
    {
        for (int i = 0; i < _commitTemplates.Count; i++)
        {
            _templateNames.Add($"{i + 1}: {_commitTemplates[i].Name}");
        }

        _templateSelector.ItemsSource = _templateNames;
        _templateSelector.SelectionChanged += (_, _) => LoadSelectedTemplate();
        _templateName.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBox.TextProperty)
            {
                UpdateSelectedTemplate();
            }
        };
        _templateText.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBox.TextProperty)
            {
                UpdateSelectedTemplate();
            }
        };
        _templateRegex.IsCheckedChanged += (_, _) => UpdateSelectedTemplate();
        _templateSelector.SelectedIndex = 0;

        return new StackPanel
        {
            Spacing = 6,
            Children =
            {
                new TextBlock { Text = TranslatedStrings.CommitTemplates },
                _templateSelector,
                new TextBlock { Text = TranslatedStrings.CommitTemplateName },
                _templateName,
                new TextBlock { Text = TranslatedStrings.CommitTemplateText },
                _templateText,
                _templateRegex,
                new TextBlock
                {
                    Text = TranslatedStrings.CommitTemplateRegexHint, TextWrapping = TextWrapping.Wrap
                }
            }
        };
    }

    private Expander CreateCommitValidationEditor()
    {
        _firstLineLimit.Value = AppSettings.CommitValidationMaxCntCharsFirstLine;
        _lineLimit.Value = AppSettings.CommitValidationMaxCntCharsPerLine;
        _requireEmptySecondLine.IsChecked = AppSettings.CommitValidationSecondLineMustBeEmpty;
        _validationRegex.Text = AppSettings.CommitValidationRegEx;
        return new Expander
        {
            Header = TranslatedStrings.SettingsCommitValidation,
            Content = new StackPanel
            {
                Spacing = 6,
                Children =
                {
                    new TextBlock { Text = TranslatedStrings.SettingsCommitFirstLineLimit },
                    _firstLineLimit,
                    new TextBlock { Text = TranslatedStrings.SettingsCommitLineLimit },
                    _lineLimit,
                    _requireEmptySecondLine,
                    new TextBlock { Text = TranslatedStrings.SettingsCommitValidationRegex },
                    _validationRegex
                }
            }
        };
    }

    private void LoadSelectedTemplate()
    {
        int index = _templateSelector.SelectedIndex;
        if (_updatingTemplateEditor || index < 0 || index >= _commitTemplates.Count)
        {
            return;
        }

        _updatingTemplateEditor = true;
        try
        {
            CommitTemplateItem template = _commitTemplates[index];
            _templateName.Text = template.Name;
            _templateText.Text = template.Text;
            _templateRegex.IsChecked = template.IsRegex;
        }
        finally
        {
            _updatingTemplateEditor = false;
        }
    }

    private void UpdateSelectedTemplate()
    {
        int index = _templateSelector.SelectedIndex;
        if (_updatingTemplateEditor || index < 0 || index >= _commitTemplates.Count)
        {
            return;
        }

        CommitTemplateItem template = _commitTemplates[index];
        template.Name = _templateName.Text ?? string.Empty;
        template.Text = _templateText.Text ?? string.Empty;
        template.IsRegex = _templateRegex.IsChecked == true;
        string displayName = $"{index + 1}: {template.Name}";
        if (_templateNames[index] != displayName)
        {
            _updatingTemplateEditor = true;
            try
            {
                _templateNames[index] = displayName;
                _templateSelector.SelectedIndex = index;
            }
            finally
            {
                _updatingTemplateEditor = false;
            }
        }

        _commitTemplatesChanged = true;
    }

    private void LoadGitConfig()
    {
        GitConfigScope scope = Scope;
        foreach ((string key, TextBox box) in _textBoxes)
        {
            box.Text = GitConfigWorkflow.Read(_module, scope, key);
        }

        string pullRebase = GitConfigWorkflow.Read(_module, scope, GitConfigWorkflow.PullRebaseKey);
        _pullRebase.SelectedIndex = pullRebase switch
        {
            "true" => 1,
            "false" => 2,
            _ => 0
        };
    }

    private async Task SaveAsync()
    {
        if (_firstLineLimit.Value is not decimal firstLineLimit || decimal.Truncate(firstLineLimit) != firstLineLimit
                                                                || _lineLimit.Value is not decimal lineLimit ||
                                                                decimal.Truncate(lineLimit) != lineLimit)
        {
            _status.Text = TranslatedStrings.SettingsCommitInvalidLineLimit;
            return;
        }

        string validationRegex = _validationRegex.Text ?? string.Empty;
        try
        {
            _ = new Regex(validationRegex);
        }
        catch (ArgumentException exception)
        {
            _status.Text = string.Format(TranslatedStrings.SettingsCommitInvalidRegex, exception.Message);
            return;
        }

        GitConfigScope scope = Scope;
        Dictionary<string, string> values =
            _textBoxes.ToDictionary(pair => pair.Key, pair => pair.Value.Text?.Trim() ?? string.Empty);
        values[GitConfigWorkflow.PullRebaseKey] = _pullRebase.SelectedIndex switch
        {
            1 => "true",
            2 => "false",
            _ => string.Empty
        };

        string? error = await Task.Run(() =>
        {
            foreach ((string key, string value) in values)
            {
                if (GitConfigWorkflow.Write(_module, scope, key, value) is { } failure)
                {
                    return failure;
                }
            }

            return null;
        });

        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        if (error is not null)
        {
            _status.Text = error;
            return;
        }

        if (_commitTemplatesChanged)
        {
            try
            {
                CommitTemplateItem.SaveToSettings([.. _commitTemplates]);
            }
            catch (Exception exception)
            {
                _status.Text = exception.ToStringWithData();
                return;
            }
        }

        foreach ((string _, Func<bool> _, Action<bool> set, CheckBox box) in _appSettings.Concat(_commitSettings)
                     .Concat(_confirmationSettings).Concat(_blameSettings))
        {
            set(box.IsChecked == true);
        }

        AppSettings.CommitValidationMaxCntCharsFirstLine = (int)firstLineLimit;
        AppSettings.CommitValidationMaxCntCharsPerLine = (int)lineLimit;
        AppSettings.CommitValidationSecondLineMustBeEmpty = _requireEmptySecondLine.IsChecked == true;
        AppSettings.CommitValidationRegEx = validationRegex;
        Close(true);
    }
}
