using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using LegoFinder.Application;
using LegoFinder.Domain;
using LegoFinder.Infrastructure;
using Microsoft.Win32;

namespace LegoFinder;

public partial class MainWindow : Window
{
    private const string ConnectionString =
        "Data Source=.;Initial Catalog=LegoFinderDB;Integrated Security=True;" +
        "Connect Timeout=30;Encrypt=False;TrustServerCertificate=True";

    private static readonly string ImageBaseDir =
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images");

    private readonly LegoService _service;

    private List<LegoSet> _sets = new();
    private List<LegoMinifig> _minifigs = new();
    private List<Theme> _themes = new();
    private LegoProduct? _current;

    public MainWindow()
    {
        InitializeComponent();
        _service = new LegoService(ConnectionString);
        _ = LoadDataAsync();
    }

    #region TODOS
    private void PopOutBtn_Click(object sender, RoutedEventArgs e)
    {
        // TODO: Open ProductDetailWindow op basis van het huidig geselecteerde product in _current.
    }

    private void ExportFavoritesBtn_Click(object sender, RoutedEventArgs e)
    {
        // TODO: Open een dialoogvenster en sla een CSV op van de favoriete minifigs (zie de examenopgave voor meer instructies).
    }
    #endregion

    #region Gegeven skelet - geen todos
    private async Task LoadDataAsync()
    {
        productsLoadingOverlay.Visibility = Visibility.Visible;
        setsLoadingOverlay.Visibility     = Visibility.Visible;
        minifsLoadingOverlay.Visibility   = Visibility.Visible;

        productTilesListBox.ItemsSource = null;
        setsDataGrid.ItemsSource = null;
        minifsDataGrid.ItemsSource = null;

        try
        {
            await Task.Run(() =>
            {
                _themes   = _service.GetAllThemes();
                _sets     = _service.GetAllSets();
                _minifigs = _service.GetAllMinifigs();
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Could not load data:\n{ex.Message}\n\nCheck the connection string.",
                "Connection error", MessageBoxButton.OK, MessageBoxImage.Warning);

            productsLoadingOverlay.Visibility = Visibility.Collapsed;
            setsLoadingOverlay.Visibility = Visibility.Collapsed;
            minifsLoadingOverlay.Visibility = Visibility.Collapsed;
            return;
        }

        themesListBox.ItemsSource = _themes;

        productTilesListBox.ItemsSource = _sets.Cast<LegoProduct>()
                                               .Concat(_minifigs)
                                               .Select(p => new ProductTileViewModel(p))
                                               .ToList();

        setsDataGrid.ItemsSource   = _sets;
        minifsDataGrid.ItemsSource = _minifigs;

        productsLoadingOverlay.Visibility = Visibility.Collapsed;
        setsLoadingOverlay.Visibility = Visibility.Collapsed;
        minifsLoadingOverlay.Visibility = Visibility.Collapsed;
    }

    private void DisplayProduct(LegoProduct product)
    {
        _current = product;

        detailIdTextBlock.Text = product.ProductId;
        detailNameTextBlock.Text = product.Name;

        detailTypeTextBlock.Text = product switch
        {
            LegoSet     => "SET",
            LegoMinifig => "MINIFIG",
            _           => "?"
        };

        detailPartsTextBlock.Text = product is IBuildable b
            ? $"{b.NumParts:N0} parts"
            : string.Empty;

        if (product is LegoSet set)
        {
            detailThemeTextBlock.Text = set.Theme.Name;
            detailYearTextBlock.Text = set.Year.ToString();
        }
        else
        {
            detailThemeTextBlock.Text = string.Empty;
            detailYearTextBlock.Text = string.Empty;
        }

        LoadDetailThumbnail(product);
    }

    private void LoadDetailThumbnail(LegoProduct product)
    {
        detailImage.Source = null;
        if (string.IsNullOrWhiteSpace(product.ImagePath)) return;

        string subfolder = product is LegoSet ? "sets" : "minifigs";
        string full = Path.Combine(ImageBaseDir, subfolder, product.ImagePath);
        if (!File.Exists(full)) return;

        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.UriSource = new Uri(full, UriKind.Absolute);
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        bmp.DecodePixelHeight = 50;
        bmp.EndInit();
        detailImage.Source = bmp;
    }

    private void ProductTiles_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (productTilesListBox.SelectedItem is ProductTileViewModel vm)
            DisplayProduct(vm.Product);
    }

    private void SetsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (setsDataGrid.SelectedItem is LegoSet s)
            DisplayProduct(s);
    }

    private void MinifsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (minifsDataGrid.SelectedItem is LegoMinifig f)
            DisplayProduct(f);
    }

    private void SetsDataGrid_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
    {
        if (e.PropertyName is "ImagePath" or "HasImage")
            e.Cancel = true;
        else
            e.Column.IsReadOnly = true;
    }

    private void MinifsDataGrid_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
    {
        if (e.PropertyName is "ImagePath" or "HasImage")
            e.Cancel = true;
        else if (e.PropertyName is not "IsFavorite")
            e.Column.IsReadOnly = true;
    }

    private void AddThemeBtn_Click(object sender, RoutedEventArgs e)
    {
        string name = themeNameTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(name)) return;

        try
        {
            _service.AddTheme(name, null);
            themeNameTextBox.Clear();
            _themes = _service.GetAllThemes();
            themesListBox.ItemsSource = _themes;
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Error"); }
    }

    private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();

    private void StatsBtn_Click(object sender, RoutedEventArgs e)
    {
        new StatsWindow(_sets, _minifigs, _service).Show();
    }

    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private sealed class ProductTileViewModel
    {
        public ProductTileViewModel(LegoProduct product)
        {
            Product = product;            
        }

        public LegoProduct Product { get; }
        public string Name { get => Product.Name; }
        public string ThemeName { get => Product is LegoSet s ? s.Theme.Name : string.Empty; }

        public string TileImagePath { get => ResolveImageUri(Product); }

        private static string ResolveImageUri(LegoProduct p)
        {
            if (string.IsNullOrEmpty(p.ImagePath)) return string.Empty;

            string subfolder = p is LegoSet ? "sets" : "minifigs";
            string full = Path.Combine(ImageBaseDir, subfolder, p.ImagePath);
            return File.Exists(full) ? new Uri(full).AbsoluteUri : string.Empty;
        }
    }
    #endregion
}
