using Microsoft.Maui.Controls;

namespace WorkeaseMAUI.Cdw
{
    public partial class LoginPage : ContentPage
    {
        public LoginPage()
        {
            InitializeComponent();
        }

        private async void OnLoginButtonClicked(object sender, EventArgs e)
        {
            // 1. Kuhanin ang text mula sa entries
            string email = EmailEntry.Text?.Trim();
            string password = PasswordEntry.Text;

            // 2. I-set ang iyong "Correct Credentials"
            string correctEmail = "123";
            string correctPassword = "123";

            // 3. Validation Logic
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                await DisplayAlert("Kulang sa Input", "Paki-fill up ang Email at Password.", "OK");
            }
            else if (email == correctEmail && password == correctPassword)
            {
                // TAMA ANG CREDENTIALS - Proceed to MainPage
                if (Application.Current != null)
                {
                    // Ginagamit natin ang NavigationPage para sa smooth transition
                    Application.Current.MainPage = new NavigationPage(new MainPage());
                }
            }
            else
            {
                // MALI ANG CREDENTIALS
                await DisplayAlert("Login Failed", "Mali ang iyong Email o Password. Subukan ulit.", "OK");

                // Optional: I-clear ang password field para malinis
                PasswordEntry.Text = string.Empty;
            }
        }
    }
}