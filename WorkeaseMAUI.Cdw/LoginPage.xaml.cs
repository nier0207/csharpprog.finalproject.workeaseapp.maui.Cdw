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
            
            string email = EmailEntry.Text?.Trim();
            string password = PasswordEntry.Text;

            
            string correctEmail = "123";
            string correctPassword = "123";

           
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                await DisplayAlert("Input Required", "Paki-fill up ang Email at Password.", "OK");
                return;
            }

            if (email == correctEmail && password == correctPassword)
            {
                // SUCCESS - Go to MainPage
                if (Application.Current != null)
                {
                    // Ginagamit ang NavigationPage para sa transition
                    Application.Current.MainPage = new NavigationPage(new MainPage());
                }
            }
            else
            {
                // FAILED
                await DisplayAlert("Login Failed", "Mali ang Email o Password.", "OK");
                PasswordEntry.Text = string.Empty; // Clear password field
            }
        }
    }
}