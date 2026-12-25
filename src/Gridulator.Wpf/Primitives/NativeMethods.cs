using System.Runtime.InteropServices;

namespace Gridulator.Wpf.Primitives;

/// <summary>Win32 functions WPF does not expose.</summary>
internal static class NativeMethods
{
    /// <summary>The system double-click time in milliseconds (WPF counts clicks with it, but does not expose it).</summary>
    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static extern int GetDoubleClickTime();
}
