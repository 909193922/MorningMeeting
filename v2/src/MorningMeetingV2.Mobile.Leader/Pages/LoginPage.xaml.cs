using MorningMeetingV2.Mobile.Leader.ViewModels;

namespace MorningMeetingV2.Mobile.Leader.Pages;

public partial class LoginPage : ContentPage
{
    public LoginPage(LoginViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is LoginViewModel vm)
            _ = vm.CheckUpdateAsync();
    }

    private void ServerUrl_OnCompleted(object? sender, EventArgs e) => ApplyServerUrl();

    private void ServerUrl_OnUnfocused(object? sender, FocusEventArgs e) => ApplyServerUrl();

    private void ApplyServerUrl()
    {
        if (BindingContext is LoginViewModel vm)
            vm.ApplyServerUrl();
    }
}
