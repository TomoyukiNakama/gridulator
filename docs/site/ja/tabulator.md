# Tabulator との違い

Gridulator は、JavaScript のグリッド [Tabulator](https://tabulator.info/)（MIT ライセンス）の作りと動きを C# に移したものです。
このページは、Tabulator を使ったことがある人向けに、名前の対応と主な違いをまとめたものです。
Tabulator を知らない人は、読まなくてかまいません。

すべての違いの一覧は、リポジトリの [docs/DIFFERENCES.md](https://github.com/TomoyukiNakama/gridulator/blob/main/docs/DIFFERENCES.md) にあります。

## 名前の対応

| Tabulator | Gridulator |
|---|---|
| `new Tabulator("#table", { ... })` | コントロールを置き、`grid.Load(new TableOptions { ... })`。返る `GridTable` が表 |
| オプションのオブジェクト | `TableOptions`（表）と `ColumnDefinition`（列）のプロパティ。名前は Pascal 形式（`headerFilter` → `HeaderFilter`） |
| `columns: [{ title, field }]` | `Columns = new List<ColumnDefinition> { new("見出し", "Field") }` |
| `layout: "fitColumns"` | `Layout = LayoutMode.FitColumns` |
| `formatter: "money"`、`sorter: "number"` などの名前 | 同じ名前の文字列（`Formatter = "money"`） |
| `formatter: function(cell){ return "<b>...</b>"; }` | `FormatterFunction`。HTML ではなく、描く内容（`CellContent`）を返す |
| `formatterParams: { ... }` などの `*Params` | `ParamBag`（`new ParamBag().With("symbol", "¥")`）。キーの名前は同じ |
| `table.on("cellClick", fn)` | .NET のイベント（`table.CellClick += ...`） |
| `table.setFilter(...)`、`table.setSort(...)` | 機能ごとのプロパティのメソッド（`table.Filter.SetFilter(...)`、`table.Sort.SetSort(...)`） |
| `RowComponent`、`CellComponent`、`ColumnComponent` | `Row`、`Cell`、`Column` |
| Promise を返す関数 | `Task` を返すメソッド |
| CSS のテーマ | `GridTheme`（色・フォント・余白） |

## 主な違い

- **描き方:** HTML の要素を作らず、コントロールが自分で描きます。見えている行だけを描きます。
- **HTML は使えません。** 書式は `CellContent`（文字・図形・画像など）を返します。メニューとポップアップの中身は、文字か各 UI のコントロールです。
- **行のデータ:** 辞書（`IDictionary<string, object?>`）と、ふつうのクラスのオブジェクトの両方を使えます。
- **データの連動（ReactiveData）は既定でオン**です。`ObservableCollection<T>` などを渡すと、コレクションの変化が表に出ます。表での追加と削除も、コレクションに戻ります。
- **クリップボードは既定でオン**です（Tabulator はオフ）。
- **型による違い:** 項目の型に変換できない値（`int` の項目に `"abc"` など）は、編集で確定できません。
- **ファイル:** 書き出しは文字かバイト列を返し、取り込みは読んだ文字を受け取ります。ファイルを開く・保存するのはアプリです。

## まだ使えない機能

- サーバーからの読み込み（Ajax）、印刷、HTML の表からの取り込み、Spreadsheet
- PDF の書き出し（書き出す表を受け取り、好きなライブラリに渡せます）
- タッチ操作のイベント、セル・行の mouseMove などの細かいマウスのイベント
- 行を別の表に動かすこと
- 表示言語は英語と日本語の 2 つ（文言は差し替えられます）

ほかにも、一部だけ移した機能があります。くわしくは [docs/DIFFERENCES.md](https://github.com/TomoyukiNakama/gridulator/blob/main/docs/DIFFERENCES.md) の「まだ移植していない機能」を見てください。
