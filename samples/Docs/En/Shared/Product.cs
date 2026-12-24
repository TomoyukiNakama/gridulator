using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Gridulator.Docs;

// <product>
/// <summary>One row of the product list. It implements INotifyPropertyChanged so that the screen learns about value changes.</summary>
public class Product : INotifyPropertyChanged
{
    private string _code = string.Empty;
    private string _name = string.Empty;
    private string _category = string.Empty;
    private decimal _price;
    private int _stock;
    private bool _discontinued;
    private DateTime _releaseDate;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Code { get => _code; set => Set(ref _code, value); }

    public string Name { get => _name; set => Set(ref _name, value); }

    public string Category { get => _category; set => Set(ref _category, value); }

    public decimal Price { get => _price; set => Set(ref _price, value); }

    public int Stock { get => _stock; set => Set(ref _stock, value); }

    public bool Discontinued { get => _discontinued; set => Set(ref _discontinued, value); }

    public DateTime ReleaseDate { get => _releaseDate; set => Set(ref _releaseDate, value); }

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
// </product>
