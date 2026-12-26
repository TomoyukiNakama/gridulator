// Ported from Tabulator (MIT) src/js/modules/Localize/Localize.js and defaults/langs.js
using System.Globalization;

namespace Gridulator.Modules;

/// <summary>Localized UI strings (Tabulator "localize" module). Keys use upstream paths such as "pagination|next".</summary>
public sealed class LocalizeModule : GridModule
{
    private string _locale = "default";

    internal LocalizeModule(GridTable table)
        : base(table)
    {
    }

    /// <inheritdoc />
    public override string Name => "localize";

    /// <inheritdoc />
    public override int InitOrder => -100;

    /// <summary>Language packs by locale code; "default" holds the fallback (English) strings.</summary>
    public static Dictionary<string, Dictionary<string, string>> Languages { get; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["default"] = new(StringComparer.Ordinal)
        {
            ["groups|item"] = "item",
            ["groups|items"] = "items",
            ["data|loading"] = "Loading",
            ["data|error"] = "Error",
            ["pagination|page_size"] = "Page Size",
            ["pagination|page_title"] = "Show Page",
            ["pagination|first"] = "First",
            ["pagination|first_title"] = "First Page",
            ["pagination|last"] = "Last",
            ["pagination|last_title"] = "Last Page",
            ["pagination|prev"] = "Prev",
            ["pagination|prev_title"] = "Prev Page",
            ["pagination|next"] = "Next",
            ["pagination|next_title"] = "Next Page",
            ["pagination|all"] = "All",
            ["pagination|counter|showing"] = "Showing",
            ["pagination|counter|of"] = "of",
            ["pagination|counter|rows"] = "rows",
            ["pagination|counter|pages"] = "pages",
            ["headerFilters|default"] = "filter column...",
        },
        ["ja"] = new(StringComparer.Ordinal)
        {
            ["groups|item"] = "件",
            ["groups|items"] = "件",
            ["data|loading"] = "読み込み中",
            ["data|error"] = "エラー",
            ["pagination|page_size"] = "表示件数",
            ["pagination|page_title"] = "ページを表示",
            ["pagination|first"] = "最初",
            ["pagination|first_title"] = "最初のページ",
            ["pagination|last"] = "最後",
            ["pagination|last_title"] = "最後のページ",
            ["pagination|prev"] = "前へ",
            ["pagination|prev_title"] = "前のページ",
            ["pagination|next"] = "次へ",
            ["pagination|next_title"] = "次のページ",
            ["pagination|all"] = "すべて",
            ["pagination|counter|showing"] = "表示中",
            ["pagination|counter|of"] = "/",
            ["pagination|counter|rows"] = "行",
            ["pagination|counter|pages"] = "ページ",
            ["headerFilters|default"] = "絞り込み...",
        },
    };

    /// <summary>Raised when the locale changes.</summary>
    public event EventHandler? LocaleChanged;

    /// <summary>The active locale code.</summary>
    public string Locale => _locale;

    /// <summary>The culture matching the active locale, if it is a valid culture name.</summary>
    public CultureInfo? Culture { get; private set; }

    /// <inheritdoc />
    internal override void Initialize() => SetLocale(Table.Options.Locale ?? "default", raise: false);

    /// <summary>
    /// Sets the locale (Tabulator <c>setLocale</c>); "default" for English, <see cref="TableOptions.SystemLocale"/> for
    /// the operating system's display language. Falls back from "ja-JP" to "ja".
    /// </summary>
    public void SetLocale(string locale) => SetLocale(locale, raise: true);

    private void SetLocale(string locale, bool raise)
    {
        if (string.IsNullOrEmpty(locale)) locale = "default";

        // Upstream locale === true: navigator.language. The invariant culture (no name) means no language: English.
        if (string.Equals(locale, TableOptions.SystemLocale, StringComparison.OrdinalIgnoreCase))
        {
            locale = CultureInfo.CurrentUICulture.Name;
            if (locale.Length == 0) locale = "default";
        }

        if (!Languages.ContainsKey(locale))
        {
            var prefix = locale.Split('-')[0];
            locale = Languages.ContainsKey(prefix) ? prefix : "default";
        }

        _locale = locale;
        try
        {
            Culture = locale == "default" ? null : CultureInfo.GetCultureInfo(locale);
        }
        catch (CultureNotFoundException)
        {
            Culture = null;
        }

        if (raise)
        {
            LocaleChanged?.Invoke(this, EventArgs.Empty);
            Table.RowManager.RefreshActiveData(PipelineStage.Display);
        }
    }

    /// <summary>Gets a localized string (Tabulator <c>langText</c>), falling back to "default".</summary>
    public string Text(string path)
    {
        if (Languages.TryGetValue(_locale, out var lang) && lang.TryGetValue(path, out var v)) return v;
        return Languages["default"].TryGetValue(path, out var d) ? d : string.Empty;
    }
}
