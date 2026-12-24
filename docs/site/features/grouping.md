# グループ化

## できること

- 同じ値を持つ行をまとめて、グループにします。グループの先頭には見出しの行が出ます。
- 見出しの行をクリックすると、グループを閉じたり開いたりします。
- 2 段、3 段とグループを重ねられます。
- 値の代わりに、関数でまとめ方を決められます。
- 見出しの文字を自分で決められます。
- コードからまとめ方を変えたり、グループを開閉したりできます。

## 最小のコード

まとめる項目の名前を `GroupBy` に書きます。

[!code-csharp[](../../../samples/Docs/En/Shared/Features/GroupingExamples.cs#basic)]

## 結果の画像

![分類ごとにまとめた表](../images/features/grouping-basic.png)

見出しの行には、グループの値と行の数が出ます。
左の三角は、グループが開いているか閉じているかを表します。

見出しの「items」の部分は、表示言語で変わります。`Locale = "ja"` にすると「件」になります（[表示言語](localization.md)）。

## よく使う設定

### 見出しの文字と、最初に閉じておく

[!code-csharp[](../../../samples/Docs/En/Shared/Features/GroupingExamples.cs#header)]

![すべてのグループを閉じた状態から、野菜のグループだけを開いた表](../images/features/grouping-header.png)

この画像は、表を作った後に「野菜」の見出しをクリックした状態です。

`GroupHeader` には、段ごとに 1 つずつ関数を書きます。1 つ目が一番外側の段です。
関数が段の数より少ないときは、足りない段に 1 つ目の関数を使います。

| `GroupHeaderFunc` の引数 | 意味 |
|---|---|
| `value` | グループの値 |
| `count` | グループの中の行の数（内側のグループの行も含みます） |
| `data` | グループの中の行のデータ |
| `group` | グループ（`GroupRow`） |

### 関数でまとめる、何段にもまとめる

`GroupByFunctions` には、行のデータを受け取って、まとめるための値を返す関数を書きます。
関数を 2 つ書くと、2 段にまとめます。`GroupBy` も同じで、項目名を 2 つ書くと 2 段になります。

[!code-csharp[](../../../samples/Docs/En/Shared/Features/GroupingExamples.cs#functions)]

![分類の中を、さらに価格の帯でまとめた表](../images/features/grouping-functions.png)

この画像は、「果物」以外の分類を閉じた状態です。

### コードから操作する

グループの操作は、`GridTable` の `Groups` と、グループ（`GroupRow`）にあります。

[!code-csharp[](../../../samples/Docs/En/Shared/Features/GroupingExamples.cs#code)]

グループを開いたり閉じたりするたびに、`GroupVisibilityChanged` イベントが起きます。

[!code-csharp[](../../../samples/Docs/En/Shared/Features/GroupingExamples.cs#event)]

上の 2 つのコードを動かしたときの出力です。

[!code-text[](output/grouping-code.txt)]

| `Groups` のメンバー | 意味 |
|---|---|
| `SetGroupBy(項目名, ...)` | 項目名でまとめ直します。空の配列（`Array.Empty<string>()`）を渡すと、グループ化をやめます |
| `SetGroupBy(関数, ...)` | 関数でまとめ直します |
| `Groups` | 一番外側のグループ |
| `AllGroups()` | すべての段のグループ（外側から順に、深さ優先） |
| `IsEnabled` | グループ化しているか |
| `SetGroupVisible(グループ, 開くか)` | グループを開くか閉じます |

| `GroupRow` のメンバー | 意味 |
|---|---|
| `Key` | グループの値 |
| `Level` | 段。一番外側が 0 です |
| `Parent` | 1 つ外側のグループ。一番外側では `null` |
| `SubGroups` | 1 つ内側のグループ |
| `Rows` | グループの中の行。内側のグループがあるときは空です |
| `AllRows` | 内側のグループも含めた、すべての行 |
| `HeaderText` | 見出しの文字 |
| `IsVisible` | 開いているか |
| `Show()`、`Hide()`、`Toggle()` | 開く、閉じる、切り替える |

行（`Row`）の `Group` で、その行が入っている一番内側のグループがわかります。

### 表全体の設定

| `TableOptions` の設定 | 意味 | 既定値 |
|---|---|---|
| `GroupBy` | まとめる項目名。外側の段から順に書きます | なし |
| `GroupByFunctions` | まとめるための値を返す関数。`GroupBy` より優先されます | なし |
| `GroupStartOpen` | 最初にグループを開いておくか | `true` |
| `GroupHeader` | 見出しの文字を作る関数。段ごとに 1 つ | なし（値と行の数） |
| `GroupToggleOnHeaderClick` | 見出しの行のクリックで開閉するか | `true` |

見出しの行の色と、段ごとの字下げは、`GridTable.Theme` の `GroupBackground`、`GroupText`、`GroupIndent` で変えられます。

## 注意点

- グループは、行が最初に出てくる順に並びます。並べ替えると、グループの順も変わります。グループを値の順に並べたいときは、同じ項目で並べ替えてください（[並べ替え](sorting.md)）。
- 値が `null` の行は、「null」という見出しのグループにまとまります。
- 開いているか閉じているかは、グループの値ごとに覚えています。並べ替えや絞り込みの後も、`SetGroupBy` でまとめ直した後も、そのままです。
- `Show()` や `Hide()` を呼ぶと、開閉の状態が変わらないときも `GroupVisibilityChanged` が起きます。
- `SetGroupBy()` と引数なしで書くと、コンパイルエラー（呼び出しがあいまい）になります。グループ化をやめるときは `SetGroupBy(Array.Empty<string>())` と書いてください。
- 行の値を変えても、その行はすぐには別のグループに移りません。次に並べ替えや絞り込みをしたときに、まとめ直します。
- グループの見出しの行は、`GetRows` で返る行には入りません。
- ページ分けと一緒に使うと、見出しの行も 1 行として数えます（[ページ分け](pagination.md)）。
- 見出しの文字に書けるのは、ただの文字だけです。色や太さを部分ごとに変えることはできません。
- グループごとの集計は、[集計行](calculations.md) を見てください。
