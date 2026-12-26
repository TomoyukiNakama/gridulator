# ツリー表示

## できること

- 子の行を持つデータを、木の形（ツリー）で表示します。子の行は、親の行のすぐ下に字下げして出ます。
- 子の行は、さらに子の行を持てます。何段でも重ねられます。
- 子のある行には、開閉のボタン（⊞ と ⊟）が出ます。クリックすると、子の行を出したり隠したりします。
- 最初にどの行を開いておくかを決められます。
- コードから開閉したり、子の行を足したり消したりできます。

## 最小のコード

子の行は、データの 1 つのプロパティ（辞書なら 1 つのキー）に、コレクションで持たせます。
この例では、次のクラスを使います。分類の行も商品の行も、同じクラスです。

[!code-csharp[](../../../../samples/Docs/Shared/Features/DataTreeExamples.cs#item)]

データは次のとおりです。「その他」には子がありません。

[!code-csharp[](../../../../samples/Docs/Shared/Features/DataTreeExamples.cs#data)]

`DataTree` を `true` にし、子の行を持つプロパティの名前を `DataTreeChildField` に書きます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/DataTreeExamples.cs#basic)]

## 結果の画像

![分類の下に商品が、ぶどうの下にさらに 2 つの品種が字下げして並んだ表](../images/features/data-tree-basic.png)

開閉のボタンと字下げは、一番左の列に出ます。
子の行の前には、親とのつながりを表す線（枝の線）が出ます。

## よく使う設定

### 見た目と、最初の開き方

[!code-csharp[](../../../../samples/Docs/Shared/Features/DataTreeExamples.cs#options)]

![一番上の段だけを開き、枝の線を描かずに大きく字下げした表](../images/features/data-tree-options.png)

`DataTreeStartExpandedFunction` には、行（`Row`）と段（一番上が 0）を受け取って、最初に開いておくなら `true` を返す関数を書きます。
この例では一番上の段だけを開くので、「ぶどう」は閉じたままです。

### 表全体の設定

| `TableOptions` の設定 | 意味 | 既定値 |
|---|---|---|
| `DataTree` | ツリーで表示するか | `false` |
| `DataTreeChildField` | 子の行を持つプロパティ（辞書ならキー）の名前 | `"_children"` |
| `DataTreeStartExpanded` | 最初に、子のある行をすべて開いておくか | `false` |
| `DataTreeStartExpandedFunction` | 行ごとに、最初に開いておくかを決める関数。`DataTreeStartExpanded` より優先されます | なし |
| `DataTreeChildIndent` | 1 段ごとの字下げの幅 | `9` |
| `DataTreeBranchElement` | 子の行の前に枝の線を描くか | `true` |
| `DataTreeElementColumn` | 開閉のボタンと字下げを出す列の項目名 | なし（一番左の列） |
| `DataTreeFilter` | 子の行も絞り込むか | `true` |
| `DataTreeSort` | 子の行も並べ替えるか | `true` |
| `DataTreeSelectPropagate` | 行を選んだとき、その下の行もすべて選ぶか（選ぶのをやめるときも同じ） | `false` |
| `DataTreeChildColumnCalcs` | 表示している子の行も[集計行](calculations.md)の計算に入れるか | `false` |
| `DataTreeExpandElement` | 閉じている行の開閉のボタンの代わりに描く文字（`"▶"` など） | なし（＋の入った四角） |
| `DataTreeCollapseElement` | 開いている行の開閉のボタンの代わりに描く文字（`"▼"` など） | なし（－の入った四角） |

子の行のプロパティの値は、次のように扱います。

- コレクション（`List<T>`、`ObservableCollection<T>`、配列など）なら、その要素が 1 つずつ子の行になります。
- コレクションでないオブジェクトなら、それが 1 つの子の行になります。
- `null` なら、子はありません。
- **空のコレクションでも、開閉のボタンが出ます。** 子がない行は `null` にしてください。

### 子の行もまとめて選ぶ・集計に入れる

[!code-csharp[](../../../../samples/Docs/Shared/Features/DataTreeExamples.cs#select)]

![「果物」とその下の行がすべて選ばれ、開閉のボタンが▶と▼の文字になった表。在庫の合計は 48](../images/features/data-tree-select.png)

- `DataTreeSelectPropagate` では、閉じている行の下の行も選びます。画像では「ぶどう」の下の 2 行も選ばれています（閉じているので見えません）。
- `DataTreeChildColumnCalcs` で集計に入るのは、今表示している子の行だけです。閉じている行の下の行と、絞り込みで隠れた行は入りません。画像の合計 48 は、「巨峰」と「シャインマスカット」を入れていません。
- `DataTreeExpandElement` と `DataTreeCollapseElement` には文字だけを指定できます。絵は描けません。

### コードから操作する

[!code-csharp[](../../../../samples/Docs/Shared/Features/DataTreeExamples.cs#code)]

行を開いたり閉じたりするたびに、`DataTree` の `RowExpanded`、`RowCollapsed` イベントが起きます。
`GridTable` ではなく、`GridTable.DataTree` のイベントです。

[!code-csharp[](../../../../samples/Docs/Shared/Features/DataTreeExamples.cs#event)]

上の 2 つのコードを動かしたときの出力です。
「メロン」を足してから消したので、最後は元の 3 つに戻っています。

[!code-text[](output/data-tree-code.txt)]

| 行（`Row`）のメンバー | 意味 |
|---|---|
| `TreeExpand()`、`TreeCollapse()`、`TreeToggle()` | 開く、閉じる、切り替える |
| `IsTreeExpanded` | 開いているか |
| `HasTreeChildren` | 子があるか |
| `TreeChildren` | 子の行 |
| `TreeLevel` | 段。一番上が 0 です |
| `TreeParent` | 親の行。一番上の段では `null` |
| `Delete()` | 行を消します。子の行なら、親のデータのコレクションからも消します |

| `DataTree` のメンバー | 意味 |
|---|---|
| `AddChild(親の行, データ, top)` | 子の行を足して、足した行を返します。`top` が `true` なら先頭に、`false`（既定）なら末尾に足します。親のデータのコレクションにも足します |
| `Expand(行)`、`Collapse(行)`、`Toggle(行)` | 開く、閉じる、切り替える |
| `GetChildren(行)` | 子の行 |
| `HasChildren(行)` | 子があるか |
| `RowExpanded`、`RowCollapsed` | 開いた、閉じたときのイベント |

## 注意点

- 開閉のボタンをクリックしても、行は選ばれません。編集も始まりません。
- `GetRows()` と `GetRows(RowRange.Active)` は、一番上の段の行だけを返します。子の行は、`TreeChildren` でたどるか、`GetRows(RowRange.Display)`（今表示している行）で取り出します。
- 絞り込みは、行ごとに、その行自身の値で決めます。親の行が絞り込みで隠れると、子の行も隠れます。子の行だけが条件に合っていても、表示されません。
- `DataTreeFilter` が `true` のときは、子の行も同じ条件で絞り込みます。親の行の値で絞り込むと、条件に合わない子の行は隠れます。
- 並べ替えは、同じ親を持つ子の行の中で行います。
- `AddChild` は、親の行を開きません。親が閉じているときは、足した行は見えません。
- 子の行をすべて消すと、親のプロパティは `null` になり（辞書ならキーが消え）、親の行は閉じます。
- 子のコレクションが `ObservableCollection<T>` か `BindingList<T>` なら、項目を足したり、消したり、入れ替えたりすると、すぐに子の行が変わります。子の項目のプロパティの変更（`INotifyPropertyChanged`）も、一番上の段のコレクションと同じく、すぐに表に出ます。
  子のプロパティを別のコレクションに置き換えたとき（`INotifyPropertyChanged` があるとき）も、子の行が変わります。
  残った子の行は、開閉の状態と選択を保ちます。
  `TableOptions.ReactiveData`（既定でオン）と、表が追いかけている一番上の段のコレクションが必要です（[データの連動](binding.md)を見てください）。
- `List<T>` や配列を直接変えても、表の行は変わりません。子の行を足すときは `AddChild`、消すときは `Delete()` を使ってください。
- 開閉の状態や子の行の数で、表示する行の数が変わります。[ページ分け](pagination.md)では、子の行も 1 行として数えます。
- 子の行は、`DataTreeChildColumnCalcs` を `true` にしない限り、[集計行](calculations.md)の計算に入りません。
- `Selection.SelectAll()` と Ctrl + A は、一番上の段の行だけを選びます。子の行は、クリックすれば選べます。
- 子のプロパティが `null` のとき、`AddChild` はプロパティの型のコレクションを作って入れます。
  `ObservableCollection<T>` などのクラスなら、そのクラスを作ります。`IList<T>`、`ICollection<T>`、`IEnumerable<T>` なら、`List<T>` を作ります。
  配列（`T[]`）なら、新しい配列を作ります。配列に足したり、配列から消したりすると、新しい配列に置き換わります。
- 開閉のボタンを絵（画像）に変えることはできません。文字だけです。
