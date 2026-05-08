using WorkeaseMAUI.Cdw.Views;

namespace WorkeaseMAUI.Cdw
{
    public partial class MainPage : ContentPage
    {
        public MainPage()
        {
            InitializeComponent();

         
            MainContentArea.Content = new DashboardView();
        }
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
            
            await Task.WhenAll(
                MenuOverlay.FadeTo(0, 250, Easing.CubicIn),
                MenuPanel.TranslateTo(300, 0, 250, Easing.CubicIn)
            );

            MenuOverlay.IsVisible = false;
        }
        private void OnHomeClicked(object sender, EventArgs e)
        {
            MainContentArea.Content = new DashboardView();
        }

        private void OnAttendanceClicked(object sender, EventArgs e)
        {
            MainContentArea.Content = new AttendanceView();
        }

        private void OnHealthClicked(object sender, EventArgs e)
        {
           
            MainContentArea.Content = new HealthView(); 
        }

        private void OnFeeClicked(object sender, EventArgs e)
        {
            MainContentArea.Content = new FeeView();
        }

        private void OnReportsClicked(object sender, EventArgs e)
        {
            MainContentArea.Content = new ReportsView();
        }
        private void OnTermsClicked(object sender, EventArgs e)
        {
            MainContentArea.Content = new TermsAndConditionsView();
            OnCloseMenuClicked(sender, e);
        }
    }
}