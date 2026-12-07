using GitExtensions.Extensibility;
using GitExtensions.Extensibility.Git;

namespace GitUI.CommandsDialogs;

internal static class SparseCheckoutWorkflow
{
    public static async Task<bool> IsEnabledAsync(IGitModule module, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(module);
        ExecutionResult result = await module.GitExecutable.ExecuteAsync(
            new GitArgumentBuilder("config") { "--type=bool", "--get", "core.sparseCheckout" },
            throwOnErrorExit: false, cancellationToken: cancellationToken);
        if (result.ExitCode == 1)
        {
            return false;
        }

        result.ThrowIfErrorExit();
        return result.StandardOutput.Trim() switch
        {
            "true" => true,
            "false" => false,
            _ => throw new InvalidDataException("Git returned an invalid sparse checkout setting.")
        };
    }
}
