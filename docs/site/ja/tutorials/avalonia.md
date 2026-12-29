# Avalonia チュートリアル: 商品一覧を表示する

このページでは、Avalonia アプリに Gridulator の表を置いて、商品の一覧を表示します。
そのあと、列の設定、並べ替えと絞り込み、編集、データとの連動を順に加えます。
最初の表示までは 15 分ほどで終わります。

## できること

このチュートリアルを終えると、次のことができるようになります。

- 自分のクラスのコレクションを、表として表示する
- 列の見出し、幅、文字の寄せ方、表示の書式を決める
- 見出しのクリックで並べ替え、見出しの下の入力欄で絞り込む
- セルを編集し、入力した値をチェックする
- コレクションへの追加・削除や値の変更を、そのまま表に反映させる

できあがりは次の画面です。

![編集と連動を加えた商品一覧](../images/avalonia/tutorial-binding.png)

## 最小のコード

### 1. 準備する

必要なものは次のとおりです。

- .NET 10 SDK
- Avalonia 12 のアプリのプロジェクト（`net10.0`。Gridulator には `net8.0` 向けのビルドもあります）

Avalonia 版は .NET 8 以降で使えます。.NET Framework では使えません。
.NET Framework のアプリでは、WinForms 版か WPF 版を使ってください。

自分のプロジェクトに、NuGet パッケージの `Gridulator.Avalonia` を追加します。
今はプレビュー版（正式版の前の試用版）だけなので、`--prerelease` を付けます。

```powershell
dotnet add package Gridulator.Avalonia --prerelease
```

Visual Studio では、NuGet パッケージマネージャーで「プレリリースを含める」をオンにして、`Gridulator.Avalonia` を検索します。

追加するのは `Gridulator.Avalonia` だけで足ります。
表の計算を受け持つ `Gridulator.Core` は、一緒にインストールされます。

### 2. 表示するデータを用意する

商品を表すクラスを作ります。
値が変わったことを表に知らせるため、`INotifyPropertyChanged` を実装します。
これは手順 7 の「データと連動させる」で使います。表示するだけなら、普通のプロパティでもかまいません。

