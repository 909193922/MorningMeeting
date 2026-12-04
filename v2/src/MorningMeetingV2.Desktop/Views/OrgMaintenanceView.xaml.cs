using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Desktop.ViewModels;

namespace MorningMeetingV2.Desktop.Views;

public partial class OrgMaintenanceView
{
    public OrgMaintenanceView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        DataContextChanged += (_, e) => HookViewModel(e.NewValue);
    }

    private void OnLoaded(object sender, System.Windows.RoutedEventArgs e) =>
        HookViewModel(DataContext);

    private void HookViewModel(object? dataContext)
    {
        if (dataContext is OrgMaintenanceViewModel vm)
            vm.EndGridEdit = CommitAllGridEdits;
    }

    private void CommitAllGridEdits()
    {
        CommitGrid(LinesGrid);
        CommitGrid(LineGroupsGrid);
        CommitGrid(GroupLinesGrid);
        CommitGrid(UsersGrid);
        CommitGrid(UserGroupsGrid);
    }

    private static void CommitGrid(DataGrid grid)
    {
        grid.CommitEdit(DataGridEditingUnit.Cell, true);
        grid.CommitEdit(DataGridEditingUnit.Row, true);
        grid.CancelEdit();
    }

    private static readonly HashSet<ComboBox> RestoringGroupSummary = [];

    private void GroupCombo_OnPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not ComboBox combo)
            return;
        var item = FindAncestor<ComboBoxItem>(e.OriginalSource as DependencyObject);
        if (item?.DataContext is GroupChoice choice)
        {
            choice.IsSelected = !choice.IsSelected;
            ShowGroupSummary(combo, defer: true);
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

    private void GroupCombo_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox combo)
            ShowGroupSummary(combo, defer: true);
    }

    private void GroupCombo_OnDropDownClosed(object? sender, EventArgs e)
    {
        if (sender is ComboBox combo)
            ShowGroupSummary(combo, defer: true);
    }

    private void GroupCombo_OnLostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is ComboBox combo)
            ShowGroupSummary(combo, defer: true);
    }

    private static void ShowGroupSummary(ComboBox combo, bool defer)
    {
        if (!RestoringGroupSummary.Add(combo))
            return;
        try
        {
            if (combo.DataContext is not UserGroupRow row)
                return;
            if (combo.SelectedIndex >= 0)
                combo.SelectedIndex = -1;
            if (BindingOperations.GetBinding(combo, ComboBox.TextProperty) is null)
            {
                combo.SetBinding(ComboBox.TextProperty, new Binding(nameof(UserGroupRow.Summary))
                {
                    Source = row,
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
            RestoringGroupSummary.Remove(combo);
        }

        if (!defer)
            return;
        combo.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, () => ShowGroupSummary(combo, defer: false));
    }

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

    private void GroupLinesGrid_OnBeginningEdit(object sender, DataGridBeginningEditEventArgs e)
    {
        if (e.Row.Item is LineGroupLineVm row && row.Id != 0)
            e.Cancel = true;
    }
}
