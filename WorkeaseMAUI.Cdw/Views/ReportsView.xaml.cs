using System;
using System.IO;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using CommunityToolkit.Maui.Storage;
using Workease.Services;
using WorkeaseMAUI.Cdw.Dtos;
using WorkeaseMAUI.Cdw.Helper;
using WorkeaseMAUI.Cdw.Services;
using WorkEaseMaui.Services;

namespace WorkeaseMAUI.Cdw.Views;

public partial class ReportsView : ContentView, INotifyPropertyChanged
{
    private LocalDatabase? _database;
    private ApiService? _api;
    private SessionManager? _session;

    private int _currentYear = DateTime.Now.Year;
    private int _currentMonth = DateTime.Now.Month;
    private bool _isGenerating = false;

    public ObservableCollection<MonthHelper> MonthsList { get; set; } = new();

    // ── Bound Data ────────────────────────────────────────────
    private AttendanceMonthlyStatsDto _attendanceStats = new();
    private HealthMonthlyStatsDto _healthStats = new();

    public AttendanceMonthlyStatsDto AttendanceStats
    {
        get => _attendanceStats;
        set { _attendanceStats = value; OnPropertyChanged(); }
    }

    public HealthMonthlyStatsDto HealthStats
    {
        get => _healthStats;
        set { _healthStats = value; OnPropertyChanged(); }
    }

    public bool IsGenerating
    {
        get => _isGenerating;
        set { _isGenerating = value; OnPropertyChanged(); }
    }

    // ── Localization ──────────────────────────────────────────
    public string ReportsTitleText => LocalizationService.Instance.Translate("reports_title") ?? "Reports";
    public string MonthlyOverviewText => LocalizationService.Instance.Translate("monthly_overview_title") ?? "Monthly Overview";
    public string AttendanceLabelText => LocalizationService.Instance.Translate("attendance_label") ?? "Attendance";
    public string HealthInsightsText => LocalizationService.Instance.Translate("health_insights_title") ?? "Health Insights";
    public string GenerateReportButtonText => LocalizationService.Instance.Translate("generate_report_button") ?? "Generate Monthly Report (PDF)";
    public string MonthsHeaderText => LocalizationService.Instance.Translate("months_header") ?? "Months";
    public string PresentTodayLabelText => LocalizationService.Instance.Translate("present_today_label") ?? "Present Today";
    public string NormalWeightLabelText => LocalizationService.Instance.Translate("normal_weight_label") ?? "Normal Weight";
    public string UnderweightLabelText => LocalizationService.Instance.Translate("underweight_label") ?? "Underweight";
    public string OverweightLabelText => LocalizationService.Instance.Translate("overweight_label") ?? "Overweight";
    public string NoDataLabelText => LocalizationService.Instance.Translate("no_data_label") ?? "Not Weighed";

    // ── Dynamic Navigation Range Setup ────────────────────────
    public string CurrentYearText => _currentYear.ToString();

    // ── Can go back only if looking at the next year, locked to current calendar year floor ──
    public bool CanGoToPrevYear => _currentYear > DateTime.Now.Year;

    // ── Limits browsing forward up to the next consecutive calendar year ceiling ──
    public bool CanGoToNextYear => _currentYear < DateTime.Now.Year + 1;

    public ICommand PrevYearCommand { get; private set; } = null!;
    public ICommand NextYearCommand { get; private set; } = null!;

    public ReportsView()
    {
        InitializeComponent();
        InitializeYearNavigationCommands();
        BindingContext = this;

        LocalizationService.Instance.LanguageChanged += OnLanguageChanged;
        this.Unloaded += (s, e) =>
            LocalizationService.Instance.LanguageChanged -= OnLanguageChanged;

        this.Loaded += OnReportsViewLoaded;
    }

