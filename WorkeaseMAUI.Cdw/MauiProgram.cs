// MauiProgram.cs
using Microsoft.Extensions.Logging;
using CommunityToolkit.Maui;         // ── ADDED: Required for UseMauiCommunityToolkit ──
using WorkeaseMAUI.Cdw.Views;     // Ensures MainPage and LoginPage locations are resolved
using WorkeaseMAUI.Cdw.Services;
using WorkEaseMaui.Services;
using Workease.Services;
using Workease_CDW.Services;         // Clean namespace mapping for LocalizationService

namespace WorkeaseMAUI.Cdw
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()   // ── FIXED: Cleanly chained directly after UseMauiApp ──
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                });

            // ── Register Services ──────────────────────────────────
            builder.Services.AddSingleton<SessionManager>();
            builder.Services.AddSingleton<LocalDatabase>();

            builder.Services.AddSingleton<LocalizationService>(LocalizationService.Instance);

            builder.Services.AddSingleton<ApiService>();
            builder.Services.AddSingleton<AuthService>();
            builder.Services.AddSingleton<InitialSyncService>();
            builder.Services.AddSingleton<OfflineSyncUploadService>();
            builder.Services.AddTransient<FeeSyncDownloadService>();

            // ── Register Pages ─────────────────────────────────────
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<MainPage>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}