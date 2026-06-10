using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Maui.Storage;

namespace Workease.Services
{
    public class LocalizationService
    {
        private static LocalizationService? _instance;
        public static LocalizationService Instance => _instance ??= new LocalizationService();

        private Dictionary<string, Dictionary<string, string>> _translations = null!;
        private string _currentLanguage = "en";

        public string CurrentLanguage => _currentLanguage;
        public string CurrentLanguageDisplay => AvailableLanguages.FirstOrDefault(l => l.Code == _currentLanguage)?.Name ?? "English";
        public event EventHandler? LanguageChanged;

        public List<LanguageOption> AvailableLanguages => new List<LanguageOption>
        {
            new LanguageOption { Code = "en", Name = "English" },
            new LanguageOption { Code = "tl", Name = "Tagalog" }
        };

        protected LocalizationService()
        {
            InitializeTranslations();
            var savedLanguage = Preferences.Get("app_language", "en");
            SetLanguage(savedLanguage);
        }

        public string Translate(string key)
        {
            if (_translations.ContainsKey(_currentLanguage) && _translations[_currentLanguage].ContainsKey(key))
            {
                return _translations[_currentLanguage][key];
            }

            if (_translations["en"].ContainsKey(key))
            {
                return _translations["en"][key];
            }

            return $"[{key}]";
        }

        public void SetLanguage(string languageCode)
        {
            if (_currentLanguage == languageCode) return;

            _currentLanguage = languageCode;
            Preferences.Set("app_language", languageCode);

            LanguageChanged?.Invoke(this, EventArgs.Empty);
        }

