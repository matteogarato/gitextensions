using System.Text.RegularExpressions;
using GitCommands;
using GitExtensions.Extensibility;
using GitExtensions.Extensibility.Git;

namespace GitUI.CommandsDialogs;

/// <summary>
///     The options chosen by the user for a commit.
/// </summary>
public sealed record CommitRequest(
    string Message,
    bool Amend,
    bool SignOff,
    bool NoVerify,
    string Author = "",
    bool? GpgSign = null,
    string GpgKeyId = "",
    bool ResetAuthor = false,
    bool UsingCommitTemplate = false,
    string TemplateText = "",
    bool PushAfterCommit = false,
    bool UseExplicitCommitMessage = true);

/// <summary>
///     A previously used commit message and its one-line display text.
/// </summary>
public sealed record CommitMessageHistoryItem(string Message, string Preview);

internal enum AutosquashCommitKind
{
    Fixup,
    Squash,
    Amend
}

/// <summary>
///     Validates a <see cref="CommitRequest" /> and maps it onto the shared <see cref="Commands.Commit" /> builder,
///     so the Avalonia UI uses the same git semantics as the WinForms commit dialog.
/// </summary>
public static partial class CommitWorkflow
{
    private const string _amendCommitPrefix = "amend!";
    private const string _fixupCommitPrefix = "fixup!";
    private const string _squashCommitPrefix = "squash!";
    private static readonly TimeSpan _templateRegexTimeout = TimeSpan.FromSeconds(1);

    [GeneratedRegex(@"\{\{(?<pattern>.*?)\}\}(?:\[(?<index>\d+)\])?", RegexOptions.ExplicitCapture)]
    private static partial Regex TemplatePlaceholderRegex();

