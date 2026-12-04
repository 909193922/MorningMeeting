using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MorningMeetingV2.Desktop.ViewModels;

namespace MorningMeetingV2.Desktop.Views;

public partial class TaskQueryView
{
    private static readonly HashSet<ComboBox> RestoringSummary = [];

    public TaskQueryView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        DataContextChanged += async (_, e) => await LoadFiltersAsync(e.NewValue);
    }

    private async void OnLoaded(object sender, RoutedEventArgs e) =>
        await LoadFiltersAsync(DataContext);

    private static async Task LoadFiltersAsync(object? dataContext)
    {
        if (dataContext is TaskQueryViewModel vm)
            await vm.LoadFiltersCommand.ExecuteAsync(null);
    }

    private void FilterCombo_OnPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not ComboBox combo)
            return;
        var item = FindAncestor<ComboBoxItem>(e.OriginalSource as DependencyObject);
        if (item?.DataContext is QueryChoice choice)
        {
            choice.IsSelected = !choice.IsSelected;
            ShowSummary(combo, defer: true);
            combo.IsDropDownOpen = true;
            e.Handled = true;
            return;
        }
        if (!combo.IsDropDownOpen)
        {
            combo.IsDropDownOpen = true;
            e.Handled = true;
        }
    }

    private void FilterCombo_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox combo)
            ShowSummary(combo, defer: true);
    }

    private void FilterCombo_OnDropDownClosed(object? sender, EventArgs e)
    {
        if (sender is ComboBox combo)
            ShowSummary(combo, defer: true);
    }

    private void FilterCombo_OnLostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is ComboBox combo)
            ShowSummary(combo, defer: true);
    }

    private static void ShowSummary(ComboBox combo, bool defer)
    {
        if (!RestoringSummary.Add(combo))
            return;
        try
        {
            if (combo.DataContext is not TaskQueryViewModel)
                return;
            var summary = SummaryOf(combo);
            if (summary is null)
                return;
            if (combo.SelectedIndex >= 0)
                combo.SelectedIndex = -1;
            if (BindingOperations.GetBinding(combo, ComboBox.TextProperty) is null)
            {
                combo.SetBinding(ComboBox.TextProperty, new Binding(summary.Property)
                {
                    Source = summary.Source,
                    Mode = BindingMode.OneWay
                });
            }
            else
            {
                BindingOperations.GetBindingExpression(combo, ComboBox.TextProperty)?.UpdateTarget();
            }
        }
        finally
        {
            RestoringSummary.Remove(combo);
        }

        if (!defer)
            return;
        combo.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, () => ShowSummary(combo, defer: false));
    }

    private static FilterText? SummaryOf(ComboBox combo)
    {
        if (combo.DataContext is not TaskQueryViewModel vm)
            return null;
        if (ReferenceEquals(combo.ItemsSource, vm.LineGroups.DropDownItems))
            return new FilterText(vm.LineGroups, nameof(QueryFilter.Summary));
        if (ReferenceEquals(combo.ItemsSource, vm.Users.DropDownItems))
            return new FilterText(vm.Users, nameof(QueryFilter.Summary));
        if (ReferenceEquals(combo.ItemsSource, vm.Projects.DropDownItems))
            return new FilterText(vm.Projects, nameof(QueryFilter.Summary));
        return null;
    }

    private sealed record FilterText(object Source, string Property);

    private static T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
    {
        while (current is not null)
        {
            if (current is T match)
                return match;
            current = VisualTreeHelper.GetParent(current);
        }
        return null;
    }
}
