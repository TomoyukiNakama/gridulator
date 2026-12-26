# 見た目（テーマ）

## できること

- 表の色、文字（フォント）、余白を変えます。
- 暗い色のテーマ（`GridTheme.Midnight`）を使えます。
- WPF と Avalonia では、表のまわりの枠やスクロールバーを、テンプレートで変えられます。

表の中（セル、見出し、行）の見た目は、`GridTheme` で決めます。
`GridTheme` は 3 つの UI で共通です。同じテーマなら、WinForms、WPF、Avalonia で同じ見た目になります。

## 最小のコード

`Load` が返した表（`GridTable`）の `Theme` に、テーマを入れます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/ThemeExamples.cs#midnight)]

## 結果の画像

![暗い色の表。見出しは濃い灰色、行は灰色の濃淡が交互になっている](../images/features/theme-midnight.png)

## よく使う設定

### 一部の色や文字を変える

`GridTheme.Default` は、既定のテーマの写しを返します。
これをもとに、変えたいプロパティだけを書き換えて、`Theme` に入れます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/ThemeExamples.cs#custom)]

![見出しが青く、行の高さが少し高い表](../images/features/theme-custom.png)

色は `GridColor` で表します。

- `GridColor.Parse("#2f5597")`: `#rgb`、`#rrggbb`、`#aarrggbb`、`rgb(r, g, b)` の形と、いくつかの色の名前（`white`、`black`、`red`、`gray` など）を読みます。読めない文字は `FormatException` です。
- `GridColor.FromRgb(255, 255, 255)`: 赤・緑・青を 0〜255 で指定します。
- `new GridColor(a, r, g, b)`: 透明度（a）も指定します。

文字は `GridFont` で表します。
`new GridFont(フォント名, 大きさ, bold: 太字か, italic: 斜体か)` です。

### 大きさの単位

`GridTheme` の大きさ（文字の大きさ、余白、高さ）の単位は、1/96 インチです。
WPF と Avalonia の大きさの単位と同じです。
画面の拡大率が 150% なら、1.5 倍の数のピクセルで描きます。

文字の大きさも同じ単位です。ポイントではありません。
既定の 14 は、10.5 ポイントです。

### GridTheme のプロパティ

色のプロパティです。

| プロパティ | 色を付ける所 | 既定値 |
|---|---|---|
| `Background` | 表の背景（行のない所） | `#888888` |
| `Border` | 表の外枠 | `#999999` |
| `HeaderBackground` | 見出しの背景 | `#e6e6e6` |
| `HeaderText` | 見出しの文字 | `#555555` |
| `HeaderBorder` | 見出しの区切り線 | `#aaaaaa` |
| `HeaderSeparator` | 見出しの下の線 | `#999999` |
| `SortArrowActive` | 並べ替えている列の三角 | `#666666` |
| `SortArrowInactive` | 並べ替えていない列の三角 | `#bbbbbb` |
| `RowBackground` | 行の背景 | `#ffffff` |
| `RowAltBackground` | 1 行おきの行の背景（`StripedRows` が `true` のとき） | `#efefef` |
| `RowBorder` | 行とセルの区切り線 | `#aaaaaa` |
| `RowText` | 行の文字 | `#333333` |
| `RowHoverBackground` | マウスが乗っている行の背景 | `#bbbbbb` |
| `RowSelectedBackground` | 選んだ行の背景 | `#9abcea` |
| `RowSelectedBackgroundHover` | 選んだ行にマウスが乗っているときの背景 | `#769bcc` |
| `FocusBorder` | 選んでいるセルの枠 | `#2975dd` |
| `EditBox` | 編集中のセルの枠 | `#1d68cd` |
| `Error` | 入力のチェック（`Validators`）に合わないセルの枠 | `#dd0000` |
| `GroupBackground` | グループの見出し行の背景 | `#cccccc` |
| `GroupText` | グループの見出し行の文字 | `#333333` |
| `CalcBackground` | 集計の行の背景 | `#e6e6e6` |
| `FooterBackground` | ページ切り替えの帯の背景 | `#e6e6e6` |
| `FooterText` | ページ切り替えの帯の文字 | `#555555` |
| `FooterBorder` | ページ切り替えの帯の線 | `#aaaaaa` |
| `FooterActive` | 今のページのボタンの文字 | `#dd0000` |
| `PlaceholderText` | 行がないときに出す文字（`TableOptions.Placeholder`） | `#cccccc` |
| `Link` | リンクの文字 | `#1d68cd` |
| `Tick` | チェックの印（`tickCross` の書式） | `#2dc214` |
| `Cross` | バツの印（`tickCross` の書式） | `#ce1515` |
| `Star` | 星（`star` の書式） | `#ffea00` |
| `StarEmpty` | 空の星の線 | `#999999` |

文字と大きさのプロパティです。

| プロパティ | 意味 | 既定値 |
|---|---|---|
| `CellFont` | セルの文字 | `Segoe UI`、14 |
| `HeaderFont` | 見出しの文字 | `Segoe UI`、14、太字 |
| `CellPaddingX` | セルの左右の余白 | 4 |
| `CellPaddingY` | セルの上下の余白 | 4 |
| `HeaderPadding` | 見出しの余白 | 4 |
| `SortArrowWidth` | 並べ替えの三角のために見出しに空ける幅 | 18 |
| `HeaderFilterHeight` | 見出しの下の絞り込みの入力欄の高さ | 26 |
| `FooterHeight` | ページ切り替えの帯の高さ | 34 |
| `ResizeHandleWidth` | 見出しの端で、列の幅を変えられる所の幅 | 6 |
| `GroupIndent` | グループの段ごとの字下げ | 20 |
| `StripedRows` | 1 行おきに背景の色を変えるか | `true` |
| `HoverHighlight` | マウスが乗っている行の色を変えるか | `true` |

