# 機能ガイド

機能ガイドでは、Gridulator の機能を 1 ページに 1 つずつ説明します。
初めて使うときは、先に UI ごとのチュートリアル（[WinForms](../tutorials/winforms.md)、[WPF](../tutorials/wpf.md)、[Avalonia](../tutorials/avalonia.md)）を読んでください。

## ページの一覧

### 列と表示

- [列の定義](columns.md)
- [列の幅とレイアウト](layout.md)
- [列の固定](frozen.md)
- [表示の書式](formatters.md)
- [ツールチップ](tooltips.md)

### 並べ替え・絞り込み・編集

- [並べ替え](sorting.md)
- [絞り込み（フィルタ）](filtering.md)
- [編集](editing.md)
- [入力チェック](validation.md)
- [元に戻す・やり直し](history.md)

### 行のまとめ方

- [行の選択](selection.md)
- [セルの範囲選択](ranges.md)
- [グループ化](grouping.md)
- [集計行](calculations.md)
- [ページ分け](pagination.md)
- [ツリー表示](data-tree.md)
- [行の固定](frozen-rows.md)

### データ

- [データ連動](binding.md)
- [行の追加・削除・更新](rows.md)
- [行の移動](move-rows.md)
- [クリップボード](clipboard.md)
- [書き出し](export.md)
- [取り込み](import.md)
- [状態の保存と復元](persistence.md)

### 見た目とそのほか

- [見た目（テーマ）](theme.md)
- [表示言語](localization.md)
- [クリック等のイベント](events.md)
- [メニューとポップアップ](menus.md)

## 例の読み方

ほとんどの例は、表の設定（`TableOptions`）を作るだけのコードです。
作った設定は、コントロールの `Load` に渡して表を作ります。
`Load` は、表の本体（`GridTable`）を返します。並べ替えや絞り込みなどの操作は、この `GridTable` に対して行います。

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Wpf/Features/RowsFeatureWindow.cs#load)]

`TableOptions.Data` には、表示するデータを入れます。
WPF と Avalonia の `ItemsSource`、WinForms の `DataSource` を使う場合は、`Data` は空のままでかまいません。

例のデータは、チュートリアルと同じ商品の一覧です（`Product` クラス）。
例のコードは `samples/Docs/Shared/Features` にあり、3 つの UI のプロジェクトでコンパイルしています。
画像は WPF 版で撮っています。WinForms 版と Avalonia 版も、同じ表になります。

## 列の共通の定義

多くの例では、次の列を使います。

[!code-csharp[](../../../../samples/Docs/Shared/Features/DocExample.cs#columns)]
