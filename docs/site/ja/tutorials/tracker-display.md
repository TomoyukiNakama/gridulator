# 作業管理の画面を作る (1): データベースを読んで 3 つの表に出す

ここからの 3 ページでは、データベースとつながった「作業管理」の画面を作ります。
データベースは SQLite、読み書きは Dapper を使います。
SQLite は 1 つのファイルに保存するデータベースで、サーバーの用意はいりません。
Dapper は、SQL の結果をクラスに入れてくれるライブラリです。

1. **データベースを読んで 3 つの表に出す**（このページ）
2. [編集してデータベースに保存する](tracker-edit.md)
3. [並べ替える・まとめる・列の幅を覚える](tracker-group.md)

表の基本（列の定義、編集のしかた）は、先に [WinForms](winforms.md)、[WPF](wpf.md)、[Avalonia](avalonia.md) のどれかのチュートリアルを読んでください。

## できること

- データベースの内容を表に出す
- 左の表でプロジェクトを選ぶと、右の表にそのタスクを出す
- タスクを選ぶと、下の表にその作業記録を出す
- データベースの番号（担当者の番号など）を、名前で表示する
- 期限を過ぎたタスクを赤くする

できあがりのアプリは、リポジトリに入っています。そのまま動かせます。

```powershell
git clone https://github.com/TomoyukiNakama/gridulator.git
cd gridulator
dotnet run --project samples/Docs/Tracker/Gridulator.Docs.Tracker.Wpf -f net10.0-windows
```

WinForms と Avalonia は、最後の行を次のどちらかに変えます。

```powershell
dotnet run --project samples/Docs/Tracker/Gridulator.Docs.Tracker.WinForms -f net10.0-windows
dotnet run --project samples/Docs/Tracker/Gridulator.Docs.Tracker.Avalonia
```

必要なものは .NET 10 SDK だけです。
最初に動かしたとき、実行ファイルと同じフォルダーに `tracker.db` ができ、例のデータが入ります。
最初の状態に戻すには、アプリを閉じて `tracker.db` を消します。

## 最小のコード

### 1. 準備する

自分のプロジェクトで作るときは、Gridulator のほかに 2 つのパッケージを足します。

```powershell
dotnet add package Dapper
dotnet add package Microsoft.Data.Sqlite
```

コードは、次の 5 つに分けます。画面（ウィンドウ）のほかは、3 つの UI で同じものを使います。

| ファイル | 役割 |
|---|---|
| `Models.cs` | 1 行分のデータのクラス |
| `TrackerDatabase.cs` | データベースのファイルを開く。なければ作る |
| `TrackerRepository.cs` | SQL での読み書き |
| `TrackerGrids.cs` | 3 つの表の設定 |
| `TrackerScreen.cs` | 表とデータベースをつなぐ |

### 2. テーブルを作る

プロジェクトの下にタスクがあり、タスクの下に作業記録があります。

