using MorningMeetingV2.Mobile.Shared.ViewModels;

namespace MorningMeetingV2.Mobile.Shared.Pages;

public partial class TaskPreviewPage : ContentPage
{
    private const double MinScale = 1;
    private const double MaxScale = 4;

    private readonly PanGestureRecognizer _pan = new();
    private bool _turning;
    private bool _pinching;
    private bool _panAttached;
    private double _panStartX;
    private double _panStartY;

    public TaskPreviewPage(TaskPreviewViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
        _pan.PanUpdated += OnPanUpdated;
    }

    private bool IsAtRestScale => FullScreenImage.Scale <= MinScale + 0.01;

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is TaskPreviewViewModel vm && vm.LoadCommand.CanExecute(null))
            _ = vm.LoadCommand.ExecuteAsync(null);
    }

    private void OnReviewClicked(object? sender, EventArgs e)
    {
        if (BindingContext is not TaskPreviewViewModel vm)
            return;
        var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
        if (activity is null)
        {
            vm.StatusMessage = "无法打开日历";
            return;
        }

        var seed = vm.ReviewSeedDate;
        var dialog = new Android.App.DatePickerDialog(
            activity,
            (_, args) => _ = vm.ApplyReviewAsync(new DateOnly(args.Year, args.Month + 1, args.DayOfMonth)),
            seed.Year,
            seed.Month - 1,
            seed.Day);
        dialog.Show();
    }

    private void OnPrevClicked(object? sender, EventArgs e) => _ = TurnAsync(-1);

    private void OnNextClicked(object? sender, EventArgs e) => _ = TurnAsync(1);

    private void OnSwipePrev(object? sender, SwipedEventArgs e) => _ = TurnAsync(-1);

    private void OnSwipeNext(object? sender, SwipedEventArgs e) => _ = TurnAsync(1);

    private void OnFullScreenTapped(object? sender, TappedEventArgs e)
    {
        ResetFullScreenZoom();
        FullScreenLayer.IsVisible = true;
    }

    private void OnFullScreenCloseTapped(object? sender, TappedEventArgs e)
    {
        FullScreenLayer.IsVisible = false;
        ResetFullScreenZoom();
    }

    private void OnFullScreenPinchUpdated(object? sender, PinchGestureUpdatedEventArgs e)
    {
        if (e.Status == GestureStatus.Running && e.Scale <= 0)
            return;

        switch (e.Status)
        {
            case GestureStatus.Started:
                _pinching = true;
                break;
            case GestureStatus.Running:
                var current = FullScreenImage.Scale;
                if (current <= 0)
                    current = MinScale;
                var scale = Math.Clamp(current * e.Scale, MinScale, MaxScale);
                var width = FullScreenLayer.Width;
                var height = FullScreenLayer.Height;
                if (scale <= MinScale + 0.0005)
                {
                    FullScreenImage.Scale = MinScale;
                    FullScreenImage.TranslationX = 0;
                    FullScreenImage.TranslationY = 0;
                    break;
                }

                var factor = scale / current;
                var fingerX = (e.ScaleOrigin.X - 0.5) * width;
                var fingerY = (e.ScaleOrigin.Y - 0.5) * height;
                FullScreenImage.TranslationX = ClampPan(fingerX * (1 - factor) + FullScreenImage.TranslationX * factor, scale, width);
                FullScreenImage.TranslationY = ClampPan(fingerY * (1 - factor) + FullScreenImage.TranslationY * factor, scale, height);
                FullScreenImage.Scale = scale;
                break;
            case GestureStatus.Completed:
            case GestureStatus.Canceled:
                _pinching = false;
                if (IsAtRestScale)
                    ResetFullScreenZoom();
                else
                    EnsurePan();
                break;
        }
    }

    private void OnPanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        if (_pinching || IsAtRestScale)
            return;

        switch (e.StatusType)
        {
            case GestureStatus.Started:
                _panStartX = FullScreenImage.TranslationX;
                _panStartY = FullScreenImage.TranslationY;
                break;
            case GestureStatus.Running:
                FullScreenImage.TranslationX = ClampPan(_panStartX + e.TotalX, FullScreenImage.Scale, FullScreenLayer.Width);
                FullScreenImage.TranslationY = ClampPan(_panStartY + e.TotalY, FullScreenImage.Scale, FullScreenLayer.Height);
                break;
        }
    }

    private void EnsurePan()
    {
        if (_panAttached || IsAtRestScale)
            return;
        FullScreenImage.GestureRecognizers.Add(_pan);
        _panAttached = true;
    }

    private void RemovePan()
    {
        if (!_panAttached)
            return;
        FullScreenImage.GestureRecognizers.Remove(_pan);
        _panAttached = false;
    }

    private void ResetFullScreenZoom()
    {
        FullScreenImage.Scale = MinScale;
        FullScreenImage.TranslationX = 0;
        FullScreenImage.TranslationY = 0;
        RemovePan();
    }

    private static double ClampPan(double value, double scale, double size)
    {
        if (size <= 1)
            return value;
        var limit = Math.Max(0, (scale - 1) * size / 2);
        return Math.Clamp(value, -limit, limit);
    }

    private async Task TurnAsync(int delta)
    {
        if (_turning || BindingContext is not TaskPreviewViewModel vm)
            return;

        var canTurn = delta < 0 ? vm.ShowPrev : vm.ShowNext;
        var width = PreviewFrame.Width > 1 ? PreviewFrame.Width : Width;
        if (width <= 1)
            width = 400;

        _turning = true;
        try
        {
            if (!canTurn)
            {
                var nudge = delta > 0 ? -40 : 40;
                await PreviewImage.TranslateToAsync(nudge, 0, 120, Easing.CubicOut);
                await PreviewImage.TranslateToAsync(0, 0, 120, Easing.CubicOut);
                return;
            }

            var outX = delta > 0 ? -width : width;
            await PreviewImage.TranslateToAsync(outX, 0, 200, Easing.CubicIn);
            if (delta < 0)
                vm.PrevImageCommand.Execute(null);
            else
                vm.NextImageCommand.Execute(null);
            PreviewImage.TranslationX = -outX;
            await PreviewImage.TranslateToAsync(0, 0, 200, Easing.CubicOut);
        }
        finally
        {
            PreviewImage.TranslationX = 0;
            _turning = false;
        }
    }
}
