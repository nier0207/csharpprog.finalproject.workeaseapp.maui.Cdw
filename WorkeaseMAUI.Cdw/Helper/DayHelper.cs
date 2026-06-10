using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace WorkeaseMAUI.Cdw.Helper
{
    public class DayHelper : INotifyPropertyChanged
    {
        public string DayNumber { get; set; } = string.Empty;
        public int Row { get; set; }
        public int Column { get; set; }
        public bool IsToday { get; set; }

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set { _isSelected = value; OnPropertyChanged(); }
        }

        private Color _labelColor = Colors.Black;
        public Color LabelColor
        {
            get => _labelColor;
            set { _labelColor = value; OnPropertyChanged(); }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
