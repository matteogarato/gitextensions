using GitCommands.Settings;

namespace GitUI.UserManual;

public class SingleHtmlUserManual(string anchorName) : IProvideUserManual
{
    public static string Location
    {
        get
        {
            if (field is null)
            {
                string path = Path.Join(AppSettings.GetInstallDir()!, "help");
                Uri uri = new(path);
                field = uri.AbsolutePath;
            }

            return field;
        }
    }

    public string GetUrl()
    {
        return $"{Location}/index.html{(string.IsNullOrEmpty(anchorName) ? "" : "#")}{anchorName}";
    }
}
