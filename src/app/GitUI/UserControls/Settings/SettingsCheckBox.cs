using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using GitCommands.Git;
using GitUI.Properties;

namespace GitUI.UserControls.Settings;

public partial class SettingsCheckBox : UserControl
{
    private ToolTip? _tooltip;

    public SettingsCheckBox()
    {
        InitializeComponent();

        pictureBox.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(ManualSectionAnchorName))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(ManualSectionSubfolder))
            {
                ManualSectionSubfolder = "settings";
            }

            string url = UserManual.UserManual.UrlFor(ManualSectionSubfolder, ManualSectionAnchorName);
            OsShellUtil.OpenUrlInDefaultBrowser(url);
        };
    }

    public bool Checked
    {
        get => checkBox.Checked;
        set => checkBox.Checked = value;
    }

    /// <summary>
    ///     Gets or sets the anchor pointing to a section in the manual pertaining to this control.
    /// </summary>
    /// <remarks>
    ///     The URL structure:
    ///     https://git-extensions-documentation.readthedocs.io/{ManualSectionSubfolder}.html#{ManualSectionAnchorName}.
    /// </remarks>
    public string? ManualSectionAnchorName { get; set; }

    /// <summary>
    ///     Gets or sets the name of a document pertaining to this control.
    ///     Default is "settings
    /// </summary>
    /// <remarks>
    ///     The URL structure:
    ///     https://git-extensions-documentation.readthedocs.io/{ManualSectionSubfolder}.html#{ManualSectionAnchorName}.
    /// </remarks>
    [DefaultValue(null)]
    public string? ManualSectionSubfolder { get; set; }

    [EditorBrowsable(EditorBrowsableState.Always)]
    [Browsable(true)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [Bindable(true)]
    [AllowNull]
    public override string Text
    {
        get => checkBox.Text;
        set => checkBox.Text = value;
    }

    public string? ToolTipText
    {
        get;
        set
        {
            field = value;
            _tooltip ??= new ToolTip();
            _tooltip.SetToolTip(checkBox, field);
            _tooltip.SetToolTip(pictureBox, field);
            pictureBox.Visible = !string.IsNullOrEmpty(field);
        }
    }

    public ToolTipIcon ToolTipIcon
    {
        get;
        set
        {
            field = value;
            pictureBox.Image = field switch
            {
                ToolTipIcon.Warning => Resources.Warning,
                ToolTipIcon.Information => Resources.information,
                _ => throw new NotImplementedException()
            };
        }
    }

    public event EventHandler InfoClicked
    {
        add => pictureBox.Click += value;
        remove => pictureBox.Click -= value;
    }

    public event EventHandler CheckedChanged
    {
        add => checkBox.CheckedChanged += value;
        remove => checkBox.CheckedChanged -= value;
    }
}
