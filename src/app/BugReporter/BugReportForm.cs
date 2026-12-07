// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Full.cs" company="NBug Project">
//   Copyright (c) 2011 - 2013 Teoman Soygul. Licensed under MIT license.
// </copyright>
// <copyright file="BugReportForm.cs" company="Git Extensions">
//   Copyright (c) 2019 Igor Velikorossov. Licensed under MIT license.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

using System.Text.RegularExpressions;
using BugReporter.Properties;
using BugReporter.Serialization;
using GitCommands.Git;
using GitCommands.Settings;
using GitExtensions.Extensibility;
using GitExtensions.Extensibility.Translations;
using GitExtensions.Extensibility.Translations.Xliff;
using GitExtUtils;
using GitExtUtils.GitUI;
using GitExtUtils.GitUI.Theming;
using ResourceManager;
using Report = BugReporter.Info.Report;

namespace BugReporter;

public sealed partial class BugReportForm : Form, ITranslate
{
    private static readonly IErrorReportUrlBuilder _errorReportBodyBuilder;
    private static readonly GitHubUrlBuilder _urlBuilder;

    private readonly TranslationString _noReproStepsSuppliedErrorMessage =
        new("Please provide as much as information as possible to help the developers solve this issue.");

    private readonly TranslationString _submitGitHubMessage = new(
        @"Give as much as information as possible please to help the developers solve this issue. Otherwise, your issue ticket may be closed without any follow-up from the developers.

Because of this, make sure to fill in all the fields in the report template please.

Send report?");

    private readonly TranslationString _title = new("Error Report");
    private readonly TranslationString _toolTipCopy = new("Copy the issue details into clipboard");
    private readonly TranslationString _toolTipQuit = new("Quit application without reporting the issue");

    private readonly TranslationString _toolTipSendQuit =
        new("Report the issue to GitHub and quit application.\r\nA valid GitHub account is required");

    private string? _environmentInfo;
    private string? _exceptionInfo;
    private SerializableException? _lastException;
    private Report? _lastReport;

    static BugReportForm()
    {
        _errorReportBodyBuilder = new ErrorReportUrlBuilder();
        _urlBuilder = new GitHubUrlBuilder(_errorReportBodyBuilder);
    }

    public BugReportForm()
    {
        InitializeComponent();

        Icon = Resources.GitExtensionsLogoIcon;

        // Scaling
        exceptionTypeLabel.Image = DpiUtil.Scale(exceptionTypeLabel.Image!);
        exceptionDetails.PropertyColumnWidth = DpiUtil.Scale(101);
        exceptionDetails.InformationColumnWidth = DpiUtil.Scale(350);

        warningLabel.MaximumSize = new Size(warningLabel.Width, 0);
        warningLabel.AutoSize = true;

        AutoScaleMode = AppSettings.EnableAutoScale
            ? AutoScaleMode.Dpi
            : AutoScaleMode.None;

        this.AdjustForDpiScaling();
        this.EnableRemoveWordHotkey();

        toolTip.SetToolTip(btnCopy, _toolTipCopy.Text);
        toolTip.SetToolTip(sendAndQuitButton, _toolTipSendQuit.Text);
        toolTip.SetToolTip(quitButton, _toolTipQuit.Text);

        // ToDo: Displaying report contents properly requires some more work.
        mainTabs.TabPages.Remove(mainTabs.TabPages["reportContentsTabPage"]!);
    }

    [GeneratedRegex(@"\s|\r|\n", RegexOptions.ExplicitCapture)]
    private static partial Regex WhitespaceRegex { get; }

    public DialogResult ShowDialog(IWin32Window? owner, SerializableException exception, string exceptionInfo,
        string environmentInfo, bool canIgnore, bool showIgnore, bool focusDetails)
    {
        _lastException = exception;
        _lastReport = new Report(_lastException);
        _exceptionInfo = exceptionInfo;
        _environmentInfo = environmentInfo;

        Validates.NotNull(_lastReport.GeneralInfo);

        Text = $@"{_lastReport.GeneralInfo.HostApplication} {_title.Text}";

        // Fill in the 'General' tab
        warningPictureBox.Image = SystemIcons.Warning.ToBitmap();
        exceptionTextBox.Text = _lastException.Type;
        exceptionMessageTextBox.Text = _lastException.Message;
        targetSiteTextBox.Text = _lastException.TargetSite;
        applicationTextBox.Text =
            $@"{_lastReport.GeneralInfo.HostApplication} [{_lastReport.GeneralInfo.HostApplicationVersion}]";
        gitTextBox.Text = _lastReport.GeneralInfo.GitVersion;
        dateTimeTextBox.Text = _lastReport.GeneralInfo.DateTime;
        clrTextBox.Text = _lastReport.GeneralInfo.ClrVersion;

        // Fill in the 'Exception' tab
        exceptionDetails.Initialize(_lastException);

        if (focusDetails)
        {
            mainTabs.SelectedTab = exceptionTabPage;

            // Hold back users from reporting UserExternalOperationExceptions directly
            sendAndQuitButton.Enabled = false;
        }

        ControlBox = canIgnore;
        IgnoreButton.Enabled = showIgnore && canIgnore;
        IgnoreButton.Visible = showIgnore;

        DialogResult = DialogResult.None;

        // ToDo: Fill in the 'Report Contents' tab);
        DialogResult result = ShowDialog(owner);

        // Write back the user description (as we passed 'report' as a reference since it is a reference object anyway)
        _lastReport.GeneralInfo.UserDescription = descriptionTextBox.Text;

        return result;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        this.FixVisualStyle();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        descriptionTextBox.Focus();
    }

    private static bool CheckContainsInfo(string input)
    {
        string text = WhitespaceRegex.Replace(input, string.Empty);
        return !string.IsNullOrWhiteSpace(text);
    }

    private void QuitButton_Click(object sender, EventArgs e)
    {
        DialogResult = DialogResult.Abort;
        Close();
    }

    private void SendAndQuitButton_Click(object sender, EventArgs e)
    {
        bool hasUserText = CheckContainsInfo(descriptionTextBox.Text);
        if (!hasUserText)
        {
            MessageBoxes.ShowError(this, _noReproStepsSuppliedErrorMessage.Text, _title.Text);
            descriptionTextBox.Focus();
            return;
        }

        if (!MessageBoxes.Confirm(this, _submitGitHubMessage.Text, _title.Text,
                MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2))
        {
            return;
        }

        Validates.NotNull(_lastException);

        string? url = _urlBuilder.Build("https://github.com/gitextensions/gitextensions/issues/new", _lastException,
            _exceptionInfo, _environmentInfo, descriptionTextBox.Text);
        new Executable(url!).Start(useShellExecute: true, throwOnErrorExit: false);

        DialogResult = DialogResult.Abort;
        Close();
    }

    private void btnCopy_Click(object sender, EventArgs e)
    {
        Validates.NotNull(_lastException);

        string report = _errorReportBodyBuilder.CopyText(_lastException, _exceptionInfo, _environmentInfo,
            descriptionTextBox.Text);
        if (string.IsNullOrWhiteSpace(report))
        {
            return;
        }

        Clipboard.SetDataObject(report, true, 5, 100);

        DialogResult = DialogResult.None;
    }

    private void IgnoreButton_Click(object sender, EventArgs e)
    {
        DialogResult = DialogResult.Ignore;
        Close();
    }

    internal TestAccessor GetTestAccessor()
    {
        return new TestAccessor(this);
    }

    internal readonly struct TestAccessor(BugReportForm form)
    {
        public TextBox ExceptionTextBox
        {
            get => form.exceptionTextBox;
        }

        public TextBox ExceptionMessageTextBox
        {
            get => form.exceptionMessageTextBox;
        }

        public TextBox TargetSiteTextBox
        {
            get => form.targetSiteTextBox;
        }

        public ExceptionDetails ExceptionDetails
        {
            get => form.exceptionDetails;
        }

        public TextBox ApplicationTextBox
        {
            get => form.applicationTextBox;
        }

        public TextBox GitTextBox
        {
            get => form.gitTextBox;
        }

        public TextBox DateTimeTextBox
        {
            get => form.dateTimeTextBox;
        }

        public TextBox ClrTextBox
        {
            get => form.clrTextBox;
        }

        public static bool CheckContainsInfo(string input)
        {
            return BugReportForm.CheckContainsInfo(input);
        }
    }

    #region Translation

    public void AddTranslationItems(ITranslation translation)
    {
        TranslationUtils.AddTranslationItemsFromFields(Name, this, translation);
    }

    public void TranslateItems(ITranslation translation)
    {
        TranslationUtils.TranslateItemsFromFields(Name, this, translation);
    }

    private void TranslateItem(string itemName, object item)
    {
        IDictionary<string, TranslationFile> translation = Translator.GetTranslation(AppSettings.CurrentTranslation);

        if (translation.Count == 0)
        {
            return;
        }

        (string itemName, object item)[] itemsToTranslate = [(itemName, item)];

        foreach (KeyValuePair<string, TranslationFile> pair in translation)
        {
            TranslationUtils.TranslateItemsFromList(Name, pair.Value, itemsToTranslate);
        }
    }

    #endregion
}
