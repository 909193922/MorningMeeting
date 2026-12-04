using System.ComponentModel;

namespace MorningMeetingV2.Desktop.Services;

public sealed class ApiBusy : INotifyPropertyChanged
{
    private int _count;

    public bool IsBusy => _count > 0;

    public event PropertyChangedEventHandler? PropertyChanged;

    public void Enter() => Change(1);

    public void Exit() => Change(-1);

    private void Change(int delta)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
            Apply(delta);
        else
            dispatcher.Invoke(() => Apply(delta));
    }

    private void Apply(int delta)
    {
        var next = Math.Max(0, _count + delta);
        var wasBusy = _count > 0;
        _count = next;
        if (wasBusy != IsBusy)
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsBusy)));
    }
}