    private async void OnReportsViewLoaded(object? sender, EventArgs e)
    {
        var services = Handler?.MauiContext?.Services ?? App.Services;
        _database = services?.GetService<LocalDatabase>();
        _api = services?.GetService<ApiService>();
        _session = services?.GetService<SessionManager>();

        _currentMonth = DateTime.Now.Month;
        _currentYear = DateTime.Now.Year;

        InitializeMonthTimeline();
        NotifyYearPropertiesChanged();
        await LoadReportDataAsync();
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            NotifyLocalizationChanged();
            InitializeMonthTimeline();
        });
    }

    private void NotifyLocalizationChanged()
    {
        OnPropertyChanged(nameof(ReportsTitleText));
        OnPropertyChanged(nameof(MonthlyOverviewText));
        OnPropertyChanged(nameof(AttendanceLabelText));
        OnPropertyChanged(nameof(HealthInsightsText));
        OnPropertyChanged(nameof(GenerateReportButtonText));
        OnPropertyChanged(nameof(MonthsHeaderText));
        OnPropertyChanged(nameof(PresentTodayLabelText));
        OnPropertyChanged(nameof(NormalWeightLabelText));
        OnPropertyChanged(nameof(UnderweightLabelText));
        OnPropertyChanged(nameof(OverweightLabelText));
        OnPropertyChanged(nameof(NoDataLabelText));
    }

    private void InitializeYearNavigationCommands()
    {
        PrevYearCommand = new Command(async () =>
        {
            if (!CanGoToPrevYear) return;
            _currentYear--;
            NotifyYearPropertiesChanged();
            await LoadReportDataAsync();
        });

        NextYearCommand = new Command(async () =>
        {
            if (!CanGoToNextYear) return;
            _currentYear++;
            NotifyYearPropertiesChanged();
            await LoadReportDataAsync();
        });
    }

    private void NotifyYearPropertiesChanged()
    {
        OnPropertyChanged(nameof(CurrentYearText));
        OnPropertyChanged(nameof(CanGoToPrevYear));
        OnPropertyChanged(nameof(CanGoToNextYear));
    }

    private void InitializeMonthTimeline()
    {
        MonthsList.Clear();

        Func<string, string> getShort = (key) =>
        {
            string raw = LocalizationService.Instance.Translate(key) ?? key;
            return raw.Substring(0, Math.Min(3, raw.Length)).ToUpper();
        };

        string[] months =
        {
            getShort("month_jan"), getShort("month_feb"), getShort("month_mar"),
            getShort("month_apr"), getShort("month_may"), getShort("month_jun"),
            getShort("month_jul"), getShort("month_aug"), getShort("month_sep"),
            getShort("month_oct"), getShort("month_nov"), getShort("month_dec")
        };

        for (int i = 0; i < 12; i++)
        {
            MonthsList.Add(new MonthHelper
            {
                MonthNumber = i + 1,
                MonthAbbreviation = months[i],
                IsSelected = (i + 1 == _currentMonth)
            });
        }
    }

    private async Task LoadReportDataAsync()
    {
        if (_database is null) return;

        try
        {
            var attendanceTask = _database.GetMonthlyAttendanceStatsAsync(_currentMonth, _currentYear);
            var healthTask = _database.GetMonthlyHealthStatsAsync(_currentMonth, _currentYear);

            await Task.WhenAll(attendanceTask, healthTask);

            AttendanceStats = attendanceTask.Result;
            HealthStats = healthTask.Result;

            System.Diagnostics.Debug.WriteLine(
                $"[Reports] Loaded — Attendance: {AttendanceStats.PercentageDisplay} | " +
                $"Normal: {HealthStats.NormalCount}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Reports] Load error: {ex.Message}");
        }
    }

    private async void OnMonthSelected(object sender, TappedEventArgs e)
    {
        if (sender is not BindableObject bindable) return;
        if (bindable.BindingContext is not MonthHelper selectedMonth) return;
        if (selectedMonth.IsSelected) return;

        _currentMonth = selectedMonth.MonthNumber;

        foreach (var month in MonthsList)
            month.IsSelected = (month.MonthNumber == _currentMonth);

        await LoadReportDataAsync();
    }

    private async void OnGenerateReportClicked(object sender, EventArgs e)
    {
        if (_api is null || _session is null) return;

        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
        {
            await Application.Current!.MainPage!.DisplayAlert(
                "No Internet",
                "Please connect to the internet to generate a report.",
                "OK");
            return;
        }

        try
        {
            IsGenerating = true;
            btnGenerateReport.IsEnabled = false;

            var center = await _database!.GetCenterAsync();
            if (center is null)
            {
                await Application.Current!.MainPage!.DisplayAlert("Error", "No center data found.", "OK");
                return;
            }

            var dto = new GenerateNarrativeDto
            {
                CenterId = center.CdwCenterId,
                CycleInfo = "12th Cycle Implementation",
                SchoolYear = $"CY {_currentYear}-{_currentYear + 1}",
                PreparedBy = _session.GetUserName(),
                NotedBy = string.Empty,
                Month = _currentMonth,
                Year = _currentYear,
                Observations = string.Empty
            };

            var report = await _api.GenerateNarrativeAsync(dto);
            if (report is null)
            {
                await Application.Current!.MainPage!.DisplayAlert("Error", "Failed to generate report. Please try again.", "OK");
                return;
            }

            var fileBytes = await _api.DownloadReportAsync(report.ReportId);
            if (fileBytes is null || fileBytes.Length == 0)
            {
                await Application.Current!.MainPage!.DisplayAlert("Error", "Failed to download report file.", "OK");
                return;
            }

            var safeTitle = (report.ReportTitle ?? $"Report_{_currentMonth}_{_currentYear}")
                                .Replace(" ", "_").Replace("—", "-").Replace("/", "-");

            var targetFileName = $"{safeTitle}.docx";

            using var stream = new MemoryStream(fileBytes);
            var fileSaverResult = await FileSaver.Default.SaveAsync(targetFileName, stream, CancellationToken.None);

            if (fileSaverResult.IsSuccessful)
            {
                await Application.Current!.MainPage!.DisplayAlert(
                    "Success",
                    $"Report successfully saved to:\n{fileSaverResult.FilePath}",
                    "OK");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Reports] Generate error: {ex.Message}");
            await Application.Current!.MainPage!.DisplayAlert("Error", $"Report generation failed: {ex.Message}", "OK");
        }
        finally
        {
            IsGenerating = false;
            btnGenerateReport.IsEnabled = true;
        }
    }

    #region Property Changed
    public new event PropertyChangedEventHandler? PropertyChanged;
    protected new void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    #endregion
}