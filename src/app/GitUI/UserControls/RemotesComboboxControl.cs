using GitCommands.Remotes;

namespace GitUI.UserControls;

public partial class RemotesComboboxControl : GitModuleControl
{
    public RemotesComboboxControl()
    {
        InitializeComponent();
        InitializeComplete();
        AllowMultiselect = false;
    }

    public string SelectedRemote
    {
        get => comboBoxRemotes.Text;
        set => comboBoxRemotes.Text = value;
    }

    public bool AllowMultiselect
    {
        get;
        set
        {
            field = value;
            buttonSelectMultipleRemotes.Visible = field;
            if (field)
            {
                throw new NotImplementedException();
            }
        }
    }

    private void RemotesComboboxControl_Load(object sender, EventArgs e)
    {
        if (Site?.DesignMode is true)
        {
            return;
        }

        ConfigFileRemoteSettingsManager remotesManager = new(() => Module);
        comboBoxRemotes.DataSource = remotesManager.LoadRemotes(false).Select(x => x.Name).ToList();
    }
}
