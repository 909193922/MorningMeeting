using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HandyControl.Controls;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Desktop.Services;
using SkiaSharp;

namespace MorningMeetingV2.Desktop.ViewModels;

public partial class ChartStatsViewModel : ObservableObject
{
    private static readonly SolidColorPaint CompletedFill = new(new SKColor(21, 101, 192));
    private static readonly SolidColorPaint TargetFill = new(new SKColor(245, 165, 36));
    private static readonly SolidColorPaint TargetStroke = new(new SKColor(245, 165, 36), 3);

    private readonly ApiClient _api;
    private readonly ColumnSeries<int> _trendCompleted = CompletedColumns();
    private readonly LineSeries<int> _trendTargetLine = new()
    {
        Name = "目标",
        Values = Array.Empty<int>(),
        Stroke = TargetStroke,
        GeometryStroke = TargetStroke,
        GeometrySize = 8,
        Fill = null,
        LineSmoothness = 0
    };
    private readonly ColumnSeries<int> _trendTargetColumns = TargetColumns();
    private readonly ColumnSeries<int> _lineCompleted = CompletedColumns();
    private readonly RowSeries<int> _meetingRows = CompletedRows();
    private readonly RowSeries<int> _projectRows = CompletedRows();
    private readonly Axis _trendX = CategoryAxis();
    private readonly Axis _lineX = CategoryAxis();
    private readonly Axis _meetingY = CategoryAxis();
    private readonly Axis _projectY = new()
    {
        TextSize = 12,
        Labels = [],
        MinStep = 1,
        ForceStepToMin = true
    };
    private readonly Axis _projectX = ValueAxis();
    private int _queryVersion;

    public ObservableCollection<ChartChoice> Months { get; }
    public QueryFilter LineGroups { get; } = new();
    public QueryFilter MeetingTypes { get; } = new();
    public ObservableCollection<ISeries> TrendSeries { get; } = [];
    public ObservableCollection<ISeries> LineGroupSeries { get; } = [];
    public ObservableCollection<ISeries> MeetingSeries { get; } = [];
    public ObservableCollection<ISeries> ProjectSeries { get; } = [];
    public Axis[] TrendXAxes { get; }
    public Axis[] TrendYAxes { get; }
    public Axis[] LineGroupXAxes { get; }
    public Axis[] LineGroupYAxes { get; }
    public Axis[] MeetingXAxes { get; }
    public Axis[] MeetingYAxes { get; }
    public Axis[] ProjectXAxes { get; }
    public Axis[] ProjectYAxes { get; }

    [ObservableProperty] private int _year = DateTime.Today.Year;
    [ObservableProperty] private ChartChoice? _selectedMonth;
    [ObservableProperty] private int _targetTotal;
    [ObservableProperty] private int _completedCount;
    [ObservableProperty] private int _inProgressCount;
    [ObservableProperty] private string _completionRateText = "无目标";
    [ObservableProperty] private string _trendTitle = "月趋势";
    [ObservableProperty] private double _meetingChartHeight = 280;
    [ObservableProperty] private double _projectChartHeight = 280;

    public ChartStatsViewModel(ApiClient api)
    {
        _api = api;
        Months = new ObservableCollection<ChartChoice>(
            new[] { new ChartChoice { Id = 0, Name = "全部" } }
                .Concat(Enumerable.Range(1, 12).Select(month => new ChartChoice { Id = month, Name = month + "月" })));
        SelectedMonth = Months.First(m => m.Id == DateTime.Today.Month);
        TrendSeries.Add(_trendCompleted);
        TrendSeries.Add(_trendTargetLine);
        LineGroupSeries.Add(_lineCompleted);
        MeetingSeries.Add(_meetingRows);
        ProjectSeries.Add(_projectRows);
        TrendXAxes = [_trendX];
        TrendYAxes = [ValueAxis()];
        LineGroupXAxes = [_lineX];
        LineGroupYAxes = [ValueAxis()];
        MeetingXAxes = [ValueAxis()];
        MeetingYAxes = [_meetingY];
        ProjectXAxes = [_projectX];
        ProjectYAxes = [_projectY];
        _ = InitializeAsync();
    }

    [RelayCommand]
    private Task QueryAsync() => LoadChartAsync();

