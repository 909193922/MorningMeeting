using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HandyControl.Controls;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Desktop.Helpers;
using MorningMeetingV2.Desktop.Services;

namespace MorningMeetingV2.Desktop.ViewModels;

public partial class PublicTemplatesViewModel : ObservableObject
{
    private readonly ApiClient _api;

    public Action? EndGridEdit { get; set; }

    public ObservableCollection<TemplateVm> Templates { get; } = [];
    public ObservableCollection<PublicTemplateProjectCheckVm> Projects { get; } = [];

    [ObservableProperty] private TemplateVm? _selectedTemplate;

    public PublicTemplatesViewModel(ApiClient api)
    {
        _api = api;
        _ = LoadTemplatesAsync();
    }

    partial void OnSelectedTemplateChanged(TemplateVm? value) => _ = LoadProjectsAsync();

    [RelayCommand]
    private async Task LoadTemplatesAsync()
    {
        try
        {
            EndGridEdit?.Invoke();
            var selId = SelectedTemplate?.Id ?? 0;
            Templates.Clear();
            foreach (var row in await _api.ListPublicTemplatesAsync())
                Templates.Add(row);
            SelectedTemplate = Templates.FirstOrDefault(t => t.Id == selId) ?? Templates.FirstOrDefault();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand]
    private void AddTemplate() => Templates.Add(new TemplateVm { IsActive = true, IsPublic = true, Version = 1 });

    [RelayCommand]
    private async Task SaveTemplatesAsync()
    {
        try
        {
            EndGridEdit?.Invoke();
            await _api.SavePublicTemplatesAsync(Templates.ToList());
            Growl.Success("模板已保存");
            await LoadTemplatesAsync();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand]
    private async Task DeleteSelectedTemplateAsync()
    {
        if (SelectedTemplate is null)
            return;
        EndGridEdit?.Invoke();
        if (SelectedTemplate.Id == 0)
        {
            Templates.Remove(SelectedTemplate);
            Projects.Clear();
            return;
        }
        if (!DeleteConfirm.Ask("该公共模板"))
            return;
        try
        {
            await _api.DeletePublicTemplatesAsync([SelectedTemplate.Id]);
            Growl.Success("已删除");
            await LoadTemplatesAsync();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    private async Task LoadProjectsAsync()
    {
        Projects.Clear();
        if (SelectedTemplate is null || SelectedTemplate.Id == 0)
            return;
        try
        {
            foreach (var row in await _api.ListPublicTemplateProjectsAsync(SelectedTemplate.Id))
                Projects.Add(row);
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand]
    private async Task SaveProjectsAsync()
    {
        if (SelectedTemplate is null || SelectedTemplate.Id == 0)
        {
            Growl.Warning("请先保存模板");
            return;
        }
        try
        {
            EndGridEdit?.Invoke();
            var ids = Projects.Where(p => p.IsChecked).Select(p => p.ProjectId).ToList();
            await _api.SavePublicTemplateProjectsAsync(SelectedTemplate.Id, ids);
            Growl.Success("模板项目已保存");
            await LoadProjectsAsync();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }
}
