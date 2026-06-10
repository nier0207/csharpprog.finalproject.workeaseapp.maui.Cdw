using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Workease.Services; // Matches your localization namespace
using WorkeaseMAUI.Cdw.Dtos;
using WorkeaseMAUI.Cdw.Models;
using WorkeaseMAUI.Cdw.Services;

namespace WorkeaseMAUI.Cdw.Views
{
    public partial class AddHealthView : ContentView, INotifyPropertyChanged
    {
        private readonly LocalDatabase _localDb;
        private List<ChildSummaryDto> _allChildren = new();
        private Border? _previouslySelectedBorder = null;
        private int? _selectedChildId = null;

        public ObservableCollection<ChildSummaryDto> AvailableChildren { get; set; } = new();

        #region Localization Property Bindings
        public string SearchPlaceholderText => LocalizationService.Instance.Translate("add_health_search_placeholder");
        public string SelectChildText => LocalizationService.Instance.Translate("add_health_select_child");
        public string RecordingMetricsForText => LocalizationService.Instance.Translate("add_health_recording_for");
        public string HeightLabelText => LocalizationService.Instance.Translate("add_health_height_label");
        public string WeightLabelText => LocalizationService.Instance.Translate("add_health_weight_label");
        public string RecordDateLabelText => LocalizationService.Instance.Translate("add_health_date_label");
        public string NotesLabelText => LocalizationService.Instance.Translate("add_health_notes_label");
        public string NotesPlaceholderText => LocalizationService.Instance.Translate("add_health_notes_placeholder");
        public string BtnCreateText => LocalizationService.Instance.Translate("add_health_btn_create");
        public string BtnCancelText => LocalizationService.Instance.Translate("add_health_btn_cancel");

        // Dynamic multi-language replacement wrapper
        public string DisplayTargetChildName => string.IsNullOrEmpty(TargetChildName)
            ? LocalizationService.Instance.Translate("add_health_tap_child_hint")
            : TargetChildName;
        #endregion

        #region Form Data Properties

        private string _targetChildName = string.Empty;
        public string TargetChildName
        {
            get => _targetChildName;
            set
            {
                _targetChildName = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(DisplayTargetChildName));
            }
        }

        private string _childSearchQuery = string.Empty;
        public string ChildSearchQuery
        {
            get => _childSearchQuery;
            set { _childSearchQuery = value; OnPropertyChanged(); }
        }

        private string _inputHeight = string.Empty;
        public string InputHeight
        {
            get => _inputHeight;
            set { _inputHeight = value; OnPropertyChanged(); }
        }

        private string _inputWeight = string.Empty;
        public string InputWeight
        {
            get => _inputWeight;
            set { _inputWeight = value; OnPropertyChanged(); }
        }

        private DateTime _recordDate = DateTime.Today;
        public DateTime RecordDate
        {
            get => _recordDate;
            set { _recordDate = value; OnPropertyChanged(); }
        }

        private string _inputNotes = string.Empty;
        public string InputNotes
        {
            get => _inputNotes;
            set { _inputNotes = value; OnPropertyChanged(); }
        }

        #endregion

        public AddHealthView()
        {
            InitializeComponent();
            _localDb = IPlatformApplication.Current?.Services.GetService<LocalDatabase>()
                       ?? throw new InvalidOperationException("LocalDatabase service could not be resolved.");
            BindingContext = this;

            LocalizationService.Instance.LanguageChanged += OnLanguageChanged;
            this.Unloaded += (s, e) => LocalizationService.Instance.LanguageChanged -= OnLanguageChanged;

            Dispatcher.Dispatch(async () => await LoadChildrenFromDatabaseAsync());
        }

