using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HandyControl.Controls;
using Microsoft.Win32;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Desktop.Helpers;
using MorningMeetingV2.Desktop.Services;
using MorningMeetingV2.Desktop.Windows;
using MorningMeetingV2.Domain.Enums;

namespace MorningMeetingV2.Desktop.ViewModels;

public partial class TemplatesViewModel : ObservableObject
{
    private readonly ApiClient _api;

    public Action? EndGridEdit { get; set; }

    public ObservableCollection<TemplateVm> Templates { get; } = [];
    public ObservableCollection<TemplateVm> PublicTemplates { get; } = [];
    public ObservableCollection<TemplateProjectVm> TemplateProjects { get; } = [];
    public ObservableCollection<TemplateImageDisplayRow> TemplateProjectImages { get; } = [];
    public ObservableCollection<ProjectVm> AllProjects { get; } = [];

    [ObservableProperty] private TemplateVm? _selectedTemplate;
    [ObservableProperty] private TemplateProjectVm? _selectedTemplateProject;
    [ObservableProperty] private TemplateImageDisplayRow? _selectedTemplateProjectImage;
    [ObservableProperty] private string _previewLineGroupName = "线别组";
    [ObservableProperty] private bool _isTextMode;
    [ObservableProperty] private bool _isContentLocked;
    [ObservableProperty] private string _templateProjectCrumb = "";
    [ObservableProperty] private string _detailCrumb = "";

    public string ApiBaseUrl => _api.BaseUrl;
    private readonly HashSet<long> _publicProjectIds = [];
    private bool CanAddTemplateProject() => SelectedTemplate?.Id > 0;
    private bool CanDeleteTemplateProject() =>
        SelectedTemplateProject is not null
        && !_publicProjectIds.Contains(SelectedTemplateProject.ProjectId);

    public void NotifyProjectChoiceChanged() =>
        DeleteSelectedTemplateProjectCommand.NotifyCanExecuteChanged();

    public TemplatesViewModel(ApiClient api)
    {
        _api = api;
        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        await LoadProjectsAsync();
        await LoadPublicTemplatesAsync();
        await LoadTemplatesAsync();
    }

