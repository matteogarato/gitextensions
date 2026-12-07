using GitCommands.Git;
using ResourceManager;

namespace GitUI.UserControls;

public partial class GotoUserManualControl : GitExtensionsControl
{
    private readonly TranslationString _gotoUserManualControlTooltip =
        new("Read more about this feature at {0}");

    private bool _isLoaded;

    public GotoUserManualControl()
    {
        InitializeComponent();
        InitializeComplete();
    }

    public string ManualSectionAnchorName
    {
        get;
        set
        {
            field = value;
            if (_isLoaded)
            {
                UpdateTooltip();
            }
        }
    } = null!;

    public string ManualSectionSubfolder
    {
        get;
        set
        {
            field = value;
            if (_isLoaded)
            {
                UpdateTooltip();
            }
        }
    } = null!;

    private void GotoUserManualControl_Load(object sender, EventArgs e)
    {
        _isLoaded = true;
        UpdateTooltip();
    }

    private void UpdateTooltip()
    {
        string caption = string.Format(_gotoUserManualControlTooltip.Text, GetUrl());
        toolTip1.SetToolTip(pictureBoxHelpIcon, caption);
        toolTip1.SetToolTip(linkLabelHelp, caption);
    }

    private void OpenManual()
    {
        string url = GetUrl();
        OsShellUtil.OpenUrlInDefaultBrowser(url);
    }

    private string GetUrl()
    {
        return UserManual.UserManual.UrlFor(ManualSectionSubfolder, ManualSectionAnchorName);
    }

    private void linkLabelHelp_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
    {
        OpenManual();
    }
}
