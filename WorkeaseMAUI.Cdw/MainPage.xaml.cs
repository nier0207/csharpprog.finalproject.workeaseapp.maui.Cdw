using System;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using WorkeaseMAUI.Cdw.Views;
using WorkeaseMAUI.Cdw.Services;
using WorkEaseMaui.Services;
using Workease.Services;

namespace WorkeaseMAUI.Cdw
{
    public partial class MainPage : ContentPage
    {
        private readonly LocalDatabase _localDb;
        private readonly SessionManager _sessionManager;

        public MainPage(LocalDatabase localDb, SessionManager sessionManager)
        {
            InitializeComponent();
            _localDb = localDb;
            _sessionManager = sessionManager;

            LoadUserProfile();
            UpdateUILanguage();

            MainContentArea.Content = new DashboardView();
        }

        public void UpdateUILanguage()
        {
            // 1. Update MainPage Sidebar Navigation Text Elements
            NavHomeLabel.Text = LocalizationService.Instance.Translate("dashboard");
            NavAttendanceLabel.Text = LocalizationService.Instance.Translate("attendance");
            NavHealthLabel.Text = LocalizationService.Instance.Translate("health_records");
            NavFeeLabel.Text = LocalizationService.Instance.Translate("fees");
            NavReportsLabel.Text = LocalizationService.Instance.Translate("reports");

            MenuSettingsHeaderLabel.Text = LocalizationService.Instance.Translate("settings_header");
            MenuTranslateLabel.Text = " " + LocalizationService.Instance.Translate("menu_translate");
            MenuThemeLabel.Text = " " + LocalizationService.Instance.Translate("menu_theme");
            MenuTermsLabel.Text = " " + LocalizationService.Instance.Translate("menu_terms");
            MenuLogoutLabel.Text = " " + LocalizationService.Instance.Translate("menu_logout");

            // 2. Safely check if the currently loaded sub-view matches initialized states
            if (MainContentArea.Content is DashboardView activeDashboard)
            {
                activeDashboard.UpdateDashboardStrings();
            }
            else if (MainContentArea.Content is AttendanceView activeAttendance)
            {
                activeAttendance.UpdateAttendanceStrings();
            }
            // FIXED: Added reactive auto-refresh support context hook for the Terms view card layout
            else if (MainContentArea.Content is TermsAndConditionsView activeTerms)
            {
                activeTerms.UpdateTermsStrings();
            }
        }

        // ── VIEW INJECTION MECHANICS ──────────────────────────────────────────
        public void SwitchView(ContentView newView)
        {
            if (newView != null)
            {
                MainContentArea.Content = newView;
            }
        }

