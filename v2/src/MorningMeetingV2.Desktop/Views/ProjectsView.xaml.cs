using System.Windows.Controls;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Desktop.ViewModels;
using MorningMeetingV2.Domain.Enums;

namespace MorningMeetingV2.Desktop.Views;

public partial class ProjectsView
{
    private ProjectVm? _editing;
    private bool _editorLoaded;

    public ProjectsView()
    {
        InitializeComponent();
        Loaded += (_, _) => HookViewModel(DataContext);
        DataContextChanged += (_, e) => HookViewModel(e.NewValue);
    }

    private void ProjectPane_OnClick(object sender, System.Windows.RoutedEventArgs e) =>
        PaneFold.Toggle(ProjectColumn, 2, ProjectBody, (System.Windows.Controls.Button)sender);

    private void DetailPane_OnClick(object sender, System.Windows.RoutedEventArgs e) =>
        PaneFold.Toggle(DetailColumn, 1, DetailBody, (System.Windows.Controls.Button)sender);

    private void HookViewModel(object? dataContext)
    {
        if (dataContext is not ProjectsViewModel vm)
            return;
        vm.EndGridEdit = CommitAllGridEdits;
        vm.FlushEditor = FlushEditorAsync;
        HtmlEditor.ServerBaseUrl = vm.ApiBaseUrl;
        HtmlEditor.UploadLocalFile = vm.UploadEditorImageAsync;
        HtmlEditor.SaveRequested -= OnSaveContent;
        HtmlEditor.SaveRequested += OnSaveContent;
    }

    private async Task FlushEditorAsync()
    {
        if (!_editorLoaded || _editing is null)
            return;
        _editing.ContentHtml = await HtmlEditor.GetHtmlForSaveAsync();
    }

    private async void OnSaveContent(object? sender, EventArgs e)
    {
        if (DataContext is not ProjectsViewModel vm)
            return;
        try
        {
            var html = await HtmlEditor.GetHtmlForSaveAsync();
            await vm.SaveContentAsync(html);
        }
        catch (Exception ex)
        {
            HandyControl.Controls.Growl.Error(ex.Message);
        }
    }

    private async void ProjectsGrid_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DataContext is not ProjectsViewModel vm)
            return;
        if (_editorLoaded && _editing is not null)
            _editing.ContentHtml = await HtmlEditor.GetHtmlAsync();
        _editing = vm.SelectedProject;
        _editorLoaded = false;
        vm.SyncTextMode();
        if (!vm.IsTextMode || _editing is null)
            return;
        await HtmlEditor.SetHtmlAsync(_editing.ContentHtml);
        _editorLoaded = ReferenceEquals(_editing, vm.SelectedProject);
    }

    private async void DisplayKindCombo_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.Count == 0)
            return;
        if (sender is not ComboBox combo || combo.DataContext is not ProjectVm row)
            return;
        if (DataContext is not ProjectsViewModel vm || !ReferenceEquals(vm.SelectedProject, row))
            return;
        if (combo.SelectedValue is not ProjectDisplayKind kind)
            return;
        if (e.RemovedItems.Count == 0)
            return;
        if (e.RemovedItems[0] is DisplayKindOption previous && previous.Value == kind)
            return;

        if (_editorLoaded && ReferenceEquals(_editing, row))
            row.ContentHtml = await HtmlEditor.GetHtmlAsync();
        row.DisplayKind = kind;
        _editing = row;
        _editorLoaded = false;
        vm.SyncTextMode();
        if (!vm.IsTextMode)
            return;
        await HtmlEditor.SetHtmlAsync(row.ContentHtml);
        _editorLoaded = true;
    }

    private void CommitAllGridEdits()
    {
        CommitGrid(ProjectsGrid);
        CommitGrid(ImagesGrid);
    }

    private static void CommitGrid(DataGrid grid)
    {
        grid.CommitEdit(DataGridEditingUnit.Cell, true);
        grid.CommitEdit(DataGridEditingUnit.Row, true);
        grid.CancelEdit();
    }
}