        private void OnLanguageChanged(object? sender, EventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                OnPropertyChanged(nameof(SearchPlaceholderText));
                OnPropertyChanged(nameof(SelectChildText));
                OnPropertyChanged(nameof(RecordingMetricsForText));
                OnPropertyChanged(nameof(DisplayTargetChildName));
                OnPropertyChanged(nameof(HeightLabelText));
                OnPropertyChanged(nameof(WeightLabelText));
                OnPropertyChanged(nameof(RecordDateLabelText));
                OnPropertyChanged(nameof(NotesLabelText));
                OnPropertyChanged(nameof(NotesPlaceholderText));
                OnPropertyChanged(nameof(BtnCreateText));
                OnPropertyChanged(nameof(BtnCancelText));

                // Re-filters and runs localized conversion strings across the list entries immediately
                FilterAndDisplayChildren();
            });
        }

        private async Task LoadChildrenFromDatabaseAsync()
        {
            try
            {
                var localChildren = await _localDb.GetChildrenAsync();
                _allChildren = localChildren.Select(c => new ChildSummaryDto
                {
                    ChildId = c.ChildId,
                    ChildFullName = c.ChildFullName,
                    ChildGender = c.ChildGender
                }).ToList();

                FilterAndDisplayChildren();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AddHealthView] Error loading children: {ex.Message}");
            }
        }

        private void OnChildSearchChanged(object sender, TextChangedEventArgs e)
        {
            FilterAndDisplayChildren();
        }

        private void FilterAndDisplayChildren()
        {
            if (_previouslySelectedBorder != null)
            {
                VisualStateManager.GoToState(_previouslySelectedBorder, "Normal");
            }

            _previouslySelectedBorder = null;
            _selectedChildId = null;
            TargetChildName = string.Empty;
            AvailableChildren.Clear();

            var query = ChildSearchQuery?.Trim().ToLower() ?? string.Empty;
            var filtered = string.IsNullOrEmpty(query)
                ? _allChildren
                : _allChildren.Where(c => c.ChildFullName.ToLower().Contains(query));

            foreach (var child in filtered)
            {
                // Clone or safely intercept properties to swap raw gender strings into localized values
                var localizedChildItem = new ChildSummaryDto
                {
                    ChildId = child.ChildId,
                    ChildFullName = child.ChildFullName,
                    ChildGender = LocalizeGenderString(child.ChildGender)
                };

                AvailableChildren.Add(localizedChildItem);
            }
        }

        /// <summary>
        /// Translates row text structures dynamically based on active runtime configuration dictionaries
        /// </summary>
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

        private void OnChildSelected(object sender, TappedEventArgs e)
        {
            if (sender is Border clickedBorder && clickedBorder.BindingContext is ChildSummaryDto selectedChild)
            {
                if (_previouslySelectedBorder == clickedBorder)
                    return;

                if (_previouslySelectedBorder != null)
                {
                    VisualStateManager.GoToState(_previouslySelectedBorder, "Normal");
                }

                VisualStateManager.GoToState(clickedBorder, "Selected");
                _previouslySelectedBorder = clickedBorder;

                _selectedChildId = selectedChild.ChildId;
                TargetChildName = selectedChild.ChildFullName;
            }
        }

        private async void OnCreateRecordClicked(object sender, EventArgs e)
        {
            string errTitle = LocalizationService.Instance.Translate("add_health_err_title");

            if (_selectedChildId == null)
            {
                await Application.Current.MainPage.DisplayAlert(errTitle, LocalizationService.Instance.Translate("add_health_err_select_child"), "OK");
                return;
            }

            if (!double.TryParse(InputHeight, out double height) || height <= 0)
            {
                await Application.Current.MainPage.DisplayAlert(errTitle, LocalizationService.Instance.Translate("add_health_err_height"), "OK");
                return;
            }

            if (!double.TryParse(InputWeight, out double weight) || weight <= 0)
            {
                await Application.Current.MainPage.DisplayAlert(errTitle, LocalizationService.Instance.Translate("add_health_err_weight"), "OK");
                return;
            }

            try
            {
                var newRecord = new LocalHealthRecord
                {
                    ChildId = _selectedChildId.Value,
                    HealthHeightCm = (decimal)height,
                    HealthWeightKg = (decimal)weight,
                    HealthRecordDate = this.RecordDate,
                    HealthNotes = string.IsNullOrWhiteSpace(InputNotes) ? "No remarks added." : InputNotes.Trim()
                };

                int recordLocalId = await _localDb.AddHealthRecordAsync(newRecord);
                System.Diagnostics.Debug.WriteLine($"Successfully inserted record locally with Id: {recordLocalId}");

                string successTitle = LocalizationService.Instance.Translate("add_health_success_title");
                string successTemplate = LocalizationService.Instance.Translate("add_health_success_msg");

                await Application.Current.MainPage.DisplayAlert(successTitle, string.Format(successTemplate, TargetChildName), "OK");

                ReturnToMainHealthView();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AddHealthView] Error saving health record: {ex.Message}");
                await Application.Current.MainPage.DisplayAlert("Error", "Failed to save health record. Please try again.", "OK");
            }
        }

        private void OnCancelClicked(object sender, EventArgs e)
        {
            ReturnToMainHealthView();
        }

        private void ReturnToMainHealthView()
        {
            MainPage? mainPage = ResolveMainPageInstance();
            if (mainPage != null)
            {
                mainPage.SwitchView(new HealthView());
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("[AddHealthView] Critical Navigation Error: Workspace shell window container could not be found.");
            }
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
}