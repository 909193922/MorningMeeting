using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Domain.Enums;

namespace MorningMeetingV2.Desktop.ViewModels;

public partial class ProjectContentPreviewViewModel : ObservableObject
{
    private readonly List<string> _urls;

    public ProjectContentPreviewViewModel(TaskPreviewProjectVm project)
    {
        Title = string.IsNullOrWhiteSpace(project.Name) ? "项目预览" : project.Name;
        IsText = project.DisplayKind == ProjectDisplayKind.Text;
        _urls = project.ImageUrls;
        UpdatePage();
    }

    public string Title { get; }
    public bool IsText { get; }
    public bool IsImage => !IsText;

    [ObservableProperty] private int _imageIndex;
    [ObservableProperty] private string? _currentImageUrl;
    [ObservableProperty] private string _pageText = "";

    partial void OnImageIndexChanged(int value) => UpdatePage();

    [RelayCommand]
    private void PrevImage()
    {
        if (ImageIndex > 0)
            ImageIndex--;
    }

    [RelayCommand]
    private void NextImage()
    {
        if (ImageIndex < _urls.Count - 1)
            ImageIndex++;
    }

    private void UpdatePage()
    {
        if (_urls.Count == 0 || ImageIndex < 0 || ImageIndex >= _urls.Count)
        {
            CurrentImageUrl = null;
            PageText = "";
            return;
        }

        CurrentImageUrl = _urls[ImageIndex];
        PageText = $"第 {ImageIndex + 1} 页 / 共 {_urls.Count} 页";
    }
}
