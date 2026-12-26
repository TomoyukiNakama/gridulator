# 逆引き（「〇〇したい」）

よくある「〇〇したい」に、短いコードで答えます。くわしい説明は、各項目の終わりにある機能ガイドのページを見てください。

コードの中の `table` は、表（`GridTable`）です。コントロールの `Load` が返す値か、コントロールの `Table` プロパティで取り出せます。
`grid` や `_grid` は、画面に置いたコントロール（`GridControl`）です。
例のデータは、商品（`Product`: Code, Name, Category, Price, Stock, Discontinued, ReleaseDate）の一覧です。

## 行を足して、その行までスクロールしたい

[!code-csharp[](../../../samples/Docs/Gridulator.Docs.Wpf/Features/RowsFeatureWindow.cs#scroll)]

WPF の例です。WinForms と Avalonia も同じ書き方です。→ [行の追加・削除・更新](features/rows.md)

## 選んだ行のデータを取りたい

[!code-csharp[](../../../samples/Docs/Shared/Features/HowToExamples.cs#selected)]

→ [行の選択](features/selection.md)

## 選んだ行を消したい

[!code-csharp[](../../../samples/Docs/Shared/Features/HowToExamples.cs#delete-selected)]

コレクションを `ItemsSource`（WinForms は `DataSource`）に渡しているときは、コレクションからも消えます。→ [行の追加・削除・更新](features/rows.md)

## 金額を「¥1,234」の形で出したい

[!code-csharp[](../../../samples/Docs/Shared/Features/HowToExamples.cs#yen)]

→ [表示の書式](features/formatters.md)

## 条件で文字の色を変えたい

[!code-csharp[](../../../samples/Docs/Shared/Features/HowToExamples.cs#color)]

→ [表示の書式](features/formatters.md)（「自分で書式を書く」）

## 編集できる列とできない列を分けたい・行によって編集を禁止したい

[!code-csharp[](../../../samples/Docs/Shared/Features/HowToExamples.cs#editable)]

→ [編集](features/editing.md)（「編集できるかどうかを決める」）

## 入力を 0 以上の整数に限りたい

[!code-csharp[](../../../samples/Docs/Shared/Features/HowToExamples.cs#validate)]

→ [入力チェック](features/validation.md)

## 絞り込んだ後の件数を出したい

[!code-csharp[](../../../samples/Docs/Shared/Features/HowToExamples.cs#count)]

`show` には、ステータスバーに文字を出す処理などを渡します。→ [絞り込み](features/filtering.md)（「絞り込んだことを知る」）

## 列の並び・幅・並べ替えを、次に起動したときに戻したい

[!code-csharp[](../../../samples/Docs/Shared/Features/HowToExamples.cs#persist)]

→ [状態の保存と復元](features/persistence.md)

## DataTable を表示・編集したい

[!code-csharp[](../../../samples/Docs/Gridulator.Docs.Wpf/Features/BindingFeatureWindow.cs#datatable)]

WPF の例です。WinForms は `DataSource` に `DataTable` をそのまま渡せます。→ [データの連動](features/binding.md)

## 別スレッドで取ってきたデータを表に出したい

[!code-csharp[](../../../samples/Docs/Gridulator.Docs.Wpf/Features/BindingFeatureWindow.cs#thread)]

WPF の例です。コレクションへの追加と削除は UI スレッドで行います。→ [データの連動](features/binding.md)（「スレッドの決まり」）

## 列を最初は隠しておき、後から出したい

[!code-csharp[](../../../samples/Docs/Shared/Features/HowToExamples.cs#hidden)]

→ [列の定義](features/columns.md)

## セルのダブルクリックで詳細画面を開きたい

[!code-csharp[](../../../samples/Docs/Shared/Features/HowToExamples.cs#double-click)]

`open` には、詳細画面を開く処理を渡します。→ [クリック等のイベント](features/events.md)

## 合計の行を出したい

[!code-csharp[](../../../samples/Docs/Shared/Features/HowToExamples.cs#total)]

→ [集計行](features/calculations.md)
