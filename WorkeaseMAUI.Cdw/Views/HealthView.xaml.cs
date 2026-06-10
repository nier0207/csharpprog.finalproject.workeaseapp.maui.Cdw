using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using Workease.Services; // Ensure pointing to your exact namespace directory
using WorkeaseMAUI.Cdw.Dtos;
using WorkeaseMAUI.Cdw.Helper;
using WorkeaseMAUI.Cdw.Models;
using WorkeaseMAUI.Cdw.Services;

namespace WorkeaseMAUI.Cdw.Views;

public partial class HealthView : ContentView, INotifyPropertyChanged
{
    private LocalDatabase? _database;
    private int _currentYear = DateTime.Now.Year;
    private int _currentMonth = DateTime.Now.Month;
    private string _searchQuery = string.Empty;
    private System.Threading.CancellationTokenSource? _searchCts;
    private bool _isResettingFilter;

    private int? _selectedChildId = null;
    private string _selectedChildName = string.Empty;

    public ObservableCollection<MonthHelper> MonthsList { get; set; } = new();
    public ObservableCollection<HealthWithChildDto> ChildrenHealthRecords { get; set; } = new();

    #region Localization Properties Bindings
    public string SearchChildPlaceholderText => LocalizationService.Instance.Translate("search_child_placeholder");
    public string HealthRecordTitleText => LocalizationService.Instance.Translate("health_record_title");
    public string MonthsHeaderText => LocalizationService.Instance.Translate("months_header");
    public string HealthMetricsTitleText => LocalizationService.Instance.Translate("health_metrics_title");
    public string HeightLabelText => LocalizationService.Instance.Translate("height_label");
    public string WeightLabelText => LocalizationService.Instance.Translate("weight_label");
    public string BmiStatusLabelText => LocalizationService.Instance.Translate("bmi_status_label");
    #endregion

    #region Navigation Control Setup
    public string CurrentYearText => _currentYear.ToString();

    // ── UPDATED: Constraints locked dynamically to Current Year and Next Year only ──
    public bool CanGoToPrevYear => _currentYear > DateTime.Now.Year;
    public bool CanGoToNextYear => _currentYear < DateTime.Now.Year + 1;

    public ICommand PrevYearCommand { get; private set; } = null!;
    public ICommand NextYearCommand { get; private set; } = null!;
    #endregion

    public string SearchQuery
    {
        get => _searchQuery;
        set
        {
            if (_searchQuery != value)
            {
                _searchQuery = value;
                OnPropertyChanged();
            }
        }
    }

