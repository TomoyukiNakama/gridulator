# 入力チェック

## できること

- 編集で入力した値が、条件に合うかを調べます。たとえば「空にできない」「0 以上」「10 文字まで」などです。
- 条件に合わないときの動きを選べます。エディタを閉じずに入力し直させるか、値は入れてセルに印を付けるかです。
- 条件に合わなかったことを、イベントで知らせます。
- 自分で書いた関数を、条件として使えます。
- コードから、表のすべてのセルをチェックできます。

入力チェックは、[編集](editing.md)で入力した値に対して行います。

## 最小のコード

列の `Validators` に、条件を文字で書きます。
条件に設定が要るものは、`"min:0"` のように `:` の後に書きます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/ValidationExamples.cs#basic)]

複数の条件を書くと、すべての条件に合う値だけを入力できます。

## 結果の画像

次の画像は、価格に「-5」と入力して Enter キーを押した状態です。
`"min:0"` に合わないので、エディタは閉じません。
正しい値を入れ直すか、Esc キーで取り消します。

![価格に -5 を入力して、エディタが閉じずに残っている表](../images/features/validation-basic.png)

## よく使う設定

### 条件の種類

`Validators` に使える名前です。
`required` 以外の条件は、値が空（null か空の文字）のときは調べません。空にさせないときは、`required` も書きます。

| 書き方 | 合う値 |
|---|---|
| `"required"` | 空でない値 |
| `"numeric"` | 数値にできる値 |
| `"integer"` | 整数にできる値（`"5"` は合い、`"5.5"` は合わない） |
| `"float"` | 小数部分のある数値（`"5.5"` は合い、`"5"` は合わない） |
| `"string"` | 数値にできない値（`"abc"` は合い、`"5"` は合わない） |
| `"alphanumeric"` | 半角の英字と数字だけの値 |
| `"min:数"` | 数以上の数値 |
| `"max:数"` | 数以下の数値 |
| `"minLength:数"` | 文字数が数以上 |
| `"maxLength:数"` | 文字数が数以下 |
| `"starts:文字"` | 文字で始まる。大文字と小文字は区別しません |
| `"ends:文字"` | 文字で終わる。大文字と小文字は区別しません |
| `"in:値の並び"` | 並びのどれかと同じ文字。値は縦線（&#124;）で区切ります（例: <code>"in:赤&#124;青"</code>）。大文字と小文字は区別します |
| `"regex:正規表現"` | 正規表現に合う |
| `"unique"` | ほかの行の同じ列に、同じ値がない |

存在しない名前を書いても、例外は起きません。その条件は飛ばし、ほかの条件は調べます。
列を作るときに、`System.Diagnostics.Trace` で警告を書きます。Visual Studio のデバッガーの出力ウィンドウで見られます。

### 条件に合わないときの動き（ValidationMode）

`TableOptions.ValidationMode` で選びます。

| 値 | 動き |
|---|---|
| `"blocking"`（既定） | 値を入れません。エディタを閉じずに残します |
| `"highlight"` | 値を入れて、セルに赤い枠を付けます |
| `"manual"` | 編集のときは調べません。コードから調べたときだけ印を付けます |

[!code-csharp[](../../../../samples/Docs/Shared/Features/ValidationExamples.cs#highlight)]

次の画像は、`"highlight"` で、商品名を空にし、価格に「-20」を入れた状態です。

![条件に合わないセルに赤い枠が付いた表](../images/features/validation-highlight.png)

赤い枠は、そのセルに条件に合う値を入れ直すと消えます。

`"blocking"` で条件に合わないとき、エディタの外をクリックしても、ほかのセルには移りません。
見出しのクリックでの並べ替えもしません。

### 条件に合わなかったことを知る

条件に合わない値で確定しようとすると、`ValidationFailed` イベントが起きます。
`"blocking"` と `"highlight"` で起きます。`"manual"` では起きません。

[!code-csharp[](../../../../samples/Docs/Shared/Features/ValidationExamples.cs#event)]

結果の画像の操作をしたときの出力です。

[!code-text[](output/validation-basic.txt)]

| `ValidationFailedEventArgs` | 意味 |
|---|---|
| `Cell` | 編集したセル |
| `Value` | 入力された値 |
| `Errors` | 合わなかった条件。`Validators` に書いた文字のまま（`"min:0"` など） |

`"highlight"` では、`ValidationFailed` の後に `CellEdited` が起きます。

### 自分で条件を書く

その列だけで使う条件は、`ValidatorFunctions` に関数で書きます。
何度も使う条件は、`ValidateModule.Validators` に名前を付けて登録すると、`Validators` に名前で書けます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/ValidationExamples.cs#custom)]

関数の引数は、セル、入力された値、設定の順です。条件に合えば true を返します。
`Validators` に書いた条件では、設定に `:` の後の文字が入ります。`ValidatorFunctions` では、設定は null です。

次の出力は、`table.Validate.Validate(セル, 値)` で、値が条件に合うかを調べた結果です。
合わなかった条件の名前が返ります。`ValidatorFunctions` の関数は、`function`、`function1`、`function2` … という名前になります。

[!code-text[](output/validation-custom.txt)]

### コードからチェックする

[!code-csharp[](../../../../samples/Docs/Shared/Features/ValidationExamples.cs#code)]

[!code-text[](output/validation-code.txt)]

| メソッドとプロパティ | 意味 |
|---|---|
| `table.Validate.ValidateTable()` | すべての行のセルを調べ、合わないセルに印を付けます。合わないセルを返します |
| `table.Validate.ValidateCell(セル)` | 1 つのセルの今の値を調べ、印を付けます。合えば true を返します |
| `table.Validate.Validate(セル, 値)` | 値が条件に合うかを調べます。印は付けません。合わなかった条件を返します |
| `table.Validate.InvalidCells` | 印の付いているセル |
| `table.Validate.ClearValidation()` | すべての印を消します。セルの並びを渡すと、そのセルだけ消します |
| `cell.IsValid` | 最後に調べたとき、条件に合ったか |
| `cell.ValidationErrors` | 最後に調べたとき、合わなかった条件 |

`ValidateTable()` は、絞り込みで隠れている行も調べます。

## 注意点

- 自分で書いた規則のほかに、編集した文字を項目の型に変換できないとき（`int` のプロパティに `abc` など）は、エラー `"type"` が付きます。`ValidationMode` が `"highlight"` や `"manual"` でも、エディタは開いたままになります（[編集](editing.md)）。
- チェックするのは、エディタで入力した値だけです。
  `cell.SetValue`、`row.Update`、貼り付け、`ItemsSource` や `DataSource` のデータの変更では調べません。
  必要なら、変更の後に `ValidateCell` か `ValidateTable` を呼びます。
- 値を変えずに確定したときも、条件を調べます。
- `"float"` は「小数部分がある」という条件です。`"5"` のような整数は合いません。小数も整数も入れられるようにするには `"numeric"` を使います。
- `"in"` は文字として比べます。数値の列（エディタが `"number"`）では、入力した値が数値になるので、`"in:1|2"` に合いません。
- `"min"` と `"max"` は、数値にできない文字（`"abc"` など）を合わないとします。
- `cell.ClearValidation()` は、1 つのセルの印を消します。`table.Validate.ClearValidation(new[] { cell })` と同じです。セルは `table.Validate.InvalidCells` から消え、赤い枠も消えます。
- `"blocking"` でエディタを取り消す（Esc キー）と、そのセルの印は消えます。
