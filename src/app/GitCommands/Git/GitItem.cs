using System.Diagnostics;
using GitExtensions.Extensibility.Git;

namespace GitCommands.Git;

[DebuggerDisplay("GitItem( {" + nameof(FileName) + "} )")]
public class GitItem : IObjectGitItem
{
    public GitItem(int mode, GitObjectType objectType, ObjectId objectId, string name)
    {
        Mode = mode;
        ObjectType = objectType;
        ObjectId = objectId;
        FileName = Name = name;
    }

    public string FileName { get; set; }
    public int Mode { get; }

    public ObjectId ObjectId { get; }
    public GitObjectType ObjectType { get; }
    public string Name { get; }

    public string Guid
    {
        get => ObjectId.ToString();
    }
}