    public HealthView()
    {
        InitializeComponent();
        InitializeYearNavigationCommands();
        BindingContext = this;

        // Wire event listener to clear/reload context strings when user selects different languages
        LocalizationService.Instance.LanguageChanged += OnLanguageChanged;
        this.Unloaded += (s, e) => LocalizationService.Instance.LanguageChanged -= OnLanguageChanged;

        this.Loaded += OnHealthViewLoaded;
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            NotifyLocalizationChanged();
            InitializeMonthTimeline(); // Regenerate timeline text context labels
        });
    }

    private void NotifyLocalizationChanged()
    {
        OnPropertyChanged(nameof(SearchChildPlaceholderText));
        OnPropertyChanged(nameof(HealthRecordTitleText));
        OnPropertyChanged(nameof(MonthsHeaderText));
        OnPropertyChanged(nameof(HealthMetricsTitleText));
        OnPropertyChanged(nameof(HeightLabelText));
        OnPropertyChanged(nameof(WeightLabelText));
        OnPropertyChanged(nameof(BmiStatusLabelText));
    }

    private async void OnHealthViewLoaded(object? sender, EventArgs e)
    {
        var services = Handler?.MauiContext?.Services ?? App.Services;
        _database = services?.GetService<LocalDatabase>();

        _currentMonth = DateTime.Now.Month;
        _currentYear = DateTime.Now.Year;

        InitializeMonthTimeline();
        NotifyYearPropertiesChanged();
        await LoadHealthDataAsync();
    }

    private void InitializeYearNavigationCommands()
    {
        PrevYearCommand = new Command(async () =>
        {
            // ── UPDATED: Condition evaluates against true dynamic current calendar year ──
            if (_currentYear > DateTime.Now.Year)
            {
                _currentYear--;
                NotifyYearPropertiesChanged();
                ResetSearchFilter();
                await LoadHealthDataAsync();
            }
        });

        NextYearCommand = new Command(async () =>
        {
            // ── UPDATED: Condition restricts tracking past next consecutive calendar year ──
            if (_currentYear < DateTime.Now.Year + 1)
            {
                _currentYear++;
                NotifyYearPropertiesChanged();
                ResetSearchFilter();
                await LoadHealthDataAsync();
            }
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

        // Match standard picker array dictionary lookups using service definitions directly
        string[] localMonths = new[]
        {
            LocalizationService.Instance.Translate("month_jan").Substring(0, Math.Min(3, LocalizationService.Instance.Translate("month_jan").Length)).ToUpper(),
            LocalizationService.Instance.Translate("month_feb").Substring(0, Math.Min(3, LocalizationService.Instance.Translate("month_feb").Length)).ToUpper(),
            LocalizationService.Instance.Translate("month_mar").Substring(0, Math.Min(3, LocalizationService.Instance.Translate("month_mar").Length)).ToUpper(),
            LocalizationService.Instance.Translate("month_apr").Substring(0, Math.Min(3, LocalizationService.Instance.Translate("month_apr").Length)).ToUpper(),
            LocalizationService.Instance.Translate("month_may").Substring(0, Math.Min(3, LocalizationService.Instance.Translate("month_may").Length)).ToUpper(),
            LocalizationService.Instance.Translate("month_jun").Substring(0, Math.Min(3, LocalizationService.Instance.Translate("month_jun").Length)).ToUpper(),
            LocalizationService.Instance.Translate("month_jul").Substring(0, Math.Min(3, LocalizationService.Instance.Translate("month_jul").Length)).ToUpper(),
            LocalizationService.Instance.Translate("month_aug").Substring(0, Math.Min(3, LocalizationService.Instance.Translate("month_aug").Length)).ToUpper(),
            LocalizationService.Instance.Translate("month_sep").Substring(0, Math.Min(3, LocalizationService.Instance.Translate("month_sep").Length)).ToUpper(),
            LocalizationService.Instance.Translate("month_oct").Substring(0, Math.Min(3, LocalizationService.Instance.Translate("month_oct").Length)).ToUpper(),
            LocalizationService.Instance.Translate("month_nov").Substring(0, Math.Min(3, LocalizationService.Instance.Translate("month_nov").Length)).ToUpper(),
            LocalizationService.Instance.Translate("month_dec").Substring(0, Math.Min(3, LocalizationService.Instance.Translate("month_dec").Length)).ToUpper()
        };

        for (int i = 0; i < 12; i++)
        {
            MonthsList.Add(new MonthHelper
            {
                MonthNumber = i + 1,
                MonthAbbreviation = localMonths[i],
                IsSelected = (i + 1 == _currentMonth)
            });
        }
    }

    private async Task LoadHealthDataAsync()
    {
        if (_database is null) return;

        try
        {
            List<HealthWithChildDto> records;

            if (_selectedChildId.HasValue)
            {
                records = await _database.GetChildAllHealthAsync(_selectedChildId.Value);
            }
            else
            {
                records = await _database.GetFilteredHealthWithChildAsync(_currentMonth, _currentYear);
            }

            MainThread.BeginInvokeOnMainThread(() =>
            {
                ChildrenHealthRecords.Clear();
                foreach (var r in records)
                    ChildrenHealthRecords.Add(r);
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Health] Load error: {ex.Message}");
        }
    }

    private async void OnSearchQueryChanged(object sender, TextChangedEventArgs e)
    {
        if (_isResettingFilter) return;

        _searchCts?.Cancel();
        _searchCts = new System.Threading.CancellationTokenSource();
        var token = _searchCts.Token;

        var query = e.NewTextValue?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(query))
        {
            _selectedChildId = null;
            _selectedChildName = string.Empty;
            await LoadHealthDataAsync();
            return;
        }

        try
        {
            await Task.Delay(400, token);
            if (_database is null || token.IsCancellationRequested) return;

            var matchingChildren = await _database.SearchChildrenByNameAsync(query);

            if (token.IsCancellationRequested) return;

            if (!matchingChildren.Any())
            {
                _selectedChildId = null;
                _selectedChildName = string.Empty;
                MainThread.BeginInvokeOnMainThread(() => ChildrenHealthRecords.Clear());
                return;
            }

            var topChild = matchingChildren.First();
            _selectedChildId = topChild.ChildId;
            _selectedChildName = topChild.ChildFullName;

            await LoadHealthDataAsync();
        }
        catch (TaskCanceledException) { }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[Health] Search error: {ex.Message}"); }
    }

    private async void OnMonthSelected(object sender, TappedEventArgs e)
    {
        if (sender is not BindableObject bindable || bindable.BindingContext is not MonthHelper selectedMonth) return;
        if (selectedMonth.IsSelected && !_selectedChildId.HasValue) return;

        _currentMonth = selectedMonth.MonthNumber;

        foreach (var month in MonthsList)
        {
            month.IsSelected = (month.MonthNumber == _currentMonth);
        }

        ResetSearchFilter();
        await LoadHealthDataAsync();
    }

    private void ResetSearchFilter()
    {
        _selectedChildId = null;
        _selectedChildName = string.Empty;

        if (!string.IsNullOrEmpty(SearchQuery))
        {
            try
            {
                _isResettingFilter = true;
                SearchQuery = string.Empty;
            }
            finally
            {
                _isResettingFilter = false;
            }
        }
    }

    private void OnHealthRecordTapped(object sender, TappedEventArgs e)
    {
        if (sender is not BindableObject bindable || bindable.BindingContext is not HealthWithChildDto clickedRecord) return;

        var recordEntity = new LocalHealthRecord
        {
            LocalId = clickedRecord.LocalId,
            ServerHealthRecordId = clickedRecord.ServerHealthRecordId,
            ChildId = clickedRecord.ChildId,
            HealthHeightCm = clickedRecord.HealthHeightCm,
            HealthWeightKg = clickedRecord.HealthWeightKg,
            HealthRecordDate = clickedRecord.HealthRecordDate,
            HealthNotes = clickedRecord.HealthNotes,
            IsSynced = clickedRecord.IsSynced,
            SyncAction = clickedRecord.SyncAction
        };

        MainPage? mainPage = ResolveMainPageInstance();
        if (mainPage != null) mainPage.SwitchView(new UpdateHealthView(recordEntity));
    }

    private void OnAddHealthRecordClicked(object sender, TappedEventArgs e)
    {
        MainPage? mainPage = ResolveMainPageInstance();
        if (mainPage != null) mainPage.SwitchView(new AddHealthView());
    }

    private MainPage? ResolveMainPageInstance()
    {
        if (Application.Current?.MainPage is MainPage directPage) return directPage;
        if (Application.Current?.MainPage is NavigationPage navPage && navPage.CurrentPage is MainPage navMain) return navMain;
        if (Shell.Current?.CurrentPage is MainPage shellMain) return shellMain;
        return null;
    }

    #region Property Changed Implementation
    public new event PropertyChangedEventHandler? PropertyChanged;
    protected new void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    #endregion
}