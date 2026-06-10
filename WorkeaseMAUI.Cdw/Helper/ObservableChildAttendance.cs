using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using WorkeaseMAUI.Cdw.Dtos;

namespace WorkeaseMAUI.Cdw.Helper;

public class ObservableChildAttendance : INotifyPropertyChanged
{
    private bool _isPresent;
    private DateTime _attendanceDate;
    private bool _isSynced;
    private string _statusText = string.Empty; // Added backing field for localization string

    public ChildAttendanceStatusDto BaseDto { get; }

    public int ChildId => BaseDto.ChildId;
    public string ChildFullName => BaseDto.ChildFullName;

    public int AttendanceLocalId
    {
        get => BaseDto.AttendanceLocalId;
        set => BaseDto.AttendanceLocalId = value;
    }
    public int ServerAttendanceId
    {
        get => BaseDto.ServerAttendanceId;
        set => BaseDto.ServerAttendanceId = value;
    }
    public bool IsRecorded
    {
        get => BaseDto.IsRecorded;
        set => BaseDto.IsRecorded = value;
    }

    public bool IsPresent
    {
        get => _isPresent;
        set
        {
            if (_isPresent != value)
            {
                _isPresent = value;
                BaseDto.IsPresent = value;
                OnPropertyChanged();
            }
        }
    }

    public DateTime AttendanceDate
    {
        get => _attendanceDate;
        set
        {
            if (_attendanceDate != value)
            {
                _attendanceDate = value;
                BaseDto.AttendanceDate = value;
                OnPropertyChanged();
            }
        }
    }

    public bool IsSynced
    {
        get => _isSynced;
        set
        {
            if (_isSynced != value)
            {
                _isSynced = value;
                BaseDto.IsSynced = value;
                OnPropertyChanged();
            }
        }
    }

    // ADDED: UI bindable string property for localized display text ("Present" / "Absent")
    public string StatusText
    {
        get => _statusText;
        set
        {
            if (_statusText != value)
            {
                _statusText = value;
                OnPropertyChanged();
            }
        }
    }

    public ObservableChildAttendance(ChildAttendanceStatusDto dto)
    {
        BaseDto = dto;
        _isPresent = dto.IsPresent;
        _attendanceDate = dto.AttendanceDate;
        _isSynced = dto.IsSynced;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}