using GitCommands.Git;
using GitExtensions.Extensibility.Git;

namespace GitUI.UserControls.RevisionGrid.Columns;

public sealed class NestledVirtualRef(IGitRef gitRef, string completeName, bool trackingBranchIsGone) : IGitRef
{
    public bool TrackingBranchIsGone
    {
        get => trackingBranchIsGone;
    }

    public string Name { get; } = GitRef.ParseName(completeName);

    /// <summary>
    ///     <see cref="ObjectId" /> of a nestled ref is always default/zero.
    /// </summary>
    public ObjectId ObjectId
    {
        get => default;
    }

    public string? Guid
    {
        get => null;
    }

    public string CompleteName
    {
        get => completeName;
    }

    public string LocalName
    {
        get => GitRef.ComputeLocalName(IsRemote, Remote, Name);
    }

    /// <summary>
    ///     The tracked local branch name as on the remote for <see cref="IsHead" />,
    ///     or the tracking local branch for <see cref="IsRemote" />.
    /// </summary>
    public string MergeWith
    {
        get => gitRef.LocalName;
        set => throw new NotSupportedException();
    }

    public string Remote
    {
        get => gitRef.TrackingRemote;
    }

    public string TrackingRemote
    {
        get => gitRef.Remote;
        set => throw new NotSupportedException();
    }

    public bool IsHead
    {
        get => gitRef.IsRemote;
    }

    public bool IsRemote
    {
        get => gitRef.IsHead;
    }

    public bool IsTag
    {
        get => false;
    }

    public bool IsStash
    {
        get => false;
    }

    public bool IsDereference
    {
        get => false;
    }

    public bool IsSelected { get; set; }
    public bool IsSelectedHeadMergeSource { get; set; }

    public bool IsBisect
    {
        get => false;
    }

    public bool IsBisectGood
    {
        get => false;
    }

    public bool IsBisectBad
    {
        get => false;
    }

    public IGitModule Module
    {
        get => gitRef.Module;
    }

    public bool IsTrackingRemote(IGitRef? remote)
    {
        return remote is not null && IsHead && remote.IsRemote
               && MergeWith == remote.LocalName && TrackingRemote == remote.Remote;
    }

    public override bool Equals(object? obj)
    {
        return obj is NestledVirtualRef other && CompleteName == other.CompleteName;
    }

    public override int GetHashCode()
    {
        return completeName.GetHashCode();
    }

    public override string ToString()
    {
        return $"NestledVirtualRef: {CompleteName}";
    }
}
