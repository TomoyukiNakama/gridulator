using System.Diagnostics;
using Gridulator.WinForms;

namespace Gridulator.Docs.WinForms.Features;

/// <summary>Feature guide "Events": link clicks (WinForms).</summary>
public static class LinkClickedExample
{
    public static void Attach(GridControl grid)
    {
        // <linkclicked>
        // The URL is not opened automatically. The app decides whether to open it
        grid.LinkClicked += (_, url) =>
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        // </linkclicked>
    }
}
