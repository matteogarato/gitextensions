using GitCommands.Git.Tag;

namespace GitCommands.Git.Extensions;

public static class TagOperationExtensions
{
    public static bool CanProvideMessage(this TagOperation operation)
    {
        return operation switch
        {
            TagOperation.Lightweight => false,
            TagOperation.Annotate or TagOperation.SignWithDefaultKey or TagOperation.SignWithSpecificKey => true,
            _ => throw new NotSupportedException($"Invalid tag operation: {operation}")
        };
    }
}
