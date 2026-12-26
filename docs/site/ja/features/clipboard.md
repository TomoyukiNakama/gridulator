# クリップボード

## できること

- Ctrl+C で、選んだ行や、選んだセルの値をコピーします。
- Ctrl+V で、クリップボードの文字を表に貼り付けます。
  行として足す、同じ行に上書きする、すべてを入れ替える、選んだセルから書き込む、の 4 つから選べます。
- Excel などの表計算ソフトとの間で、コピーと貼り付けができます。文字は、タブ区切り（TSV）です。
- コードから、コピーする文字を作ったり、文字を貼り付けたりできます。

コピーと貼り付けは、何も設定しなくても使えます。

## 最小のコード

貼り付けのしかたは `ClipboardPasteAction` で決めます。
次の例は、貼り付けた行を、コードが同じ行に上書きします。
行を見分ける項目は `Index` で決めます（[行の追加・削除・更新](rows.md) を見てください）。

[!code-csharp[](../../../../samples/Docs/Shared/Features/ClipboardExamples.cs#options)]

この表に、次の文字を貼り付けると、P-001 の在庫が 77 になります。

```text
Code	Stock
P-001	77
```

## 結果の画像

次の画像は、既定の `"insert"` で 2 行を貼り付けた後の表です。
`"insert"` は、`TableOptions.AddRowPos` の位置に行を足します。既定は表の最後です。
この例では `AddRowPos` を `Top` にしているので、貼り付けた行は表の先頭に入ります。

[!code-csharp[](../../../../samples/Docs/Shared/Features/ClipboardExamples.cs#paste)]

![先頭に新商品A と新商品B が入った表](../images/features/clipboard-paste.png)

[!code-text[](output/clipboard-paste.txt)]

足した行のデータは、表の今の行と同じクラス（ここでは `Product`）で作ります。
文字の値は、プロパティの型に変換します（`"120"` は `decimal` の 120）。
変換できない値（`decimal` のプロパティに `"abc"` など）は、飛ばします。例外は起きません。
そのプロパティは新しいオブジェクトの初めの値のままになり、残りの貼り付けは行います。

## よく使う設定

### キーボードの操作

| 操作 | 動き |
|---|---|
| Ctrl+C（行を選んでいるとき） | 選んだ行をコピーします。1 行目は見出しです（`ClipboardCopyHeader`） |
| Ctrl+C（行を選ばず、セルを選んでいるとき） | そのセルの値だけをコピーします。見出しは付きません |
| Ctrl+C（どちらも選んでいないとき） | `ClipboardCopyRowRange` の行をコピーします |
| Ctrl+V | `ClipboardPasteAction` のしかたで貼り付けます |

行を選べるのは、`TableOptions.SelectableRows` が `true` のときです。
`TableOptions.Keybindings` を `false` にすると、Ctrl+C と Ctrl+V も働きません。

### 貼り付けのしかた

| `ClipboardPasteAction` | 動き |
|---|---|
| `"insert"`（既定） | 貼り付けた行を、`TableOptions.AddRowPos` の位置（既定は最後）に、貼り付けた順で足します |
| `"update"` | 貼り付けた行の `Index` の値で表の行を探し、その行の値を上書きします。見つからない行は、`GridTable.UpdateOrAddData` と同じように足します |
| `"replace"` | 表の行をすべて消し、貼り付けた行に入れ替えます |
| `"range"` | 選んでいるセルを左上として、右と下に向かってセルに書き込みます |

`"insert"`、`"update"`、`"replace"` では、貼り付ける文字の 1 行目で、どの列の値かを決めます。

1. 1 行目がすべて列の見出し（`ColumnDefinition` の 1 つ目の引数）と一致すれば、見出しとして使います。
2. そうでなく、すべて列の項目名と一致すれば、項目名として使います。
3. どちらでもなければ、1 行目もデータとして扱い、表示している列の順に当てはめます。

`"` で囲んだ値は、Excel と同じように 1 つの値として読みます。
そのため、表からコピーした行は、値にタブや改行が入っていても、そのまま貼り付けられます。

`"update"` では、プロパティの型に変換できない値は飛ばします。その値は元のままです。行のほかの値は書き込みます。
`"update"` で足す行では、`"insert"` と同じく、そのプロパティは新しいオブジェクトの最初の値のままです。

`"range"` の例です。りんごの価格のセルから書き込みます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/ClipboardExamples.cs#range)]

![りんごとみかんの価格と在庫が書き換わった表](../images/features/clipboard-range.png)

- 書き込むのは、表示している行と列の範囲だけです。はみ出した分は捨てます。行は足しません。
- 値は、そのセルの今の値の型に変換します。変換できない値は、そのセルを飛ばします。
- コードから `"range"` で貼り付けるときは、左上のセル（`Cell`）を `Paste` の 2 つ目の引数に渡します。渡さないと何もしません。
- 始めのセルは[固定した行](frozen-rows.md)にあってもかまいません。行は矢印キーで動く順番に書き込みます。固定した行を上から順に、その後にスクロールする行です。スクロールする行から始めた貼り付けは、固定した行には書き込みません。

### コードからコピーの文字を作る

`GridTable.Clipboard` の `CopyText` は、コピーする文字を返します。
システムのクリップボードには入れません。入れるときは、UI の機能（WPF と WinForms は `Clipboard.SetText`）を使います。

[!code-csharp[](../../../../samples/Docs/Shared/Features/ClipboardExamples.cs#copy)]

[!code-text[](output/clipboard-copy.txt)]

| メソッド | 意味 |
|---|---|
| `CopyText()` | コピーする文字を返します。行を選んでいればその行、なければ `ClipboardCopyRowRange` の行です。`Copied` イベントが起きます |
| `CopyText(範囲)` | 範囲の名前（下の表）の行の文字を返します。`Copied` イベントが起きます |
| `ToText(行, 見出しを入れるか)` | 渡した行の文字を返します。イベントは起きません |
| `Paste(文字)` | 文字を `ClipboardPasteAction` のしかたで貼り付け、変わった行を返します |
| `Paste(文字, セル)` | `"range"` のとき、そのセルから書き込みます |

`ClipboardCopyRowRange` に使える名前です。

| 名前 | コピーする行 |
|---|---|
| `"active"`（既定） | 絞り込みを通った行。並べ替えた順です |
| `"visible"` | 表示している順の行（ページ分けのときは今のページ、グループ分けのときは開いているグループの行）。画面に見えている行だけではありません |
| `"selected"` | 選んでいる行 |
| `"all"` | すべての行。読み込んだ順です |

### コピーする文字の形

- 列はタブで、行は改行（`\n`）で区切ります。最後の行の後に改行は付きません。
- コピーするのは、表示している列のうち、項目名があり、`ColumnDefinition.Download` が `false` でない列です。
- 見出しは、列の見出し（`Title`）です。
- 値は、表示の書式（`Formatter`）をかける前の値です。日時は `2020-02-17T00:00:00.0000000` のような形になります。
  形を変えるときは、列の `Accessor` を使います。2 つ目の引数 `type` が `"clipboard"` のときがコピーです（[書き出し](export.md) の例を見てください）。
- 値にタブ、改行、`"` が入っているときは、Excel と同じように `"` で囲みます。

### イベント

| `GridTable.Clipboard` のイベント | 起きるとき |
|---|---|
| `Copied` | Ctrl+C でコピーしたとき（行でも 1 つのセルでも）と、`CopyText` で文字を作ったとき。引数は作った文字です |
| `Pasted` | 貼り付けで行が変わったとき。引数は変わった行の一覧です |
| `PasteError` | 文字を貼り付けられず、何も変わらなかったとき。引数は貼り付けた文字です |

`PasteError` が起きるのは、次のときです。

- `"insert"`、`"update"`、`"replace"` で、文字が 1 つの値（タブも改行もない）のとき。
- `"range"` で、始めのセルがないとき。フォーカスのあるセルがないときや、`Paste` にセルを渡さなかったときです。表示されていないセルも同じです。

[!code-csharp[](../../../../samples/Docs/Shared/Features/ClipboardExamples.cs#pasteerror)]

[!code-text[](output/clipboard-paste-error.txt)]

### 表全体の設定

| `TableOptions` の設定 | 意味 | 既定値 |
|---|---|---|
| `Clipboard` | Ctrl+C と Ctrl+V を使うか | `true` |
| `ClipboardPaste` | 貼り付けを許すか。`false` にすると、Ctrl+V も `Paste` も何もしません | `true` |
| `ClipboardCopyHeader` | 行をコピーするとき、1 行目に見出しを入れるか | `true` |
| `ClipboardCopyRowRange` | 行を選んでいないときにコピーする行 | `"active"` |
| `ClipboardPasteAction` | 貼り付けのしかた | `"insert"` |
| `RowFactory` | `"insert"`、`"replace"`、`"update"` で足す行のデータを作る関数。なければ、今の行と同じクラスを作ります（引数なしのコンストラクタがないときは `Dictionary`） | なし |

## 注意点

- 既定の `"insert"` では、1 つのセルの値（タブも改行もない文字）を貼り付けても、何も起きません。`PasteError` が起きます。
  Ctrl+C でセルの値をコピーし、別のセルに Ctrl+V で貼り付けたいときは、`ClipboardPasteAction = "range"` にしてください。
- `"update"` で行を探せるのは、`Index` の項目が列にあり、貼り付ける文字にもその列があるときだけです。
  そうでないときは、貼り付けた行をすべて足します。
- `"update"` で足す行は、1 行ずつ足します。`AddRowPos` が `Top` のときは、逆の順で先頭に並びます。
- `"replace"` は、`SetData` と同じように表のデータを入れ替えます。
  表が変えられるコレクション（読み取り専用でない `ObservableCollection`、`BindingList`、`BindingSource`、`DataView`）を追いかけているときは、そのコレクションの項目を貼り付けた行に入れ替えます。連動はそのまま続きます。
  それ以外のデータでは、コレクションを変えません。表は貼り付けた行を出し、`ItemsSource`（WinForms では `DataSource`）もそれに変わります。
  [データ連動](binding.md#コードからデータを入れ替える) を見てください。
- セルの範囲（四角い範囲）をコピー・貼り付けするには、[セルの範囲選択](ranges.md) を使います。範囲選択を使うと、Ctrl+C と Ctrl+V はアクティブな範囲に対して働き、`ClipboardCopyRowRange`、`ClipboardCopyHeader`、`ClipboardPasteAction` は使いません。
- `ClipboardCopyRowRange` と `ClipboardPasteAction` に、表にない名前を書いても例外は起きません。
  `ClipboardCopyRowRange` は `"active"`、`ClipboardPasteAction` は `"insert"` として動きます。
