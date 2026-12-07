using System.Text;
using GitExtensions.Extensibility.Git;

namespace GitUI.UserControls.RevisionGrid;

public sealed class ArtificialCommitChangeCount
{
    /// <summary>
    ///     If the count is valid (i.e. not: updating, unknown (i.e. a modal form) or unused).
    /// </summary>
    public bool DataValid { get; private set; }

    /// <summary>
    ///     Number of changed files.
    /// </summary>
    public IReadOnlyList<GitItemStatus> Changed { get; private set; } = [];

    /// <summary>
    ///     Number of new files.
    /// </summary>
    public IReadOnlyList<GitItemStatus> New { get; private set; } = [];

    /// <summary>
    ///     Number of deleted files.
    /// </summary>
    public IReadOnlyList<GitItemStatus> Deleted { get; private set; } = [];

    /// <summary>
    ///     Number of submodules where the commit has changed
    ///     (regardless if they are dirty or not).
    /// </summary>
    public IReadOnlyList<GitItemStatus> SubmodulesChanged { get; private set; } = [];

    /// <summary>
    ///     Number of dirty submodules (with changes that are not committed)
    ///     (regardless if the commit is changed or not).
    /// </summary>
    public IReadOnlyList<GitItemStatus> SubmodulesDirty { get; private set; } = [];

    /// <summary>
    ///     Any valid change in any category.
    /// </summary>
    public bool HasChanges
    {
        get =>
            DataValid
            && ((Changed?.Count ?? 0) > 0
                || (New?.Count ?? 0) > 0
                || (Deleted?.Count ?? 0) > 0
                || (SubmodulesChanged?.Count ?? 0) > 0
                || (SubmodulesDirty?.Count ?? 0) > 0);
    }

    /// <summary>
    ///     Update the change count.
    /// </summary>
    /// <param name="items">Git items.</param>
    public void Update(IReadOnlyList<GitItemStatus>? items)
    {
        if (items is not null)
        {
            DataValid = true;
            Changed = items.Where(item => item is { IsNew: false, IsDeleted: false, IsSubmodule: false }).ToList();
            New = items.Where(item => item is { IsNew: true, IsSubmodule: false }).ToList();
            Deleted = items.Where(item => item is { IsDeleted: true, IsSubmodule: false }).ToList();
            SubmodulesChanged = items.Where(item => item is { IsSubmodule: true, IsChanged: true }).ToList();
            SubmodulesDirty = items.Where(item => item is { IsSubmodule: true, IsDirty: true }).ToList();
        }
        else
        {
            DataValid = false;
            Changed = [];
            New = [];
            Deleted = [];
            SubmodulesChanged = [];
            SubmodulesDirty = [];
        }
    }

    /// <summary>
    ///     Summary for the changes, limited if too big.
    /// </summary>
    /// <returns>string with changes.</returns>
    public string GetSummary()
    {
        StringBuilder builder = new();

        // TODO use translation strings here
        Append(Changed, "changed file");
        Append(Deleted, "deleted file");
        Append(New, "new file");
        Append(SubmodulesChanged, "changed submodule");
        Append(SubmodulesDirty, "dirty submodule");

        return builder.ToString();

        void Append(IReadOnlyList<GitItemStatus> items, string singular)
        {
            if (items?.Count is not > 0)
            {
                return;
            }

            if (builder.Length != 0)
            {
                builder.AppendLine();
            }

            builder.Append($"{items.Count} {singular}{(items.Count == 1 ? "" : "s")}")
                .AppendLine();

            const int maxItems = 5;

            for (int i = 0; i < maxItems && i < items.Count; i++)
            {
                builder.Append("- ").AppendLine(items[i].Name);
            }

            if (items.Count > maxItems)
            {
                int unlistedCount = items.Count - maxItems;
                builder.Append("- (").Append(unlistedCount).Append(" more file");
                if (unlistedCount != 1)
                {
                    builder.Append('s');
                }

                builder.Append(')').AppendLine();
            }
        }
    }
}
