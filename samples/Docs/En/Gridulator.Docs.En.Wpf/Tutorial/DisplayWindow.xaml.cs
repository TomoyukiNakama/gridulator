using System.Windows;

namespace Gridulator.Docs.Wpf.Tutorial;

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
