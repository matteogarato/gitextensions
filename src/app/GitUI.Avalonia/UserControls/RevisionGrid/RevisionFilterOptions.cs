namespace GitUI.UserControls.RevisionGrid;

/// <summary>
///     The history filters that go beyond the text search of the revision grid.
/// </summary>
public sealed record RevisionFilterOptions
{
    public DateTime? DateFrom { get; set; }

    public DateTime? DateTo { get; set; }

    public string PathFilter { get; set; } = string.Empty;

    public string BranchFilter { get; set; } = string.Empty;

    public bool HideMergeCommits { get; set; }

    public bool IgnoreCase { get; set; } = true;

    /// <summary>
    ///     Gets an override for the commit limit, or <see langword="null" /> to use the configured default.
    ///     Zero means unlimited.
    /// </summary>
    public int? CommitsLimit { get; set; }

    public bool ShowOnlyFirstParent { get; set; }

    public bool ShowCurrentBranchOnly { get; set; }

    public bool ShowReflogReferences { get; set; }

    public bool SimplifyByDecoration { get; set; }

    /// <summary>
    ///     Gets a value indicating whether any of the options restricts the history.
    /// </summary>
    public bool IsActive
    {
        get => this != new RevisionFilterOptions();
    }

    /// <summary>
    ///     Turns a user-entered path into the quoted pathspec passed after <c>--</c> to <c>git log</c>.
    /// </summary>
    public static string BuildPathSpec(string? path)
    {
        string trimmed = path?.Trim() ?? string.Empty;
        return trimmed.Length == 0 ? string.Empty : trimmed.QuoteIfNotQuotedAndNe();
    }
}