        private async void LoadUserProfile()
        {
            try
            {
                var profile = await _localDb.GetUserProfileAsync();
                if (profile != null)
                {
                    SidebarUserName.Text = profile.UserName;
                    SidebarUserEmail.Text = profile.UserEmail;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading sidebar profile: {ex.Message}");
            }
        }

        // ── DRAWER OPEN / CLOSE ANIMATIONS ─────────────────────────
        private async void OnMenuClicked(object sender, EventArgs e)
        {
            MenuOverlay.IsVisible = true;
            MenuOverlay.Opacity = 0;
            MenuPanel.TranslationX = 300;

            await Task.WhenAll(
                MenuOverlay.FadeTo(1, 300, Easing.CubicOut),
                MenuPanel.TranslateTo(0, 0, 300, Easing.CubicOut)
            );
        }

        private async void OnCloseMenuClicked(object sender, EventArgs e)
        {
            await CloseMenuAsync();
        }

        public async Task CloseMenuAsync()
        {
            await Task.WhenAll(
                MenuOverlay.FadeTo(0, 250, Easing.CubicIn),
                MenuPanel.TranslateTo(300, 0, 250, Easing.CubicIn)
            );

            MenuOverlay.IsVisible = false;
        }

        // ── BOTTOM TAB CLICKS ROUTING ────────────────────────────────────────
        private void OnHomeClicked(object sender, EventArgs e)
        {
            SwitchView(new DashboardView());
        }

        private void OnAttendanceClicked(object sender, EventArgs e)
        {
            SwitchView(new AttendanceView());
        }

        private void OnHealthClicked(object sender, EventArgs e)
        {
            SwitchView(new HealthView());
        }

        private void OnFeeClicked(object sender, EventArgs e)
        {
            SwitchView(new FeeView());
        }

        private void OnReportsClicked(object sender, EventArgs e)
        {
            SwitchView(new ReportsView());
        }

        private async void OnTermsClicked(object sender, EventArgs e)
        {
            SwitchView(new TermsAndConditionsView());
            await CloseMenuAsync();
        }

        // ── THEME PREFERENCES ACTION SELECTIONS ──────────────────────────────
        private async void OnThemeSettingsClicked(object sender, EventArgs e)
        {
            await CloseMenuAsync();
            await Task.Delay(250);

            string action = await DisplayActionSheet(
                "Select Theme Preference",
                "Cancel",
                null,
                "Light Mode",
                "Dark Mode",
                "Follow System Default");

            switch (action)
            {
                case "Light Mode":
                    Application.Current!.UserAppTheme = AppTheme.Light;
                    _sessionManager.SaveThemeMode("Light");
                    break;

                case "Dark Mode":
                    Application.Current!.UserAppTheme = AppTheme.Dark;
                    _sessionManager.SaveThemeMode("Dark");
                    break;

                case "Follow System Default":
                    Application.Current!.UserAppTheme = AppTheme.Unspecified;
                    _sessionManager.SaveThemeMode("Default");
                    break;
            }
        }

        // ── LOCALIZATION TRANSLATE ACTIONS ───────────────────────────────────
        private async void OnLanguageSettingsClicked(object sender, EventArgs e)
        {
            await CloseMenuAsync();
            await Task.Delay(250);

            string action = await DisplayActionSheet(
                "Select Language / Piliin ang Wika",
                "Cancel",
                null,
                "English",
                "Filipino (Tagalog)");

            switch (action)
            {
                case "English":
                    LocalizationService.Instance.SetLanguage("en");
                    _sessionManager.SaveLanguageCode("en");
                    UpdateUILanguage();
                    break;

                case "Filipino (Tagalog)":
                    LocalizationService.Instance.SetLanguage("tl");
                    _sessionManager.SaveLanguageCode("tl");
                    UpdateUILanguage();
                    break;
            }
        }

        // ── WORKER DISCONNECT / SECURE LOGOUT FLOW MANAGEMENT ────────────────
        private async void OnLogoutClicked(object sender, EventArgs e)
        {
            await CloseMenuAsync();

            string title = LocalizationService.Instance.Translate("logout_title") ?? "Sign Out";
            string msg = LocalizationService.Instance.Translate("logout_message") ?? "Are you sure you want to log out and clear local data?";
            string yes = LocalizationService.Instance.Translate("generic_yes") ?? "Yes";
            string no = LocalizationService.Instance.Translate("generic_no") ?? "Cancel";

            bool confirmLogout = await DisplayAlert(title, msg, yes, no);
            if (!confirmLogout) return;

            try
            {
                // 1. Purge all local tables inside the SQLite database
                await _localDb.ClearAllAsync();

                // 2. Clear state parameters through your session manager
                await _sessionManager.ClearSessionAsync();

                // 3. Reset application preferences keys
                Preferences.Default.Remove("AuthTokenString");
                Preferences.Default.Set("IsUserAuthenticated", false);

                // ── UPDATED: PURGE REMEMBER ME PERSISTENCE ──
                Preferences.Default.Remove("RememberMe");
                Preferences.Default.Remove("SavedEmail");
                Preferences.Default.Remove("SavedPassword");

                // Clear SecureStorage key token if also used interchangeably
                SecureStorage.Default.Remove("auth_token");

                // 4. Reset the visual navigation window context completely using MAUI's Service Provider
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    if (Application.Current?.MainPage != null)
                    {
                        var loginPage = Application.Current.Handler?.MauiContext?.Services.GetService<LoginPage>();

                        if (loginPage != null)
                        {
                            Application.Current.MainPage = new NavigationPage(loginPage);
                        }
                        else
                        {
                            System.Diagnostics.Debug.WriteLine("LoginPage service could not be resolved from DI container.");
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error occurred during full data purge and logout: {ex.Message}");
                await DisplayAlert("Navigation Error", ex.Message, "OK");
            }
        }
    }
}