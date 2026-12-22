using System.Windows;
using System.Windows.Input;
using LegoFinder.Application;
using LegoFinder.Domain;

namespace LegoFinder;

public partial class StatsWindow : Window
{
    public StatsWindow(
        List<LegoSet>     sets,
        List<LegoMinifig> minifigs,
        LegoService       service)
    {
        InitializeComponent();

        var counts = service.GetProductCountByType(sets, minifigs);
        totalSetsVal.Text = counts["Sets"].ToString();
        totalMinifsVal.Text = counts["Minifigs"].ToString();
        grandTotalVal.Text = counts.Values.Sum().ToString();

        statsThemeDataGrid.ItemsSource = service.GetThemeStatistics(sets).ToList();

        statsTopSetsDataGrid.ItemsSource = service.GetTopSetsByPartCount(sets, 10)
            .Select(s => new
            {
                s.ProductId,
                s.Name,
                s.Year,
                Theme    = s.Theme?.Name ?? string.Empty,
                s.NumParts
            })
            .ToList();
    }

    private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
            DragMove();
    }
}
