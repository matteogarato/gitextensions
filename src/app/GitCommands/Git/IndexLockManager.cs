using System.IO.Abstractions;
using GitExtensions.Extensibility.Git;

namespace GitCommands.Git;

public interface IIndexLockManager
{
    /// <summary>
    ///     Determines whether the given repository has index.lock file.
    /// </summary>
    /// <returns><see langword="true" /> if index is locked; otherwise <see langword="false" />.</returns>
    bool IsIndexLocked();

    /// <summary>
    ///     Delete index.lock in the current working folder.
    /// </summary>
    /// <param name="includeSubmodules">
    ///     If <see langword="true" /> all submodules will be scanned for index.lock files and have them delete, if found.
    /// </param>
    /// <exception cref="FileDeleteException">Unable to delete specific index.lock.</exception>
    void UnlockIndex(bool includeSubmodules = true);
}

/// <summary>
///     Facilitates detection and deletion of index.lock files.
/// </summary>
public sealed class IndexLockManager(
    IGitModule module,
    IGitDirectoryResolver gitDirectoryResolver,
    IFileSystem fileSystem)
    : IIndexLockManager
{
    private const string _indexLock = "index.lock";

    public IndexLockManager(IGitModule module)
        : this(module, new GitDirectoryResolver(), new FileSystem())
    {
    }

    /// <summary>
    ///     Determines whether the given repository has index.lock file.
    /// </summary>
    /// <returns><see langword="true" /> if index is locked; otherwise <see langword="false" />.</returns>
    public bool IsIndexLocked()
    {
        string indexLockFile = Path.Join(gitDirectoryResolver.Resolve(module.WorkingDir), _indexLock);
        return fileSystem.File.Exists(indexLockFile);
    }

    /// <summary>
    ///     Delete index.lock in the current working folder.
    /// </summary>
    /// <param name="includeSubmodules">
    ///     If <see langword="true" /> all submodules will be scanned for index.lock files and have them delete, if found.
    /// </param>
    /// <exception cref="FileDeleteException">Unable to delete specific index.lock.</exception>
    public void UnlockIndex(bool includeSubmodules = true)
    {
        string workingFolderIndexLock = Path.Join(gitDirectoryResolver.Resolve(module.WorkingDir), _indexLock);
        if (!includeSubmodules)
        {
            DeleteIndexLock(workingFolderIndexLock);
            return;
        }

        // get the list of files to delete
        IReadOnlyList<string> submodules = module.GetSubmodulesLocalPaths();
        IEnumerable<string> list = submodules.Select(sm =>
        {
            string submodulePath = module.GetSubmoduleFullPath(sm);
            string submoduleIndexLock = Path.Join(gitDirectoryResolver.Resolve(submodulePath), _indexLock);
            return submoduleIndexLock;
        }).Union(new[] { workingFolderIndexLock });

        foreach (string indexLock in list)
        {
            DeleteIndexLock(indexLock);
        }
    }

    private void DeleteIndexLock(string fileName)
    {
        if (!fileSystem.File.Exists(fileName))
        {
            return;
        }

        try
        {
            fileSystem.File.Delete(fileName);
        }
        catch (Exception ex)
        {
            throw new FileDeleteException(fileName, ex);
        }
    }
}
