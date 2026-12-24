using Avalonia.Controls;
using Gridulator.Avalonia;

namespace Gridulator.Docs.Avalonia.Features;

/// <summary>Feature guide "Events": link clicks (Avalonia).</summary>
public static class LinkClickedExample
{
    public static void Attach(GridControl grid)
    {
        // <linkclicked>
        // The URL is not opened automatically. The app decides whether to open it
        grid.LinkClicked += async (_, url) =>
        {
            if (TopLevel.GetTopLevel(grid) is { } top)
            {
                await top.Launcher.LaunchUriAsync(new Uri(url));
            }
        };
        // </linkclicked>
    }
}
