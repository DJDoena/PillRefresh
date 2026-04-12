using System.Globalization;
using Ical.Net;
using Ical.Net.CalendarComponents;
using Ical.Net.DataTypes;
using Ical.Net.Serialization;
using mitoSoft.Holidays;
using Res = DoenaSoft.PillRefresh.Resource;

namespace DoenaSoft.PillRefresh;

public sealed class PillCalculator
{
    private readonly IInteraction _interaction;

    public PillCalculator(IInteraction interaction)
    {
        _interaction = interaction;
    }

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

        var icsFile = Path.Combine(Path.GetTempPath(), "pill.ics");

        var ics = new CalendarSerializer().SerializeToString(calendar);

        File.WriteAllText(icsFile, ics);

        return icsFile;
    }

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
