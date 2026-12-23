// Ported from Tabulator (MIT) src/js/core/Module.js
namespace Gridulator;

/// <summary>
/// Base class for table features (Tabulator modules). A module registers pipeline handlers
/// in its constructor and applies initial options in <see cref="Initialize"/>.
/// </summary>
public abstract class GridModule
{
    /// <summary>Creates the module.</summary>
    protected GridModule(GridTable table) => Table = table ?? throw new ArgumentNullException(nameof(table));

    /// <summary>The owning table.</summary>
    protected GridTable Table { get; }

    /// <summary>Upstream module name, e.g. "sort".</summary>
    public abstract string Name { get; }

    /// <summary>Initialization order; lower runs first (Tabulator <c>moduleInitOrder</c>).</summary>
    public virtual int InitOrder => 0;

    /// <summary>Called once after columns are created and before data is loaded.</summary>
    internal protected virtual void Initialize() { }

    /// <summary>Called after the columns were (re)built.</summary>
    internal protected virtual void OnColumnsChanged() { }
}
