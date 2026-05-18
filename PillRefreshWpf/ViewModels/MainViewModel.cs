using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using DoenaSoft.PillRefresh;
using PillRefreshWpf.Commands;
using PillRefreshWpf.Services;

namespace PillRefreshWpf.ViewModels;

/// <summary>
/// Main ViewModel for the Pill Refresh wizard application.
/// </summary>
public class MainViewModel : ViewModelBase
{
    private readonly WpfInteraction _interaction;
    private readonly PillCalculator _calculator;

    private int _currentStep;
    private string _pillCount = string.Empty;
    private string _dosageCount = string.Empty;
    private string _reminderDays = string.Empty;
    private string _eventName = string.Empty;
    private string _countryCode = "de";
    private string _administrativeDivision = "RheinlandPfalz";
    private string _statusMessage = string.Empty;
    private string _calculationResult = string.Empty;
    private bool _isCalculationComplete;

    public MainViewModel()
    {
        _interaction = new WpfInteraction();
        _calculator = new PillCalculator(_interaction);

        NextCommand = new RelayCommand(ExecuteNext, CanExecuteNext);
        PreviousCommand = new RelayCommand(ExecutePrevious, CanExecutePrevious);
        CalculateCommand = new RelayCommand(ExecuteCalculate, CanExecuteCalculate);
        ResetCommand = new RelayCommand(ExecuteReset);
        OpenFileCommand = new RelayCommand(ExecuteOpenFile, CanExecuteOpenFile);

        CurrentStep = 1;
        UpdateStatusMessage();
    }

    #region Properties

