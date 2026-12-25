# Validation

## What you can do

- Check whether a value entered by editing follows rules. For example, "cannot be empty", "0 or more", or "up to 10 characters".
- Choose what happens when a value breaks a rule: keep the editor open so the user enters it again, or set the value and mark the cell.
- Get an event when a value breaks a rule.
- Use your own functions as rules.
- Check all the cells of the table from code.

Validation is done on values entered by [editing](editing.md).

## Minimal code

Write rules as text in the column's `Validators`.
For rules that need a setting, write it after `:`, as in `"min:0"`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ValidationExamples.cs#basic)]

If you write more than one rule, only values that follow all the rules can be entered.

## Result

The image below shows the table after typing "-5" in Price and pressing Enter.
The value breaks `"min:0"`, so the editor does not close.
Enter a correct value, or cancel with the Esc key.

![A table where -5 was typed in Price and the editor stays open](../images/features/validation-basic.png)

## Common settings

### Rule types

These are the names you can use in `Validators`.
Rules other than `required` are not checked when the value is empty (null or empty text). To prevent empty values, also write `required`.

| Syntax | Values that pass |
|---|---|
| `"required"` | Values that are not empty |
| `"numeric"` | Values that can be converted to a number |
| `"integer"` | Values that can be converted to an integer (`"5"` passes, `"5.5"` fails) |
| `"float"` | Numbers with a fractional part (`"5.5"` passes, `"5"` fails) |
| `"string"` | Values that cannot be converted to a number (`"abc"` passes, `"5"` fails) |
| `"alphanumeric"` | Values made only of ASCII letters and digits |
| `"min:number"` | Numbers greater than or equal to the number |
| `"max:number"` | Numbers less than or equal to the number |
| `"minLength:number"` | The length is at least the number |
| `"maxLength:number"` | The length is at most the number |
| `"starts:text"` | Starts with the text. Not case-sensitive |
| `"ends:text"` | Ends with the text. Not case-sensitive |
| `"in:list of values"` | Text equal to one of the values. Separate the values with a vertical bar (&#124;) (example: <code>"in:red&#124;blue"</code>). Case-sensitive |
| `"regex:regular expression"` | Matches the regular expression |
| `"unique"` | No other row has the same value in the same column |

If you write a name that does not exist, no exception is thrown. That rule is skipped, and the other rules are still checked.
A warning is written with `System.Diagnostics.Trace` when the column is created. You can see it in the Output window of the Visual Studio debugger.

### What happens when a value breaks a rule (ValidationMode)

Choose with `TableOptions.ValidationMode`.

| Value | Behavior |
|---|---|
| `"blocking"` (default) | The value is not set. The editor stays open |
| `"highlight"` | The value is set, and the cell gets a red border |
| `"manual"` | Nothing is checked when editing. Cells are marked only when you check from code |

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ValidationExamples.cs#highlight)]

The image below shows `"highlight"` after emptying a Name and entering "-20" in Price.

![A table with red borders on the cells that break rules](../images/features/validation-highlight.png)

The red border disappears when you enter a valid value in that cell again.

With `"blocking"`, when a value breaks a rule, clicking outside the editor does not move to another cell.
Clicking a header does not sort either.

### Know when a value breaks a rule

When you try to commit a value that breaks a rule, the `ValidationFailed` event is raised.
It is raised with `"blocking"` and `"highlight"`. It is not raised with `"manual"`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ValidationExamples.cs#event)]

This is the output after the action shown in the result image.

[!code-text[](output/validation-basic.txt)]

| `ValidationFailedEventArgs` | Meaning |
|---|---|
| `Cell` | The edited cell |
| `Value` | The entered value |
| `Errors` | The rules that were broken, as written in `Validators` (such as `"min:0"`) |

With `"highlight"`, `CellEdited` is raised after `ValidationFailed`.

### Write your own rules

Write a rule used only by one column as a function in `ValidatorFunctions`.
For a rule you use many times, register it with a name in `ValidateModule.Validators`, and you can write the name in `Validators`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ValidationExamples.cs#custom)]

The arguments of the function are, in order: the cell, the entered value and the setting. Return true if the value passes.
For a rule written in `Validators`, the setting is the text after `:`. For `ValidatorFunctions`, the setting is null.

The output below is the result of checking values with `table.Validate.Validate(cell, value)`.
It returns the names of the rules that were broken. Functions in `ValidatorFunctions` are named `function`, `function1`, `function2` and so on.

[!code-text[](output/validation-custom.txt)]

### Check from code

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ValidationExamples.cs#code)]

[!code-text[](output/validation-code.txt)]

| Method or property | Meaning |
|---|---|
| `table.Validate.ValidateTable()` | Checks the cells of all rows and marks the invalid cells. Returns the invalid cells |
| `table.Validate.ValidateCell(cell)` | Checks the current value of one cell and marks it. Returns true if it passes |
| `table.Validate.Validate(cell, value)` | Checks whether a value follows the rules. Does not mark. Returns the rules that were broken |
| `table.Validate.InvalidCells` | The marked cells |
| `table.Validate.ClearValidation()` | Removes all marks. If you pass a list of cells, removes only those |
| `cell.IsValid` | Whether the value passed the last check |
| `cell.ValidationErrors` | The rules that were broken at the last check |

`ValidateTable()` also checks rows hidden by filtering.

## Notes

- Besides the rules you write, the error `"type"` appears when edited text cannot be converted to the type of the field (such as `abc` for an `int` property). It always keeps the editor open, even when `ValidationMode` is `"highlight"` or `"manual"` ([Editing](editing.md)).
- Only values entered in an editor are checked.
  `cell.SetValue`, `row.Update`, pasting, and changes to the `ItemsSource` or `DataSource` data are not checked.
  If needed, call `ValidateCell` or `ValidateTable` after the change.
- Rules are checked even when you commit without changing the value.
- `"float"` means "has a fractional part". Integers such as `"5"` fail. To allow both decimals and integers, use `"numeric"`.
- `"in"` compares as text. In a number column (editor `"number"`), the entered value becomes a number, so it does not pass `"in:1|2"`.
- `"min"` and `"max"` fail text that cannot be converted to a number (such as `"abc"`).
- `cell.ClearValidation()` removes the mark from one cell. It works like `table.Validate.ClearValidation(new[] { cell })`. The cell is removed from `table.Validate.InvalidCells`, and the red border disappears.
- If you cancel the editor (Esc key) with `"blocking"`, the mark on that cell is removed.
