using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using WorkeaseMAUI.Cdw.Helper;
using WorkeaseMAUI.Cdw.Services;
using WorkeaseMAUI.Cdw.Models;
using Workease.Services;
using WorkeaseMAUI.Cdw.Dtos;

namespace WorkeaseMAUI.Cdw.Views
{
    public partial class AttendanceView : ContentView, INotifyPropertyChanged
    {
        private int _currentYear = DateTime.Now.Year;
        private int _currentMonthIndex;
        private DayHelper? _lastSelectedDay;
        private IDispatcherTimer? _timer;
        private LocalDatabase? _database;

        public ObservableCollection<DayHelper> CurrentDays { get; set; } = new();
        public ObservableCollection<ObservableChildAttendance> ChildrenAttendance { get; set; } = new();

        #region Year Navigation Setup
        public string CurrentYearText => _currentYear.ToString();
        public bool CanGoToPrevYear => _currentYear > DateTime.Now.Year;
        public bool CanGoToNextYear => _currentYear < DateTime.Now.Year + 1;

        public ICommand PrevYearCommand { get; private set; } = null!;
        public ICommand NextYearCommand { get; private set; } = null!;
        #endregion

        public AttendanceView()
        {
            InitializeComponent();
            InitializeYearNavigation();

            BindingContext = this;
            _currentMonthIndex = DateTime.Now.Month - 1;

            UpdateAttendanceStrings();
            RenderMonth(_currentYear, _currentMonthIndex + 1);

            this.Loaded += OnAttendanceViewLoaded;
            this.Unloaded += OnAttendanceViewUnloaded;
        }

        public void UpdateAttendanceStrings()
        {
            if (AttendanceTitleLabel != null)
                AttendanceTitleLabel.Text = LocalizationService.Instance.Translate("attendance_header") ?? "Attendance Records ";

            if (SectionHeaderLabel != null)
                SectionHeaderLabel.Text = LocalizationService.Instance.Translate("mark_attendance") ?? "Mark Attendance";

            if (StatusHeaderLabel != null)
                StatusHeaderLabel.Text = LocalizationService.Instance.Translate("status_header") ?? "Status";

            if (DaySunLabel != null) DaySunLabel.Text = LocalizationService.Instance.Translate("day_sun") ?? "Sun";
            if (DayMonLabel != null) DayMonLabel.Text = LocalizationService.Instance.Translate("day_mon") ?? "Mon";
            if (DayTueLabel != null) DayTueLabel.Text = LocalizationService.Instance.Translate("day_tue") ?? "Tue";
            if (DayWedLabel != null) DayWedLabel.Text = LocalizationService.Instance.Translate("day_wed") ?? "Wed";
            if (DayThuLabel != null) DayThuLabel.Text = LocalizationService.Instance.Translate("day_thu") ?? "Thu";
            if (DayFriLabel != null) DayFriLabel.Text = LocalizationService.Instance.Translate("day_fri") ?? "Fri";
            if (DaySatLabel != null) DaySatLabel.Text = LocalizationService.Instance.Translate("day_sat") ?? "Sat";

            var localizedMonths = new List<string>
            {
                LocalizationService.Instance.Translate("month_jan") ?? "January",
                LocalizationService.Instance.Translate("month_feb") ?? "February",
                LocalizationService.Instance.Translate("month_mar") ?? "March",
                LocalizationService.Instance.Translate("month_apr") ?? "April",
                LocalizationService.Instance.Translate("month_may") ?? "May",
                LocalizationService.Instance.Translate("month_jun") ?? "June",
                LocalizationService.Instance.Translate("month_jul") ?? "July",
                LocalizationService.Instance.Translate("month_aug") ?? "August",
                LocalizationService.Instance.Translate("month_sep") ?? "September",
                LocalizationService.Instance.Translate("month_oct") ?? "October",
                LocalizationService.Instance.Translate("month_nov") ?? "November",
                LocalizationService.Instance.Translate("month_dec") ?? "December"
            };

            if (MonthPicker != null)
            {
                MonthPicker.SelectedIndexChanged -= OnMonthPickerChanged;
                MonthPicker.ItemsSource = localizedMonths;
                MonthPicker.SelectedIndex = _currentMonthIndex;
                MonthPicker.SelectedIndexChanged += OnMonthPickerChanged;
            }

            UpdateDateTime();
            UpdateChildrenCollectionText();
        }

