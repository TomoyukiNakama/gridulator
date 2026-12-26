using System.Globalization;

namespace Gridulator.Core.Tests;

// Upstream Localize: locale false (default) = the default (English) language; locale true = navigator.language,
// falling back to its prefix ("ja-jp" -> "ja") and then to "default".
public class SystemLocaleTests
{
    private static string WithUiCulture(string culture, Func<string> action)
    {
        var old = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = culture.Length == 0 ? CultureInfo.InvariantCulture : new CultureInfo(culture);
            return action();
        }
        finally
        {
            CultureInfo.CurrentUICulture = old;
        }
    }

    private static string LocaleFor(string? option) =>
        new GridTable(new TableOptions { Locale = option, Columns = TestData.PeopleColumns() }).Localize.Locale;

    [Theory]
    [InlineData("ja-JP", "ja")]
    [InlineData("ja", "ja")]
    [InlineData("en-US", "default")]
    [InlineData("fr-FR", "default")]
    [InlineData("", "default")] // invariant culture: no language
    public void SystemLocale_follows_the_os_display_language(string uiCulture, string expected)
    {
        Assert.Equal(expected, WithUiCulture(uiCulture, () => LocaleFor(TableOptions.SystemLocale)));
    }

    [Fact]
    public void Without_Locale_the_text_is_english_even_on_a_japanese_os()
    {
        Assert.Equal("default", WithUiCulture("ja-JP", () => LocaleFor(null)));
    }

    [Fact]
    public void SetLocale_accepts_the_system_value_too()
    {
        var result = WithUiCulture("ja-JP", () =>
        {
            var t = new GridTable(new TableOptions { Columns = TestData.PeopleColumns() });
            t.Localize.SetLocale(TableOptions.SystemLocale);
            return t.Localize.Locale + "|" + t.Localize.Text("pagination|next");
        });
        Assert.Equal("ja|次へ", result);
    }
}
