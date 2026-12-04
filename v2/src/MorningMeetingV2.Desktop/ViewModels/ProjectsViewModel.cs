using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HandyControl.Controls;
using Microsoft.Win32;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Desktop.Helpers;
using MorningMeetingV2.Desktop.Services;
using MorningMeetingV2.Domain.Enums;

namespace MorningMeetingV2.Desktop.ViewModels;

public partial class ProjectsViewModel : ObservableObject
{
    private readonly ApiClient _api;

    public Action? EndGridEdit { get; set; }
    public Func<Task>? FlushEditor { get; set; }

    public ObservableCollection<ProjectVm> Projects { get; } = [];
    public ObservableCollection<ProjectImageVm> ProjectImages { get; } = [];
    public DisplayKindOption[] DisplayKinds { get; } =
    [
        new(ProjectDisplayKind.Image, "图片"),
        new(ProjectDisplayKind.Text, "文字")
    ];

    [ObservableProperty] private ProjectVm? _selectedProject;
    [ObservableProperty] private ProjectImageVm? _selectedProjectImage;
    [ObservableProperty] private bool _isTextMode;
    [ObservableProperty] private string _detailCrumb = "";

    public string ApiBaseUrl => _api.BaseUrl;

    public ProjectsViewModel(ApiClient api)
    {
        _api = api;
        _ = LoadAsync();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            EndGridEdit?.Invoke();
            var selId = SelectedProject?.Id ?? 0;
            Projects.Clear();
            foreach (var x in await _api.ListProjectsAsync())
                Projects.Add(x);
            SelectedProject = Projects.FirstOrDefault(p => p.Id == selId) ?? Projects.FirstOrDefault();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    partial void OnSelectedProjectChanged(ProjectVm? value)
    {
        DetailCrumb = value is null
            ? ""
            : string.Join(" ", new[] { value.Code, value.Name }.Where(part => !string.IsNullOrWhiteSpace(part)));
        SyncTextMode();
        _ = LoadImagesAsync();
    }

    public void SyncTextMode() => IsTextMode = SelectedProject?.DisplayKind == ProjectDisplayKind.Text;

    public async Task<string?> UploadEditorImageAsync(string path)
    {
        var uploaded = await _api.UploadFileAsync(path);
        return _api.BaseUrl.TrimEnd('/') + "/" + uploaded.RelativePath.Replace('\\', '/').TrimStart('/');
    }

    public async Task SaveContentAsync(string? html)
    {
        if (SelectedProject is null)
            return;
        SelectedProject.ContentHtml = html;
        if (SelectedProject.Id == 0)
        {
            Growl.Warning("正文已记在新项目上，请先保存项目。");
            return;
        }

        await _api.SaveProjectContentAsync(SelectedProject.Id, html);
        Growl.Success("正文已保存");
    }

    private async Task LoadImagesAsync()
    {
        ProjectImages.Clear();
        if (SelectedProject is null || SelectedProject.Id == 0)
            return;
        try
        {
            foreach (var row in await _api.ListProjectImagesAsync(SelectedProject.Id))
                ProjectImages.Add(row);
            SelectedProjectImage = ProjectImages.FirstOrDefault();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand]
    private void AddProject() => Projects.Add(new ProjectVm { IsPublic = true, IsActive = true, DisplayKind = ProjectDisplayKind.Image });

    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            if (FlushEditor is not null)
                await FlushEditor();
            await _api.SaveProjectsAsync(Projects.ToList());
            Growl.Success("项目已保存");
            await LoadAsync();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand]
    private async Task DeleteSelectedAsync()
    {
        if (SelectedProject is null)
            return;
        EndGridEdit?.Invoke();
        if (SelectedProject.Id == 0)
        {
            Projects.Remove(SelectedProject);
            return;
        }
        if (!DeleteConfirm.Ask("该项目"))
            return;
        try
        {
            await _api.DeleteProjectsAsync([SelectedProject.Id]);
            Growl.Success("已删除");
            await LoadAsync();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand]
    private async Task UploadImageAsync()
    {
        if (SelectedProject is null || SelectedProject.Id == 0)
        {
            Growl.Warning("请先选择已保存的项目");
            return;
        }
        var dlg = new OpenFileDialog { Filter = SlideFileUpload.FileFilter };
        if (dlg.ShowDialog() != true)
            return;
        try
        {
            var projectId = SelectedProject.Id;
            foreach (var uploaded in await SlideFileUpload.UploadAsync(_api, dlg.FileName))
            {
                ProjectImages.Add(new ProjectImageVm
                {
                    ProjectId = projectId,
                    RelativePath = uploaded.RelativePath,
                    FileName = uploaded.FileName,
                    SortOrder = ProjectImages.Count
                });
            }
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand]
    private async Task SaveImagesAsync()
    {
        if (SelectedProject is null || SelectedProject.Id == 0)
            return;
        try
        {
            foreach (var row in ProjectImages)
                row.ProjectId = SelectedProject.Id;
            await _api.SaveProjectImagesAsync(ProjectImages.ToList());
            Growl.Success("项目图片已保存");
            await LoadImagesAsync();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand]
    private async Task DeleteSelectedImageAsync()
    {
        if (SelectedProjectImage is null)
            return;
        EndGridEdit?.Invoke();
        if (SelectedProjectImage.Id == 0)
        {
            ProjectImages.Remove(SelectedProjectImage);
            return;
        }
        if (!DeleteConfirm.Ask("该项目图片"))
            return;
        try
        {
            await _api.DeleteProjectImagesAsync([SelectedProjectImage.Id]);
            Growl.Success("已删除");
            await LoadImagesAsync();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }
}

public sealed record DisplayKindOption(ProjectDisplayKind Value, string Label);
