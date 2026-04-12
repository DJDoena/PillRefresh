using System.Diagnostics;
using System.Globalization;
using Res = DoenaSoft.PillRefresh.Resource;

namespace DoenaSoft.PillRefresh;

internal static class Program
{
    private const string CountrycodeParameter = "countrycode";

    private const string AdministrativedivisionParameter = "administrativedivision";

    private static IInteraction _interaction;

    private static void Main(string[] args)
    {
        _interaction = new Interaction();

        var (countryCode, administrativeDivision, language) = GetParameters(args);

        if (!string.IsNullOrWhiteSpace(language))
        {
            var thread = Thread.CurrentThread;

            try
            {
                var ci = CultureInfo.GetCultureInfo(language);

                thread.CurrentCulture = ci;
                thread.CurrentUICulture = ci;
            }
            catch { }
        }

        _interaction.WriteLine(Res.Welcome);

        if (string.IsNullOrWhiteSpace(countryCode))
        {
            countryCode = "de";

            _interaction.WriteLine($"No {CountrycodeParameter} parameter given. Assuming '{countryCode}'.");
        }

        if (string.IsNullOrWhiteSpace(administrativeDivision))
        {
            administrativeDivision = "RheinlandPfalz";

            _interaction.WriteLine($"No {AdministrativedivisionParameter} parameter given. Assuming '{administrativeDivision}'.");
        }

        var calculator = new PillCalculator(_interaction);

        bool doAnotherCalculation;
        do
        {
            var pills = calculator.GetPillCount();

            var dosage = calculator.GetDosageCount();

            var daysLeft = Math.Floor(pills / dosage) - 1;

            var finalDay = DateTime.Now.Date.AddDays(daysLeft);

            _interaction.WriteLine(string.Format(Res.PillEnd, finalDay.ToShortDateString()));

            var reminderDay = calculator.GetReminderDay(finalDay, countryCode, administrativeDivision);

            var eventName = calculator.GetEventName();

            var icsFileName = calculator.CreateEvent(finalDay, reminderDay, eventName);

            Process.Start("explorer.exe", icsFileName);

            doAnotherCalculation = calculator.GetDoAnotherCalculation();
        }
        while (doAnotherCalculation);
    }

    private static (string countryCode, string administrativeDivision, string language) GetParameters(string[] args)
    {
        string countryCode = null;

        string administrativeDivision = null;

        string language = null;

        if (args?.Length > 0)
        {
            var countryParam = args.FirstOrDefault(a =>
            {
                var lowered = a.ToLowerInvariant();

                var startsWith = lowered.StartsWith($"/{CountrycodeParameter}=")
                    || lowered.StartsWith("/country=")
                    || lowered.StartsWith("/c=");

                return startsWith;
            });

            countryCode = countryParam?.Split('=')[1];

            var administrativeDivisionParam = args.FirstOrDefault(a =>
            {
                var lowered = a.ToLowerInvariant();

                var startsWith = lowered.StartsWith($"/{AdministrativedivisionParameter}=")
                    || lowered.StartsWith("/state=")
                    || lowered.StartsWith("/bundesland=")
                    || lowered.StartsWith("/land=")
                    || lowered.StartsWith("/kanton=")
                    || lowered.StartsWith("/bezirk=")
                    || lowered.StartsWith("/region=")
                    || lowered.StartsWith("/department=");

                return startsWith;
            });

            administrativeDivision = administrativeDivisionParam?.Split('=')[1];

            var langParam = args.FirstOrDefault(a =>
            {
                var lowered = a.ToLowerInvariant();

                var startsWith = lowered.StartsWith("/lanuage=")
                    || lowered.StartsWith("/lang=")
                    || lowered.StartsWith("/l=");

                return startsWith;
            });

            language = langParam?.Split('=')[1];

        }

        return (countryCode, administrativeDivision, language);
    }
}