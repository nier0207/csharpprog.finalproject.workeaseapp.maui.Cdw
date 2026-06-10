using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using Workease.Services;
using WorkeaseMAUI.Cdw.Dtos;
using WorkeaseMAUI.Cdw.Helper;
using WorkeaseMAUI.Cdw.Services;

namespace WorkeaseMAUI.Cdw.Views;

public partial class FeeView : ContentView, INotifyPropertyChanged
{
    private LocalDatabase? _database;
    private int _currentYear = DateTime.Now.Year;
    private int _currentMonth = DateTime.Now.Month;
    private string _searchQuery = string.Empty;
    private System.Threading.CancellationTokenSource? _searchCts;
    private IDispatcherTimer? _timer;
    private string _currentTimeText = DateTime.Now.ToString("hh:mm:ss tt");

    private FeeCenterSummaryDto _centerSummary = new();

    public ObservableCollection<MonthHelper> MonthsList { get; set; } = new();

    public FeeCenterSummaryDto CenterSummary
    {
        get => _centerSummary;
        set
        {
            if (_centerSummary != value)
            {
                _centerSummary = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CenterSummary.ChildSummaries));
            }
        }
    }

    #region Localization Properties Bindings
    public string SearchChildPlaceholderText => LocalizationService.Instance.Translate("search_child_placeholder");
    public string FeeRecordTitleText => LocalizationService.Instance.Translate("fee_record_title");
    public string MonthsHeaderText => LocalizationService.Instance.Translate("months_header");

    // Added: New localization property
    public string TapToPayText => LocalizationService.Instance.Translate("tap_to_pay_label");

    // Summary Cards / Header List Localizations
    public string TotalChildrenText => LocalizationService.Instance.Translate("total_children_label");
    public string TotalPaidText => LocalizationService.Instance.Translate("total_paid_label");
    public string TotalUnpaidText => LocalizationService.Instance.Translate("total_unpaid_label");
    public string TotalOverdueText => LocalizationService.Instance.Translate("total_overdue_label");
    public string GenderLabelText => LocalizationService.Instance.Translate("gender_label");

    // Footer/Overall Summary Localizations
    public string OverallPaidText => LocalizationService.Instance.Translate("overall_paid_label");
    public string OverallOverdueText => LocalizationService.Instance.Translate("overall_overdue_label");
    public string OverallRemainingText => LocalizationService.Instance.Translate("overall_remaining_label");
    #endregion

    #region Year Navigation Setup
    public string CurrentYearText => _currentYear.ToString();

    // ── UPDATED: Navigation constraint conditions locked dynamically to a valid range ──
    public bool CanGoToPrevYear => _currentYear > DateTime.Now.Year;
    public bool CanGoToNextYear => _currentYear < DateTime.Now.Year + 1;

    public ICommand PrevYearCommand { get; private set; } = null!;
    public ICommand NextYearCommand { get; private set; } = null!;
    #endregion

    #region MVVM Interaction Routing Bindings
    public ICommand SelectMonthCommand { get; private set; } = null!;
    public ICommand UpdateStatusCdwCommand { get; private set; } = null!;
    #endregion

    public string CurrentTimeText
    {
        get => _currentTimeText;
        set
        {
            if (_currentTimeText != value)
            {
                _currentTimeText = value;
                OnPropertyChanged();
            }
        }
    }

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

    public FeeView()
    {
        InitializeComponent();
        InitializeYearNavigationCommands();
        InitializeMvvmActionCommands();
        BindingContext = this;

        LocalizationService.Instance.LanguageChanged += OnLanguageChanged;
        this.Unloaded += (s, e) =>
        {
            LocalizationService.Instance.LanguageChanged -= OnLanguageChanged;
            LocalizationService.Instance.LanguageChanged -= OnItemLanguageChanged; // ✅ added
            StopTimer();
        };

        this.Loaded += OnFeeViewLoaded;
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            NotifyLocalizationChanged();
            InitializeMonthTimeline();

            // ✅ Refresh StatusLabel on all child summaries
            RefreshChildSummaryLabels();

            await LoadFeeDataAsync();
        });
    }

    private void RefreshChildSummaryLabels()
    {
        if (CenterSummary?.ChildSummaries is null) return;

        foreach (var child in CenterSummary.ChildSummaries)
        {
            child.RefreshLocalization();
        }
    }

    private void NotifyLocalizationChanged()
    {
        OnPropertyChanged(nameof(SearchChildPlaceholderText));
        OnPropertyChanged(nameof(FeeRecordTitleText));
        OnPropertyChanged(nameof(MonthsHeaderText));
        OnPropertyChanged(nameof(TapToPayText));
        OnPropertyChanged(nameof(TotalChildrenText));
        OnPropertyChanged(nameof(TotalPaidText));
        OnPropertyChanged(nameof(TotalUnpaidText));
        OnPropertyChanged(nameof(TotalOverdueText));
        OnPropertyChanged(nameof(OverallPaidText));
        OnPropertyChanged(nameof(OverallOverdueText));
        OnPropertyChanged(nameof(OverallRemainingText));
        OnPropertyChanged(nameof(GenderLabelText));
    }

    private async void OnFeeViewLoaded(object? sender, EventArgs e)
    {
        var services = Handler?.MauiContext?.Services ?? App.Services;
        _database = services?.GetService<LocalDatabase>();

        _currentMonth = DateTime.Now.Month;
        _currentYear = DateTime.Now.Year;

        InitializeMonthTimeline();
        NotifyYearPropertiesChanged();
        await LoadFeeDataAsync();

        SetupTimer();
    }

    private void InitializeYearNavigationCommands()
    {
        PrevYearCommand = new Command(async () =>
        {
            // ── UPDATED: Enforces limit strictly against the current calendar year ──
            if (_currentYear > DateTime.Now.Year)
            {
                _currentYear--;
                NotifyYearPropertiesChanged();
                ResetSearchFilter();
                await LoadFeeDataAsync();
            }
        });

        NextYearCommand = new Command(async () =>
        {
            // ── UPDATED: Limits calendar browsing up to the next consecutive calendar year ──
            if (_currentYear < DateTime.Now.Year + 1)
            {
                _currentYear++;
                NotifyYearPropertiesChanged();
                ResetSearchFilter();
                await LoadFeeDataAsync();
            }
        });
    }

    private void InitializeMvvmActionCommands()
    {
        SelectMonthCommand = new Command<MonthHelper>(async (month) =>
        {
            if (month == null || month.IsSelected) return;

            _currentMonth = month.MonthNumber;

            foreach (var m in MonthsList)
            {
                m.IsSelected = (m.MonthNumber == _currentMonth);
            }

            await LoadFeeDataAsync();
        });

        UpdateStatusCdwCommand = new Command<FeeChildSummaryLocalDto>(async (tappedChild) =>
        {
            if (tappedChild == null) return;
            await ProcessPaymentConfirmationAsync(tappedChild);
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

    private async Task LoadFeeDataAsync()
    {
        if (_database is null) return;

        try
        {
            var rawSummary = await _database.GetFeeSummaryByCenterForMonthAsync(
                _currentMonth, _currentYear);

            var childList = rawSummary.ChildSummaries;

            if (!string.IsNullOrWhiteSpace(SearchQuery))
            {
                string searchClean = SearchQuery.Trim();
                childList = childList
                    .Where(c => c.ChildFullName.Contains(
                        searchClean, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            foreach (var child in childList)
            {
                child.ChildGender = LocalizeGenderString(child.ChildGender);

                // ✅ Subscribe to language changes per item
                LocalizationService.Instance.LanguageChanged -= OnItemLanguageChanged;
                LocalizationService.Instance.LanguageChanged += OnItemLanguageChanged;
            }

            MainThread.BeginInvokeOnMainThread(() =>
            {
                CenterSummary = new FeeCenterSummaryDto
                {
                    TotalChildren = rawSummary.TotalChildren,
                    TotalPaidChildren = rawSummary.TotalPaidChildren,
                    TotalUnpaidChildren = rawSummary.TotalUnpaidChildren,
                    TotalOverdueChildren = rawSummary.TotalOverdueChildren,
                    OverallTotalPaid = rawSummary.OverallTotalPaid,
                    OverallTotalOverdue = rawSummary.OverallTotalOverdue,
                    OverallTotalRemaining = rawSummary.OverallTotalRemaining,
                    ChildSummaries = childList
                };

                OnPropertyChanged(nameof(CenterSummary));
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"[FeeSummary] Load failed: {ex.Message}");
        }
    }

    // ✅ When language changes refresh all item labels
    private void OnItemLanguageChanged(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            RefreshChildSummaryLabels();
        });
    }

    private string LocalizeGenderString(string rawGender)
    {
        if (string.IsNullOrWhiteSpace(rawGender)) return string.Empty;

        return rawGender.ToLower().Trim() switch
        {
            "male" => LocalizationService.Instance.Translate("gender_male"),
            "female" => LocalizationService.Instance.Translate("gender_female"),
            _ => rawGender
        };
    }

    private async void OnSearchQueryChanged(object sender, TextChangedEventArgs e)
    {
        _searchCts?.Cancel();
        _searchCts = new System.Threading.CancellationTokenSource();
        var token = _searchCts.Token;

        var query = e.NewTextValue?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(query))
        {
            _searchQuery = string.Empty;
            OnPropertyChanged(nameof(SearchQuery));
            await LoadFeeDataAsync();
            return;
        }

        try
        {
            await Task.Delay(400, token);
            if (_database is null || token.IsCancellationRequested) return;

            await LoadFeeDataAsync();
        }
        catch (TaskCanceledException) { }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[FeeSearch] Input validation matching failed: {ex.Message}");
        }
    }

    private async void OnMonthSelected(object sender, TappedEventArgs e)
    {
        if (sender is not BindableObject bindable ||
            bindable.BindingContext is not MonthHelper selectedMonth ||
            selectedMonth.IsSelected) return;

        _currentMonth = selectedMonth.MonthNumber;

        foreach (var month in MonthsList)
        {
            month.IsSelected = (month.MonthNumber == _currentMonth);
        }

        await LoadFeeDataAsync();
    }

    private async void OnStatusTapped(object sender, TappedEventArgs e)
    {
        if (_database is null) return;

        if (sender is not BindableObject bindable) return;
        if (bindable.BindingContext is not FeeChildSummaryLocalDto tappedChild) return;

        await ProcessPaymentConfirmationAsync(tappedChild);
    }

    private async Task ProcessPaymentConfirmationAsync(FeeChildSummaryLocalDto tappedChild)
    {
        if (_database is null || tappedChild is null) return;

        string okButton = LocalizationService.Instance.Translate("ok_button") ?? "OK";

        if (tappedChild.CurrentFeeIsPaid)
        {
            await Application.Current!.MainPage!.DisplayAlert(
                LocalizationService.Instance.Translate("already_paid_title") ?? "Already Paid",
                $"{tappedChild.ChildFullName} " + (LocalizationService.Instance.Translate("already_paid_msg") ?? "is already paid."),
                okButton);
            return;
        }

        if (tappedChild.CurrentFeeLocalId is null or 0)
        {
            await Application.Current!.MainPage!.DisplayAlert(
                LocalizationService.Instance.Translate("no_record_title") ?? "No Fee Record",
                LocalizationService.Instance.Translate("no_record_msg") ?? "No fee record found for this month.",
                okButton);
            return;
        }

        bool confirm = await Application.Current!.MainPage!.DisplayAlert(
            LocalizationService.Instance.Translate("confirm_title") ?? "Confirm Payment",
            $"{LocalizationService.Instance.Translate("confirm_msg")} {tappedChild.ChildFullName}?\n₱{tappedChild.FeeTotalRemaining:N2}",
            LocalizationService.Instance.Translate("yes_button") ?? "Yes",
            LocalizationService.Instance.Translate("cancel_button") ?? "Cancel");

        if (!confirm) return;

        try
        {
            var feeRecord = await _database.GetFeeByLocalIdAsync(tappedChild.CurrentFeeLocalId.Value);

            if (feeRecord is null)
            {
                await Application.Current!.MainPage!.DisplayAlert(
                    LocalizationService.Instance.Translate("error_title") ?? "Error",
                    LocalizationService.Instance.Translate("record_not_found_msg") ?? "Fee record not found in local database.",
                    okButton);
                return;
            }

            await _database.MarkFeeAsPaidAsync(feeRecord);
            await LoadFeeDataAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Fee] Mark paid error: {ex.Message}");
        }
    }

    private void ResetSearchFilter()
    {
        if (!string.IsNullOrEmpty(SearchQuery))
        {
            _searchQuery = string.Empty;
            OnPropertyChanged(nameof(SearchQuery));
        }
    }

    #region Real-Time Clock Counter Logic
    private void SetupTimer()
    {
        if (_timer != null) return;

        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(1);
        _timer.Tick += (s, e) => UpdateTimeCounter();
        _timer.Start();

        UpdateTimeCounter();
    }

    private void StopTimer()
    {
        if (_timer != null)
        {
            _timer.Stop();
            _timer = null;
        }
    }

    private void UpdateTimeCounter()
    {
        CurrentTimeText = DateTime.Now.ToString("hh:mm:ss tt");
    }
    #endregion

    #region Property Changed
    public new event PropertyChangedEventHandler? PropertyChanged;
    protected new void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    #endregion
}