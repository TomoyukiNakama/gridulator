using System.Diagnostics;
using Gridulator.WinForms;

namespace Gridulator.Docs.WinForms.Features;

/// <summary>機能ガイド「イベント」: リンクのクリック（WinForms）。</summary>
public static class LinkClickedExample
{
    public static void Attach(GridControl grid)
    {
        // <linkclicked>
        // URL は自動では開かない。開くかどうかはアプリで決める
        grid.LinkClicked += (_, url) =>
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        // </linkclicked>
    }
}
