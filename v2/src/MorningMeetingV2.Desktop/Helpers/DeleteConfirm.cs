using System.Windows;

namespace MorningMeetingV2.Desktop.Helpers;

public static class DeleteConfirm
{
    public static bool Ask(string itemDescription = "选中记录")
    {
        return MessageBox.Show(
            $"确定删除{itemDescription}？此操作不可撤销。",
            "确认删除",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning) == MessageBoxResult.Yes;
    }
}
