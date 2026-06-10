using Microsoft.Maui.Networking;
using Microsoft.Maui.Storage;
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Workease_CDW.Services;
using WorkeaseMAUI.Cdw.Services;
using WorkEaseMaui.Services;
using Workease.Services;

namespace WorkeaseMAUI.Cdw
{
    public partial class LoginPage : ContentPage
    {
        private readonly AuthService _authService;
        private readonly SessionManager _session;
        private readonly LocalDatabase _localDb;
        private readonly InitialSyncService _initialSync;
        private bool _isAutoLoggingIn = false;

        public LoginPage(AuthService authService,
                         SessionManager session,
                         LocalDatabase localDb,
                         InitialSyncService initialSync)
        {
            InitializeComponent();
            _authService = authService;
            _session = session;
            _localDb = localDb;
            _initialSync = initialSync;
        }

        /// <summary>
        /// Automatically checks for "Remember Me" credentials and triggers 
        /// an offline/online safe auto-login workflow when the app opens.
        /// </summary>
        protected override async void OnAppearing()
        {
            base.OnAppearing();

            // Prevent multi-triggering cycles if OnAppearing fires multiple times
            if (_isAutoLoggingIn) return;

            bool isRemembered = Preferences.Default.Get("RememberMe", false);
            RememberMeCheckBox.IsChecked = isRemembered;

            if (isRemembered)
            {
                string savedEmail = Preferences.Default.Get("SavedEmail", string.Empty);
                string savedPassword = Preferences.Default.Get("SavedPassword", string.Empty);

                if (string.IsNullOrWhiteSpace(savedEmail) || string.IsNullOrWhiteSpace(savedPassword))
                {
                    System.Diagnostics.Debug.WriteLine("[AUTO-LOGIN] RememberMe flag true, but credentials are empty strings. Aborting.");

                    RememberMeCheckBox.IsChecked = false;
                    Preferences.Default.Set("RememberMe", false);
                    return;
                }

                _isAutoLoggingIn = true;

                // Pre-populate input fields visually
                EmailEntry.Text = savedEmail;
                PasswordEntry.Text = savedPassword;

                // Check if local SQLite data already exists for offline reliability
                var isDataLocal = await _localDb.IsInitialDownloadDoneAsync();

                if (isDataLocal)
                {
                    System.Diagnostics.Debug.WriteLine("[AUTO-LOGIN] Local data detected. Bypassing login cleanly.");
                    NavigateToMainDashboard();
                    return;
                }

                // If "Remember Me" is true but data isn't downloaded yet, attempt background check
                if (Connectivity.Current.NetworkAccess == NetworkAccess.Internet)
                {
                    System.Diagnostics.Debug.WriteLine("[AUTO-LOGIN] Data missing but internet is active. Processing background sync.");
                    PerformAutomaticBackgroundLogin();
                }
                else
                {
                    _isAutoLoggingIn = false;
                }
            }
        }

        /// <summary>
        /// Background helper to handle the edge case where remember me is true 
        /// but initial setup download was interrupted or never completed.
        /// </summary>
        private async void PerformAutomaticBackgroundLogin()
        {
            string email = EmailEntry.Text?.Trim() ?? string.Empty;
            string password = PasswordEntry.Text ?? string.Empty;

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                _isAutoLoggingIn = false;
                return;
            }

            try
            {
                var response = await _authService.LoginAsync(email, password);
                if (response != null && response.UserType == "CDW")
                {
                    // SECURITY CHECK: Verify user account matches the active database state
                    await HandleUserAccountMismatchGuardAsync(response.UserId);

                    await _session.SaveSessionAsync(response.Token, response.UserType, response.UserId, response.UserName);
                    await SecureStorage.Default.SetAsync("auth_token", response.Token);

                    // Trigger the download overlay since local database setup was incomplete
                    DialogOverlay.IsVisible = true;
                    SyncStatusLabel.Text = "Downloading data...";
                    SyncProgressBar.IsVisible = true;
                    SyncProgressBar.IsRunning = true;

                    var result = await _initialSync.RunAsync();

                    SyncProgressBar.IsRunning = false;
                    SyncProgressBar.IsVisible = false;

                    if (result.Success)
                    {
                        SyncStatusLabel.Text = "Data successfully downloaded";
                    }
                    else
                    {
                        SyncStatusLabel.Text = "Setup complete (Offline Mode)";
                    }

                    // FIXED: Capitalized to match x:Name="GetStartedButton" in XAML
                    GetStartedButton.IsVisible = true;
                    return;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("[AUTO-LOGIN INTERRUPT] Exception: " + ex.Message);
            }

            _isAutoLoggingIn = false;
        }

        private void OnRememberMeLabelTapped(object sender, TappedEventArgs e)
        {
            RememberMeCheckBox.IsChecked = !RememberMeCheckBox.IsChecked;
        }

        private async void OnLoginButtonClicked(object sender, EventArgs e)
        {
            // ── Step 1: Check internet ────────────────────────────
            if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
            {
                await DisplayAlert("No Internet", "You need an active internet connection to log in.", "OK");
                return;
            }

            // ── Step 2: Validate inputs ───────────────────────────
            string email = EmailEntry.Text?.Trim() ?? string.Empty;
            string password = PasswordEntry.Text ?? string.Empty;

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                await DisplayAlert("Input Required", "Please enter both email and password.", "OK");
                return;
            }

