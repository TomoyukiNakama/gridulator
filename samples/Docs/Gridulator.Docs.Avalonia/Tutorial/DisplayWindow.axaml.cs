using Avalonia.Controls;

namespace Gridulator.Docs.Avalonia.Tutorial;

// <code>
public partial class DisplayWindow : Window
{
    public DisplayWindow()
    {
        InitializeComponent();
        DataContext = new ProductsViewModel();
    }
}
// </code>
