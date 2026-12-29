# Gridulator

Gridulator は、WinForms・WPF・Avalonia のアプリで使える表（データグリッド）のコントロールです。

まず、使う UI のチュートリアルを読んでください。機能ごとの説明は[機能ガイド](features/index.md)にあります。

- [WinForms のチュートリアル](tutorials/winforms.md)
- [WPF のチュートリアル](tutorials/wpf.md)
- [Avalonia のチュートリアル](tutorials/avalonia.md)
- [作業管理の画面を作る](tutorials/tracker-display.md): 上のどれかの次に読むもの。SQLite のデータベースとつながった画面を、3 ページで作ります

## できること

- 1 つの仕組み（`Gridulator.Core`）で、WinForms・WPF・Avalonia に同じ表を出します。
- 並べ替え、絞り込み、編集、入力チェック、グループ化、集計、ページ分け、ツリー表示、範囲選択とクリップボード、書き出しと取り込みなどができます。
- 見えている行だけを描くので、行が多くても軽く動きます。

## 対応環境

| UI | 対応する .NET |
|---|---|
| WinForms、WPF | .NET Framework 4.7.2 以上、.NET 8 以降 |
| Avalonia | .NET 8 以降 |

NuGet でプレビュー版を公開しています: [`Gridulator.WinForms`](https://www.nuget.org/packages/Gridulator.WinForms)、[`Gridulator.Wpf`](https://www.nuget.org/packages/Gridulator.Wpf)、[`Gridulator.Avalonia`](https://www.nuget.org/packages/Gridulator.Avalonia)。追加のしかたは[チュートリアル](tutorials/wpf.md)を見てください。

## 3 つの用語

| 用語 | 意味 |
|---|---|
| コントロール（`GridControl`） | 画面に置く部品。UI ごとに 1 つずつあります |
| 表（`GridTable`） | データと、並べ替えや選択などの状態を持つもの。コントロールの `Table` で取り出します |
| 列の定義（`ColumnDefinition`） | 列の見出し、表示する項目、幅、書式などの設定 |

## ほかのページ

- [逆引き](howto.md): 「〇〇したい」への短い答え
- [トラブルシューティング](troubleshooting.md): よくある困りごと
- [Tabulator との違い](tabulator.md): Tabulator を使ったことがある人向け
- [API リファレンス（英語）](../api/Gridulator.yml): すべての型とメンバー

[English documentation](../index.md)