        private void InitializeTranslations()
        {
            _translations = new Dictionary<string, Dictionary<string, string>>
            {
                ["en"] = new Dictionary<string, string>
                {
                    // MainPage Navigation Bar
                    ["dashboard"] = "Dashboard",
                    ["attendance"] = "Attendance",
                    ["health_records"] = "Health",
                    ["attendance_marked"] = "Attendance marked as {0} for {1} at {2}",
                    ["fees"] = "Fees",
                    ["reports"] = "Reports",
                    ["settings_header"] = "SETTINGS",
                    ["menu_translate"] = "Translate",
                    ["menu_notifications"] = "Notifications",
                    ["menu_theme"] = "Theme",
                    ["menu_terms"] = "Terms & Conditions",
                    ["menu_logout"] = "Logout",

                    // Logout Confirmation Popups
                    ["logout_title"] = "Confirm Logout",
                    ["logout_message"] = "Are you sure you want to log out of your account?",
                    ["generic_yes"] = "Yes, Logout",
                    ["generic_no"] = "Cancel",

                    // DashboardView
                    ["welcome_back"] = "Welcome Back",
                    ["primary_assignment"] = "Primary Assignment",
                    ["community_metrics"] = "Community Metrics",
                    ["total_children"] = "Total Children",
                    ["male_header"] = "Male",
                    ["female_header"] = "Female",
                    ["total_accumulated_fees"] = "Total Accumulated Fees",
                    ["unsynced_title"] = "Unsynced Offline Changes",
                    ["unsynced_desc"] = "Tap here to synchronize updates with backend.",
                    ["unsynced_desc_count"] = "Tap here to synchronize {0} offline updates.",

                    // FIXED INJECTION: New Sync States (English Layout Strings)
                    ["sync_center_title"] = "Sync Center",
                    ["sync_checking_desc"] = "🔄 Checking sync status & records...",
                    ["sync_success_desc"] = "✅ Database is fully synchronized.",
                    ["system_update_title"] = "System Update",

                    // AttendanceView View Headers
                    ["attendance_header"] = "Attendance Records",
                    ["mark_attendance"] = "Mark Attendance",
                    ["status_header"] = "Status",

                    // AttendanceView Calendar Weekdays
                    ["day_sun"] = "Sun",
                    ["day_mon"] = "Mon",
                    ["day_tue"] = "Tue",
                    ["day_wed"] = "Wed",
                    ["day_thu"] = "Thu",
                    ["day_fri"] = "Fri",
                    ["day_sat"] = "Sat",

                    // AttendanceView Month Selection Picker
                    ["month_jan"] = "January",
                    ["month_feb"] = "February",
                    ["month_mar"] = "March",
                    ["month_apr"] = "April",
                    ["month_may"] = "May",
                    ["month_jun"] = "June",
                    ["month_jul"] = "July",
                    ["month_aug"] = "August",
                    ["month_sep"] = "September",
                    ["month_oct"] = "October",
                    ["month_nov"] = "November",
                    ["month_dec"] = "December",

                    // Attendance Child Dynamic Row Status
                    ["status_present"] = "Present",
                    ["status_absent"] = "Absent",

                    // HealthRecordsView
                    ["search_child_placeholder"] = "Search Child name...",
                    ["health_record_title"] = "Health Record ",
                    ["months_header"] = "Months",
                    ["health_metrics_title"] = "Health Metrics",
                    ["height_label"] = "Height",
                    ["weight_label"] = "Weight",
                    ["bmi_status_label"] = "BMI Status",

                    // AddHealthRecordsView
                    ["add_health_search_placeholder"] = "Search Child name...",
                    ["add_health_select_child"] = "Select a Child",
                    ["add_health_recording_for"] = "Recording Metrics For:",
                    ["add_health_tap_child_hint"] = "[Tap a child above]",
                    ["add_health_height_label"] = "Height (cm)",
                    ["add_health_weight_label"] = "Weight (kg)",
                    ["add_health_date_label"] = "Record Date",
                    ["add_health_notes_label"] = "Health Notes / Remarks",
                    ["add_health_notes_placeholder"] = "Add notes about child development...",
                    ["add_health_btn_create"] = "Create Health Record",
                    ["add_health_btn_cancel"] = "Cancel",
                    ["add_health_err_title"] = "Validation Error",
                    ["add_health_err_select_child"] = "Please select a child from the list first.",
                    ["add_health_err_height"] = "Please enter a valid height measurement greater than 0.",
                    ["add_health_err_weight"] = "Please enter a valid weight measurement greater than 0.",
                    ["add_health_success_title"] = "Success",
                    ["add_health_success_msg"] = "Health metrics record created successfully for {0}!",

                    ["gender_male"] = "Male",
                    ["gender_female"] = "Female",

                    // UpdateHealthRecordsView
                    ["update_health_title"] = "Update Health Record",
                    ["update_health_metrics_for"] = "Updating Metrics For:",
                    ["update_btn_save"] = "Update Details",
                    ["update_success_msg"] = "Health record details updated smoothly!",

                    // FeeView UI Layout Elements
                    ["fee_record_title"] = "Fee Record",
                    ["total_children_label"] = "Total Children",
                    ["total_paid_label"] = "Total Paid",
                    ["total_unpaid_label"] = "Total Unpaid",
                    ["total_overdue_label"] = "Total Overdue",

                    // Row Layout Data Items
                    ["fee_gender_prefix"] = "Sex: ",
                    ["fee_tap_to_pay"] = "tap to pay",
                    ["fee_receipt_no"] = "OR NO.",

                    // Footer Layout Labels
                    ["overall_paid_label"] = "Paid",
                    ["overall_overdue_label"] = "Overdue",
                    ["overall_remaining_label"] = "Balance",

                    // Alert Popups / Prompt Dialogs
                    ["already_paid_title"] = "Already Paid",
                    ["already_paid_msg"] = "is already paid.",
                    ["no_record_title"] = "No Fee Record",
                    ["no_record_msg"] = "No fee record found for this month.",
                    ["confirm_title"] = "Confirm Payment",
                    ["confirm_msg"] = "Mark fee as PAID for",
                    ["yes_button"] = "Yes, Mark Paid",
                    ["cancel_button"] = "Cancel",
                    ["error_title"] = "Error",
                    ["record_not_found_msg"] = "Fee record not found in local database.",
                    ["ok_button"] = "OK",

                    ["gender_label"] = "Gender",
                    ["status_paid"] = "Paid",
                    ["status_overdue"] = "Overdue",
                    ["status_unpaid"] = "Unpaid",
                    ["tap_to_pay_label"] = "tap to pay",

                    // ReportsView Target Context Elements
                    ["reports_title"] = "Reports",
                    ["monthly_overview_title"] = "Monthly Overview",
                    ["attendance_label"] = "Attendance",
                    ["collection_label"] = "Collection",
                    ["health_insights_title"] = "Health Insights",
                    ["generate_report_button"] = "Generate Monthly Report (PDF)",
                    ["present_today_label"] = "Present Today",
                    ["normal_weight_label"] = "Normal Weight Children",
                    ["underweight_label"] = "Underweight (Follow-up)",
                    ["overweight_label"] = "Overweight (Monitor)",
                    ["no_data_label"] = "Not Weighed",

                    // TermsAndConditionsView (English Layout Strings)
                    ["terms_title"] = "Terms & Conditions",
                    ["terms_last_updated"] = "Last updated: May 2026",
                    ["terms_sec1_header"] = "1. Acceptance of Terms",
                    ["terms_sec1_body"] = "By using Workease, you agree to comply with and be bound by these terms. Please review them carefully.",
                    ["terms_sec2_header"] = "2. Privacy Policy",
                    ["terms_sec2_body"] = "Your privacy is important to us. We collect data solely to improve your experience within the application, including attendance tracking and health records.",
                    ["terms_sec3_header"] = "3. User Responsibilities",
                    ["terms_sec3_body"] = "Users are responsible for maintaining the confidentiality of their account information and all activities that occur under their account.",
                    ["terms_sec4_header"] = "4. Limitation of Liability",
                    ["terms_sec4_body"] = "Workease shall not be liable for any indirect, incidental, or consequential damages resulting from the use or inability to use the service.",
                    ["terms_btn_understand"] = "I Understand"
                },
                ["tl"] = new Dictionary<string, string>
                {
                    // MainPage Navigation Bar
                    ["dashboard"] = "Dashboard",
                    ["attendance"] = "Pagdalo",
                    ["health_records"] = "Kalusugan",
                    ["attendance_marked"] = "Na-markahan ang pagdalo bilang {0} para sa {1} sa {2}",
                    ["fees"] = "Bayarin",
                    ["reports"] = "Ulat",
                    ["settings_header"] = "MGA SETTING",
                    ["menu_translate"] = "Piliin ang Wika",
                    ["menu_notifications"] = "Mga Abiso",
                    ["menu_theme"] = "Tema",
                    ["menu_terms"] = "Mga Tuntunin at Kundisyon",
                    ["menu_logout"] = "Mag-logout",

                    // Logout Confirmation Popups
                    ["logout_title"] = "Kumpirmahin ang Pag-logout",
                    ["logout_message"] = "Sigurado ka bang nais mong mag-logout sa iyong account?",
                    ["generic_yes"] = "Oo, Mag-logout",
                    ["generic_no"] = "Kanselahin",

                    // DashboardView
                    ["welcome_back"] = "Maligayang Pagbabalik",
                    ["primary_assignment"] = "Pangunahing Takdang-Gawain",
                    ["community_metrics"] = "Mga Sukat ng Komunidad",
                    ["total_children"] = "Kabuuan ng mga Bata",
                    ["male_header"] = "Lalaki",
                    ["female_header"] = "Babae",
                    ["total_accumulated_fees"] = "Kabuuan ng Naipong Bayarin",
                    ["unsynced_title"] = "Hindi Naka-sync na mga Pagbabago",
                    ["unsynced_desc"] = "Pindutin dito upang i-sync ang mga update sa backend.",
                    ["unsynced_desc_count"] = "Pindutin dito upang i-sync ang {0} na hindi naka-sync na mga update.",

                    // FIXED INJECTION: New Sync States (Filipino Layout Strings)
                    ["sync_center_title"] = "Sync Center",
                    ["sync_checking_desc"] = "🔄 Sinusuri ang katayuan ng pagkakaugnay...",
                    ["sync_success_desc"] = "✅ Ganap na naka-synchronize ang database.",
                    ["system_update_title"] = "Update ng Sistema",

                    // AttendanceView View Headers
                    ["attendance_header"] = "Mga Talaan ng Pagdalo",
                    ["mark_attendance"] = "Talaan ng Pagdalo",
                    ["status_header"] = "Katayuan",

                    // AttendanceView Calendar Weekdays
                    ["day_sun"] = "Lin",
                    ["day_mon"] = "Lun",
                    ["day_tue"] = "Mar",
                    ["day_wed"] = "Miy",
                    ["day_thu"] = "Huw",
                    ["day_fri"] = "Biy",
                    ["day_sat"] = "Sab",

                    // AttendanceView Month Selection Picker
                    ["month_jan"] = "Enero",
                    ["month_feb"] = "Pebrero",
                    ["month_mar"] = "Marso",
                    ["month_apr"] = "Abril",
                    ["month_may"] = "Mayo",
                    ["month_jun"] = "Hunyo",
                    ["month_jul"] = "Hulyo",
                    ["month_aug"] = "Agosto",
                    ["month_sep"] = "Setyembre",
                    ["month_oct"] = "Oktubre",
                    ["month_nov"] = "Nobyembre",
                    ["month_dec"] = "Disyembre",

                    // Attendance Child Dynamic Row Status
                    ["status_present"] = "Nandito",
                    ["status_absent"] = "Liban",

                    // HealthRecordsView
                    ["search_child_placeholder"] = "Maghanap ng pangalan ng bata...",
                    ["health_record_title"] = "Talaan ng Kalusugan ",
                    ["months_header"] = "Mga Buwan",
                    ["health_metrics_title"] = "Sukat ng Kalusugan",
                    ["height_label"] = "Taas",
                    ["weight_label"] = "Timbang",
                    ["bmi_status_label"] = "Katayuan ng BMI",

                    // AddHealthRecordsView
                    ["add_health_search_placeholder"] = "Maghanap ng pangalan ng bata...",
                    ["add_health_select_child"] = "Pumili ng Bata",
                    ["add_health_recording_for"] = "Tinatala ang Sukat Para kay:",
                    ["add_health_tap_child_hint"] = "[Pindutin ang bata sa itaas]",
                    ["add_health_height_label"] = "Taas (cm)",
                    ["add_health_weight_label"] = "Timbang (kg)",
                    ["add_health_date_label"] = "Petsa ng Pagtala",
                    ["add_health_notes_label"] = "Mga Tala / Pahayag ukol sa Kalusugan",
                    ["add_health_notes_placeholder"] = "Magdagdag ng tala ukol sa paglaki ng bata...",
                    ["add_health_btn_create"] = "Ipasok ang Talaan",
                    ["add_health_btn_cancel"] = "Kanselahin",
                    ["add_health_err_title"] = "Maling Input",
                    ["add_health_err_select_child"] = "Mangyaring pumili muna ng bata sa listahan.",
                    ["add_health_err_height"] = "Mangyaring maglagay ng tamang taas na higit sa 0.",
                    ["add_health_err_weight"] = "Mangyaring maglagay ng tamang timbang na higit sa 0.",
                    ["add_health_success_title"] = "Tagumpay",
                    ["add_health_success_msg"] = "Matagumpay na nailikha ang talaan ng kalusugan para kay {0}!",

                    ["gender_male"] = "Lalaki",
                    ["gender_female"] = "Babae",

                    // UpdateHealthRecordsView
                    ["update_health_title"] = "I-update ang Talaan ng Kalusugan",
                    ["update_health_metrics_for"] = "Ina-update ang Sukat Para kay:",
                    ["update_btn_save"] = "I-update ang Detalye",
                    ["update_success_msg"] = "Maayos na nai-update ang mga detalye ng talaang pangkalusugan!",

                    // FeeView UI Layout Elements
                    ["fee_record_title"] = "Talaan ng Bayad",
                    ["total_children_label"] = "Kabuuan ng Bata",
                    ["total_paid_label"] = "Nabayaran Na",
                    ["total_unpaid_label"] = "Hindi pa Bayad",
                    ["total_overdue_label"] = "Kulang/Overdue",

                    // Row Layout Data Items
                    ["fee_gender_prefix"] = "Kasarian: ",
                    ["fee_tap_to_pay"] = "pindutin para magbayad",
                    ["fee_receipt_no"] = "OR BLG.",

                    // Footer Layout Labels
                    ["overall_paid_label"] = "Nabayaran",
                    ["overall_overdue_label"] = "Overdue",
                    ["overall_remaining_label"] = "Balanse",

                    // Alert Popups / Prompt Dialogs
                    ["already_paid_title"] = "Bayad Na",
                    ["already_paid_msg"] = "ay tapos na sa buwang ito.",
                    ["no_record_title"] = "Walang Talaan",
                    ["no_record_msg"] = "Walang natagpuang talaan ng bayad para sa buwang ito.",
                    ["confirm_title"] = "Kumpirmahin ang Pagbabayad",
                    ["confirm_msg"] = "Ilista ba ang bayarin bilang BAYAD NA para kay",
                    ["yes_button"] = "Oo, Ilista na Bayad",
                    ["cancel_button"] = "Kanselahin",
                    ["error_title"] = "Mali",
                    ["record_not_found_msg"] = "Hindi mahanap ang talaan ng bayad sa lokal na database.",
                    ["ok_button"] = "OK",

                    ["gender_label"] = "Kasarian",
                    ["status_paid"] = "Bayad Na",
                    ["status_overdue"] = "Overdue",
                    ["status_unpaid"] = "Hindi Bayad",
                    ["tap_to_pay_label"] = "pindutin para magbayad",

                    // ReportsView Target Context Elements
                    ["reports_title"] = "Mga Ulat",
                    ["monthly_overview_title"] = "Pangkalahatang-ideya ng Buwan",
                    ["attendance_label"] = "Pagdalo",
                    ["collection_label"] = "Koleksyon",
                    ["health_insights_title"] = "Mga Insight sa Kalusugan",
                    ["generate_report_button"] = "Gumawa ng Buwanang Ulat (PDF)",
                    ["present_today_label"] = "Nandito Ngayong Araw",
                    ["normal_weight_label"] = "Mga Batang May Wastong Timbang",
                    ["underweight_label"] = "Kulang sa Timbang (Sundan)",
                    ["overweight_label"] = "Sobrang Timbang (Bantayan)",
                    ["no_data_label"] = "Hindi Pa Natimbang",

                    // TermsAndConditionsView (Filipino Layout Strings)
                    ["terms_title"] = "Mga Tuntunin at Kundisyon",
                    ["terms_last_updated"] = "Huling na-update: Mayo 2026",
                    ["terms_sec1_header"] = "1. Pagtanggap sa mga Tuntunin",
                    ["terms_sec1_body"] = "Sa paggamit ng Workease, sumasang-ayon ka na sumunod at masailalim sa mga tuntuning ito. Paki-suri nang mabuti.",
                    ["terms_sec2_header"] = "2. Patakaran sa Privacy",
                    ["terms_sec2_body"] = "Mahalaga sa amin ang iyong privacy. Nangongolekta kami ng data para lamang mapabuti ang iyong karanasan sa loob ng application, kabilang ang pagsubaybay sa attendance at mga talaan ng kalusugan.",
                    ["terms_sec3_header"] = "3. Mga Responsibilidad ng User",
                    ["terms_sec3_body"] = "Ang mga user ay may pananagutan sa pagpapanatili ng pagiging kumpidensyal ng impormasyon ng kanilang account at lahat ng aktibidad na nagaganap sa ilalim nito.",
                    ["terms_sec4_header"] = "4. Limitasyon ng Pananagutan",
                    ["terms_sec4_body"] = "Ang Workease ay hindi mananagot para sa anumang hindi direkta, hindi sinasadya, o kasunod na mga pinsala na nagreresulta mula sa paggamit o kawalan ng kakayahang gamitin ang serbisyo.",
                    ["terms_btn_understand"] = "Naiintindihan Ko"
                }
            };
        }
    }

    public class LanguageOption
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }
}