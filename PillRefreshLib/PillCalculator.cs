using System.Globalization;
using DoenaSoft.AbstractionLayer.UI.Contracts;
using Ical.Net;
using Ical.Net.CalendarComponents;
using Ical.Net.DataTypes;
using Ical.Net.Serialization;
using mitoSoft.Holidays;
using Res = DoenaSoft.PillRefresh.Resource;

namespace DoenaSoft.PillRefresh;

/// <summary>
/// Provides functionality for calculating pill supply and creating calendar reminders.
/// </summary>
public sealed class PillCalculator
{
    private readonly IInteraction _interaction;

    /// <summary>
    /// Initializes a new instance of the <see cref="PillCalculator"/> class.
    /// </summary>
    /// <param name="interaction">The interaction interface for user communication.</param>
    public PillCalculator(IInteraction interaction)
    {
        _interaction = interaction;
    }

    /// <summary>
    /// Performs a complete pill supply calculation and creates a calendar reminder.
    /// </summary>
    /// <param name="countryCode">The ISO country code for holiday lookup (e.g., "us", "de", "gb"). Used to identify regional holidays.</param>
    /// <param name="administrativeDivision">The administrative division within the country (e.g., state, province, canton, region). Examples: "California" (US), "Bayern" (Germany), "Zurich" (Switzerland). Used for region-specific holiday lookups.</param>
    /// <returns>The file path to the generated iCalendar (.ics) file.</returns>
    public string Calculate(string countryCode
        , string administrativeDivision)
    {
        var pills = this.GetPillCount();

        var dosage = this.GetDosageCount();

        var finalDay = this.CalculateFinalDay(pills, dosage);

        _interaction.WriteLine(string.Format(Res.PillEnd, finalDay.ToShortDateString()));

        var reminderDay = this.GetReminderDay(finalDay, countryCode, administrativeDivision);

        var eventName = this.GetEventName();

        var icsFileName = this.CreateEvent(finalDay, reminderDay, eventName);

        return icsFileName;
    }

    /// <summary>
    /// Prompts the user for the number of pills remaining and returns the value.
    /// </summary>
    /// <returns>The number of pills left.</returns>
    public double GetPillCount()
    {
        bool inputSuccess;
        double pills;
        do
        {
            _interaction.WriteLine(Res.PillsLeft);

            var input = _interaction.ReadLine();

            (inputSuccess, pills) = ReadDouble(input);

            if (!inputSuccess)
            {
                _interaction.WriteLine(Res.ErrorNotANumber);
            }
        } while (!inputSuccess);

        return pills;
    }

    /// <summary>
    /// Prompts the user for the daily dosage and returns the value.
    /// </summary>
    /// <returns>The number of pills taken per day.</returns>
    public double GetDosageCount()
    {
        bool inputSuccess;
        double dosage;
        do
        {
            _interaction.WriteLine(Res.PillsPerDay);

            var input = _interaction.ReadLine();

            (inputSuccess, dosage) = ReadDouble(input);

            if (!inputSuccess)
            {
                _interaction.WriteLine(Res.ErrorNotANumber);
            }
        } while (!inputSuccess);

        return dosage;
    }

    /// <summary>
    /// Calculates the final day when the pill supply will run out based on current count and daily dosage.
    /// </summary>
    /// <param name="pills">The current number of pills available.</param>
    /// <param name="dosage">The number of pills taken per day.</param>
    /// <returns>The date when the pills will run out.</returns>
    public DateTime CalculateFinalDay(double pills
        , double dosage)
    {
        var daysLeft = Math.Floor(pills / dosage) - 1;

        var finalDay = DateTime.Now.Date.AddDays(daysLeft);

        return finalDay;
    }

    /// <summary>
    /// Calculates the reminder day based on the final day, avoiding weekends and holidays.
    /// </summary>
    /// <param name="finalDay">The final day when pills will run out.</param>
    /// <param name="countryCode">The ISO country code for holiday lookup (e.g., "us", "de", "gb").</param>
    /// <param name="administrativeDivision">The administrative division within the country (e.g., state, province, canton, region). Examples: "California" (US), "Bayern" (Germany), "Zurich" (Switzerland). Used for region-specific holiday lookups.</param>
    /// <returns>The calculated reminder date, adjusted for weekends and holidays.</returns>
    public DateTime GetReminderDay(DateTime finalDay
        , string countryCode
        , string administrativeDivision)
    {
        bool inputSuccess;
        DateTime reminderDay = default;
        do
        {
            _interaction.WriteLine(Res.ReminderDays);

            var reminderInput = _interaction.ReadLine();

            inputSuccess = uint.TryParse(reminderInput, out var reminderCount);

            if (!inputSuccess)
            {
                _interaction.WriteLine(Res.ErrorNotANumber);
            }
            else
            {
                reminderDay = finalDay.AddDays(-reminderCount);

                if (reminderDay < DateTime.Now.Date)
                {
                    _interaction.WriteLine(Res.ErrorReminder);

                    inputSuccess = false;
                }
            }
        } while (!inputSuccess);

        var holidays = HolidaysHelper.GetHolidays(countryCode);

        if (holidays != null)
        {
            while (holidays.IsHoliday(reminderDay, administrativeDivision))
            {
                reminderDay = reminderDay.AddDays(-1);
            }
        }
        else
        {
            _interaction.WriteLine("No holiday calendar found. Proceeding without holidays.");
        }

        if (reminderDay.DayOfWeek == DayOfWeek.Saturday)
        {
            reminderDay = reminderDay.AddDays(-1);
        }
        else if (reminderDay.DayOfWeek == DayOfWeek.Sunday)
        {
            reminderDay = reminderDay.AddDays(-2);
        }
        else if (reminderDay.DayOfWeek == DayOfWeek.Monday) //in case the doctor takes two weeks vacation
        {
            reminderDay = reminderDay.AddDays(-3);
        }

        return reminderDay;
    }