            // ── Step 3: UI busy state ─────────────────────────────
            LoginButton.IsEnabled = false;
            LoginButton.Text = "LOGGING IN...";

            try
            {
                // ── Step 4: Call API ──────────────────────────────
                var response = await _authService.LoginAsync(email, password);

                if (response is null)
                {
                    await DisplayAlert("Login Failed", "Invalid email or password.", "OK");
                    return;
                }

                // ── Step 5: Role check ────────────────────────────
                if (response.UserType != "CDW")
                {
                    await DisplayAlert("Access Denied", "This app is for CDW workers only.", "OK");
                    return;
                }

                // ── CRITICAL FIX STEP: Account Mismatch Guard Check ──
                await HandleUserAccountMismatchGuardAsync(response.UserId);

                // ── Step 5.5: Save Remember Me Preferences ─────────
                if (RememberMeCheckBox.IsChecked)
                {
                    Preferences.Default.Set("RememberMe", true);
                    Preferences.Default.Set("SavedEmail", email);
                    Preferences.Default.Set("SavedPassword", password);
                }
                else
                {
                    Preferences.Default.Remove("RememberMe");
                    Preferences.Default.Remove("SavedEmail");
                    Preferences.Default.Remove("SavedPassword");
                }

                // ── Step 6: Save session ──────────────────────────
                await _session.SaveSessionAsync(response.Token, response.UserType, response.UserId, response.UserName);
                await SecureStorage.Default.SetAsync("auth_token", response.Token);

                // ── Step 7: Check initial download ────────────────
                var isDone = await _localDb.IsInitialDownloadDoneAsync();

                if (!isDone)
                {
                    DialogOverlay.IsVisible = true;
                    SyncStatusLabel.Text = "Downloading data...";
                    SyncProgressBar.IsVisible = true;
                    SyncProgressBar.IsRunning = true;
                    GetStartedButton.IsVisible = false;

                    var result = await _initialSync.RunAsync();

                    SyncProgressBar.IsRunning = false;
                    SyncProgressBar.IsVisible = false;

                    if (result.Success)
                    {
                        SyncStatusLabel.Text = "Data successfully downloaded";
                        GetStartedButton.Text = "Get started";
                    }
                    else
                    {
                        SyncStatusLabel.Text = "Setup complete (Offline Mode)";
                        GetStartedButton.Text = "Continue Offline";
                    }

                    GetStartedButton.IsVisible = true;
                }
                else
                {
                    NavigateToMainDashboard();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LOGIN] Exception: {ex.Message}");
                await DisplayAlert("Connection Error", $"Could not reach server.\n{ex.Message}", "OK");
            }
            finally
            {
                LoginButton.IsEnabled = true;
                LoginButton.Text = "LOGIN";
            }
        }

        /// <summary>
        /// Handles password field masking visibility states dynamically
        /// </summary>
        private void OnTogglePasswordClicked(object sender, EventArgs e)
        {
            PasswordEntry.IsPassword = !PasswordEntry.IsPassword;

            // UPDATED: Modified asset strings to match eye_hidden.png and eye_visible.png
            if (PasswordEntry.IsPassword)
            {
                TogglePasswordButton.Source = "eye_hidden.png";
            }
            else
            {
                TogglePasswordButton.Source = "eye_visible.png";
            }
        }

        /// <summary>
        /// SECURITY CONTROLLER: Validates current logging user against previous cached SQLite account session data.
        /// If a mismatch is found, it performs a complete local storage wipe for security compliance.
        /// </summary>
        private async Task HandleUserAccountMismatchGuardAsync(int currentLoggingUserId)
        {
            try
            {
                // Pull string or int identifier of the active current worker profile session cache
                string cachedUserIdStr = _session.GetUserId().ToString();

                if (!string.IsNullOrEmpty(cachedUserIdStr) && int.TryParse(cachedUserIdStr, out int cachedUserId))
                {
                    // If the account logging in differs from the current localized physical state
                    if (cachedUserId != currentLoggingUserId)
                    {
                        System.Diagnostics.Debug.WriteLine($"[ACCOUNT GUARD] Mismatch! Cached User: {cachedUserId}, Logging In: {currentLoggingUserId}. Purging device data store completely.");

                        // 1. Drops tables or purges structural files from path
                        await _localDb.PurgeLocalDatabaseAsync();

                        // 2. Erase legacy tokens from Secure Storage environment variables
                        SecureStorage.Default.Remove("auth_token");

                        // 3. Drop active local session memory parameters
                        _session.ClearSessionAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("[ACCOUNT GUARD] Warning during mismatch cleanup check execution: " + ex.Message);
            }
        }

        private void OnGetStartedButtonClicked(object sender, EventArgs e)
        {
            DialogOverlay.IsVisible = false;
            NavigateToMainDashboard();
        }

        private void NavigateToMainDashboard()
        {
            if (Handler?.MauiContext?.Services != null)
            {
                var mainPage = Handler.MauiContext.Services.GetRequiredService<MainPage>();
                Application.Current!.MainPage = new NavigationPage(mainPage);
            }
        }
    }
}