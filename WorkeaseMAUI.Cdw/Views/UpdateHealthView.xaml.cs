using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Workease.Services; // Matches your localization service namespace
using WorkeaseMAUI.Cdw.Models;
using WorkeaseMAUI.Cdw.Services;

namespace WorkeaseMAUI.Cdw.Views
{
    public partial class UpdateHealthView : ContentView, INotifyPropertyChanged
    {
        private readonly LocalDatabase _localDb;
        private readonly LocalHealthRecord _currentRecord;

        #region Localization Property Bindings

        public string UpdateHealthTitleText => LocalizationService.Instance.Translate("update_health_title");
        public string UpdatingMetricsForText => LocalizationService.Instance.Translate("update_health_metrics_for");
        public string HeightLabelText => LocalizationService.Instance.Translate("add_health_height_label");
        public string WeightLabelText => LocalizationService.Instance.Translate("add_health_weight_label");
        public string RecordDateLabelText => LocalizationService.Instance.Translate("add_health_date_label");
        public string NotesLabelText => LocalizationService.Instance.Translate("add_health_notes_label");
        public string NotesPlaceholderText => LocalizationService.Instance.Translate("add_health_notes_placeholder");
        public string BtnSaveText => LocalizationService.Instance.Translate("update_btn_save");
        public string BtnCancelText => LocalizationService.Instance.Translate("add_health_btn_cancel");

        #endregion

        #region Form Data Properties

        private string _targetChildName = "Loading...";
        public string TargetChildName
        {
            get => _targetChildName;
            set { _targetChildName = value; OnPropertyChanged(); }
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

        public UpdateHealthView(LocalHealthRecord selectedRecord)
        {
            InitializeComponent();

            _localDb = IPlatformApplication.Current?.Services.GetService<LocalDatabase>()
                       ?? throw new InvalidOperationException("LocalDatabase service could not be resolved.");

            _currentRecord = selectedRecord;
            BindingContext = this;

            // Handle runtime language toggle changes
            LocalizationService.Instance.LanguageChanged += OnLanguageChanged;
            this.Unloaded += (s, e) => LocalizationService.Instance.LanguageChanged -= OnLanguageChanged;

            Dispatcher.Dispatch(async () => await InitializeViewDataAsync());
        }

        private void OnLanguageChanged(object? sender, EventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                OnPropertyChanged(nameof(UpdateHealthTitleText));
                OnPropertyChanged(nameof(UpdatingMetricsForText));
                OnPropertyChanged(nameof(HeightLabelText));
                OnPropertyChanged(nameof(WeightLabelText));
                OnPropertyChanged(nameof(RecordDateLabelText));
                OnPropertyChanged(nameof(NotesLabelText));
                OnPropertyChanged(nameof(NotesPlaceholderText));
                OnPropertyChanged(nameof(BtnSaveText));
                OnPropertyChanged(nameof(BtnCancelText));
            });
        }

        private async Task InitializeViewDataAsync()
        {
            InputHeight = _currentRecord.HealthHeightCm.ToString("F1");
            InputWeight = _currentRecord.HealthWeightKg.ToString("F1");
            RecordDate = _currentRecord.HealthRecordDate;
            InputNotes = _currentRecord.HealthNotes == "No remarks added." ? string.Empty : _currentRecord.HealthNotes;

            try
            {
                var childProfile = await _localDb.GetChildByIdAsync(_currentRecord.ChildId);

                if (childProfile != null)
                {
                    TargetChildName = childProfile.ChildFullName;
                }
                else
                {
                    TargetChildName = "Unknown Student";
                }
            }
            catch (Exception ex)
            {
                TargetChildName = "Error Loading Name";
                System.Diagnostics.Debug.WriteLine($"[UpdateHealthView] Error fetching child name details: {ex.Message}");
            }
        }

        private async void OnUpdateRecordClicked(object sender, EventArgs e)
        {
            string errTitle = LocalizationService.Instance.Translate("add_health_err_title");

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
                _currentRecord.HealthHeightCm = (decimal)height;
                _currentRecord.HealthWeightKg = (decimal)weight;
                _currentRecord.HealthRecordDate = this.RecordDate;
                _currentRecord.HealthNotes = string.IsNullOrWhiteSpace(InputNotes) ? "No remarks added." : InputNotes.Trim();

                await _localDb.UpdateHealthRecordAsync(_currentRecord);

                string successTitle = LocalizationService.Instance.Translate("add_health_success_title");
                string successMsg = LocalizationService.Instance.Translate("update_success_msg");

                await Application.Current.MainPage.DisplayAlert(successTitle, successMsg, "OK");
                ReturnToMainHealthView();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[UpdateHealthView] Error modifying record entity data: {ex.Message}");
                await Application.Current.MainPage.DisplayAlert("Error", "Could not complete the updates. Please check inputs and try again.", "OK");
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
                System.Diagnostics.Debug.WriteLine("[UpdateHealthView] Critical Navigation Error: Unable to locate MainPage workspace window.");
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