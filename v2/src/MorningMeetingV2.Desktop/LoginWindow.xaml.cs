using System.Windows;
using MorningMeetingV2.Desktop.ViewModels;

namespace MorningMeetingV2.Desktop;

public partial class LoginWindow : HandyControl.Controls.Window
{
    private readonly LoginViewModel _vm;

    public LoginWindow(LoginViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        DataContext = _vm;
        _vm.LoginSucceeded += (_, _) =>
        {
            Dispatcher.Invoke(() =>
            {
                DialogResult = true;
                Close();
            });
        };
    }

    private void ServerUrl_LostFocus(object sender, RoutedEventArgs e) =>
        _vm.ApplyServerUrl();

    private async void LoginClick(object sender, RoutedEventArgs e)
    {
        _vm.Password = PwdBox.Password;
        if (_vm.LoginCommand.CanExecute(null))
            await _vm.LoginCommand.ExecuteAsync(null);
    }
}
