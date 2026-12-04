using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Mobile.Shared.Services;
using ProjectDisplayKind = MorningMeetingV2.Domain.Enums.ProjectDisplayKind;
using DomainTaskStatus = MorningMeetingV2.Domain.Enums.TaskStatus;

namespace MorningMeetingV2.Mobile.Shared.ViewModels;

[QueryProperty(nameof(TaskId), "taskId")]
public partial class TaskPreviewViewModel(MobileApiClient api, ClientUiSettings ui) : ObservableObject
{
    [ObservableProperty] private long _taskId;
    [ObservableProperty] private DateOnly _taskDate;
    [ObservableProperty] private string _lineGroupName = "";
    [ObservableProperty] private DomainTaskStatus _status;
    [ObservableProperty] private bool _isOnDisplay;
    [ObservableProperty] private int _selectedProjectIndex;
    [ObservableProperty] private TaskPreviewProjectVm? _selectedProject;
    [ObservableProperty] private int _currentImageIndex;
    [ObservableProperty] private string _pageText = "";
    [ObservableProperty] private string _headerText = "";
    [ObservableProperty] private string? _statusMessage;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private bool _readOnly;
    [ObservableProperty] private bool _isProjectRailOpen = true;
    [ObservableProperty] private DateOnly? _mappedDate;

    public ClientUiSettings Ui { get; } = ui;

    public double ProjectRailWidth => IsProjectRailOpen ? Ui.ProjectButtonMaxWidth : 0;

    partial void OnIsProjectRailOpenChanged(bool value) => OnPropertyChanged(nameof(ProjectRailWidth));

    public ObservableCollection<TaskPreviewProjectVm> Projects { get; } = [];

    public ObservableCollection<ProjectChoiceItem> ProjectChoices { get; } = [];

    public bool IsTextProject => SelectedProject?.DisplayKind == ProjectDisplayKind.Text;

    public bool IsImageProject => !IsTextProject;

    public HtmlWebViewSource? CurrentHtmlSource =>
        IsTextProject
            ? new HtmlWebViewSource { Html = WrapHtml(RewriteHtml(SelectedProject?.ContentHtml)) }
            : null;

    public bool ShowPrev => !IsTextProject && CurrentImageIndex > 0;

    public bool ShowNext
    {
        get
        {
            if (IsTextProject)
                return false;
            var count = GetImageCount();
            return count > 1 && CurrentImageIndex < count - 1;
        }
    }

    public string? CurrentImageUrl
    {
        get
        {
            if (Projects.Count == 0 || SelectedProjectIndex < 0 || SelectedProjectIndex >= Projects.Count)
                return null;
            var imgs = Projects[SelectedProjectIndex].ImageUrls;
            if (imgs.Count == 0 || CurrentImageIndex < 0 || CurrentImageIndex >= imgs.Count)
                return null;
            return imgs[CurrentImageIndex];
        }
    }

    public bool CanOperate => !ReadOnly && Status == DomainTaskStatus.InProgress && !IsBusy;

    partial void OnIsBusyChanged(bool value) => OnPropertyChanged(nameof(CanOperate));

    partial void OnStatusChanged(DomainTaskStatus value) => OnPropertyChanged(nameof(CanOperate));

    partial void OnSelectedProjectChanged(TaskPreviewProjectVm? value)
    {
        SelectedProjectIndex = value is null ? -1 : Projects.IndexOf(value);
        foreach (var choice in ProjectChoices)
            choice.IsSelected = choice.Project == value;
        CurrentImageIndex = 0;
        UpdatePageText();
        OnPropertyChanged(nameof(CurrentImageUrl));
        NotifyPreviewMode();
    }

