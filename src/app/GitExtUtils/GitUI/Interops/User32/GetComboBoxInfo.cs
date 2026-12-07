using System.Runtime.InteropServices;
using GitUI.Interops;

namespace GitExtUtils.GitUI.Interops.User32;

internal static partial class NativeMethods
{
    [DllImport("user32.dll", SetLastError = true, ExactSpelling = true)]
    internal static extern unsafe Interop.Bool GetComboBoxInfo(nint hWnd,
        Interops.NativeMethods.Comboboxinfo* pcbi);
}