    internal static string CreateAutosquashMessage(GitRevision revision, AutosquashCommitKind kind)
    {
        ArgumentNullException.ThrowIfNull(revision);
        string prefix = kind switch
        {
            AutosquashCommitKind.Fixup => _fixupCommitPrefix,
            AutosquashCommitKind.Squash => _squashCommitPrefix,
            AutosquashCommitKind.Amend => _amendCommitPrefix,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        string subject = revision.Subject.StartsWith(prefix, StringComparison.Ordinal)
            ? revision.Subject
            : $"{prefix} {revision.Subject}";

        if (kind is not AutosquashCommitKind.Amend)
        {
            return subject;
        }

        string body = revision.Body ??
                      throw new InvalidOperationException("The selected commit message was not loaded.");
        return $"{subject}{Environment.NewLine}{Environment.NewLine}{body}";
    }

    internal static bool IsFixupOrSquashMessage(string message)
    {
        return message.StartsWith(_fixupCommitPrefix, StringComparison.Ordinal)
               || message.StartsWith(_squashCommitPrefix, StringComparison.Ordinal);
    }

    internal static bool IsAutosquashMessage(string message)
    {
        return IsFixupOrSquashMessage(message)
               || message.StartsWith(_amendCommitPrefix, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Expands regex placeholders against the current branch in a commit template.
    /// </summary>
    /// <param name="template">The selected template.</param>
    /// <param name="branchName">The current branch name.</param>
    /// <returns>The expanded template text.</returns>
    public static string ExpandTemplate(CommitTemplateItem template, string branchName)
    {
        string message = template.Text;
        if (!template.IsRegex)
        {
            return message;
        }

        foreach (Match placeholder in TemplatePlaceholderRegex().Matches(template.Text))
        {
            string pattern = placeholder.Groups["pattern"].Value;
            int groupIndex = int.TryParse(placeholder.Groups["index"].ValueSpan, out int parsedIndex) ? parsedIndex : 1;
            Match match = Regex.Match(branchName, pattern, RegexOptions.None, _templateRegexTimeout);
            string replacement = match.Success && groupIndex < match.Groups.Count
                ? match.Groups[groupIndex].Value
                : string.Empty;
            message = message.Replace(placeholder.Value, replacement, StringComparison.Ordinal);
        }

        return message;
    }

    /// <summary>
    ///     Returns a user-facing error if the commit cannot be created, otherwise <see langword="null" />.
    /// </summary>
    public static string? Validate(CommitRequest request, int stagedCount, bool isMergeInProgress,
        bool hasUnresolvedConflicts)
    {
        if (hasUnresolvedConflicts)
        {
            return TranslatedStrings.UnresolvedConflicts;
        }

        if (request.UseExplicitCommitMessage
            && (string.IsNullOrWhiteSpace(request.Message)
                || (request.UsingCommitTemplate && request.Message == request.TemplateText)))
        {
            return TranslatedStrings.EnterCommitMessageError;
        }

        // An amend may only change the message and a merge commit may legitimately have nothing staged.
        if (stagedCount == 0 && !request.Amend && !isMergeInProgress)
        {
            return TranslatedStrings.NoStagedChangesError;
        }

        return null;
    }

    public static ArgumentString BuildCommand(
        CommitRequest request,
        int stagedCount,
        string commitMessagePath,
        Func<string?, string?> getPathForGitExecution)
    {
        return Commands.Commit(
            request.Amend,
            request.SignOff,
            request.Author,
            request.UseExplicitCommitMessage,
            request.UseExplicitCommitMessage ? commitMessagePath : null,
            getPathForGitExecution,
            request.NoVerify,
            request.GpgSign,
            request.GpgKeyId,
            stagedCount == 0,
            request.ResetAuthor);
    }

    /// <summary>
    ///     Returns warnings for configured commit-message validation rules.
    /// </summary>
    /// <param name="message">The commit message to validate.</param>
    /// <returns>The validation warnings that require confirmation.</returns>
    public static IReadOnlyList<string> GetMessageValidationWarnings(string message)
    {
        List<string> warnings = [];
        string[] lines = message.Split(Delimiters.NewLines, StringSplitOptions.RemoveEmptyEntries);

        if (AppSettings.CommitValidationMaxCntCharsFirstLine > 0
            && lines.Length > 0
            && lines[0].Length > AppSettings.CommitValidationMaxCntCharsFirstLine)
        {
            warnings.Add(TranslatedStrings.CommitMsgFirstLineInvalid);
        }

        if (AppSettings.CommitValidationMaxCntCharsPerLine > 0)
        {
            foreach (string line in lines)
            {
                if (line.Length > AppSettings.CommitValidationMaxCntCharsPerLine)
                {
                    warnings.Add(string.Format(TranslatedStrings.CommitMsgLineInvalid, line));
                }
            }
        }

        if (AppSettings.CommitValidationSecondLineMustBeEmpty)
        {
            string[] allLines = message.Split(Delimiters.NewLines, StringSplitOptions.None);
            if (allLines.Length > 2 && allLines[1].Length > 0)
            {
                warnings.Add(TranslatedStrings.CommitMsgSecondLineNotEmpty);
            }
        }

        if (!string.IsNullOrEmpty(AppSettings.CommitValidationRegEx)
            && !message.StartsWith(_fixupCommitPrefix, StringComparison.Ordinal)
            && !message.StartsWith(_squashCommitPrefix, StringComparison.Ordinal)
            && !Regex.IsMatch(GetTextToValidate(message), AppSettings.CommitValidationRegEx,
                RegexOptions.None, TimeSpan.FromSeconds(1)))
        {
            warnings.Add(TranslatedStrings.CommitMsgRegExNotMatched);
        }

        return warnings;

        static string GetTextToValidate(string text)
        {
            if (!text.StartsWith(_amendCommitPrefix, StringComparison.Ordinal)
                || !text.ContainsAny(Delimiters.LineFeedAndCarriageReturnSearchValues))
            {
                return text;
            }

            string[] lines = text.Split(Delimiters.NewLines, StringSplitOptions.None);
            if (lines.Length > 2 && lines[1].Length == 0)
            {
                return string.Join(Environment.NewLine, lines.AsSpan(2));
            }

            return text;
        }
    }

    /// <summary>
    ///     Builds a distinct, bounded history list with the last saved message first.
    /// </summary>
    /// <param name="previousMessages">Messages read from repository history.</param>
    /// <param name="lastMessage">The last message saved by the application.</param>
    /// <param name="maxCount">The maximum number of messages to return.</param>
    /// <returns>The messages and their one-line previews.</returns>
    public static IReadOnlyList<CommitMessageHistoryItem> BuildMessageHistory(
        IEnumerable<string?> previousMessages,
        string lastMessage,
        int maxCount)
    {
        if (maxCount <= 0)
        {
            return [];
        }

        List<string> messages =
        [
            .. previousMessages
                .Where(message => !string.IsNullOrWhiteSpace(message))
                .Select(message => message?.TrimEnd('\r', '\n') ?? string.Empty)
                .Distinct(StringComparer.Ordinal)
                .Take(maxCount)
        ];

        if (!string.IsNullOrWhiteSpace(lastMessage))
        {
            string normalizedLastMessage = lastMessage.TrimEnd('\r', '\n');
            messages.RemoveAll(message => message == normalizedLastMessage);
            messages.Insert(0, normalizedLastMessage);
            if (messages.Count > maxCount)
            {
                messages.RemoveAt(maxCount);
            }
        }

        return messages.Select(message => new CommitMessageHistoryItem(
                message,
                message.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty))
            .ToArray();
    }
}
