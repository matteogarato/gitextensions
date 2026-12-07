namespace GitUI.Shells;

public abstract class ShellDescriptor : IShellDescriptor
{
    /// <inheritdoc />
    protected string? ExecutableCommandLine { get; set; }

    /// <inheritdoc />
    protected string ExecutableName { get; set; } = null!;

    /// <inheritdoc />
    protected string? ExecutablePath { get; set; }

    /// <inheritdoc />
    protected Image Icon { get; set; } = null!;

    /// <inheritdoc />
    protected string Name { get; set; } = null!;

    /// <inheritdoc />
    public string? ExecutableCommandLine
    {
        get => ExecutableCommandLine;
    }

    /// <inheritdoc />
    public string ExecutableName
    {
        get => ExecutableName;
    }

    /// <inheritdoc />
    public string? ExecutablePath
    {
        get => ExecutablePath;
    }

    /// <inheritdoc />
    public bool HasExecutable
    {
        get => ExecutablePath is not null;
    }

    /// <inheritdoc />
    public Image Icon
    {
        get => Icon;
    }

    /// <inheritdoc />
    public string Name
    {
        get => Name;
    }

    /// <inheritdoc />
    public abstract string GetChangeDirCommand(string path);
}
