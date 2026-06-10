using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace WorkeaseMAUI.Cdw.Helper
{
    public class MonthHelper : INotifyPropertyChanged
    {
        private bool _isSelected;
        private string _monthAbbreviation = string.Empty;
        private int _monthNumber;

        public string MonthAbbreviation
        {
            get => _monthAbbreviation;
            set => _monthAbbreviation = value;
        }

        public int MonthNumber
        {
            get => _monthNumber;
            set => _monthNumber = value;
        }

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged();
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
