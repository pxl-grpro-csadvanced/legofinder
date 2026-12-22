using System.Windows;
using System.Windows.Input;

namespace LegoFinder;

public partial class ProductDetailWindow : Window
{
    //TODO: zorg er voor dat de details van het geselecteerde product getoond worden
    public ProductDetailWindow()
    {
        InitializeComponent();
    }

    private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
            DragMove();
    }
}