    [RelayCommand]
    private async Task LoadTemplatesAsync()
    {
        try
        {
            EndGridEdit?.Invoke();
            var selId = SelectedTemplate?.Id ?? 0;
            Templates.Clear();
            foreach (var t in await _api.ListTemplatesAsync())
                Templates.Add(t);
            SelectedTemplate = Templates.FirstOrDefault(t => t.Id == selId) ?? Templates.FirstOrDefault();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    private async Task LoadProjectsAsync()
    {
        AllProjects.Clear();
            foreach (var p in await _api.ListSelectableProjectsAsync())
                AllProjects.Add(p);
    }

    partial void OnSelectedTemplateChanged(TemplateVm? value)
    {
        SelectedTemplateProject = null;
        RefreshCrumbs();
        AddTemplateProjectCommand.NotifyCanExecuteChanged();
        _ = LoadTemplateProjectsAsync();
    }

    partial void OnSelectedTemplateProjectChanged(TemplateProjectVm? value)
    {
        DeleteSelectedTemplateProjectCommand.NotifyCanExecuteChanged();
        SyncTextMode();
        _ = LoadTemplateProjectImagesAsync();
    }

    private async Task LoadPublicTemplatesAsync()
    {
        try
        {
            PublicTemplates.Clear();
            foreach (var row in await _api.ListPublicTemplatesAsync())
            {
                if (row.IsActive)
                    PublicTemplates.Add(row);
            }
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    public async Task ApplyPublicTemplateAsync(TemplateVm row)
    {
        if (row.Id != 0 || row.SourcePublicTemplateId is not > 0)
            return;
        var source = PublicTemplates.FirstOrDefault(t => t.Id == row.SourcePublicTemplateId);
        if (source is null)
        {
            Growl.Warning("请先在公共模板中维护");
            return;
        }
        row.Name = source.Name;
        var checks = await _api.ListPublicTemplateProjectsAsync(source.Id);
        row.Projects = checks.Where(c => c.IsChecked).Select(c => new TemplateProjectVm
        {
            ProjectId = c.ProjectId,
            SortOrder = c.SortOrder,
            IsEnabled = c.IsActive,
            CanChangeProject = false
        }).ToList();
        if (!ReferenceEquals(SelectedTemplate, row))
            return;
        _publicProjectIds.Clear();
        TemplateProjects.Clear();
        foreach (var project in row.Projects)
        {
            _publicProjectIds.Add(project.ProjectId);
            TemplateProjects.Add(project);
        }
        SelectedTemplateProject = TemplateProjects.FirstOrDefault();
        DeleteSelectedTemplateProjectCommand.NotifyCanExecuteChanged();
        RefreshCrumbs();
    }

    private async Task LoadTemplateProjectsAsync()
    {
        TemplateProjects.Clear();
        TemplateProjectImages.Clear();
        _publicProjectIds.Clear();
        if (SelectedTemplate is null)
            return;
        try
        {
            if (SelectedTemplate.SourcePublicTemplateId is > 0)
            {
                var checks = await _api.ListPublicTemplateProjectsAsync(SelectedTemplate.SourcePublicTemplateId.Value);
                foreach (var check in checks.Where(c => c.IsChecked))
                    _publicProjectIds.Add(check.ProjectId);
            }
            if (SelectedTemplate.Id == 0)
            {
                foreach (var row in SelectedTemplate.Projects)
                {
                    row.CanChangeProject = !_publicProjectIds.Contains(row.ProjectId);
                    TemplateProjects.Add(row);
                }
            }
            else
            {
                foreach (var row in await _api.ListTemplateProjectsAsync(SelectedTemplate.Id))
                {
                    row.CanChangeProject = !_publicProjectIds.Contains(row.ProjectId);
                    TemplateProjects.Add(row);
                }
            }
            SelectedTemplateProject = TemplateProjects.FirstOrDefault();
            DeleteSelectedTemplateProjectCommand.NotifyCanExecuteChanged();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    public void ReloadImages()
    {
        SyncTextMode();
        _ = LoadTemplateProjectImagesAsync();
    }

    public void SyncTextMode()
    {
        var project = CurrentContentProject();
        IsTextMode = project?.DisplayKind == ProjectDisplayKind.Text;
        IsContentLocked = project?.IsPublic == true;
        RefreshCrumbs();
    }

    partial void OnIsContentLockedChanged(bool value) => NotifyImageCommands();

    private void NotifyImageCommands()
    {
        UploadTemplateImageCommand.NotifyCanExecuteChanged();
        SaveTemplateProjectImagesCommand.NotifyCanExecuteChanged();
        DeleteSelectedTemplateImageCommand.NotifyCanExecuteChanged();
    }

    private bool CanEditTemplateImages() => !IsContentLocked;

    private bool RejectLockedProject()
    {
        if (!IsContentLocked)
            return false;
        Growl.Warning("公共项目请在项目编辑中修改");
        return true;
    }

    public void RefreshCrumbs()
    {
        TemplateProjectCrumb = SelectedTemplate?.Name ?? "";
        var projectName = CurrentContentProject()?.Name;
        DetailCrumb = string.IsNullOrWhiteSpace(projectName)
            ? TemplateProjectCrumb
            : string.IsNullOrWhiteSpace(TemplateProjectCrumb)
                ? projectName
                : TemplateProjectCrumb + " / " + projectName;
    }

    public ProjectVm? CurrentContentProject()
    {
        var id = SelectedTemplateProject?.ProjectId ?? 0;
        return id <= 0 ? null : AllProjects.FirstOrDefault(p => p.Id == id);
    }

    public async Task<string?> UploadEditorImageAsync(string path)
    {
        var uploaded = await _api.UploadFileAsync(path);
        return _api.BaseUrl.TrimEnd('/') + "/" + uploaded.RelativePath.Replace('\\', '/').TrimStart('/');
    }

    public async Task SaveContentAsync(string? html)
    {
        var project = CurrentContentProject();
        if (project is null || project.Id == 0)
        {
            Growl.Warning("请先选择已保存的文字项目。");
            return;
        }

        if (project.IsPublic)
        {
            Growl.Warning("公共项目请在项目编辑中修改");
            return;
        }

        project.ContentHtml = html;
        await _api.SaveProjectContentAsync(project.Id, html);
        Growl.Success("正文已保存");
    }

    private async Task LoadTemplateProjectImagesAsync()
    {
        var selected = SelectedTemplateProject;
        TemplateProjectImages.Clear();
        if (selected is null || selected.ProjectId <= 0)
            return;
        try
        {
            foreach (var row in await _api.ListProjectImagesForTemplateAsync(selected.ProjectId))
            {
                TemplateProjectImages.Add(new TemplateImageDisplayRow
                {
                    FileName = row.FileName,
                    RelativePath = row.RelativePath,
                    SortOrder = row.SortOrder,
                    IsProjectImage = true
                });
            }
            if (selected.Id == 0)
                return;
            var extraSort = TemplateProjectImages.Count;
            foreach (var row in await _api.ListTemplateProjectImagesAsync(selected.Id))
            {
                TemplateProjectImages.Add(new TemplateImageDisplayRow
                {
                    Id = row.Id,
                    TemplateProjectId = row.TemplateProjectId,
                    FileName = row.FileName,
                    RelativePath = row.RelativePath,
                    SortOrder = extraSort + row.SortOrder,
                    IsProjectImage = false
                });
            }
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand]
    private void AddTemplate() => Templates.Add(new TemplateVm { IsActive = true, Version = 1 });

    [RelayCommand]
    private async Task DeleteSelectedTemplateAsync()
    {
        if (SelectedTemplate is null)
            return;
        EndGridEdit?.Invoke();
        if (SelectedTemplate.Id == 0)
        {
            Templates.Remove(SelectedTemplate);
            TemplateProjects.Clear();
            TemplateProjectImages.Clear();
            return;
        }
        if (!DeleteConfirm.Ask("该模板（含模板项目与追加图片）"))
            return;
        try
        {
            await _api.DeleteTemplatesAsync([SelectedTemplate.Id]);
            Growl.Success("已删除");
            await LoadTemplatesAsync();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand]
    private async Task SaveTemplatesAsync()
    {
        try
        {
            EndGridEdit?.Invoke();
            if (SelectedTemplate is { Id: 0 })
                SelectedTemplate.Projects = TemplateProjects.ToList();
            if (Templates.Any(t => t.Id == 0 && t.SourcePublicTemplateId is not > 0))
            {
                Growl.Warning("请选择公共模板");
                return;
            }
            await _api.SaveTemplatesAsync(Templates.ToList());
            Growl.Success("模板已保存");
            await LoadTemplatesAsync();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand(CanExecute = nameof(CanAddTemplateProject))]
    private void AddTemplateProject()
    {
        if (SelectedTemplate is null || SelectedTemplate.Id == 0)
        {
            Growl.Warning("请先选择已保存的模板");
            return;
        }
        TemplateProjects.Add(new TemplateProjectVm
        {
            TemplateId = SelectedTemplate.Id,
            IsEnabled = true,
            CanChangeProject = true,
            SortOrder = TemplateProjects.Count
        });
    }

    [RelayCommand]
    private async Task SaveTemplateProjectsAsync()
    {
        if (SelectedTemplate is null || SelectedTemplate.Id == 0)
            return;
        try
        {
            foreach (var row in TemplateProjects)
                row.TemplateId = SelectedTemplate.Id;
            await _api.SaveTemplateProjectsAsync(TemplateProjects.ToList());
            Growl.Success("模板项目已保存");
            await LoadTemplateProjectsAsync();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand(CanExecute = nameof(CanDeleteTemplateProject))]
    private async Task DeleteSelectedTemplateProjectAsync()
    {
        if (SelectedTemplateProject is null)
            return;
        if (_publicProjectIds.Contains(SelectedTemplateProject.ProjectId))
        {
            Growl.Warning("公共模板中的项目不能删除");
            return;
        }
        EndGridEdit?.Invoke();
        if (SelectedTemplateProject.Id == 0)
        {
            TemplateProjects.Remove(SelectedTemplateProject);
            return;
        }
        if (!DeleteConfirm.Ask("该模板项目"))
            return;
        try
        {
            await _api.DeleteTemplateProjectsAsync([SelectedTemplateProject.Id]);
            Growl.Success("已删除");
            await LoadTemplateProjectsAsync();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand(CanExecute = nameof(CanEditTemplateImages))]
    private async Task UploadTemplateImageAsync()
    {
        if (RejectLockedProject())
            return;
        if (SelectedTemplateProject is null || SelectedTemplateProject.Id == 0)
        {
            Growl.Warning("请先选择已保存的模板项目行");
            return;
        }
        var dlg = new OpenFileDialog { Filter = SlideFileUpload.FileFilter };
        if (dlg.ShowDialog() != true)
            return;
        try
        {
            var templateProjectId = SelectedTemplateProject.Id;
            foreach (var uploaded in await SlideFileUpload.UploadAsync(_api, dlg.FileName))
            {
                TemplateProjectImages.Add(new TemplateImageDisplayRow
                {
                    TemplateProjectId = templateProjectId,
                    RelativePath = uploaded.RelativePath,
                    FileName = uploaded.FileName,
                    SortOrder = TemplateProjectImages.Count,
                    IsProjectImage = false
                });
            }
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand(CanExecute = nameof(CanEditTemplateImages))]
    private async Task SaveTemplateProjectImagesAsync()
    {
        if (RejectLockedProject())
            return;
        try
        {
            var extras = TemplateProjectImages.Where(x => !x.IsProjectImage).Select(x => x.ToVm()).ToList();
            await _api.SaveTemplateProjectImagesAsync(extras);
            Growl.Success("模板图片已保存");
            await LoadTemplateProjectImagesAsync();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand(CanExecute = nameof(CanEditTemplateImages))]
    private async Task DeleteSelectedTemplateImageAsync()
    {
        if (RejectLockedProject())
            return;
        if (SelectedTemplateProjectImage is null)
            return;
        if (SelectedTemplateProjectImage.IsProjectImage)
        {
            Growl.Warning("项目附件不能在这里删除");
            return;
        }
        EndGridEdit?.Invoke();
        if (SelectedTemplateProjectImage.Id == 0)
        {
            TemplateProjectImages.Remove(SelectedTemplateProjectImage);
            return;
        }
        if (!DeleteConfirm.Ask("该模板图片"))
            return;
        try
        {
            await _api.DeleteTemplateProjectImagesAsync([SelectedTemplateProjectImage.Id]);
            Growl.Success("已删除");
            await LoadTemplateProjectImagesAsync();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand]
    private async Task PreviewAsync()
    {
        if (SelectedTemplate is null || SelectedTemplate.Id == 0)
        {
            Growl.Warning("请选择已保存的模板");
            return;
        }
        try
        {
            var vm = await _api.PreviewTemplateAsync(new TemplatePreviewRequestVm
            {
                TemplateId = SelectedTemplate.Id,
                LineGroupName = PreviewLineGroupName,
                SampleTaskDate = DateOnly.FromDateTime(DateTime.Today)
            });
            var previewVm = new PreviewWindowViewModel();
            previewVm.Load(vm);
            var win = new PreviewWindow(previewVm);
            win.Owner = System.Windows.Application.Current.MainWindow;
            win.ShowDialog();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }
}

public class TemplateImageDisplayRow
{
    public long Id { get; set; }
    public long TemplateProjectId { get; set; }
    public string FileName { get; set; } = "";
    public string RelativePath { get; set; } = "";
    public int SortOrder { get; set; }
    public bool IsProjectImage { get; set; }
    public string Source => IsProjectImage ? "项目" : "追加";

    public TemplateProjectImageVm ToVm() => new()
    {
        Id = Id,
        TemplateProjectId = TemplateProjectId,
        FileName = FileName,
        RelativePath = RelativePath,
        SortOrder = SortOrder
    };
}
