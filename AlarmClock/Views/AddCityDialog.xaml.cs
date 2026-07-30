using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AlarmClock.Services;

namespace AlarmClock.Views;

/// <summary>Search countries and return a zone to display on World Clock.</summary>
public partial class AddCityDialog : Window
{
    private readonly TimeZoneCatalogService _catalog = new();

    public TimeZoneCatalogService.ZoneSearchResult? Result { get; private set; }

    public AddCityDialog()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            SearchBox.Focus();
            RefreshList(string.Empty);
        };
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        var q = SearchBox.Text?.Trim() ?? string.Empty;
        HintText.Text = q.Length == 0 ? "Popular countries" : $"Results for “{q}”";
        RefreshList(q);
    }

    private void RefreshList(string query)
    {
        ResultsList.ItemsSource = _catalog.SearchCountries(query).Take(50).ToList();
    }

    private void ResultsList_MouseDoubleClick(object sender, MouseButtonEventArgs e) => TryAccept();

    private void Add_Click(object sender, RoutedEventArgs e) => TryAccept();

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void TryAccept()
    {
        if (ResultsList.SelectedItem is TimeZoneCatalogService.CountrySearchResult c)
        {
            // Display country name; time zone drives the live clock
            Result = new TimeZoneCatalogService.ZoneSearchResult(
                c.Country,
                c.TimeZoneId,
                c.Detail);
            DialogResult = true;
            Close();
            return;
        }

        MessageBox.Show(this,
            "Select a country from the list to display its current time.",
            "Search country",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }
}
