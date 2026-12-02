using System.Runtime.InteropServices;

namespace GitUI.Interops;

internal static partial class NativeMethods
{
    [DllImport(Libraries.WinInet)]
    public static extern bool InternetGetConnectedState(out int description, int reservedValue);
}
