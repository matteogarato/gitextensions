using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using GitCommands.Git;
using GitCommands.Settings;
using GitCommands.UserRepositoryHistory;
using GitExtensions.Extensibility.Git;
using GitExtUtils;
using GitExtUtils.GitUI;
using GitUI;
using GitUI.CommandsDialogs;
using GitUI.Compat;
using GitUIPluginInterfaces;
using Microsoft.VisualStudio.Threading;

namespace GitExtensions;

public class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // The JoinableTaskContext must capture Avalonia's UI SynchronizationContext —
            // the twin of the `using (new Form())` trick in the WinForms Program.
            AvaloniaSynchronizationContext.InstallIfNeeded();
            ThreadHelper.JoinableTaskContext = new JoinableTaskContext();

            ShimServices.Install(desktop);
            UnhandledErrorReporter reporter = new(desktop);
            reporter.Attach();
            desktop.Exit += (_, _) => reporter.Dispose();

            AppSettings.LoadSettings();
            ManagedExtensibility.Initialise(userPluginsPath: AppSettings.UserPluginsPath);
            ThemePreference.Apply(AppSettings.ThemeId);

            string[] args = Environment.GetCommandLineArgs();
            GitModule module = new(Program.ServiceContainer.GetRequiredService<IGitExecutorProvider>(),
                GetWorkingDir(args));
            if (module.IsValidGitWorkingDir())
            {
                AppSettings.RecentWorkingDir = module.WorkingDir;
                ThreadHelper.JoinableTaskFactory.Run(() =>
                    RepositoryHistoryManager.Locals.AddAsMostRecentAsync(module.WorkingDir));
            }

            desktop.MainWindow = new FormBrowse(Program.ServiceContainer, module);
        }

        base.OnFrameworkInitializationCompleted();
    }

    // Twin of GitExtensions/Program.cs GetWorkingDir (keep in sync on upstream drift).
    private static string? GetWorkingDir(string[] args)
    {
        string? workingDir = null;

        if (args.Length >= 3)
        {
            // there is bug in .net
            // while parsing command line arguments, it unescapes " incorrectly
            // https://github.com/gitextensions/gitextensions/issues/3489
            string dirArg = args[2].TrimEnd('"');
            if (!string.IsNullOrWhiteSpace(dirArg))
            {
                if (!Directory.Exists(dirArg))
                {
                    dirArg = Path.GetDirectoryName(dirArg)!;
                }

                workingDir = GitModule.TryFindGitWorkingDir(dirArg);

                if (Directory.Exists(workingDir))
                {
                    workingDir = Path.GetFullPath(workingDir);
                }
            }
        }

        switch (args.Length)
        {
            case <= 1 when workingDir is null && AppSettings.StartWithRecentWorkingDir:
                {
                    if (GitModule.IsValidGitWorkingDir(AppSettings.RecentWorkingDir))
                    {
                        workingDir = AppSettings.RecentWorkingDir;
                    }

                    break;
                }
            case > 1 when workingDir is null:
                // If no working dir is yet found, try to find one relative to the current working directory.
                // This allows the `fileeditor` command to discover repository configuration which is
                // required for core.commentchar support.
                workingDir = GitModule.TryFindGitWorkingDir(Environment.CurrentDirectory);
                break;
        }

        return workingDir;
    }
}
