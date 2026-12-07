using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Headless.XUnit;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Threading;
using GitExtensions;
using GitUI.CommandsDialogs;
using Microsoft.VisualStudio.Threading;
using NSubstitute;
using ShimApplication = GitExtensions.Shims.WinForms.Application;

namespace GitUI.AvaloniaTests;

public sealed class UnhandledErrorReporterTests
{
    [AvaloniaFact]
    public void Attach_should_report_dispatcher_and_task_manager_exceptions()
    {
        List<Exception> reports = [];
        using UnhandledErrorReporter reporter = new(exception =>
        {
            reports.Add(exception);
            return true;
        });
        reporter.Attach();
        reporter.Attach();
        InvalidOperationException dispatcherError = new("dispatcher failure");
        InvalidOperationException taskError = new("task failure");
        Dispatcher.UIThread.Post(() => throw dispatcherError);
        Dispatcher.UIThread.RunJobs();
        ShimApplication.OnThreadException(taskError);
        reports.Should().Equal(dispatcherError, taskError);
        reporter.Dispose();
        Action afterDispose = () => ShimApplication.OnThreadException(taskError);
        afterDispose.Should().Throw<InvalidOperationException>().WithMessage("task failure");
        reports.Should().HaveCount(2);
    }

    [AvaloniaFact]
    public void Attach_should_not_suppress_errors_when_reporting_fails()
    {
        using UnhandledErrorReporter reporter = new(_ => throw new InvalidOperationException("reporting failed"));
        reporter.Attach();
        InvalidOperationException original = new("original failure");
        Action action = () => ShimApplication.OnThreadException(original);
        action.Should().Throw<InvalidOperationException>().WithInnerException<InvalidOperationException>()
            .WithMessage("original failure");
    }

    [AvaloniaFact]
    public void Attach_should_leave_dispatcher_exception_unhandled_if_dialog_fails()
    {
        using UnhandledErrorReporter reporter = new(_ => throw new InvalidOperationException("reporting failed"));
        reporter.Attach();
        bool wasHandled = true;
        Dispatcher.UIThread.UnhandledException += RecordFallback;
        try
        {
            Dispatcher.UIThread.Post(() => throw new InvalidOperationException("dispatcher error"));
            Dispatcher.UIThread.RunJobs();
            wasHandled.Should().BeFalse();
        }
        finally
        {
            Dispatcher.UIThread.UnhandledException -= RecordFallback;
        }

        return;

        void RecordFallback(object sender, DispatcherUnhandledExceptionEventArgs args)
        {
            wasHandled = args.Handled;
            args.Handled = true;
        }
    }

    [AvaloniaFact]
    public async Task Attach_should_receive_failures_from_FileAndForget()
    {
        ThreadHelper.JoinableTaskContext = new JoinableTaskContext();
        Exception? reported = null;
        using UnhandledErrorReporter reporter = new(exception =>
        {
            reported = exception;
            return true;
        });
        reporter.Attach();
        ThreadHelper.FileAndForget(() => throw new InvalidOperationException("background failure"));
        for (int i = 0; i < 200 && reported is null; i++)
        {
            await Task.Delay(10);
        }

        reported.Should().BeOfType<InvalidOperationException>().Which.Message.Should().Be("background failure");
    }

    [AvaloniaFact]
    public void Attach_should_show_report_for_thread_exception()
    {
        IClassicDesktopStyleApplicationLifetime desktop = Substitute.For<IClassicDesktopStyleApplicationLifetime>();
        Window owner = new();
        owner.Show();
        desktop.MainWindow.Returns(owner);
        using UnhandledErrorReporter reporter = new(desktop);
        reporter.Attach();
        string? details = null;
        try
        {
            Dispatcher.UIThread.Post(() =>
            {
                UnhandledErrorWindow dialog = owner.OwnedWindows.OfType<UnhandledErrorWindow>().Single();
                details = ((Grid)dialog.Content!).Children.OfType<TextBox>().Single().Text;
                dialog.Close();
            });
            ShimApplication.OnThreadException(new InvalidOperationException("reported failure"));
            details.Should().Contain("reported failure");
        }
        finally
        {
            owner.Close();
        }
    }

    [AvaloniaFact]
    public async Task UnhandledErrorWindow_should_show_and_copy_exception_details()
    {
        ThreadHelper.JoinableTaskContext = new JoinableTaskContext();
        InvalidOperationException exception = new("example error");
        UnhandledErrorWindow window = new(exception);
        try
        {
            window.Show();
            Grid grid = (Grid)window.Content!;
            TextBox details = grid.Children.OfType<TextBox>().Single();
            Button copy = grid.Children.OfType<StackPanel>().Single().Children.OfType<Button>().First();
            TextBlock status = grid.Children.OfType<TextBlock>().Single(item => item.Name == "lblErrorReportStatus");
            details.IsReadOnly.Should().BeTrue();
            details.Text.Should().Contain("example error");
            copy.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            for (int i = 0; i < 100 && status.Text != TranslatedStrings.UnhandledErrorCopied; i++)
            {
                await Task.Delay(10);
            }

            status.Text.Should().Be(TranslatedStrings.UnhandledErrorCopied);
            IClipboard clipboard = window.Clipboard ?? throw new InvalidOperationException("Clipboard is unavailable.");
            (await clipboard.TryGetTextAsync()).Should().Be(exception.ToString());
        }
        finally
        {
            window.Close();
        }
    }
}
