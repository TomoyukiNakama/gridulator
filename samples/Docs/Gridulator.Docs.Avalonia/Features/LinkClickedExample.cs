using Avalonia.Controls;
using Gridulator.Avalonia;

namespace Gridulator.Docs.Avalonia.Features;

/// <summary>機能ガイド「イベント」: リンクのクリック（Avalonia）。</summary>
public static class LinkClickedExample
{
    public static void Attach(GridControl grid)
    {
        // <linkclicked>
        // URL は自動では開かない。開くかどうかはアプリで決める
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
