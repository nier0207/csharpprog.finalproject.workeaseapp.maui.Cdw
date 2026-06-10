using System;
using Microsoft.Maui.Controls;
using Microsoft.Extensions.DependencyInjection; // Ensures GetRequiredService extension works perfectly
using WorkEaseMaui.Services;
using WorkeaseMAUI.Cdw.Services;
using Workease.Services;

namespace WorkeaseMAUI.Cdw
{
    public partial class App : Application
    {
        public static IServiceProvider Services { get; private set; } = null!;
        private readonly SessionManager _sessionManager;

        public App(IServiceProvider services)
        {
            InitializeComponent();
            Services = services;

            // Resolve the session manager
            _sessionManager = services.GetRequiredService<SessionManager>();

            // Sync and initialize the Localization Service with the saved user preference
            string savedLang = _sessionManager.GetLanguageCode() ?? "en";
            LocalizationService.Instance.SetLanguage(savedLang);

            // Set the main initial interface layout structure
            MainPage = new NavigationPage(services.GetRequiredService<LoginPage>());
        }

        protected override void OnStart()
        {
            base.OnStart();
            ApplySavedTheme();
        }

        protected override void OnResume()
        {
            base.OnResume();
            ApplySavedTheme();
        }

        private void ApplySavedTheme()
        {
            string savedTheme = _sessionManager.GetThemeMode();

            if (savedTheme == "Dark")
            {
                UserAppTheme = AppTheme.Dark;
            }
            else if (savedTheme == "Light")
            {
                UserAppTheme = AppTheme.Light;
            }
            else
            {
                UserAppTheme = AppTheme.Unspecified; // Falls back to system setting
            }
        }
    }
}