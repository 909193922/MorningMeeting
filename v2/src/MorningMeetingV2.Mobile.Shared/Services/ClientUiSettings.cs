using CommunityToolkit.Mvvm.ComponentModel;

namespace MorningMeetingV2.Mobile.Shared.Services;

public partial class ClientUiSettings : ObservableObject
{
    [ObservableProperty] private double _projectButtonMaxWidth = 160;
}
