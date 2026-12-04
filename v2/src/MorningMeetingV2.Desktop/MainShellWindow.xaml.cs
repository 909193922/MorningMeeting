using MorningMeetingV2.Desktop.ViewModels;

namespace MorningMeetingV2.Desktop;

public partial class MainShellWindow
{
    public MainShellWindow(ShellViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        vm.OpenDefault();
    }
}