[!code-csharp[](../../../../samples/Docs/Shared/Product.cs#product)]

画面に渡すデータの入れ物（ビューモデル）を作ります。
`ObservableCollection` は、追加や削除を知らせてくれるコレクションです。
`ProductCatalog.Create()` は例のデータを作るメソッドです。自分のデータに置き換えてください。

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Tutorial/ProductsViewModel.cs#viewmodel)]

### 3. 表を置く

ウィンドウに `GridControl` を置き、`ItemsSource` に商品のコレクションをバインドします。
`GridControl` は、Gridulator の Avalonia 用のコントロールです。
`xmlns:g="using:Gridulator.Avalonia"` で、`g:` を Gridulator のコントロールの名前空間にします。

[!code-xml[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Tutorial/DisplayWindow.axaml#window)]

`x:DataType` は、バインディングの元になる型です。
この例のプロジェクトは、バインディングをコンパイル時に確かめる設定（`AvaloniaUseCompiledBindingsByDefault`）にしているので、指定が必要です。

コードビハインドで、ビューモデルを `DataContext` に入れます。

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Tutorial/DisplayWindow.axaml.cs#code)]

## 結果の画像

アプリを起動すると、商品が表で表示されます。

![列を自動で作った商品一覧](../images/avalonia/tutorial-display.png)

列は指定していません。
このときは `Product` の公開プロパティから、列が自動で作られます。
見出しはプロパティ名のままで、発売日は日時の内部の書き方（ISO 8601）で表示されます。
次の「列を設定する」で直します。

行がたくさんあっても、画面に見えている行だけを描くので、表示は重くなりません。

## よく使う設定

### 4. 列を設定する

列を自分で決めるには、コードビハインドで `Load` を呼びます。
`Load` は、表の本体（`GridTable`）を作ってコントロールに表示させるメソッドです。
`GridTable` は、列の定義、データ、並べ替えや絞り込みの状態をまとめて持ちます。

AXAML では、コードから呼べるようにコントロールに名前を付けます。

[!code-xml[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Tutorial/ColumnsWindow.axaml#grid)]

`TableOptions` に表全体の設定を、`ColumnDefinition` に列ごとの設定を書きます。
`new ColumnDefinition("価格", "Price")` の 1 つ目は見出し、2 つ目は値を取り出すプロパティの名前です。

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Tutorial/ColumnsWindow.axaml.cs#columns)]

![列を設定した商品一覧](../images/avalonia/tutorial-columns.png)

ここで使った設定です。

| 設定 | 意味 | 既定値 |
|---|---|---|
| `TableOptions.Layout` | 列の幅の決め方。`FitColumns` は、表の幅いっぱいに列を広げます | `FitData`（中身に合わせた幅） |
| `ColumnDefinition.Width` | 列の幅（ピクセル） | なし（自動） |
| `ColumnDefinition.HozAlign` | セルの文字の寄せ方 | `Left` |
| `ColumnDefinition.Formatter` | 表示の書式の名前 | なし（値をそのまま文字にする） |
| `ColumnDefinition.FormatterParams` | 書式に渡す設定 | なし |

書式の例です。

- `money`: 数値を桁区切りで表示します。`symbol` で通貨記号、`precision` で小数の桁数を決めます。
- `tickCross`: true をチェックの印で表示します。`crossElement` を false にすると、false のときは何も表示しません。
- `datetime`: 日時を `outputFormat` の形で表示します。

`Load` と `DataContext` の順番は、どちらが先でもかまいません。
`ItemsSource` に入っているデータは、新しく作った表にも渡されます。

### 5. 並べ替えと絞り込み

並べ替えは、何も設定しなくても使えます。

- 見出しをクリックすると、その列で並べ替えます。もう一度クリックすると、逆の順になります。
- Shift キーを押しながら別の見出しをクリックすると、複数の列で並べ替えます。

最初から並べておくには、`InitialSort` を使います。
複数の列を書くときは、**後に書いた列ほど優先されます**。

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Tutorial/SortFilterWindow.axaml.cs#initialsort)]

見出しの下に絞り込みの入力欄を出すには、列に `HeaderFilter` を設定します。

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Tutorial/SortFilterWindow.axaml.cs#headerfilter)]

- `"input"`: 文字の入力欄です。入力した文字を含む行だけが残ります。大文字と小文字は区別しません。
- `"list"`: その列にある値の一覧から選びます。選んだ値と同じ行だけが残ります。

入力欄の絞り込みは、入力が 300 ミリ秒止まったときに行われます（`TableOptions.HeaderFilterLiveFilterDelay`）。

コードから絞り込むこともできます。
次の例は、ボタンで「在庫が 0 より多い商品だけ」にし、別のボタンで元に戻します。

[!code-xml[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Tutorial/SortFilterWindow.axaml#layout)]

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Tutorial/SortFilterWindow.axaml.cs#filter)]

`Grid.Table` は、`Load` で作った表です。

- `SetFilter(項目, 比べ方, 値)` は、それまでのコードの絞り込みを置き換えます。比べ方には `"="`、`"!="`、`"<"`、`"<="`、`">"`、`">="`、`"like"`（含む）などがあります。
- `ClearFilter()` は、コードの絞り込みを外します。見出しの入力欄の絞り込みは残ります。両方を外すには `ClearFilter(true)` を使います。

次の画像は、分類を「果物」で絞り込み、分類の昇順と価格の高い順に並べた状態です。

![分類で絞り込んだ商品一覧](../images/avalonia/tutorial-sortfilter.png)

### 6. 編集する

列に `Editor` を設定すると、その列のセルを編集できます。
`Validators` には、入力できる値の条件を書きます。

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Tutorial/EditWindow.axaml.cs#editors)]

| `Editor` | 編集のしかた |
|---|---|
| `"input"` | 文字を入力する |
| `"number"` | 数値を入力する |
| `"list"` | 一覧から選ぶ。選べる値は `EditorParams` の `values` に書く |
| `"tickCross"` | クリックするか、Space キーを押すと、true と false が切り替わる |

キーボードとマウスの操作です。

- 編集できるセルをクリックすると、編集が始まります。
- セルを選んだ状態で F2 キーを押すか、文字を打っても編集が始まります。
  ただし `"list"` と `"tickCross"` の列は、文字を打っても編集は始まりません。
- Enter キーで確定し、Esc キーで取り消します。
- Tab キーで確定し、右の編集できるセルの編集に移ります。Shift+Tab で左に移ります。

`Validators` の例です。

- `"required"`: 空にできない
- `"min:0"`: 0 以上
- `"integer"`: 整数

条件に合わない値で確定しようとすると、エディタは閉じません。
正しい値を入れ直すか、Esc キーで取り消します。

編集の結果は、イベントで受け取れます。
この例では、ウィンドウの下の文字に表示します。

[!code-xml[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Tutorial/EditWindow.axaml#layout)]

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Tutorial/EditWindow.axaml.cs#events)]

- `CellEdited`: 編集で値が変わったときに起きます。前の値は `OldValue`、新しい値は `NewValue` です。
- `ValidationFailed`: `Validators` の条件に合わない値で確定しようとしたときに起きます。

次の画像は、価格のセルを編集している状態です。

![価格を編集している商品一覧](../images/avalonia/tutorial-edit.png)

### 7. データと連動させる

ここまでの表は、`ItemsSource` のコレクションと連動しています。
特別な設定はいりません。

- コレクションに商品を足すと、表に行が増えます。消すと、行も消えます。
- 商品のプロパティを変えると、そのセルが描き直されます。
- 表で編集した値は、コレクションの商品に入ります。表で消した行は、コレクションからも消えます。

次の例では、ボタンでコレクションと商品を変えます。

[!code-xml[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Tutorial/BindingWindow.axaml#layout)]

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Tutorial/BindingWindow.axaml.cs#changes)]

表で編集した値がコレクションに入っていることは、`CellEdited` で確かめられます。
`e.Cell.Row.Data` は、その行の商品（`Product`）そのものです。

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Tutorial/BindingWindow.axaml.cs#writeback)]

次の画像は、商品を追加し、その価格を表で 150 に変えた状態です。
ウィンドウの下に、コレクションの商品の値が出ています。

![コレクションと連動した商品一覧](../images/avalonia/tutorial-binding.png)

別のスレッドからデータを変えるときは、次の決まりがあります。

- **商品のプロパティの変更**は、どのスレッドからでもかまいません。表は UI スレッドで描き直します。
- **コレクションへの追加・削除・並べ替え**は、UI スレッドで行ってください。
  別のスレッドで行うと、`InvalidOperationException` が起きます。
  メッセージ（英語）には「Make the change on the UI thread」（UI スレッドから変更してください）と、直し方が書かれています。
  Avalonia では `Dispatcher.UIThread.Post` を使って UI スレッドで変更します。

## 注意点

- NuGet パッケージはプレビュー版です。公開 API は、プレビュー版の間に変わることがあります。
- Avalonia 版は .NET 8 以降が必要です。
- 連動するのは、`ObservableCollection` のように追加と削除を知らせるコレクション（`INotifyCollectionChanged`）と、`BindingList` です。
  `List<T>` や配列は、後から項目を足したり消したりしても表には出ません（項目のプロパティの変更は反映されます）。
- 値の変更が表に出るのは、`INotifyPropertyChanged` を実装したクラスだけです。
- 商品の値が変わっても、並べ替えと絞り込みはやり直しません。行は今の位置のまま描き直されます。
  並べ直すには、見出しをクリックするか、コードから並べ替えを設定し直します。
- 表がウィンドウから外れている間（タブを切り替えたときなど）は、コレクションの変更を追いかけません。
  表がもう一度表示されたときに、まとめて反映します。
- 列を自動で作ったとき、日時はそのまま（ISO 8601 の形で）表示されます。見やすくするには、列を設定して `datetime` の書式を使います。
- 連動をやめるには、`TableOptions.ReactiveData` を false にします。

## 次に読むもの

- [作業管理の画面を作る](tracker-display.md): SQLite のデータベースとつながった、3 つの表の画面を作ります。
- [WPF のチュートリアル](wpf.md)
- [WinForms のチュートリアル](winforms.md)
- 機能ごとの説明は[機能ガイド](../features/index.md)にあります。
