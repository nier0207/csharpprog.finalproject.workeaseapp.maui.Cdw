using System.Threading.Tasks;
using Microsoft.Maui.Storage;

namespace WorkEaseMaui.Services
{
    public class SessionManager
    {
        private const string TOKEN_KEY = "jwt_token";
        private const string ROLE_KEY = "user_role";
        private const string USERID_KEY = "user_id";
        private const string USERNAME_KEY = "user_name";
        private const string THEME_KEY = "user_theme_mode";       // Key for tracking theme mode
        private const string LANGUAGE_KEY = "SelectedLanguage";  // Key for tracking localization language code

        public async Task SaveSessionAsync(string token, string role,
                                           int userId, string userName,
                                           string themeMode = "Light", string languageCode = "en")
        {
            await SecureStorage.SetAsync(TOKEN_KEY, token);
            Preferences.Set(ROLE_KEY, role);
            Preferences.Set(USERID_KEY, userId);
            Preferences.Set(USERNAME_KEY, userName);
            Preferences.Set(THEME_KEY, themeMode);
            Preferences.Set(LANGUAGE_KEY, languageCode);
        }

        public async Task<string?> GetTokenAsync() =>
            await SecureStorage.GetAsync(TOKEN_KEY);

        public string GetRole() => Preferences.Get(ROLE_KEY, string.Empty);
        public int GetUserId() => Preferences.Get(USERID_KEY, 0);
        public string GetUserName() => Preferences.Get(USERNAME_KEY, string.Empty);

        // Helper to retrieve the saved theme mode string ("Light" or "Dark")
        public string GetThemeMode() => Preferences.Get(THEME_KEY, "Light");

        // Helper to explicitly change just the theme mode at runtime
        public void SaveThemeMode(string themeMode) => Preferences.Set(THEME_KEY, themeMode);

        // Helper to retrieve the saved language culture code string (e.g., "en", "tl")
        public string GetLanguageCode() => Preferences.Get(LANGUAGE_KEY, "en");

        // Helper to explicitly change just the app language at runtime
        public void SaveLanguageCode(string languageCode) => Preferences.Set(LANGUAGE_KEY, languageCode);

        public bool IsLoggedIn() =>
            !string.IsNullOrEmpty(Preferences.Get(ROLE_KEY, string.Empty));

        public async Task ClearSessionAsync()
        {
            SecureStorage.Remove(TOKEN_KEY);
            Preferences.Remove(ROLE_KEY);
            Preferences.Remove(USERID_KEY);
            Preferences.Remove(USERNAME_KEY);
            Preferences.Remove(THEME_KEY);
            Preferences.Remove(LANGUAGE_KEY);
        }
    }
}