行の高さは、`CellFont` の高さと `CellPaddingY` から決まります。折り返した文字や画像がある行は、それに合わせて高くなります。
どの行も決まった高さにしたいときは、`TableOptions.RowHeight` を使います。

`GridTheme.Midnight` は、`Background`、`Border`、見出し、行、グループ、集計、ページ切り替えの帯、並べ替えの三角、`PlaceholderText`、`Link` の色を暗い色にしたテーマです。
文字と大きさは既定と同じです。

### WPF: 枠とテンプレート

WPF の `GridControl` は、テンプレートを持つコントロール（`Control`）です。
既定のテンプレートは、枠（`Border`）の中に、表を描く部分とスクロールバーを置いています。

枠の色と太さは、コントロールのプロパティで変えられます。
`BorderBrush`、`BorderThickness`、`Padding`、`Background` がテンプレートに渡されます。

[!code-xml[](../../../../samples/Docs/Gridulator.Docs.Wpf/Features/ThemeWindow.xaml#grid)]

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Wpf/Features/ThemeWindow.xaml.cs#code)]

枠の形やスクロールバーを変えるときは、スタイルでテンプレートを置き換えます。

[!code-xml[](../../../../samples/Docs/Gridulator.Docs.Wpf/Features/GridControlStyle.xaml#style)]

| テンプレートの部品の名前 | 型 | 必要か |
|---|---|---|
| `PART_Surface` | `Gridulator.Wpf.Primitives.GridSurface` | 必ず置きます。表はここに描かれます |
| `PART_VerticalScrollBar` | `ScrollBar` | なくてもかまいません |
| `PART_HorizontalScrollBar` | `ScrollBar` | なくてもかまいません |

スクロールバーは、必要なときだけ表示されます（`GridControl` が `Visibility` を切り替えます）。
部品の名前は、`GridControl.SurfacePartName` などの定数にもなっています。

### Avalonia: 枠とコントロールテーマ

Avalonia の `GridControl` は、テンプレートを持つコントロール（`TemplatedControl`）です。
既定の見た目は `GridControl.DefaultTheme`（`ControlTheme`）です。

枠の色、太さ、角の丸みは、コントロールのプロパティで変えられます。
`BorderBrush`、`BorderThickness`、`CornerRadius`、`Padding`、`Background` がテンプレートに渡されます。

[!code-xml[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Features/ThemeWindow.axaml#grid)]

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Features/ThemeWindow.axaml.cs#code)]

テンプレートを置き換えるときは、`GridControl` の型をキーにした `ControlTheme` を、アプリやウィンドウのリソースに入れます。
`App.axaml` の `Application.Resources` に入れると、すべての `GridControl` に効きます。

[!code-xml[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Features/GridControlTheme.axaml#theme)]

部品の名前と役割は、WPF と同じです（`PART_Surface` の型は `Gridulator.Avalonia.Primitives.GridSurface`）。
コントロールの `Theme` プロパティに `ControlTheme` を直接入れたときは、そちらが使われます。

Avalonia では、言葉が 2 つあるので気をつけてください。

- `GridControl.Theme`: Avalonia の `ControlTheme`（枠とテンプレート）
- `GridTable.Theme`: Gridulator の `GridTheme`（表の中の色と文字）

### WinForms

WinForms の `GridControl` には、テンプレートはありません。
見た目は、`GridTable.Theme` で決めます。

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.WinForms/Features/ThemeForm.cs#code)]

`BackColor` は、表を `Load` する前だけ使われます。表を出した後は、`GridTheme.Background` で塗ります。
編集中に出る入力欄の文字は、`CellFont` に合わせます。

### 高 DPI（画面の拡大率）

WPF と Avalonia は、UI が拡大率に合わせて描くので、設定はいりません。

WinForms では、アプリを高 DPI に対応させると、`GridControl` は拡大率に合わせて描きます。
拡大率の違うモニターにウィンドウを動かしたときも、描き直します。

.NET 8 以降では、`Main` の最初で設定します。

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.WinForms/Features/ThemeForm.cs#highdpi)]

.NET Framework 4.7.2 では、`App.config` と `app.manifest` で設定します。

[!code-xml[](../../../../samples/Docs/Gridulator.Docs.WinForms/App.config)]

[!code-xml[](../../../../samples/Docs/Gridulator.Docs.WinForms/app.manifest)]

`app.manifest` は、プロジェクトの `ApplicationManifest` で指定します。

## 注意点

- 表に入れた後のテーマのプロパティを書き換えても、表はすぐには描き直しません。行の高さも計算し直しません。
  テーマを書き換えたら、もう一度 `Theme` に入れてください。`Theme` に入れると、行の高さと列の幅を計算し直して描き直します。
- `GridTheme.Default` と `GridTheme.Midnight` は、呼ぶたびに新しい写しを返します。書き換えても、ほかの表には影響しません。
- 表ごとにテーマを持ちます。アプリ全体の既定のテーマを変える設定はありません。表を作るたびに `Theme` に入れてください。
- `TableOptions` にはテーマの設定はありません。`Load` の後で `GridTable.Theme` に入れます。
- WPF の `Style` や Avalonia の `ControlTheme` で、セルの色や文字は変えられません。`GridTheme` を使ってください。
- 指定したフォントがない PC では、ほかのフォントで描かれます。
- このページの WPF のテンプレート、Avalonia の `ControlTheme`、WinForms の例の画像はありません。表の中の見た目は、上の画像と同じです。
