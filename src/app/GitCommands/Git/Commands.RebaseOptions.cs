namespace GitCommands.Git;

public static partial class Commands
{
    public record RebaseOptions
    {
        public string? BranchName { get; set; }
        public string? From { get; set; }
        public string? OnTo { get; set; }

        // Common options
        public bool Interactive { get; set; }
        public bool PreserveMerges { get; set; }
        public bool AutoSquash { get; set; }
        public bool AutoStash { get; set; }
        public bool IgnoreDate { get; set; }
        public bool CommitterDateIsAuthorDate { get; set; }
        public bool? UpdateRefs { get; set; }
        public bool SupportRebaseMerges { get; set; } = true;
    }
}
