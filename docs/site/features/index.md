# 機能ガイド

機能ガイドでは、Gridulator の機能を 1 ページに 1 つずつ説明します。
初めて使うときは、先に UI ごとのチュートリアル（[WinForms](../tutorials/winforms.md)、[WPF](../tutorials/wpf.md)、[Avalonia](../tutorials/avalonia.md)）を読んでください。

## 例の読み方

ほとんどの例は、表の設定（`TableOptions`）を作るだけのコードです。
作った設定は、コントロールの `Load` に渡して表を作ります。
`Load` は、表の本体（`GridTable`）を返します。並べ替えや絞り込みなどの操作は、この `GridTable` に対して行います。

```csharp
// WinForms / WPF / Avalonia で共通
GridTable table = grid.Load(options);
```

`TableOptions.Data` には、表示するデータを入れます。
WPF と Avalonia の `ItemsSource`、WinForms の `DataSource` を使う場合は、`Data` は空のままでかまいません。

例のデータは、チュートリアルと同じ商品の一覧です（`Product` クラス）。
例のコードは `samples/Docs/Shared/Features` にあり、3 つの UI のプロジェクトでコンパイルしています。
画像は WPF 版で撮っています。WinForms 版と Avalonia 版も、同じ表になります。

## 列の共通の定義

多くの例では、次の列を使います。

[!code-csharp[](../../../samples/Docs/Shared/Features/DocExample.cs#columns)]