    public int CurrentStep
    {
        get => _currentStep;
        set
        {
            if (SetProperty(ref _currentStep, value))
            {
                UpdateStatusMessage();
                OnPropertyChanged(nameof(IsStep1));
                OnPropertyChanged(nameof(IsStep2));
                OnPropertyChanged(nameof(IsStep3));
                OnPropertyChanged(nameof(IsStep4));
                OnPropertyChanged(nameof(IsStep5));
                (NextCommand as RelayCommand)?.RaiseCanExecuteChanged();
                (PreviousCommand as RelayCommand)?.RaiseCanExecuteChanged();
                (CalculateCommand as RelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public bool IsStep1 => CurrentStep == 1;
    public bool IsStep2 => CurrentStep == 2;
    public bool IsStep3 => CurrentStep == 3;
    public bool IsStep4 => CurrentStep == 4;
    public bool IsStep5 => CurrentStep == 5;

    public string PillCount
    {
        get => _pillCount;
        set => SetProperty(ref _pillCount, value);
    }

    public string DosageCount
    {
        get => _dosageCount;
        set => SetProperty(ref _dosageCount, value);
    }

    public string ReminderDays
    {
        get => _reminderDays;
        set => SetProperty(ref _reminderDays, value);
    }

    public string EventName
    {
        get => _eventName;
        set => SetProperty(ref _eventName, value);
    }

    public string CountryCode
    {
        get => _countryCode;
        set => SetProperty(ref _countryCode, value);
    }

    public string AdministrativeDivision
    {
        get => _administrativeDivision;
        set => SetProperty(ref _administrativeDivision, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public string CalculationResult
    {
        get => _calculationResult;
        set => SetProperty(ref _calculationResult, value);
    }

    public bool IsCalculationComplete
    {
        get => _isCalculationComplete;
        set
        {
            if (SetProperty(ref _isCalculationComplete, value))
            {
                (OpenFileCommand as RelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    private string? _generatedFilePath;

    #endregion

    #region Commands

    public ICommand NextCommand { get; }
    public ICommand PreviousCommand { get; }
    public ICommand CalculateCommand { get; }
    public ICommand ResetCommand { get; }
    public ICommand OpenFileCommand { get; }

    #endregion

    #region Command Implementations

    private bool CanExecuteNext()
    {
        return CurrentStep switch
        {
            1 => !string.IsNullOrWhiteSpace(CountryCode) && !string.IsNullOrWhiteSpace(AdministrativeDivision),
            2 => double.TryParse(PillCount, out var pills) && pills > 0,
            3 => double.TryParse(DosageCount, out var dosage) && dosage > 0,
            4 => uint.TryParse(ReminderDays, out _),
            _ => false
        };
    }

    private void ExecuteNext()
    {
        if (CurrentStep < 5)
        {
            CurrentStep++;
        }
    }

    private bool CanExecutePrevious()
    {
        return CurrentStep > 1 && !IsCalculationComplete;
    }

    private void ExecutePrevious()
    {
        if (CurrentStep > 1)
        {
            CurrentStep--;
        }
    }

    private bool CanExecuteCalculate()
    {
        return CurrentStep == 5 && !string.IsNullOrWhiteSpace(EventName);
    }

    private void ExecuteCalculate()
    {
        try
        {
            // Parse inputs
            if (!double.TryParse(PillCount, out var pills))
            {
                MessageBox.Show("Invalid pill count.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (!double.TryParse(DosageCount, out var dosage))
            {
                MessageBox.Show("Invalid dosage count.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (!uint.TryParse(ReminderDays, out var reminderDaysCount))
            {
                MessageBox.Show("Invalid reminder days.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Calculate final day
            var finalDay = _calculator.CalculateFinalDay(pills, dosage);

            // Calculate initial reminder day (before adjustments)
            var reminderDay = finalDay.AddDays(-reminderDaysCount);

            // Validate reminder day is not in the past
            if (reminderDay < DateTime.Now.Date)
            {
                MessageBox.Show(
                    $"The reminder date ({reminderDay:d}) would be in the past. Please reduce the number of reminder days or get more pills.",
                    "Invalid Reminder Date",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            // Adjust for holidays using holiday helper directly
            var holidayAdjustedDay = AdjustForHolidays(reminderDay, CountryCode, AdministrativeDivision);

            // Adjust for weekends
            var finalReminderDay = AdjustForWeekends(holidayAdjustedDay);

            // Create event
            _generatedFilePath = _calculator.CreateEvent(finalDay, finalReminderDay, EventName);

            // Update result
            var adjustmentNote = string.Empty;
            if (finalReminderDay != reminderDay)
            {
                adjustmentNote = $"\n(Original reminder date {reminderDay:D} was adjusted for weekends/holidays)";
            }

            CalculationResult = $"Calculation Complete!\n\n" +
                              $"Pills will run out on: {finalDay:D}\n" +
                              $"Reminder set for: {finalReminderDay:D}{adjustmentNote}\n" +
                              $"Event: {EventName}\n\n" +
                              $"Calendar file created:\n{_generatedFilePath}";

            IsCalculationComplete = true;
            StatusMessage = "Calculation completed successfully!";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error during calculation: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private DateTime AdjustForHolidays(DateTime date, string countryCode, string administrativeDivision)
    {
        try
        {
            // Get holidays for the country using the mitoSoft.Holidays library
            var holidays = mitoSoft.Holidays.HolidaysHelper.GetHolidays(countryCode?.ToLowerInvariant());

            if (holidays == null)
            {
                // Country code not found - no holiday adjustment needed
                return date;
            }

            var adjustedDate = date;
            const int MaxIterations = 365; // Safety limit: prevent infinite loops
            var iterations = 0;

            // Keep moving back until we find a non-holiday or hit the limit
            while (iterations < MaxIterations)
            {
                bool isHoliday;
                try
                {
                    isHoliday = holidays.IsHoliday(adjustedDate, administrativeDivision);
                }
                catch
                {
                    // If IsHoliday throws (invalid division), stop adjusting
                    break;
                }

                if (!isHoliday)
                {
                    // Found a non-holiday date
                    break;
                }

                // It's a holiday, move back one day
                adjustedDate = adjustedDate.AddDays(-1);
                iterations++;
            }

            if (iterations >= MaxIterations)
            {
                // Couldn't find non-holiday date within a year - use original date
                // This prevents infinite loops with bad data
                return date;
            }

            return adjustedDate;
        }
        catch
        {
            // If anything goes wrong with holiday checking, just return the original date
            return date;
        }
    }

    private DateTime AdjustForWeekends(DateTime date)
    {
        var adjustedDate = date;

        // Adjust backwards if on weekend or Monday
        if (adjustedDate.DayOfWeek == DayOfWeek.Saturday)
        {
            adjustedDate = adjustedDate.AddDays(-1); // Move to Friday
        }
        else if (adjustedDate.DayOfWeek == DayOfWeek.Sunday)
        {
            adjustedDate = adjustedDate.AddDays(-2); // Move to Friday
        }
        else if (adjustedDate.DayOfWeek == DayOfWeek.Monday)
        {
            adjustedDate = adjustedDate.AddDays(-3); // Move to Friday (account for doctor vacation)
        }

        return adjustedDate;
    }

    private void ExecuteReset()
    {
        var result = MessageBox.Show("Are you sure you want to start over?", "Confirm Reset",
            MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            CurrentStep = 1;
            PillCount = string.Empty;
            DosageCount = string.Empty;
            ReminderDays = string.Empty;
            EventName = string.Empty;
            CalculationResult = string.Empty;
            IsCalculationComplete = false;
            _generatedFilePath = null;
            _interaction.ClearMessages();
            UpdateStatusMessage();
        }
    }

    private bool CanExecuteOpenFile()
    {
        return IsCalculationComplete && !string.IsNullOrEmpty(_generatedFilePath);
    }

    private void ExecuteOpenFile()
    {
        if (!string.IsNullOrEmpty(_generatedFilePath) && File.Exists(_generatedFilePath))
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = _generatedFilePath,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening file: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    #endregion

    private void UpdateStatusMessage()
    {
        StatusMessage = CurrentStep switch
        {
            1 => "Step 1 of 5: Enter country and region information",
            2 => "Step 2 of 5: How many pills do you have left?",
            3 => "Step 3 of 5: How many pills do you take per day?",
            4 => "Step 4 of 5: How many days before running out should you be reminded?",
            5 => "Step 5 of 5: Enter a name for the calendar event",
            _ => string.Empty
        };
    }
}
