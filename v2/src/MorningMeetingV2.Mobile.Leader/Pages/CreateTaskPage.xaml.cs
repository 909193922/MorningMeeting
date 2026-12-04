using MorningMeetingV2.Mobile.Leader.ViewModels;

namespace MorningMeetingV2.Mobile.Leader.Pages;

public partial class CreateTaskPage : ContentPage
{
    public CreateTaskPage(CreateTaskViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is CreateTaskViewModel vm && vm.InitializeCommand.CanExecute(null))
            _ = vm.InitializeCommand.ExecuteAsync(null);
    }
}
