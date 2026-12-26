# Localization

## What you can do

- The text that the grid shows by itself (pagination buttons and so on) is English by default. You can switch it to Japanese, which is built in.
- Replace some of the text with your own words, or add your own language.
- Switch the language after the table is created.

Column headers and cell values are shown exactly as your app passes them. The display language does not change them.

## Minimal code

Write the language name in `Locale` of `TableOptions`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/LocalizationExamples.cs#ja)]

The grid in this example is grouped by category, split into pages of 6 rows, and has a header filter on the Name column.

## Result

![A grid whose own text is in Japanese: the header filter placeholder, the group header count, the row counter and the pagination buttons](../images/features/localization-ja.png)

Without `Locale`, the text is English:

![A grid whose own text is in English: "filter column...", "(8 items)", "Showing 1-5 of 26 rows", "First", "Prev", "Next" and "Last"](../images/features/localization-default.png)

## Common settings

### Available languages

| `Locale` value | Language |
|---|---|
| `null` (default), `"default"` | English |
| `"ja"` | Japanese |
| `TableOptions.SystemLocale` (`"system"`) | The display language of Windows (or of the OS), from `CultureInfo.CurrentUICulture`. On a Japanese OS it is Japanese; for a language that has no translation, it is English |

- For a name with a `-`, such as `"ja-JP"`, the part before the `-` (`"ja"`) is used.
- Upper and lower case are not distinguished.
- Any other name (`"en"`, `"fr"` and so on) gives English.

### Text that changes with the display language

| Key | English | Japanese | Where it appears |
|---|---|---|---|
| groups\|item | item | 件 | Group header (when the group has 1 row) |
| groups\|items | items | 件 | Group header (when the group has 2 or more rows) |
| pagination\|first | First | 最初 | Pagination button |
| pagination\|prev | Prev | 前へ | Pagination button |
| pagination\|next | Next | 次へ | Pagination button |
| pagination\|last | Last | 最後 | Pagination button |
| pagination\|first_title | First Page | 最初のページ | Text shown when the mouse is over the button (tooltip) |
| pagination\|prev_title | Prev Page | 前のページ | Same as above |
| pagination\|next_title | Next Page | 次のページ | Same as above |
| pagination\|last_title | Last Page | 最後のページ | Same as above |
| pagination\|page_title | Show Page | ページを表示 | Tooltip of the number buttons (followed by the page number) |
| pagination\|counter\|showing | Showing | 表示中 | Pagination row counter |
| pagination\|counter\|of | of | / | Same as above |
| pagination\|counter\|rows | rows | 行 | Same as above |
| pagination\|counter\|pages | pages | ページ | Same as above |
| pagination\|page_size | Page Size | 表示件数 | Label of the list for choosing the number of rows per page (`PaginationSizeSelector`) |
| pagination\|all | All | すべて | The choice 0 in that list (all rows on one page) |
| headerFilters\|default | filter column... | 絞り込み... | Light placeholder text in an empty header filter box |

If a column has `HeaderFilterPlaceholder`, the header filter uses that text instead.

There are also the keys `data|loading` and `data|error`, but in the current version they do not appear on screen.

### Choosing the text yourself

The text for each language is in `LocalizeModule.Languages` (`LocalizeModule` is in the `Gridulator.Modules` namespace).
It is a dictionary keyed by language name, and each value is a "key → text" dictionary.
If you add a new language here, you can write its name in `Locale`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/LocalizationExamples.cs#custom)]

![A grid whose pagination buttons are the symbols ≪ ‹ › ≫](../images/features/localization-custom.png)

- Keys that the added language does not have use the English text. That is why this example lists only the four keys it changes.
  To base a language on Japanese, copy the Japanese dictionary first (`new Dictionary<string, string>(LocalizeModule.Languages["ja"])`), then change it.
- There is only one `Languages` for the whole app. Changing it affects every table. Change it before creating tables.

### Switching after the table is created

Use `Localize` on `GridTable`. When you switch, the grid's text changes right away.

| `Localize` member | Meaning |
|---|---|
| `SetLocale(language name)` | Switches the language. The name is handled the same way as `Locale` |
| `Locale` | The current language name. `"default"` for English |
| `LocaleChanged` | Event raised when `SetLocale` switches the language |
| `Text(key)` | The text of the key in the current language |
| `Culture` | The `CultureInfo` that matches the current language. `null` for English (`"default"`) and when .NET cannot make a culture from the name. On .NET 8 and later, an unknown but well-formed name such as `"xx"` can still make a culture, so it is not `null` |

`Culture` is used as the comparison language when you sort a text column with `locale` set to `true` in `SorterParams` (see [Sorting](sorting.md)).

## Notes

- Without `Locale`, the text is English even if the computer's language is Japanese. To follow the computer's language, write `Locale = TableOptions.SystemLocale`. To always use Japanese, write `Locale = "ja"`.
- `TableOptions.SystemLocale` reads the language when the table is created (or when `SetLocale` is called). Changing the Windows language later does not change the grid.
- The display language does not change how numbers and dates are formatted.