    /// <summary>
    /// Prompts the user for the reminder event name and returns the value.
    /// </summary>
    /// <returns>The name for the calendar event.</returns>
    public string GetEventName()
    {
        bool inputSuccess;
        string eventName;
        do
        {
            _interaction.WriteLine(Res.ReminderName);

            eventName = _interaction.ReadLine();

            inputSuccess = !string.IsNullOrWhiteSpace(eventName);

            if (!inputSuccess)
            {
                _interaction.WriteLine(Res.ErrorReminderName);
            }
        } while (!inputSuccess);

        return eventName!;
    }

    /// <summary>
    /// Creates an iCalendar (.ics) file with an event and reminder.
    /// </summary>
    /// <param name="finalDay">The date when the pills will run out.</param>
    /// <param name="reminderDay">The date for the reminder alarm.</param>
    /// <param name="eventName">The name/summary of the calendar event.</param>
    /// <returns>The file path to the generated .ics file.</returns>
    public string CreateEvent(DateTime finalDay
        , DateTime reminderDay
        , string eventName)
    {
        var eventTime = new CalDateTime(finalDay.AddHours(6), TimeZoneInfo.Local.Id); //midnight causes a faulty Outlook import where the end is 24 hours before the start

        var finalDayEvent = new CalendarEvent()
        {
            Start = eventTime,
            End = eventTime,
            Description = finalDay.ToShortDateString(),
            Summary = eventName,
            Uid = Guid.NewGuid().ToString(),
        };

        finalDayEvent.AddProperty(new CalendarProperty("X-MICROSOFT-CDO-BUSYSTATUS", "FREE"));


        finalDayEvent.Alarms.Add(new Alarm()
        {
            Trigger = new Trigger()
            {
                Duration = Duration.FromTimeSpanExact(reminderDay - finalDay),
            },
            Action = "DISPLAY",
            Description = "Reminder",
        });

        var calendar = new Ical.Net.Calendar();

        calendar.Events.Add(finalDayEvent);

        var fileName = $"{eventName}_{finalDay:yyyy-MM-dd}.ics";

        foreach (var c in Path.GetInvalidFileNameChars())
        {
            fileName = fileName.Replace(c, '_');
        }

        var icsFile = Path.Combine(Path.GetTempPath(), fileName);

        var ics = new CalendarSerializer().SerializeToString(calendar);

        File.WriteAllText(icsFile, ics);

        return icsFile;
    }

    /// <summary>
    /// Prompts the user whether they want to perform another calculation.
    /// </summary>
    /// <returns><c>true</c> if the user wants to perform another calculation; otherwise, <c>false</c>.</returns>
    public bool GetDoAnotherCalculation()
    {
        bool inputSuccess;
        bool doAnotherCalculation;
        do
        {
            _interaction.WriteLine(Res.AnotherCalculation);

            var input = _interaction.ReadLine().ToLower();

            doAnotherCalculation = input is "y"
                or "j"
                or "ja"
                or "yes";

            inputSuccess = doAnotherCalculation
                || input == "n"
                || input == "no"
                || input == "nein";

            if (!inputSuccess)
            {
                _interaction.WriteLine(Res.ErrorAnotherCalculation);
            }
        } while (!inputSuccess);

        return doAnotherCalculation;
    }

    private static (bool inputSuccess, double number) ReadDouble(string input)
    {
        var inputSuccess = double.TryParse(input, NumberStyles.Float, CultureInfo.CurrentCulture, out var number);

        var uiCulture = CultureInfo.CurrentUICulture;

        if (!inputSuccess && CultureInfo.CurrentCulture.Name != uiCulture.Name)
        {
            inputSuccess = double.TryParse(input, NumberStyles.Float, uiCulture, out number);
        }

        inputSuccess = inputSuccess && number > 0;

        return (inputSuccess, number);
    }
}
