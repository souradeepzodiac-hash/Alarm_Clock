using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using AlarmClock.ViewModels;

namespace AlarmClock.Views;

public partial class WorldClockPage : UserControl
{
    private System.Windows.Point _dragStart;
    private bool _dragging;
    private object? _dragItem;

    public WorldClockPage()
    {
        InitializeComponent();
    }

    private WorldClockViewModel? Vm => DataContext as WorldClockViewModel;

    private void AddCity_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is null) return;

        // Search by country → display that country's live time on the list
        var dlg = new AddCityDialog
        {
            Owner = Window.GetWindow(this)
        };

        if (dlg.ShowDialog() == true && dlg.Result is not null)
        {
            Vm.SelectedSearchResult = dlg.Result;
            if (Vm.AddCityCommand.CanExecute(null))
                Vm.AddCityCommand.Execute(null);
        }
    }

    private void SortManual_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is not null) Vm.SortMode = "Manual";
    }

    private void SortAlpha_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is not null) Vm.SortMode = "Alphabetical";
    }

    private void CityList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragStart = e.GetPosition(null);
        _dragItem = GetDataFromListBox(CityList, e.GetPosition(CityList));
        _dragging = false;
    }

    private void CityList_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _dragItem is null || Vm is null || !Vm.IsManualSort)
            return;

        var pos = e.GetPosition(null);
        if (Math.Abs(pos.X - _dragStart.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(pos.Y - _dragStart.Y) < SystemParameters.MinimumVerticalDragDistance)
            return;

        if (_dragging) return;
        _dragging = true;
        DragDrop.DoDragDrop(CityList, _dragItem, DragDropEffects.Move);
        _dragging = false;
        _dragItem = null;
    }

    private void CityList_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = Vm?.IsManualSort == true ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    private void CityList_Drop(object sender, DragEventArgs e)
    {
        if (Vm is null || !Vm.IsManualSort) return;

        var source = e.Data.GetData(typeof(WorldClockCityViewModel)) as WorldClockCityViewModel
                     ?? _dragItem as WorldClockCityViewModel;
        if (source is null) return;

        var target = GetDataFromListBox(CityList, e.GetPosition(CityList)) as WorldClockCityViewModel;
        var from = Vm.Cities.IndexOf(source);
        var to = target is null ? Vm.Cities.Count - 1 : Vm.Cities.IndexOf(target);
        if (from >= 0 && to >= 0)
            Vm.Reorder(from, to);

        _dragItem = null;
    }

    private static object? GetDataFromListBox(ListBox source, System.Windows.Point point)
    {
        var element = source.InputHitTest(point) as DependencyObject;
        while (element is not null and not ListBoxItem)
            element = VisualTreeHelper.GetParent(element);

        return element is ListBoxItem item ? item.DataContext : null;
    }
}