        private void UpdateChildrenCollectionText()
        {
            if (ChildrenAttendance == null || !ChildrenAttendance.Any()) return;

            string presentWord = LocalizationService.Instance.Translate("status_present") ?? "Present";
            string absentWord = LocalizationService.Instance.Translate("status_absent") ?? "Absent";

            foreach (var child in ChildrenAttendance)
            {
                child.StatusText = child.IsPresent ? presentWord : absentWord;
            }

            var tempSource = AttendanceCollectionView.ItemsSource;
            AttendanceCollectionView.ItemsSource = null;
            AttendanceCollectionView.ItemsSource = tempSource;
        }

        private async void OnAttendanceViewLoaded(object? sender, EventArgs e)
        {
            var services = Handler?.MauiContext?.Services ?? App.Services;
            if (services != null)
            {
                _database = services.GetService<LocalDatabase>();
            }

            if (_database != null)
            {
                await _database.DebugCheckAllTableCountsAsync();
            }

            await LoadAttendanceForSelectedDateOrTodayAsync();
            SetupTimer();
        }

        private void InitializeYearNavigation()
        {
            PrevYearCommand = new Command(() =>
            {
                if (_currentYear > DateTime.Now.Year)
                {
                    _currentYear--;
                    NotifyYearPropertiesChanged();
                    RenderMonth(_currentYear, _currentMonthIndex + 1);
                    _ = LoadAttendanceForSelectedDateOrTodayAsync();
                }
            });

            NextYearCommand = new Command(() =>
            {
                if (_currentYear < DateTime.Now.Year + 1)
                {
                    _currentYear++;
                    NotifyYearPropertiesChanged();
                    RenderMonth(_currentYear, _currentMonthIndex + 1);
                    _ = LoadAttendanceForSelectedDateOrTodayAsync();
                }
            });
        }

        private void NotifyYearPropertiesChanged()
        {
            OnPropertyChanged(nameof(CurrentYearText));
            OnPropertyChanged(nameof(CanGoToPrevYear));
            OnPropertyChanged(nameof(CanGoToNextYear));
        }

        private async Task LoadAttendanceForSelectedDateOrTodayAsync()
        {
            int activeDay;
            if (_lastSelectedDay != null && int.TryParse(_lastSelectedDay.DayNumber, out int d))
            {
                activeDay = d;
            }
            else
            {
                activeDay = DateTime.Today.Day;
                var match = CurrentDays.FirstOrDefault(x => x.DayNumber == activeDay.ToString());
                if (match != null) _lastSelectedDay = match;
            }

            await LoadAttendanceForDateAsync(activeDay, _currentMonthIndex + 1, _currentYear);
        }

        // ── TARGETED AUTOMATIC DATABASE GENERATION ENGINE ────────────────
        private async Task LoadAttendanceForDateAsync(int day, int month, int year)
        {
            DateTime targetDate;
            try
            {
                targetDate = new DateTime(year, month, day);
                // Skip weekend logic as before
                if (targetDate.DayOfWeek == DayOfWeek.Saturday || targetDate.DayOfWeek == DayOfWeek.Sunday)
                {
                    MainThread.BeginInvokeOnMainThread(() => ChildrenAttendance.Clear());
                    return;
                }
            }
            catch
            {
                MainThread.BeginInvokeOnMainThread(() => ChildrenAttendance.Clear());
                return;
            }

            if (_database == null) return;

            // ✅ NEW: Strict check - only enable auto-generation if target is strictly today
            bool isToday = targetDate.Date == DateTime.Today;

            try
            {
                var children = await _database.GetChildrenAsync() ?? new List<LocalChild>();
                var existingRecords = await _database.GetChildrenAttendanceStatusAsync(day, month, year) ?? new List<ChildAttendanceStatusDto>();

                string presentWord = LocalizationService.Instance.Translate("status_present") ?? "Present";
                string absentWord = LocalizationService.Instance.Translate("status_absent") ?? "Absent";

                var updatedRecordsList = new List<ObservableChildAttendance>();

                foreach (var child in children)
                {
                    var match = existingRecords.FirstOrDefault(r => r.ChildId == child.ChildId);

                    if (match != null && match.IsRecorded)
                    {
                        var observableRecord = new ObservableChildAttendance(match)
                        {
                            StatusText = match.IsPresent ? presentWord : absentWord
                        };
                        updatedRecordsList.Add(observableRecord);
                    }
                    // ✅ ONLY AUTO-GENERATE IF IT IS TODAY AND RECORD DOES NOT EXIST
                    else if (isToday)
                    {
                        var autoRecord = new LocalAttendanceRecord
                        {
                            ChildId = child.ChildId,
                            IsPresent = false,
                            AttendanceDate = new DateTime(year, month, day, 8, 0, 0),
                            IsSynced = false
                        };

                        int newLocalId = await _database.AddAttendanceAsync(autoRecord);

                        var fallbackDto = new ChildAttendanceStatusDto
                        {
                            ChildId = child.ChildId,
                            ChildFullName = child.ChildFullName,
                            IsPresent = false,
                            AttendanceDate = autoRecord.AttendanceDate,
                            AttendanceLocalId = newLocalId,
                            IsRecorded = true,
                            ServerAttendanceId = 0
                        };

                        var observableRecord = new ObservableChildAttendance(fallbackDto)
                        {
                            StatusText = absentWord
                        };
                        updatedRecordsList.Add(observableRecord);
                    }
                    else
                    {
                        // We are viewing a past/future date and no record exists
                        // We show an "Empty" state or nothing for this child
                        var emptyDto = new ChildAttendanceStatusDto
                        {
                            ChildId = child.ChildId,
                            ChildFullName = child.ChildFullName,
                            IsPresent = false,
                            IsRecorded = false, // Not recorded
                            
                        };
                        updatedRecordsList.Add(new ObservableChildAttendance(emptyDto) { StatusText = LocalizationService.Instance.Translate("status_absent") ?? "Absent" } );
                    }
                }

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    ChildrenAttendance.Clear();
                    foreach (var record in updatedRecordsList)
                    {
                        ChildrenAttendance.Add(record);
                    }
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error auto-populating baseline dataset models: {ex.Message}");
            }
        }

