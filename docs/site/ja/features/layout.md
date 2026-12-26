# 列の幅とレイアウト

## できること

- 列の幅の決め方（レイアウト）を、表全体で選べます。値の幅に合わせる、表の幅にちょうど収める、などです。
- 列ごとに、幅をピクセルか表の幅に対する割合で決められます。
- 利用者は、見出しの右端をドラッグして列の幅を変えられます。ダブルクリックすると、値に合わせた幅に戻ります。
- 設定すると、利用者は見出しをドラッグして列の順を変えられます。
- 設定すると、利用者は行の下の境目をドラッグして、行の高さを変えられます。
- 表の幅に入らない列を自動で隠せます。隠した列の値は、行の下に並べることもできます。
- コードから、列の追加、削除、移動、幅の変更、表示の切り替えができます。

## 最小のコード

レイアウトは、`TableOptions.Layout` で選びます。
次の例は、列の幅を合わせて、表の幅にちょうど収めます（`LayoutMode.FitColumns`）。

[!code-csharp[](../../../../samples/Docs/Shared/Features/LayoutExamples.cs#fitcolumns)]

## 結果の画像

![コード、商品名、価格の 3 列が表の幅いっぱいに広がった表。商品名の列が一番広い](../images/features/layout-fitcolumns.png)

`WidthGrow = 2` の商品名の列は、ほかの列より広くなります。
表（ウィンドウ）の幅を変えると、列の幅も合わせて変わります。

## よく使う設定

### レイアウトの種類

`Layout` に使える値です。既定値は `LayoutMode.FitData` です。
画像は、どれも同じ 3 列の表を、同じ幅で表示したものです。

| `LayoutMode` | 列の幅の決め方 |
|---|---|
| `FitData` | 見出しと値の幅に合わせます。表の右に余った所には何も描きません |
| `FitDataFill` | `FitData` と同じ幅です。行の背景と線は、表の右端まで描きます |
| `FitDataStretch` | `FitData` と同じ幅で、最後の列だけを広げて、表の幅に合わせます |
| `FitColumns` | すべての列の幅を合わせて、表の幅にちょうど収めます |
| `FitDataTable` | `FitData` と同じ幅です。表は最後の列の右端で終わります（下を見てください） |

`FitData`:

![FitData の表。3 列は値の幅で、右に灰色の余白がある](../images/features/layout-fitdata.png)

`FitDataFill`:

![FitDataFill の表。3 列は値の幅で、行の背景が右端まで続く](../images/features/layout-fitdatafill.png)

`FitDataStretch`:

![FitDataStretch の表。最後の価格の列が右端まで広がる](../images/features/layout-fitdatastretch.png)

`FitDataTable`:

![FitDataTable の表。見出し、行、枠は最後の列で終わり、右は空いている](../images/features/layout-fitdatatable.png)

`FitDataTable` では、最後の列までしか描きません。コントロールは自分で大きさを変えられないので、右の所は空いたままになります。
コントロールそのものを列の幅まで狭くしたいときは、親が、コントロールの求める幅を与えるようにします。

- WPF と Avalonia: `GridControl` に `HorizontalAlignment="Left"`（または `Center`、`Right`）を書きます。コントロールは、列の幅の合計を求めます。縦のスクロールバーが出ているときは、その幅も足します。
- WinForms: `GridControl` に `AutoSize = true` を設定します（`Dock = DockStyle.Fill` は使いません）。幅が列に合わせて変わり、高さは設定したままです。

後で列の幅が変わると、コントロールの幅もそれに合わせて変わります。

`FitColumns` の画像は、上の「結果の画像」です。

`FitData`、`FitDataFill`、`FitDataStretch`、`FitDataTable` で、見出しと値の幅に合わせるときは、先頭から 200 行の値を測ります。[固定した行](frozen-rows.md)が先で、その後はほかの行を表示の順に測ります。
値は、[表示の書式](formatters.md) を通した後の文字で測ります。
[計算行](calculations.md)の値も、描くときと同じ太字で測ります。

### 列ごとの幅の設定

[!code-csharp[](../../../../samples/Docs/Shared/Features/LayoutExamples.cs#width)]

上のコードを、幅 440 の表で動かしたときの列の幅です。

[!code-text[](output/layout-width.txt)]

| `ColumnDefinition` の設定 | 意味 | 既定値 |
|---|---|---|
| `Width` | 列の幅。数値は DIP（画面の拡大率が 100% のときの 1 ピクセルを 1 とする長さ）、`"20%"` のような文字はコントロールの幅に対する割合です（注意点を見てください） | なし（レイアウトで決める） |
| `MinWidth` | 幅の最小値。ドラッグでもこれより狭くなりません | `40` |
| `MaxWidth` | 幅の最大値。ドラッグでもこれより広くなりません | なし |
| `MaxInitialWidth` | 見出しと値に合わせて幅を決めるときの最大値。利用者は、これより広げられます | なし |
| `WidthGrow` | `FitColumns` で、余った幅を分けるときの割合 | `1` |
| `WidthShrink` | `FitColumns` で、幅が足りないときに `Width` を書いた列を縮める割合。0 は縮めません | `0` |

`FitColumns` では、`Width` を書いた列はその幅のままです。残りの幅を、`Width` を書いていない列で `WidthGrow` の割合に分けます。

### 表全体の設定

| `TableOptions` の設定 | 意味 | 既定値 |
|---|---|---|
| `Layout` | レイアウトの種類（上の表） | `LayoutMode.FitData` |
| `LayoutColumnsOnNewData` | `SetData` で新しいデータを読んだときに、列の幅を決め直すか | `false` |
| `ResizableColumns` | 利用者が、ドラッグで列の幅を変えられるか。表のすべての列に効きます | `true` |
| `MovableColumns` | 利用者が、見出しをドラッグして列を動かせるか | `false` |
| `ResizableRows` | 利用者が、行の下の境目をドラッグして行の高さを変えられるか | `false` |
| `ResizableRowGuide` | `ResizableRows` のとき、ドラッグ中は線だけを動かし、マウスを離したときに高さを変えるか | `false` |

### 利用者が幅を変える

見出しの右端にマウスを置くと、カーソルが左右の矢印に変わります。そこをドラッグすると、列の幅が変わります。
同じ所をダブルクリックすると、見出しと値に合わせた幅にします。`Width`（ピクセルでも割合でも）や `MaxInitialWidth` を書いた列でも同じで、それらは使いません。その後は、表の幅が変わってもその幅のままです。

幅を変えさせない列には、`ColumnDefinition.Resizable = false` を書きます。
表のすべての列で変えさせないときは、`TableOptions.ResizableColumns = false` にします。

利用者が幅を変えた列は、その後に表の幅が変わっても、その幅のままです。
`FitDataStretch` の最後の列だけは違います。表の幅が変わるまでは、利用者が変えた幅のままです。
表の幅が変わると、もう一度広がって表を埋めます。ほかの列で表がもう埋まっているときは、値に合う幅に戻ります。

### 利用者が列を動かす

`MovableColumns = true` にすると、見出しを左右にドラッグして、列の順を変えられます。
ドラッグ中は、列を置く位置に線が出ます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/LayoutExamples.cs#movable)]

`Movable = false` の列は、ドラッグしても動きません。ほかの列をその前後に置くことはできます。
列グループの見出しをドラッグすると、グループごと動きます。

### 表の幅に入らない列を隠す

`ResponsiveLayout` を設定すると、列が表の幅に入らないあいだ、列を 1 つずつ隠します。表が広がって入るようになると、隠した列をまた出します。

[!code-csharp[](../../../../samples/Docs/Shared/Features/LayoutExamples.cs#responsive)]

![幅の狭い表。分類と在庫の列が隠れ、その値が各行の下に並んでいる](../images/features/layout-responsive.png)

| 設定 | 意味 | 既定値 |
|---|---|---|
| `TableOptions.ResponsiveLayout` | `None`: 隠さない。`Hide`: 入らない列を隠す。`Collapse`: 隠して、その値を行の下に並べる | `ResponsiveLayoutMode.None` |
| `TableOptions.ResponsiveLayoutCollapseStartOpen` | `Collapse` のとき、行の下の一覧を最初から開いておくか | `true` |
| `TableOptions.ResponsiveLayoutCollapseUseFormatters` | `Collapse` のとき、一覧の値を列の書式（`Formatter`）で描くか。`false` なら値をそのまま文字にします | `true` |
| `ColumnDefinition.Responsive` | 隠す順番。数の大きい列から隠します。同じ数なら右の列からです。`0` の列は隠しません | `1` |

- 書式 `"responsiveCollapse"` の列は、行ごとの開け閉めのボタン（＋／－）になります。この列は、隠した列があるあいだだけ表示されます。ボタンを押すと、その行の一覧が開いたり閉じたりします。
- 一覧に並ぶのは、見出しの文字（`Title`）と `Field` のある列だけです。
- `FitColumns` では、各列の幅（`Width` か `MinWidth` の大きい方）の合計が表に入らないときに隠します。ほかのレイアウトでは、今の列の幅の合計で決めます。
- 隠すときと出すときに、`ColumnVisibilityChanged` が起きます。コードから `Show()` や `Hide()` を呼んだ列は、その後は自動では隠したり出したりしません。

### 利用者が行の高さを変える

`ResizableRows = true` にすると、データの行の下の境目（上下 5 ピクセルほど）にマウスを置いたとき、カーソルが上下の矢印に変わります。
そこをドラッグすると、その行の高さが変わります。

[!code-csharp[](../../../../samples/Docs/Shared/Features/LayoutExamples.cs#resizable-rows)]

- 変えた高さは、行の `Height` に入ります。コードから `row.Height = 50;` のように変えることもできます。`null` にすると、ふつうの高さに戻ります。
- ドラッグを始めたときに `RowResizing`、マウスを離したときに `RowResized` が起きます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/LayoutExamples.cs#row-resized)]

- 行の高さは 10 ピクセルより低くできません。
- グループの見出しの行と計算の行の高さは、ドラッグでは変えられません。
- 新しいデータを読み込むと、行は作り直されるので、変えた高さはなくなります。

### コードから列を操作する

列は、`GridTable` の `GetColumn`（項目名で探す）と `GetColumns`（すべての列）で取り出します。
取り出した `Column` と `GridTable` のメソッドで、列を操作します。

[!code-csharp[](../../../../samples/Docs/Shared/Features/LayoutExamples.cs#code)]

![価格、商品名、在庫、発売日の列の表。商品名の列は幅 120](../images/features/layout-code.png)

| メソッド | 意味 |
|---|---|
| `GridTable.GetColumn(項目名)` | 項目名で列を探します。見つからないときは null です |
| `GridTable.GetColumns()` | すべての列を、表示の順に返します。隠した列も入ります |
| `GridTable.GetColumns(structured: true)` | 一番上の段の列と列グループを返します。子の列は `Column.Children` にあります |
| `GridTable.AddColumn(定義, relativeTo, before)` | 列を足します。`relativeTo` を省くと最後に、書くとその列の後ろ（`before: true` で前）に足します |
| `GridTable.DeleteColumn(列)` | 列を消します |
| `GridTable.MoveColumn(動かす列, 基準の列, after)` | 列を、基準の列の後ろ（`after: false` で前）に動かします |
| `GridTable.SetColumns(定義の並び)` | すべての列を、新しい定義で作り直します |
| `Column.SetWidth(幅)` | 列の幅を変えます。`MinWidth` と `MaxWidth` の間に収めます |
| `Column.Hide()` / `Column.Show()` | 列を隠します / 表示します |

`Column` の `Width` で今の幅を、`Visible` で表示しているかを読めます。

### 列の変化を知る

列が変わると、`GridTable` のイベントが起きます。利用者の操作でも、コードからの操作でも起きます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/LayoutExamples.cs#events)]

上の 2 つのコードを動かしたときの出力です。

[!code-text[](output/layout-code.txt)]

| イベント | 起きるとき |
|---|---|
| `ColumnMoved` | 列を動かしたとき |
| `ColumnResized` | 列の幅を変えたとき。ドラッグ中は、マウスを動かすたびに起きます |
| `ColumnVisibilityChanged` | 列を隠したとき、表示したとき |
| `ColumnAdded` | `AddColumn` で列を足したとき |
| `ColumnDeleted` | `DeleteColumn` で列を消したとき。表にない列を渡したときは起きません |

## 注意点

- `SetColumns` では、`ColumnAdded` も `ColumnDeleted` も起きません。
- `MoveColumn` で動かせるのは、同じ親を持つ列どうしです（同じ列グループの中の列どうし、または一番上の段の列どうし）。親が違うと `InvalidOperationException` が起きます。
- 利用者のドラッグでは、[固定した列](frozen.md) と固定していない列の間を越えて動かせません。
- 列グループの幅は、子の列の幅の合計です。列グループの幅は、直接は変えられません。
- `"20%"` のような割合の幅は、縦のスクロールバーも含めた、コントロール全体の幅に対する割合です。`FitColumns` のときだけ、スクロールバーを除いた幅に対する割合です。
- `FitDataFill`、`FitDataTable`、`FitColumns` では、表の幅が変わると、割合の幅を計算し直します。`FitData` と `FitDataStretch` では、最初に列の幅を決めたときに計算し、その後に表の幅が変わっても変わりません。
- `FitDataTable` の割合の幅は、列の幅の合計ではなく、コントロールの幅に対する割合です。
