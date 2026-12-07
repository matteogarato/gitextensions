using GitExtensions.Extensibility;
using GitExtensions.Extensibility.Git;

namespace GitUI.CommandsDialogs;

internal sealed record CommitSignatureInfo(string Status, string Details);

internal static class CommitSignatureWorkflow
{
    public static async Task<CommitSignatureInfo> LoadAsync(
        IGitModule module, ObjectId revision, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(module);
        if (revision.IsZeroOrArtificial)
        {
            throw new ArgumentException("A real revision is required.", nameof(revision));
        }

        // Keep status and verification details together, and do not treat a failed Git command as unsigned.
        GitArgumentBuilder arguments = new("log")
        {
            "--no-show-signature", "--format=\"%G?%n%GG\"", "-1", revision.ToString()
        };
        ExecutionResult result =
            await module.GitExecutable.ExecuteAsync(arguments, cancellationToken: cancellationToken);
        return Parse(result.StandardOutput);
    }

    internal static CommitSignatureInfo Parse(string output)
    {
        int separator = output.IndexOf('\n');
        if (separator < 0)
        {
            throw new InvalidDataException("Git did not return a signature status.");
        }

        string code = output[..separator].TrimEnd('\r');
        string status = code switch
        {
            "N" => TranslatedStrings.SignatureNone,
            "G" => TranslatedStrings.SignatureGood,
            "U" => TranslatedStrings.SignatureUnknownTrust,
            "B" => TranslatedStrings.SignatureBad,
            "E" => TranslatedStrings.SignatureUnverifiable,
            "X" => TranslatedStrings.SignatureExpired,
            "Y" => TranslatedStrings.SignatureKeyExpired,
            "R" => TranslatedStrings.SignatureKeyRevoked,
            _ => throw new InvalidDataException($"Unknown Git signature status: '{code}'.")
        };
        return new CommitSignatureInfo(status, output[(separator + 1)..].TrimEnd('\r', '\n'));
    }
}