        #region Real-Time Clock Logic
        private void SetupTimer()
        {
            if (_timer != null) return;

            _timer = Dispatcher.CreateTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += (s, e) => UpdateDateTime();
            _timer.Start();

            UpdateDateTime();
        }

        private void UpdateDateTime()
        {
            string monthKey = $"month_{DateTime.Now:MMM}".ToLower();
            string currentMonthTranslation = LocalizationService.Instance.Translate(monthKey);

            if (string.IsNullOrEmpty(currentMonthTranslation) || currentMonthTranslation.StartsWith("["))
            {
                currentMonthTranslation = DateTime.Now.ToString("MMMM");
            }

            if (CurrentDateLabel != null)
                CurrentDateLabel.Text = $"{currentMonthTranslation} {DateTime.Now:dd, yyyy}";

            if (CurrentTimeLabel != null)
                CurrentTimeLabel.Text = DateTime.Now.ToString("hh:mm:ss tt");
        }
        #endregion

        #region Calendar Matrix Rendering Logic
        private void RenderMonth(int year, int month)
        {
            _lastSelectedDay = null;
            CurrentDays.Clear();

            DateTime firstDay = new DateTime(year, month, 1);
            int daysInMonth = DateTime.DaysInMonth(year, month);
            int currentColumn = (int)firstDay.DayOfWeek;
            int currentRow = 0;

            for (int day = 1; day <= daysInMonth; day++)
            {
                DateTime dateValue = new DateTime(year, month, day);
                bool isToday = dateValue.Date == DateTime.Today;
                bool isSunday = currentColumn == 0;
                bool isSaturday = currentColumn == 6;
                bool isWeekend = isSunday || isSaturday;

                var dayItem = new DayHelper
                {
                    DayNumber = day.ToString(),
                    Row = currentRow,
                    Column = currentColumn,
                    IsToday = isToday,
                    IsSelected = isToday && !isWeekend,
                    LabelColor = isToday ? Colors.White
                                 : (isSunday || isSaturday) ? Color.FromArgb("#FF6699")
                                 : Colors.Black
                };

                if (isToday && !isWeekend)
                {
                    _lastSelectedDay = dayItem;
                }

                CurrentDays.Add(dayItem);

                currentColumn++;
                if (currentColumn > 6) { currentColumn = 0; currentRow++; }
            }

            if (_lastSelectedDay == null && CurrentDays.Any())
            {
                var firstWorkDay = CurrentDays.FirstOrDefault(d => d.Column != 0 && d.Column != 6);
                if (firstWorkDay != null)
                {
                    firstWorkDay.IsSelected = true;
                    firstWorkDay.LabelColor = Colors.White;
                    _lastSelectedDay = firstWorkDay;
                }
            }
        }

