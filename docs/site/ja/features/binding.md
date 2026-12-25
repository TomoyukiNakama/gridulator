# データ連動

## できること

表に渡したコレクションと、表の中身を連動させます。

- コレクションに項目を足したり消したりすると、表の行も増えたり減ったりします。
- 項目のプロパティを変えると、その行が描き直されます。
- 表で編集した値は、コレクションの項目に入ります。表で足した行と消した行も、コレクションに反映されます。

この連動は、何も設定しなくても働きます（`TableOptions.ReactiveData` の既定は `true`）。
連動するのは、変更を知らせるコレクションです。

| 渡すもの | 追加・削除などを追いかける | 項目の値の変更を追いかける | 表の追加・削除を書き戻す |
|---|---|---|---|
| `ObservableCollection<T>` | する | 項目が `INotifyPropertyChanged` を実装していればする | する |
| `BindingList<T>` | する | 項目が `INotifyPropertyChanged` を実装していればする | する |
| `DataView`（`DataTable.DefaultView`） | する | する | する |
| `List<T>`、配列 | しない | 項目が `INotifyPropertyChanged` を実装していればする | しない |

`INotifyPropertyChanged` は、プロパティの値が変わったことを知らせるインターフェイスです。
チュートリアルの `Product` クラスが実装しています。

ここでは、チュートリアルの「データと連動させる」より詳しく説明します。

## 最小のコード

渡し方は UI ごとに違います。

### WPF

`GridControl` の `ItemsSource` に、コレクションをバインドします。

