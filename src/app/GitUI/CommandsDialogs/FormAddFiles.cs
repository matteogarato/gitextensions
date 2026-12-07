using GitExtensions.Extensibility.Git;
using GitUI.HelperDialogs;

namespace GitUI.CommandsDialogs;

public sealed partial class FormAddFiles : GitModuleForm
{
    public FormAddFiles(IGitUiCommands commands, string? addFile = null)
        : base(commands)
    {
        InitializeComponent();
        InitializeComplete();
        Filter.Text = addFile ?? ".";
    }

    private void ShowFilesClick(object sender, EventArgs e)
    {
        string arguments = $"add --dry-run{(force.Checked ? " -f" : "")} {Filter.Text}";
        FormProcess.ShowDialog(this, UiCommands, arguments, Module.WorkingDir, null, false);
    }

    private void AddFilesClick(object sender, EventArgs e)
    {
        string arguments = $"add{(force.Checked ? " -f" : "")} {Filter.Text}";
        if (FormProcess.ShowDialog(this, UiCommands, arguments, Module.WorkingDir, null, false))
        {
            Close();
        }
    }
}