        private void OnDayTapped(object sender, TappedEventArgs e)
        {
            var layout = (BindableObject)sender;
            var clickedDay = (DayHelper)layout.BindingContext;

            if (clickedDay == null || string.IsNullOrEmpty(clickedDay.DayNumber)) return;

            if (clickedDay.Column == 0 || clickedDay.Column == 6)
            {
                if (_lastSelectedDay != null)
                {
                    _lastSelectedDay.IsSelected = false;
                    _lastSelectedDay.LabelColor = _lastSelectedDay.IsToday ? Colors.White
                        : (_lastSelectedDay.Column == 0 || _lastSelectedDay.Column == 6 ? Color.FromArgb("#FF6699") : Colors.Black);
                }

                clickedDay.IsSelected = true;
                clickedDay.LabelColor = Colors.White;
                _lastSelectedDay = clickedDay;

                ChildrenAttendance.Clear();
                return;
            }

            if (_lastSelectedDay != null)
            {
                _lastSelectedDay.IsSelected = false;
                _lastSelectedDay.LabelColor = _lastSelectedDay.IsToday ? Colors.White
                    : (_lastSelectedDay.Column == 0 || _lastSelectedDay.Column == 6 ? Color.FromArgb("#FF6699") : Colors.Black);
            }

            clickedDay.IsSelected = true;
            clickedDay.LabelColor = Colors.White;
            _lastSelectedDay = clickedDay;

            if (int.TryParse(clickedDay.DayNumber, out int dayInt))
            {
                _ = LoadAttendanceForDateAsync(dayInt, _currentMonthIndex + 1, _currentYear);
            }
        }
        #endregion

        #region Navigation Drop Events
        private void OnMonthPickerChanged(object sender, EventArgs e)
        {
            int index = MonthPicker.SelectedIndex;
            if (index < 0) return;

            _currentMonthIndex = index;
            RenderMonth(_currentYear, _currentMonthIndex + 1);
            _ = LoadAttendanceForSelectedDateOrTodayAsync();
        }

        private async void OnStatusTapped(object sender, TappedEventArgs e)
        {
            if (_database == null) return;

            var layout = (BindableObject)sender;
            var tappedChild = (ObservableChildAttendance)layout.BindingContext;

            if (tappedChild == null) return;

            int activeDay = (_lastSelectedDay != null && int.TryParse(_lastSelectedDay.DayNumber, out int d)) ? d : DateTime.Today.Day;
            int activeMonth = _currentMonthIndex + 1;
            int activeYear = _currentYear;

            DateTime targetAttendanceDate = new DateTime(activeYear, activeMonth, activeDay, DateTime.Now.Hour, DateTime.Now.Minute, DateTime.Now.Second);
            if (targetAttendanceDate.DayOfWeek == DayOfWeek.Saturday || targetAttendanceDate.DayOfWeek == DayOfWeek.Sunday)
            {
                return;
            }

            tappedChild.IsPresent = !tappedChild.IsPresent;
            tappedChild.AttendanceDate = targetAttendanceDate;

            string presentWord = LocalizationService.Instance.Translate("status_present") ?? "Present";
            string absentWord = LocalizationService.Instance.Translate("status_absent") ?? "Absent";
            tappedChild.StatusText = tappedChild.IsPresent ? presentWord : absentWord;

            tappedChild.IsSynced = false;

            try
            {
                var record = new LocalAttendanceRecord
                {
                    ChildId = tappedChild.ChildId,
                    IsPresent = tappedChild.IsPresent,
                    AttendanceDate = targetAttendanceDate,
                    IsSynced = false
                };

                if (tappedChild.IsRecorded && tappedChild.AttendanceLocalId > 0)
                {
                    record.LocalId = tappedChild.AttendanceLocalId;
                    record.ServerAttendanceId = tappedChild.ServerAttendanceId > 0 ? tappedChild.ServerAttendanceId : null;
                    await _database.UpdateAttendanceAsync(record);
                }
                else
                {
                    int newLocalId = await _database.AddAttendanceAsync(record);
                    tappedChild.AttendanceLocalId = newLocalId;
                    tappedChild.IsRecorded = true;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error updating structural attendance statuses: {ex.Message}");
            }
        }
        #endregion

        #region Property Notification Engine
        public new event PropertyChangedEventHandler? PropertyChanged;
        protected new void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        #endregion

        private void OnAttendanceViewUnloaded(object? sender, EventArgs e)
        {
            if (_timer != null)
            {
                _timer.Stop();
                _timer = null;
            }
            this.Loaded -= OnAttendanceViewLoaded;
            this.Unloaded -= OnAttendanceViewUnloaded;
        }
    }
}