    private async Task InitializeAsync()
    {
        try
        {
            var groups = await _api.ListLineGroupsAsync();
            LineGroups.SetChoices(groups.Select(group => (
                group.Id,
                string.IsNullOrWhiteSpace(group.Name) ? group.Code : group.Name)));

            var templates = await _api.ListAllTemplatesAsync();
            MeetingTypes.SetChoices(templates.Select(template => (template.Id, template.DisplayName)));
        }
        catch (Exception ex)
        {
            Growl.Error(ex.Message);
        }

        await LoadChartAsync();
    }

    private async Task LoadChartAsync()
    {
        var version = ++_queryVersion;
        try
        {
            var data = await _api.GetChartStatsAsync(new ChartStatsQueryVm
            {
                Year = Year,
                Month = (int)(SelectedMonth?.Id ?? 0),
                LineGroupIds = LineGroups.HasLimit ? LineGroups.SelectedIds : [],
                TemplateIds = MeetingTypes.HasLimit ? MeetingTypes.SelectedIds : []
            });
            if (version != _queryVersion)
                return;
            Apply(data);
        }
        catch (Exception ex)
        {
            if (version == _queryVersion)
                Growl.Error(ex.Message);
        }
    }

    private void Apply(ChartStatsVm data)
    {
        TargetTotal = data.TargetTotal;
        CompletedCount = data.CompletedCount;
        InProgressCount = data.InProgressCount;
        CompletionRateText = data.TargetTotal <= 0
            ? "无目标"
            : Math.Round(data.CompletedCount * 100.0 / data.TargetTotal).ToString(CultureInfo.InvariantCulture) + "%";
        TrendTitle = data.TrendByLineGroup ? "当月线别组" : "月趋势";
        var trendTarget = data.TrendByLineGroup ? (ISeries)_trendTargetColumns : _trendTargetLine;
        if (!ReferenceEquals(TrendSeries[1], trendTarget))
            TrendSeries[1] = trendTarget;
        _trendCompleted.Values = Numbers(data.Trend, bar => bar.Completed);
        _trendTargetLine.Values = Numbers(data.Trend, bar => bar.Target);
        _trendTargetColumns.Values = Numbers(data.Trend, bar => bar.Target);
        _trendX.Labels = Labels(data.Trend);
        _lineCompleted.Values = Numbers(data.LineGroups, bar => bar.Completed);
        _lineX.Labels = Labels(data.LineGroups);
        _meetingRows.Values = Numbers(data.Templates, bar => bar.Completed);
        _meetingY.Labels = Labels(data.Templates);
        MeetingChartHeight = ChartHeight(data.Templates.Count);
        _projectRows.Values = Numbers(data.Projects, bar => bar.Completed);
        _projectY.Labels = Labels(data.Projects);
        var projectMax = data.Projects.Count == 0 ? 0 : data.Projects.Max(bar => bar.Completed);
        _projectX.MaxLimit = projectMax <= 0 ? 1 : projectMax + Math.Max(1d, Math.Ceiling(projectMax * 0.15));
        ProjectChartHeight = Math.Max(280, data.Projects.Count * 48 + 48);
    }

    private static int[] Numbers(List<ChartBarVm> bars, Func<ChartBarVm, int> pick) =>
        bars.Select(pick).ToArray();

    private static string[] Labels(List<ChartBarVm> bars) =>
        bars.Select(bar => bar.Label).ToArray();

    private static ColumnSeries<int> CompletedColumns() => new()
    {
        Name = "已完成",
        Values = Array.Empty<int>(),
        Fill = CompletedFill
    };

    private static ColumnSeries<int> TargetColumns() => new()
    {
        Name = "目标",
        Values = Array.Empty<int>(),
        Fill = TargetFill
    };

    private static RowSeries<int> CompletedRows() => new()
    {
        Name = "已完成",
        Values = Array.Empty<int>(),
        Fill = CompletedFill
    };

    private static Axis CategoryAxis() => new() { TextSize = 12, Labels = [] };

    private static Axis ValueAxis() => new()
    {
        MinLimit = 0,
        MinStep = 1,
        ForceStepToMin = true,
        Labeler = value => Math.Round(value).ToString(CultureInfo.InvariantCulture),
        TextSize = 12
    };

    private static double ChartHeight(int count) => Math.Max(280, count * 36 + 48);
}

public sealed class ChartChoice
{
    public long Id { get; init; }
    public string Name { get; init; } = "";
}
