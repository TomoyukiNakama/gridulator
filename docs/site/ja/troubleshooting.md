# トラブルシューティング

よくある困りごとと、その原因と直し方です。

## 表に何も表示されない

- **表もデータも渡していない:** コントロールを置いただけでは、何も表示されません。
  `ItemsSource`（WinForms は `DataSource`）にコレクションを入れるか、`Load` で表の設定を渡してください。→ [チュートリアル](tutorials/wpf.md)
- **列がない:** `Load` に渡した `TableOptions` に `Columns` がなく、`AutoColumns` も `false` だと、列が 1 つもありません。
  `Columns` を書くか、`AutoColumns = true` にしてください。→ [列の定義](features/columns.md)
- **WPF でテンプレートを置き換えた:** 置き換えたテンプレートには、`PART_Surface` という名前の `GridSurface` が必要です。表はそこに描かれます。→ [見た目（テーマ）](features/theme.md)

## 表の高さが決まらない（WPF・Avalonia）

`StackPanel` の中や、`ScrollViewer` の中など、高さに制限のない所に置くと、表は幅 400・高さ 300 の大きさになります。
表は自分でスクロールするので、`Grid` の行（`*` の高さ）など、大きさが決まる所に置いてください。

## コレクションを変えても、表が変わらない

- **`List<T>` や配列を渡している:** これらは、足したり消したりしたことを知らせません。
  `ObservableCollection<T>`（WinForms は `BindingList<T>` も）を使うか、表の `AddRow`・`DeleteRow` などで変えてください。→ [データの連動](features/binding.md)
- **`ReactiveData = false` にしている:** 連動をやめているので、表はコレクションを追いかけません。

## 項目の値を変えても、表示が変わらない

項目のクラスが `INotifyPropertyChanged` を実装していないと、表は値が変わったことを知りません。
`INotifyPropertyChanged` を実装するか、表の行の `Update` で値を変えてください。→ [行の追加・削除・更新](features/rows.md)

## 「The data shown in the grid was changed from a thread other than the UI thread.」の例外が出る

コレクションへの追加・削除・入れ替えを、UI スレッド以外で行いました。
これらは UI スレッドで行ってください（WPF は `Dispatcher.Invoke`、WinForms は `Control.Invoke`、Avalonia は `Dispatcher.UIThread.Post` など）。
項目のプロパティの値の変更は、どのスレッドからでもかまいません。→ [データの連動](features/binding.md)（「スレッドの決まり」）

## .NET Framework のプロジェクトで Avalonia 版が使えない

Avalonia 版（`Gridulator.Avalonia`）は .NET 8 以降だけで動きます。.NET Framework 4.7.2 以上では、WinForms 版か WPF 版を使ってください。

## 編集した値が DataTable に入らない・空の値の扱いがわからない

- WPF の `ItemsSource` には、`DataTable` ではなく `DataTable.DefaultView` を渡します。WinForms の `DataSource` には `DataTable` をそのまま渡せます。
- 列の型（`DataColumn.DataType`）に変換できない値は、編集で確定できません。エディタが開いたままになり、`ValidationFailed` が起きます。
- `DBNull` は、表では値なし（null）として扱い、空で表示します。表で値を消すと、`DataTable` には `DBNull` が入ります。

→ [データの連動](features/binding.md)

## 打った値が確定しない

項目の型に変換できない値（数の項目に文字など）や、入力チェック（`Validators`）に合わない値は、確定できません。
エディタは開いたままになります。Esc で編集をやめると、元の値に戻ります。→ [入力チェック](features/validation.md)
