using System.Windows.Controls;
using MorningMeetingV2.Desktop.ViewModels;

namespace MorningMeetingV2.Desktop.Views;

public partial class PublicTemplatesView
{
    public PublicTemplatesView()
    {
        InitializeComponent();
        Loaded += (_, _) => Hook(DataContext);
        DataContextChanged += (_, e) => Hook(e.NewValue);
    }

    private void Hook(object? dataContext)
    {
        if (dataContext is PublicTemplatesViewModel vm)
            vm.EndGridEdit = CommitGrids;
    }

    private void CommitGrids()
    {
        Commit(TemplatesGrid);
        Commit(ProjectsGrid);
    }

    private static void Commit(DataGrid grid)
    {
        grid.CommitEdit(DataGridEditingUnit.Cell, true);
        grid.CommitEdit(DataGridEditingUnit.Row, true);
        grid.CancelEdit();
    }
}
