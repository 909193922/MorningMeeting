using System.Windows.Controls;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Desktop.ViewModels;

namespace MorningMeetingV2.Desktop.Views;

public partial class TemplatesView
{
    private ProjectVm? _editing;
    private bool _editorLoaded;
    private readonly Dictionary<TemplateVm, long> _appliedSource = new();

    public TemplatesView()
    {
        InitializeComponent();
        Loaded += (_, _) => HookViewModel(DataContext);
        DataContextChanged += (_, e) => HookViewModel(e.NewValue);
    }

    private void TemplatePane_OnClick(object sender, System.Windows.RoutedEventArgs e) =>
        PaneFold.Toggle(TemplateColumn, 1, TemplateBody, (System.Windows.Controls.Button)sender);

    private void TemplateProjectPane_OnClick(object sender, System.Windows.RoutedEventArgs e) =>
        PaneFold.Toggle(TemplateProjectColumn, 1, TemplateProjectBody, (System.Windows.Controls.Button)sender);

    private void DetailPane_OnClick(object sender, System.Windows.RoutedEventArgs e) =>
        PaneFold.Toggle(DetailColumn, 1, DetailBody, (System.Windows.Controls.Button)sender);

    private void HookViewModel(object? dataContext)
    {
        if (dataContext is not TemplatesViewModel vm)
            return;
        vm.EndGridEdit = CommitAllGridEdits;
        HtmlEditor.ServerBaseUrl = vm.ApiBaseUrl;
        HtmlEditor.UploadLocalFile = vm.UploadEditorImageAsync;
        HtmlEditor.SaveRequested -= OnSaveContent;
        HtmlEditor.SaveRequested += OnSaveContent;
    }

    private async void OnSaveContent(object? sender, EventArgs e)
    {
        if (DataContext is not TemplatesViewModel vm)
            return;
        try
        {
            if (_editorLoaded && _editing is not null)
                _editing.ContentHtml = await HtmlEditor.GetHtmlForSaveAsync();
            await vm.SaveContentAsync(await HtmlEditor.GetHtmlForSaveAsync());
        }
        catch (Exception ex)
        {
            HandyControl.Controls.Growl.Error(ex.Message);
        }
    }

    private async void TemplateProjectsGrid_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DataContext is not TemplatesViewModel vm)
            return;
        if (_editorLoaded && _editing is not null && !_editing.IsPublic)
            _editing.ContentHtml = await HtmlEditor.GetHtmlAsync();
        _editorLoaded = false;
        vm.SyncTextMode();
        _editing = vm.CurrentContentProject();
        HtmlEditor.SetReadOnly(_editing?.IsPublic == true);
        if (!vm.IsTextMode || _editing is null)
            return;
        await HtmlEditor.SetHtmlAsync(_editing.ContentHtml);
        _editorLoaded = true;
    }

    private async void PublicTemplateCombo_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.Count == 0)
            return;
        if (sender is not ComboBox combo || combo.DataContext is not TemplateVm row || row.Id != 0)
            return;
        if (DataContext is not TemplatesViewModel vm)
            return;
        if (combo.SelectedValue is not long id || id <= 0)
            return;
        if (_appliedSource.TryGetValue(row, out var applied) && applied == id)
            return;
        try
        {
            row.SourcePublicTemplateId = id;
            await vm.ApplyPublicTemplateAsync(row);
            _appliedSource[row] = id;
        }
        catch (Exception ex)
        {
            HandyControl.Controls.Growl.Error(ex.Message);
        }
    }

    private async void ProjectCombo_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.Count == 0)
            return;
        if (sender is not ComboBox combo || combo.DataContext is not TemplateProjectVm row)
            return;
        if (DataContext is not TemplatesViewModel vm || !ReferenceEquals(vm.SelectedTemplateProject, row))
            return;
        if (e.RemovedItems.Count == 0 && _editorLoaded && combo.SelectedValue is long same && _editing?.Id == same)
            return;

        if (_editorLoaded && _editing is not null && !_editing.IsPublic)
            _editing.ContentHtml = await HtmlEditor.GetHtmlAsync();
        if (combo.SelectedValue is long projectId)
            row.ProjectId = projectId;
        vm.NotifyProjectChoiceChanged();
        _editorLoaded = false;
        vm.ReloadImages();
        _editing = vm.CurrentContentProject();
        HtmlEditor.SetReadOnly(_editing?.IsPublic == true);
        if (!vm.IsTextMode || _editing is null)
            return;
        await HtmlEditor.SetHtmlAsync(_editing.ContentHtml);
        _editorLoaded = true;
    }

    private void CommitAllGridEdits()
    {
        CommitGrid(TemplatesGrid);
        CommitGrid(TemplateProjectsGrid);
        CommitGrid(TemplateImagesGrid);
    }

    private static void CommitGrid(DataGrid grid)
    {
        grid.CommitEdit(DataGridEditingUnit.Cell, true);
        grid.CommitEdit(DataGridEditingUnit.Row, true);
        grid.CancelEdit();
    }
}
