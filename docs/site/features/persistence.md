# 状態の保存と復元

## できること

利用者が変えた表の状態を 1 つの文字にして、後で元に戻します。
たとえば、アプリを閉じるときに保存し、次に開いたときに同じ状態で表を出せます。

保存できるのは、次の状態です。

- 並べ替え
- 絞り込み（コードで設定したもの）と、見出しの入力欄の絞り込み
- グループ分けの項目
- ページの大きさと、今のページ
- 列の順番、幅、表示・非表示

行のデータは保存しません。データは、アプリがいつもの方法で読み込みます。

保存した文字をどこに置くか（ファイル、設定、データベースなど）は、アプリで決めます。

## 最小のコード

`GridTable.Persistence` の `Save` で、今の状態を文字にします。

[!code-csharp[](../../../samples/Docs/En/Shared/Features/PersistenceExamples.cs#save)]

次の表を作るときに、その文字を `TableOptions.InitialState` に入れます。

[!code-csharp[](../../../samples/Docs/En/Shared/Features/PersistenceExamples.cs#initial)]

## 結果の画像

保存する前に、表を次のように変えておきました。

- 価格の高い順に並べる
- 在庫が 0 より多い行だけにする
- コードの列を隠す
- 商品名の列の幅を 200 にする

保存した文字で新しく作った表です。同じ状態で開いています。

![コードの列がなく、価格の高い順に並び、在庫 0 の行がない表](../images/features/persistence-restore.png)

## よく使う設定

### 保存した文字の中身

`Save` が返すのは JSON の文字です。上の状態を保存すると、次のようになります（実際は 1 行です）。

[!code-text[](output/persistence-save.txt)]

| キー | 中身 |
|---|---|
| `version` | 文字の形の版（今は 1） |
| `sort` | 並べ替え。後のものほど優先されます |
| `filter` | コードで設定した絞り込み（項目、比べ方、値） |
| `headerFilter` | 見出しの入力欄の値 |
| `groupBy` | グループ分けの項目名 |
| `pageSize`、`page` | ページの大きさと、今のページ。ページ分けを使っていなくても入ります |
| `columns` | 列の順番に、項目名、見出し、幅、表示するか |

アプリでこの文字の中を書き換えることは、想定していません。`Save` で作った文字を、そのまま `Restore` か `InitialState` に渡してください。

### ファイルに保存して、次の起動で読む

[!code-csharp[](../../../samples/Docs/En/Shared/Features/PersistenceExamples.cs#file)]

使うときは、たとえばウィンドウを閉じるときに `GridState.Save` を呼び、表を作るときに `GridState.Load` で `TableOptions` に読み込みます。
保存先は、`Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)` の下など、利用者ごとのフォルダーにします。

[!code-text[](output/persistence-file.txt)]

### 動いている表に戻す

表を作り直さずに戻すときは、`Restore` を使います。
`Save` と `Restore` は、2 つ目の引数で、扱う部分を選べます。

[!code-csharp[](../../../samples/Docs/En/Shared/Features/PersistenceExamples.cs#parts)]

[!code-text[](output/persistence-parts.txt)]

1 行目は、並べ替えだけを保存した文字です。
`Restore` では、並べ替えだけが戻り、絞り込みは戻っていません（0 件）。

| `PersistenceParts` | 部分 |
|---|---|
| `Sort` | 並べ替え |
| `Filter` | コードで設定した絞り込み |
| `HeaderFilter` | 見出しの入力欄の絞り込み |
| `Group` | グループ分け |
| `Page` | ページの大きさと、今のページ |
| `Columns` | 列の順番、幅、表示・非表示 |
| `All`（既定） | 上のすべて |
| `None` | なし |

- `PersistenceParts.Sort | PersistenceParts.Columns` のように、`|` で組み合わせます。
- `Restore` で変わるのは、引数で選んだ部分のうち、文字に入っている部分だけです。それ以外は今のままです。
- `InitialState` は、文字に入っている部分をすべて使います。

### 表を作り直したときの列

保存した後でアプリを直し、列を足したり消したりしても、保存した文字はそのまま使えます。

- 保存した文字にない列（新しく足した列）は、保存した列の後ろに並びます。
- 保存した文字にあって、今はない列は、無視します。
- 列は項目名で見分けます。項目名のない列は、見出しで見分けます。

| `TableOptions` の設定 | 意味 | 既定値 |
|---|---|---|
| `InitialState` | 表を作るときに使う、`Save` で保存した文字 | なし |

## 注意点

- 壊れた文字や、`Save` で作っていない文字を渡すと、`FormatException` が起きます。
  `InitialState` に入れたときは、`Load`（`GridTable` を作るとき）で起きます。ファイルから読むときは、例外を受け止めて、保存した文字を使わずに表を作るようにしてください。
- 列の幅は、自動で決まった幅も、数値として保存します。戻した後は、その幅で固定されます。
- 関数で設定した絞り込み（`SetFilter(関数)`）と、関数でのグループ分けは保存しません。
- 絞り込みの値は、JSON の値（文字、数値、true / false、null）として保存します。日時は文字になります。
- 行の選択、スクロールの位置、編集中の値は保存しません。
- **最初は隠していた列（`ColumnDefinition.Visible = false`）を `Column.Show()` で出してから保存しても、隠した状態で保存されます（不具合です）。**
- **一度も描いていない表（コントロールを使わずに作った `GridTable` など）で `Save` すると、列の幅が 0 として保存されます（不具合です）。**
  この文字で戻すと、列は一番狭い幅になります。表を表示した後で保存してください。
  隠している列の幅も 0 になることがあります。
