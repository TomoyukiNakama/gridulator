using Gridulator.Data;
using Gridulator.Rendering;

namespace Gridulator;

/// <summary>Custom sorter (Tabulator <c>sorter: function(a, b, aRow, bRow, column, dir, params)</c>).</summary>
public delegate int SorterFunc(object? a, object? b, Row aRow, Row bRow, Column column, SortDirection dir, ParamBag parameters);

/// <summary>Built-in style comparison filter (Tabulator <c>filters["="]</c> etc.).</summary>
public delegate bool FilterFunc(object? filterValue, object? rowValue, object rowData, ParamBag parameters);

/// <summary>Custom row filter (Tabulator <c>setFilter(function(data, params))</c>).</summary>
public delegate bool RowFilterFunc(object rowData, ParamBag parameters);

/// <summary>Custom cell formatter: returns what to draw in the cell.</summary>
public delegate CellContent FormatterFunc(Cell cell, ParamBag parameters);

/// <summary>Decides whether a cell is editable (Tabulator <c>editable: function(cell)</c>).</summary>
public delegate bool EditableFunc(Cell cell);

/// <summary>Custom validator (Tabulator <c>validator: {type: function(cell, value, parameters)}</c>).</summary>
public delegate bool ValidatorFunc(Cell cell, object? value, object? parameter);

/// <summary>Column calculation (Tabulator <c>bottomCalc: function(values, data, calcParams)</c>).</summary>
public delegate object? CalcFunc(IReadOnlyList<object?> values, IReadOnlyList<object> data, ParamBag parameters);

/// <summary>Mutator/accessor (Tabulator <c>mutator: function(value, data, type, params, component)</c>).</summary>
public delegate object? MutatorFunc(object? value, object data, string type, ParamBag parameters, Cell? cell);

/// <summary>Builds a group header label (Tabulator <c>groupHeader: function(value, count, data, group)</c>).</summary>
public delegate string GroupHeaderFunc(object? value, int count, IReadOnlyList<object> data, GroupRow group);
