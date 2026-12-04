using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Domain.Enums;

namespace MorningMeetingV2.Desktop.ViewModels;

public partial class PreviewWindowViewModel : ObservableObject
{
    [ObservableProperty] private DateOnly _taskDate;
    [ObservableProperty] private string _lineGroupName = "";
    [ObservableProperty] private int _selectedProjectIndex;
    [ObservableProperty] private int _currentImageIndex;
    [ObservableProperty] private string _pageText = "";

    public ObservableCollection<TaskPreviewProjectVm> Projects { get; } = [];

    public bool IsText => CurrentProject()?.DisplayKind == ProjectDisplayKind.Text;

    public string? CurrentContentHtml => IsText ? CurrentProject()?.ContentHtml : null;

    public string? CurrentImageUrl
    {
        get
        {
            if (IsText)
                return null;
            var project = CurrentProject();
            if (project is null)
                return null;
            var imgs = project.ImageUrls;
            if (imgs.Count == 0 || CurrentImageIndex < 0 || CurrentImageIndex >= imgs.Count)
                return null;
            return imgs[CurrentImageIndex];
        }
    }

    private TaskPreviewProjectVm? CurrentProject()
    {
        if (SelectedProjectIndex < 0 || SelectedProjectIndex >= Projects.Count)
            return null;
        return Projects[SelectedProjectIndex];
    }

    public void Load(TaskPreviewVm vm)
    {
        TaskDate = vm.TaskDate;
        LineGroupName = vm.LineGroupName;
        Projects.Clear();
        foreach (var p in vm.Projects.OrderBy(x => x.SortOrder))
            Projects.Add(p);
        SelectedProjectIndex = Projects.Count > 0 ? 0 : -1;
        CurrentImageIndex = 0;
        NotifyCurrentProject();
    }

    partial void OnSelectedProjectIndexChanged(int value) => NotifyCurrentProject();

    private void NotifyCurrentProject()
    {
        if (!IsText)
            CurrentImageIndex = 0;
        UpdatePageText();
        OnPropertyChanged(nameof(IsText));
        OnPropertyChanged(nameof(CurrentContentHtml));
        OnPropertyChanged(nameof(CurrentImageUrl));
    }

    partial void OnCurrentImageIndexChanged(int value)
    {
        UpdatePageText();
        OnPropertyChanged(nameof(CurrentImageUrl));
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

    private int GetImageCount()
    {
        if (IsText)
            return 0;
        return CurrentProject()?.ImageUrls.Count ?? 0;
    }

    private void UpdatePageText()
    {
        var total = GetImageCount();
        PageText = total == 0 ? "" : $"第 {CurrentImageIndex + 1} 页 / 共 {total} 页";
    }
}
