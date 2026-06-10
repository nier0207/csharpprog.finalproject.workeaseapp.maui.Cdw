using System;
using Microsoft.Maui.Controls;
using Workease.Services;

namespace WorkeaseMAUI.Cdw.Views
{
    public partial class TermsAndConditionsView : ContentView
    {
        public TermsAndConditionsView()
        {
            InitializeComponent();

            // Populate the localized or default fallback strings immediately upon initialization
            UpdateTermsStrings();
        }

        /// <summary>
        /// Pulls current translation strings dynamically from the LocalizationService.
        /// </summary>
        public void UpdateTermsStrings()
        {
            // 1. Header Text Bindings
            TermsTitleLabel.Text = LocalizationService.Instance.Translate("terms_title") ?? "Terms & Conditions";
            TermsLastUpdatedLabel.Text = LocalizationService.Instance.Translate("terms_last_updated") ?? "Last updated: May 2026";

            // 2. Section Sub-headers
            Sec1Header.Text = LocalizationService.Instance.Translate("terms_sec1_header") ?? "1. Acceptance of Terms";
            Sec2Header.Text = LocalizationService.Instance.Translate("terms_sec2_header") ?? "2. Privacy Policy";
            Sec3Header.Text = LocalizationService.Instance.Translate("terms_sec3_header") ?? "3. User Responsibilities";
            Sec4Header.Text = LocalizationService.Instance.Translate("terms_sec4_header") ?? "4. Limitation of Liability";

            // 3. Section Informational Body Descriptions
            Sec1Body.Text = LocalizationService.Instance.Translate("terms_sec1_body") ?? "By using Workease, you agree to comply with and be bound by these terms. Please review them carefully.";
            Sec2Body.Text = LocalizationService.Instance.Translate("terms_sec2_body") ?? "Your privacy is important to us. We collect data solely to improve your experience within the application, including attendance tracking and health records.";
            Sec3Body.Text = LocalizationService.Instance.Translate("terms_sec3_body") ?? "Users are responsible for maintaining the confidentiality of their account information and all activities that occur under their account.";
            Sec4Body.Text = LocalizationService.Instance.Translate("terms_sec4_body") ?? "Workease shall not be liable for any indirect, incidental, or consequential damages resulting from the use or inability to use the service.";

            // 4. Action Submission Button
            AcceptTermsButton.Text = LocalizationService.Instance.Translate("terms_btn_understand") ?? "I Understand";
        }

        /// <summary>
        /// Fires when the user accepts the terms. Safely clears the content area back to the home dashboard view.
        /// </summary>
        private void OnAcceptClicked(object sender, EventArgs e)
        {
            // Traverse up the visual element tree to find the running MainPage reference
            if (Application.Current?.MainPage is NavigationPage navPage && navPage.CurrentPage is MainPage mainPage)
            {
                mainPage.SwitchView(new DashboardView());
            }
            else if (Parent?.Parent?.Parent is MainPage functionalMainPage)
            {
                // Secondary visual parent lookup safety net fallback
                functionalMainPage.SwitchView(new DashboardView());
            }
        }
    }
}