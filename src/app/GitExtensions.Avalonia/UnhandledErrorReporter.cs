using System.Diagnostics;
using System.Threading;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using GitUI.CommandsDialogs;
using GitUI.Compat;
using ShimApplication = GitExtensions.Shims.WinForms.Application;

namespace GitExtensions;

internal sealed class UnhandledErrorReporter : IDisposable
{
    private readonly Func<Exception, bool> _show;
    private bool _reporting;
    private bool _attached;

    public UnhandledErrorReporter(IClassicDesktopStyleApplicationLifetime desktop)
        : this(exception =>
        {
            return DispatcherPump.Wait(async () =>
            {
                UnhandledErrorWindow window = new(exception);
                Window? owner = desktop.MainWindow;
                if (owner is { IsVisible: true })
                {
                    await window.ShowDialog(owner);
                }
                else
                {
                    TaskCompletionSource closed = new();
                    window.Closed += (_, _) => closed.TrySetResult();
                    window.Show();
                    await closed.Task;
                }

                return true;
            });
        })
    {
    }

    internal UnhandledErrorReporter(Func<Exception, bool> show)
    {
        _show = show;
    }

    public void Attach()
    {
        if (_attached)
        {
            return;
        }

        Dispatcher.UIThread.UnhandledException += OnDispatcherException;
        ShimApplication.ThreadException += OnThreadException;
        _attached = true;
    }

    public void Dispose()
    {
        if (_attached)
        {
            Dispatcher.UIThread.UnhandledException -= OnDispatcherException;
            ShimApplication.ThreadException -= OnThreadException;
            _attached = false;
        }
    }

    private void OnDispatcherException(object sender, DispatcherUnhandledExceptionEventArgs args)
    {
        if (!args.Handled && TryReport(args.Exception))
        {
            args.Handled = true;
        }
    }

    private void OnThreadException(object? sender, ThreadExceptionEventArgs args)
    {
        if (!TryReport(args.Exception))
        {
            throw new InvalidOperationException("Could not report an unhandled application exception.", args.Exception);
        }
    }

    private bool TryReport(Exception exception)
    {
        Trace.TraceError(exception.ToString());
        if (_reporting)
        {
            return false;
        }

        _reporting = true;
        try
        {
            return _show(exception);
        }
        catch (Exception reportingException)
        {
            Trace.TraceError(reportingException.ToString());
            return false;
        }
        finally
        {
            _reporting = false;
        }
    }
}
