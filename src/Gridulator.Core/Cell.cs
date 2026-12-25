// Ported from Tabulator (MIT) src/js/core/cell/Cell.js
namespace Gridulator;

/// <summary>A cell: the intersection of a data row and a leaf column.</summary>
public sealed class Cell
{
    internal Cell(Row row, Column column)
    {
        Row = row;
        Column = column;
    }

    /// <summary>The row.</summary>
    public Row Row { get; }

    /// <summary>The column.</summary>
    public Column Column { get; }

    /// <summary>The owning table.</summary>
    public GridTable Table => Row.Table;

    /// <summary>The current value.</summary>
    public object? Value => Column.GetFieldValue(Row.Data);

    /// <summary>The value before the last change.</summary>
    public object? OldValue { get; internal set; }

    /// <summary>The value when first edited (for <see cref="IsEdited"/>).</summary>
    public object? InitialValue { get; internal set; }

    /// <summary>True if the value was changed by editing since load or the last <see cref="ClearEdited"/>.</summary>
    public bool IsEdited { get; internal set; }

    /// <summary>Validation errors from the last validation, empty when valid.</summary>
    public IReadOnlyList<string> ValidationErrors { get; internal set; } = Array.Empty<string>();

    /// <summary>True if the last validation passed.</summary>
    public bool IsValid => ValidationErrors.Count == 0;

    /// <summary>Field of the column.</summary>
    public string? Field => Column.Field;

    /// <summary>
    /// The calc row when this cell is a cell of a calculation row, passed to calc formatters
    /// (<see cref="ColumnDefinition.TopCalcFormatter"/>, <see cref="ColumnDefinition.BottomCalcFormatter"/>); null for a
    /// data cell. A calc cell's <see cref="Row"/> is a stand-in row that is not in the table: its
    /// <see cref="Gridulator.Row.Data"/> holds the calc values by field (upstream <c>CalcComponent.getData()</c>).
    /// </summary>
    public CalcRow? CalcRow { get; internal set; }

    /// <summary>Sets the value programmatically (Tabulator <c>cell.setValue</c>).</summary>
    public void SetValue(object? value) => Table.SetCellValue(this, value, CellChangeSource.Api);

    /// <summary>Restores the previous value.</summary>
    public void RestoreOldValue() => Table.SetCellValue(this, OldValue, CellChangeSource.Api);

    /// <summary>Clears the edited flag.</summary>
    public void ClearEdited()
    {
        IsEdited = false;
        InitialValue = null;
    }

    /// <summary>
    /// Clears validation errors (Tabulator <c>cell.clearValidation</c>): the cell is removed from
    /// <see cref="Modules.ValidateModule.InvalidCells"/> and the table is redrawn, like
    /// <see cref="Modules.ValidateModule.ClearValidation"/> for this cell.
    /// </summary>
    public void ClearValidation() => Table.Validate.ClearValidation(new[] { this });

    /// <inheritdoc />
    public override string ToString() => $"Cell({Row.Index}, {Column.Field})";
}

/// <summary>Why a cell value changed.</summary>
public enum CellChangeSource
{
    /// <summary>Code called <see cref="Cell.SetValue"/> or <see cref="Row.Update"/>.</summary>
    Api,

    /// <summary>The user edited the cell.</summary>
    Edit,

    /// <summary>Undo or redo.</summary>
    History,

    /// <summary>Clipboard paste.</summary>
    Paste,
}
