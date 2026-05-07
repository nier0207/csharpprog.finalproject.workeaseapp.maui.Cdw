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
    }
}