[!code-csharp[](../../../../samples/Docs/Tracker/Shared/TrackerDatabase.cs#schema)]

- `sort_index` は、画面で並べ替えた順番です。
- `deleted_at` は、消した日時です。消した行もデータベースには残し、読むときに除きます。こうすると、消した行を元に戻せます。
- `settings` には、列の幅などの画面の設定を入れます。

ファイルを開く所です。ファイルがなければ、テーブルと例のデータを作ります。

[!code-csharp[](../../../../samples/Docs/Tracker/Shared/TrackerDatabase.cs#open)]

### 3. 1 行分のクラスを作る

[!code-csharp[](../../../../samples/Docs/Tracker/Shared/Models.cs#models)]

`Progress` と `ActualHours` は、コードから値を変えます。
変わったことを表に知らせるため、`INotifyPropertyChanged` を実装します。

### 4. データを読む

[!code-csharp[](../../../../samples/Docs/Tracker/Shared/TrackerRepository.cs#read)]

SQL の列の名前とプロパティの名前を合わせておくと、Dapper が値を入れてくれます。
`Query` の結果は `ToList` で一覧にして、そのまま表に渡します。

### 5. 表の設定を書く

左のプロジェクトの表です。

[!code-csharp[](../../../../samples/Docs/Tracker/Shared/TrackerGrids.cs#projects)]

タスクの表です。編集や並べ替えの設定も入っています。それらは 2 ページ目と 3 ページ目で説明します。

[!code-csharp[](../../../../samples/Docs/Tracker/Shared/TrackerGrids.cs#tasks)]

期限の列は、メソッドを分けています。
`FormatterFunction` は、セルに描く内容を自分で決める関数です。ここで、期限を過ぎたタスクを赤くします。

[!code-csharp[](../../../../samples/Docs/Tracker/Shared/TrackerGrids.cs#due)]

### 6. 表どうしをつなぐ

行を選ぶと `RowSelectionChanged` が起きます。
選ばれた行のデータを使って、次の表の中身を `SetData` で入れ替えます。

[!code-csharp[](../../../../samples/Docs/Tracker/Shared/TrackerScreen.cs#selection)]

### 7. 画面に置く

表を 3 つ置き、`Load` に設定を渡します。
`Load` が返す `GridTable`（表の本体）を、`TrackerScreen` に渡します。

#### WPF

[!code-xml[](../../../../samples/Docs/Tracker/Gridulator.Docs.Tracker.Wpf/MainWindow.xaml#layout)]

[!code-csharp[](../../../../samples/Docs/Tracker/Gridulator.Docs.Tracker.Wpf/MainWindow.xaml.cs#window)]

#### WinForms

[!code-csharp[](../../../../samples/Docs/Tracker/Gridulator.Docs.Tracker.WinForms/MainForm.cs#layout)]

[!code-csharp[](../../../../samples/Docs/Tracker/Gridulator.Docs.Tracker.WinForms/MainForm.cs#window)]

#### Avalonia

[!code-xml[](../../../../samples/Docs/Tracker/Gridulator.Docs.Tracker.Avalonia/MainWindow.axaml#layout)]

[!code-csharp[](../../../../samples/Docs/Tracker/Gridulator.Docs.Tracker.Avalonia/MainWindow.axaml.cs#window)]

## 結果の画像

3 つ目のタスクを選んだ状態です。下の表に、そのタスクの作業記録が出ています。

WPF:

![WPF の作業管理の画面](../images/wpf/tracker-start.png)

WinForms:

![WinForms の作業管理の画面](../images/winforms/tracker-start.png)

Avalonia:

![Avalonia の作業管理の画面](../images/avalonia/tracker-start.png)

## よく使う設定

| 設定 | 意味 | 既定値 |
|---|---|---|
| `TableOptions.SelectableRows` | 行を選べるようにする | `false` |
| `TableOptions.SelectableRowsMax` | 選べる行の数の上限 | なし |
| `TableOptions.SelectableRowsRangeMode` | 行の選び方。`"click"` は、クリックした行だけを選びます。Ctrl を押しながらのクリックで足し、Shift で範囲を選びます | `"drag"`（クリックのたびに選択が切り替わる） |
| `TableOptions.Placeholder` | 行がないときに出す文字 | なし |
| `ColumnDefinition.Formatter` の `"lookup"` | 値を、`FormatterParams` の対応表の文字に置き換えて表示する | – |
| `ColumnDefinition.FormatterFunction` | セルに描く内容を決める関数 | なし |

くわしくは、[行の選択](../features/selection.md)と[表示の書式](../features/formatters.md)を見てください。

## 注意点

- `"click"` の選び方では、別の行をクリックすると `RowSelectionChanged` が 2 回起きます。1 回目は「何も選ばれていない」、2 回目は「新しい行が選ばれた」です。例のコードは、選ばれた行がないときは何もしません。
- `SetData` は表の中身を全部入れ替えます。選択と、元に戻す履歴も消えます。
- SQLite には日付の型がありません。この例では文字として保存され、Dapper が `DateTime` に戻します。
- .NET Framework（`net472`）で動かすときは、プロジェクトの `PlatformTarget` を `x64` にします。SQLite の部品（ネイティブの DLL）は CPU ごとに別で、指定しないと 32 ビット用の DLL が入り、起動時にエラーになることがあります。例のプロジェクトでは設定してあります。
- この例は、データベースを UI スレッドで読み書きします。手元の小さなファイルなら問題になりませんが、行が多いときやサーバーのデータベースでは、別のスレッドで読んでから `SetData` を UI スレッドで呼んでください。

## 次に読むもの

- [作業管理の画面を作る (2): 編集してデータベースに保存する](tracker-edit.md)
