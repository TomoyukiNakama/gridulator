using System.Reflection;
using Gridulator.Data;

namespace Gridulator.Docs.Features;

/// <summary>
/// One example of the feature guide (docs/site/features). The pages include the <c>// &lt;name&gt;</c> regions of each class.
/// It does not depend on a UI, so it is compiled into all three documentation projects.
/// Images and outputs are made with <c>--features</c> of Gridulator.Docs.En.Wpf.
/// </summary>
public abstract class DocExample
{
    /// <summary>File name of the image and output, without extension. Example: "sorting-basic".</summary>
    public abstract string Name { get; }

    /// <summary>Image width (DIP).</summary>
    public virtual int Width => 440;

    /// <summary>Image height (DIP).</summary>
    public virtual int Height => 330;

    /// <summary>Whether to take an image. Set to false for output-only examples.</summary>
    public virtual bool HasImage => true;

    /// <summary>Table options. Passed to the control's <c>Load</c>.</summary>
    public abstract TableOptions CreateOptions();

    /// <summary>Operations done from code after the table is created (shown in the docs).</summary>
    public virtual void AfterLoad(GridTable table)
    {
    }

    /// <summary>Sets up the state after a user action, for the image only (not shown in the docs).</summary>
    public virtual void Prepare(GridTable table)
    {
    }

    /// <summary>Text output shown in the docs (CSV and so on), or null if none.</summary>
    public virtual string? Output(GridTable table) => null;

    /// <summary>All examples in this assembly.</summary>
    public static IReadOnlyList<DocExample> All() =>
        typeof(DocExample).Assembly.GetTypes()
            .Where(t => !t.IsAbstract && typeof(DocExample).IsAssignableFrom(t))
            .Select(t => (DocExample)Activator.CreateInstance(t)!)
            .OrderBy(e => e.Name, StringComparer.Ordinal)
            .ToList();

    /// <summary>Product columns (shared by the feature guide examples).</summary>
    // <columns>
    protected static List<ColumnDefinition> ProductColumns() => new()
    {
        new ColumnDefinition("Code", "Code") { Width = 80 },
        new ColumnDefinition("Name", "Name") { Width = 150 },
        new ColumnDefinition("Category", "Category"),
        new ColumnDefinition("Price", "Price") { HozAlign = HorizontalAlign.Right },
        new ColumnDefinition("Stock", "Stock") { HozAlign = HorizontalAlign.Right },
    };
    // </columns>
}