    partial void OnCurrentImageIndexChanged(int value)
    {
        UpdatePageText();
        OnPropertyChanged(nameof(CurrentImageUrl));
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        if (TaskId <= 0)
            return;
        IsBusy = true;
        StatusMessage = null;
        try
        {
            var vm = await api.GetTaskPreviewAsync(TaskId);
            TaskDate = vm.TaskDate;
            MappedDate = vm.MappedDate;
            LineGroupName = vm.LineGroupName;
            Status = vm.Status;
            IsOnDisplay = vm.IsOnDisplay;
            Projects.Clear();
            ProjectChoices.Clear();
            foreach (var p in vm.Projects.OrderBy(x => x.SortOrder))
            {
                p.ImageUrls = p.ImageUrls.Select(RewriteImageUrl).ToList();
                Projects.Add(p);
                ProjectChoices.Add(new ProjectChoiceItem { Project = p });
            }
            SelectedProject = Projects.FirstOrDefault();
            CurrentImageIndex = 0;
            UpdatePageText();
            OnPropertyChanged(nameof(CurrentImageUrl));
            OnPropertyChanged(nameof(CanOperate));
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void ToggleProjectRail() => IsProjectRailOpen = !IsProjectRailOpen;

    public DateOnly ReviewSeedDate =>
        MappedDate ?? (TaskDate == default ? DateOnly.FromDateTime(DateTime.Today) : TaskDate);

    public async Task ApplyReviewAsync(DateOnly selected)
    {
        if (selected == TaskDate)
            return;
        try
        {
            await api.SetReviewAsync(TaskId, selected);
            MappedDate = selected;
            StatusMessage = null;
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    [RelayCommand]
    private Task BackAsync() => Shell.Current.GoToAsync("..");

    [RelayCommand]
    private void SelectProject(TaskPreviewProjectVm? project)
    {
        if (project is null)
            return;
        if (Projects.Contains(project))
            SelectedProject = project;
    }

    [RelayCommand]
    private void PrevImage()
    {
        if (CurrentImageIndex > 0)
            CurrentImageIndex--;
    }

    [RelayCommand]
    private void NextImage()
    {
        var count = GetImageCount();
        if (CurrentImageIndex < count - 1)
            CurrentImageIndex++;
    }

    [RelayCommand]
    private async Task SetOnDisplayAsync()
    {
        await RunActionAsync(async () =>
        {
            await api.SetOnDisplayAsync(TaskId);
            IsOnDisplay = true;
            StatusMessage = "已设为电视展示";
        });
    }

    [RelayCommand]
    private async Task CompleteTrainingAsync()
    {
        await RunActionAsync(async () =>
        {
            await api.CompleteTrainingAsync(TaskId);
            Status = DomainTaskStatus.Completed;
            StatusMessage = "培训完成";
            OnPropertyChanged(nameof(CanOperate));
        });
    }

    [RelayCommand]
    private async Task CompleteWithPhotoAsync()
    {
        if (!MediaPicker.Default.IsCaptureSupported)
        {
            StatusMessage = "此设备不支持拍照";
            return;
        }

        var permission = await Permissions.RequestAsync<Permissions.Camera>();
        if (permission != PermissionStatus.Granted)
        {
            StatusMessage = "需要相机权限";
            return;
        }

        FileResult? photo;
        try
        {
            photo = await MediaPicker.Default.CapturePhotoAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            return;
        }

        if (photo is null)
            return;

        await RunActionAsync(async () =>
        {
            var uploaded = await api.UploadFileAsync(photo.FullPath);
            await api.CompleteWithPhotoAsync(TaskId, [uploaded.RelativePath]);
            Status = DomainTaskStatus.Completed;
            StatusMessage = "拍照完成";
            OnPropertyChanged(nameof(CanOperate));
        });
    }

    private async Task RunActionAsync(Func<Task> action)
    {
        IsBusy = true;
        StatusMessage = null;
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private int GetImageCount()
    {
        if (SelectedProjectIndex < 0 || SelectedProjectIndex >= Projects.Count)
            return 0;
        return Projects[SelectedProjectIndex].ImageUrls.Count;
    }

    private void UpdatePageText()
    {
        UpdateHeaderText();
        OnPropertyChanged(nameof(ShowPrev));
        OnPropertyChanged(nameof(ShowNext));
    }

    private void UpdateHeaderText()
    {
        var parts = new List<string>();
        if (TaskDate != default)
            parts.Add(TaskDate.ToString("yyyy-MM-dd"));
        if (!string.IsNullOrWhiteSpace(LineGroupName))
            parts.Add(LineGroupName);
        if (!string.IsNullOrWhiteSpace(SelectedProject?.Name))
            parts.Add(SelectedProject.Name);
        HeaderText = string.Join("  ·  ", parts);
    }

    private void NotifyPreviewMode()
    {
        OnPropertyChanged(nameof(IsTextProject));
        OnPropertyChanged(nameof(IsImageProject));
        OnPropertyChanged(nameof(CurrentHtmlSource));
    }

    private static string WrapHtml(string body) =>
        "<!DOCTYPE html><html><head><meta charset=\"utf-8\">" +
        "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">" +
        "<style>html,body{margin:0;padding:12px;font-family:sans-serif;font-size:16px;line-height:1.6;}" +
        "img{max-width:100%;height:auto;}</style></head><body>" +
        body +
        "</body></html>";

    private string RewriteHtml(string? html)
    {
        if (string.IsNullOrEmpty(html))
            return "";
        return Regex.Replace(
            html,
            "src\\s*=\\s*([\"'])(.*?)\\1",
            match =>
            {
                var quote = match.Groups[1].Value;
                var url = RewriteImageUrl(match.Groups[2].Value);
                return $"src={quote}{url}{quote}";
            },
            RegexOptions.IgnoreCase);
    }

    private string RewriteImageUrl(string url)
    {
        var baseUrl = api.BaseUrl.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(baseUrl))
            return url;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var absolute))
            return baseUrl + "/" + url.TrimStart('/');
        if (absolute.Host is not ("0.0.0.0" or "localhost" or "127.0.0.1"))
            return url;
        var apiUri = new Uri(baseUrl + "/");
        return new UriBuilder(absolute)
        {
            Scheme = apiUri.Scheme,
            Host = apiUri.Host,
            Port = apiUri.Port
        }.Uri.ToString();
    }
}

public partial class ProjectChoiceItem : ObservableObject
{
    public required TaskPreviewProjectVm Project { get; init; }

    public string Name => Project.Name;

    public int PageCount => Project.ImageUrls.Count;

    public bool ShowPageCount => Project.DisplayKind != ProjectDisplayKind.Text;

    [ObservableProperty] private bool _isSelected;

    public Color Background => IsSelected ? Color.FromArgb("#2E7D32") : Color.FromArgb("#1565C0");

    partial void OnIsSelectedChanged(bool value) => OnPropertyChanged(nameof(Background));
}