[!code-xml[](../../../../samples/Docs/Gridulator.Docs.Wpf/Tutorial/DisplayWindow.xaml#window)]

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Wpf/Tutorial/ProductsViewModel.cs#viewmodel)]

コードで入れてもかまいません。

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Wpf/Features/BindingFeatureWindow.cs#code)]

### WinForms

`GridControl` の `DataSource` に入れます。

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.WinForms/Features/BindingFeatureForm.cs#bindinglist)]

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.WinForms/Features/BindingFeatureForm.cs#code)]

### Avalonia

`GridControl` の `ItemsSource` に、コレクションをバインドします。

[!code-xml[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Tutorial/DisplayWindow.axaml#window)]

コードで入れてもかまいません。

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Features/BindingFeatureWindow.cs#code)]

### 列と Load

上の例では列を指定していないので、項目の公開プロパティから列が自動で作られます。
列を決めるときは、`Load` に `TableOptions` を渡します。
`ItemsSource`（WinForms では `DataSource`）に入っているデータは、`Load` で作った表にも渡されます。
`Load` と `ItemsSource` の順番は、どちらが先でもかまいません。

## 結果の画像

次の例は、表を作った後でコレクションを変えます。
ここでは `ItemsSource` を使わず、`TableOptions.Data` にコレクションを直接渡しています。
この渡し方でも、同じように連動します。

[!code-csharp[](../../../../samples/Docs/Shared/Features/BindingExamples.cs#data)]

[!code-csharp[](../../../../samples/Docs/Shared/Features/BindingExamples.cs#changes)]

![コレクションの変更が反映された表。先頭に新しい商品があり、みかんが消え、りんごの価格が 9800 になっている](../images/features/binding-data.png)

## よく使う設定

### 表に反映されるもの

コレクションの次の変更が、表に反映されます。

| コレクションの変更 | 表の動き |
|---|---|
| 追加（`Add`、`Insert`） | コレクションと同じ位置に行を足します |
| 削除（`Remove`、`RemoveAt`） | その項目の行を消します |
| 移動（`Move`） | 行を同じ位置に動かします |
| 置き換え（`collection[i] = 新しい項目`） | 古い行を消し、新しい行を足します |
| まとめての変更（`Clear` など、Reset の通知） | コレクションの今の中身に合わせます。残った項目の行は、そのまま使います |
| 項目のプロパティの変更 | その行を描き直します。列の集計も計算し直します |

- 行は、項目のオブジェクトそのもので見分けます。値が同じでも、別のオブジェクトなら別の行です。
- 項目を足したり動かしたりしても、残った行の選択の状態は変わりません。
- 足した行にも、今の並べ替えと絞り込みが効きます。
- 項目の**値**が変わったときは、並べ替えと絞り込みをやり直しません。行は今の位置のまま描き直されます。
- 項目の値が変わると、`GridTable.RowUpdated` イベントが起きます。

UI スレッドでコレクションを続けて変えたときは、表の並べ替えと絞り込みは、UI スレッドの手が空いたときに 1 回だけ行います。
たくさんの項目をループで足しても、重くなりません。
その間に `GetRows` や `GetData` などで表から読むと、その時点の変更をすぐに反映してから返します。

### 書き戻されるもの

表での次の操作は、コレクションにも反映されます。

| 表での操作 | コレクションへの反映 |
|---|---|
| セルの編集、`UpdateRow`、貼り付け | 項目のプロパティに値が入ります |
| `AddRow`、`AddData`、行の貼り付け | 項目を足します。表の行の順に合う位置に入ります |
| `DeleteRow` | 項目を消します |
| `ClearData` | 項目をすべて消します（[コードからデータを入れ替える](#コードからデータを入れ替える) を見てください） |
| `ClipboardPasteAction = "replace"` での貼り付け | 項目をすべて消し、貼り付けた行を足します |
| 元に戻す・やり直す（`History`） | 上の操作と同じように反映されます |

セルの値は、項目のオブジェクトに直接書きます。
そのため、セルの編集は、どのコレクションを渡しても（`List<T>` でも）項目に入ります。

`AddRow` に、コレクションの項目と違う型のデータを渡すこともできます（例: `Product` のコレクションに `Dictionary`）。
このときは、行は表にだけ足され、コレクションには入りません。

### コードからデータを入れ替える

表には、行をすべて入れ替えるメソッドがあります。`SetData`、`ReplaceData`、`ClearData` です。
表がコレクションを追いかけている間は、次のように動きます。

| メソッド | コレクション | その後に表が追いかけるもの | `ItemsSource`（WinForms では `DataSource`） |
|---|---|---|---|
| `SetData(新しいデータ)`、`ReplaceData(新しいデータ)` | 変わりません | 新しいデータ | 新しいデータに変わります |
| `ClearData()` | 空になります | 同じコレクション | 変わりません |
| `ClipboardPasteAction = "replace"` での貼り付け | 空にしてから、貼り付けた行を足します | 同じコレクション | 変わりません |

- `ClearData` と `"replace"` の貼り付けがコレクションを変えるのは、表が変えられるコレクションのときだけです。`ReactiveData` がオンで、読み取り専用でない `ObservableCollection`、`BindingList`、`BindingSource`、`DataView` のときです。
  それ以外のデータ（`List<T>`、配列、`ReadOnlyObservableCollection` など）では、コレクションを変えません。表は `SetData(null)`（貼り付けでは、貼り付けた行での `SetData`）と同じようにそのデータを手放し、`ItemsSource` もそれに合わせて変わります。
- `ItemsSource` は、いつも表が出しているデータを指します。
  WPF と Avalonia では `SetCurrentValue` で変えるので、`ItemsSource` のバインディングはそのまま残ります。
  後でビューモデルのプロパティに新しいコレクションが入れば、表はまたそのコレクションを出します。
- `ItemsSource` が変わるのは、`ItemsSource` を自分で設定したときだけです。`Table`（または `Load`）だけを使うときは、`ItemsSource` は `null` のままです。
- 別のデータを出しつつビューモデルとそろえたいときは、表ではなく、ビューモデルのコレクション（またはプロパティ）を変えてください。


`DataTable` は、`DataView` を通して渡します。

- WPF の `ItemsSource` には、`DataTable.DefaultView` を渡します。`ItemsSource` の型は `IEnumerable` なので、`DataTable` そのものは渡せません。
- WinForms の `DataSource` には、`DataTable` をそのまま渡せます（中で `DefaultView` を使います）。
- Avalonia で `DataView` を渡したときの動きは、まだ確かめていません。

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Wpf/Features/BindingFeatureWindow.cs#datatable)]

- 列を指定しないときは、`DataTable` の列から列が作られます。行が 0 件でも作られます。
- 値のない所（`DBNull`）は、表では値なし（null）として扱います。空で表示されます。
- 表で値を消すと、`DataTable` には `DBNull` が入ります。
- 表で入れた値は、列の型に変換してから `DataTable` に入れます（例: 文字の `"7"` を `int` の列に入れると `7`）。
- 表で行を足すと、`DataView.AddNew` で `DataTable` に行を作り、値を写します。その後、表の行のデータ（`Row.Data`）は新しい `DataRowView` になります。

WinForms では、`BindingSource` を通して渡すこともできます。
`BindingSource` の `Filter` で絞り込んだ結果が、表に出ます。

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.WinForms/Features/BindingFeatureForm.cs#bindingsource)]

### スレッドの決まり

別のスレッドからデータを変えるときは、次の決まりがあります。

- **項目のプロパティの変更**は、どのスレッドからでもかまいません。
  表は変更をためておき、UI スレッドで行ごとに 1 回描き直します。
- **コレクションの追加・削除・移動・置き換え**は、UI スレッドで行ってください。
  別のスレッドで行うと、そのコードに `InvalidOperationException` が起きます。
  メッセージは英語で、「The data shown in the grid was changed from a thread other than the UI thread.」（表示中のデータが UI スレッド以外から変更された）で始まり、UI ごとの直し方が続きます。
  例外が起きた後、表は UI スレッドでコレクションの今の中身に合わせ直します。

時間のかかる読み込みは別のスレッドで行い、コレクションへの追加は UI スレッドに戻ってから行います。
`await` の後は UI スレッドに戻っているので、そのまま足せます。
別のスレッドのコードから足すときは、UI スレッドに処理を渡します。

WPF（`Dispatcher.Invoke`）:

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Wpf/Features/BindingFeatureWindow.cs#thread)]

WinForms（`Control.Invoke`）:

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.WinForms/Features/BindingFeatureForm.cs#thread)]

Avalonia（`Dispatcher.UIThread.Post`）:

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Features/BindingFeatureWindow.cs#thread)]

### 画面から外れている間

- **WPF**: `GridControl` がウィンドウから外れている間（`Unloaded` の後。タブを切り替えたときなど）は、コレクションの変更を追いかけません。
  もう一度表示されたとき（`Loaded`）に、コレクションの今の中身に合わせます。
- **Avalonia**: ビジュアルツリーから外れている間は、同じように追いかけません。もう一度つながったときに合わせます。
- **WinForms**: 表を差し替えるか、コントロールを `Dispose` するまで、追いかけ続けます。

追いかけない間は、表はコレクションと項目のイベントを登録していません。
そのため、長く生きるコレクションが、画面から外れた表をメモリに残し続けることはありません。

### 連動をやめる

`ReactiveData` を `false` にすると、連動しません。

[!code-csharp[](../../../../samples/Docs/Shared/Features/BindingExamples.cs#off)]

- コレクションに項目を足しても、表には出ません。
- 表で行を足したり消したりしても、コレクションは変わりません。
- セルの値は項目のオブジェクトから読むので、項目の値を変えると、次に描き直したときに新しい値が出ます。すぐには描き直しません。

次は、コレクションに 1 件足してから、表で 1 行消したときの出力です。

[!code-text[](output/binding-reactive-off.txt)]

| `TableOptions` の設定 | 意味 | 既定値 |
|---|---|---|
| `ReactiveData` | コレクションと表を連動させるか | `true` |
| `Data` | 表に出すデータ。`ItemsSource`（WinForms では `DataSource`）があれば、そちらが使われます | なし |

## 注意点

- コレクションへの追加・削除は、必ず UI スレッドで行ってください。別のスレッドで行うと例外になります。
- 項目の値が変わっても、並べ替えと絞り込みはやり直しません。並べ直すには、コードから並べ替えを設定し直します。
- `List<T>` と配列は、表を作ったときの中身のままです。後から足しても表には出ません。
- コードで `SetData` か `ReplaceData` を呼ぶと、表は新しいデータに切り替わり、それまでのコレクションを追いかけなくなります。`ItemsSource`（WinForms では `DataSource`）も新しいデータに変わります。
  `ClearData` は、表が変えられるコレクションを空にし、そのまま追いかけます。
  （[コードからデータを入れ替える](#コードからデータを入れ替える) と [行の追加・削除・更新](rows.md) を見てください。）
- `ItemsSource`（WinForms では `DataSource`）に別のコレクションを入れると、表はそのコレクションに切り替わります。
- 項目の値の変更が表に出るのは、`INotifyPropertyChanged` を実装したクラス（または `DataView`）だけです。
- WinForms の `DataSource` に、リストでもリストのもと（`IListSource`）でもないものを入れると、`ArgumentException` が起きます。
