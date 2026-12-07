namespace GitUI.NBugReports;

internal struct OperationInfo
{
    /// <summary>
    ///     Indicates whether the operation that caused the exception was an external operation.
    /// </summary>
    public bool IsExternalOperation { get; set; }

    /// <summary>
    ///     Indicates whether the operation that caused the exception was a user configured external operation.
    /// </summary>
    public bool IsUserExternalOperation { get; set; }

    /// <summary>
    ///     Indicates whether the operation that caused the exception is terminating the application.
    /// </summary>
    public bool IsTerminating { get; set; }

    public readonly TaskDialogIcon Icon
    {
        get => IsExternalOperation || IsUserExternalOperation ? TaskDialogIcon.Warning : TaskDialogIcon.Error;
    }
}
