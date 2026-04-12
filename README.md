# PillRefresh

A .NET application that calculates how long your medication supply will last and creates calendar reminders for obtaining new prescriptions. The application automatically adjusts reminder dates to avoid weekends and holidays, ensuring you never run out of your medication.

## Overview

PillRefresh helps you manage your medication supply by:
- Calculating the exact date when your current pill supply will run out
- Creating calendar events with reminders to refill your prescription
- Automatically avoiding weekends and holidays for reminder dates
- Supporting multiple languages and regional holiday calendars
- Generating iCalendar (.ics) files compatible with Outlook, Google Calendar, and other calendar applications

## Features

- **Smart Date Calculation**: Determines when your pills will run out based on current supply and daily dosage
- **Holiday-Aware Reminders**: Automatically adjusts reminder dates to avoid:
  - Weekends (Saturday/Sunday)
  - Public holidays (based on country and region)
  - Mondays (to account for potential doctor vacations)
- **Calendar Integration**: Creates .ics files that can be imported into any calendar application
- **Multi-Language Support**: Supports different languages and regional settings
- **Flexible Input**: Accepts decimal values for partial pills and varying dosages
- **Multiple Calculations**: Allows performing multiple calculations in one session

## Requirements

- .NET 10.0 or later (for the console application)
- The library targets:
  - .NET 10.0
  - .NET Framework 4.7.2
  - .NET Standard 2.0

## Installation

### Using the Library (NuGet)

To use PillRefreshLib in your own .NET project, install it via NuGet:

```bash
dotnet add package DoenaSoft.PillRefresh
```

Or via Package Manager Console:
```powershell
Install-Package DoenaSoft.PillRefresh
```

### Building from Source

1. Clone the repository:
   ```bash
   git clone https://github.com/DJDoena/PillRefresh.git
   cd PillRefresh
   ```

2. Build the solution:
   ```bash
   dotnet build
   ```

3. Run the application:
   ```bash
   dotnet run --project PillRefresh
   ```

## Usage

### Basic Usage

Run the application without parameters:
```bash
PillRefresh.exe
```

The application will prompt you for:
1. Number of pills remaining
2. Pills taken per day
3. Number of days before the final day to set the reminder
4. Name for the calendar event

### Command-Line Parameters

You can customize the behavior with optional parameters:

```bash
PillRefresh.exe /countrycode=<country> /administrativedivision=<region> /language=<lang>
```

#### Country Code Parameter
Specifies the country for holiday lookups:
- `/countrycode=<code>` or `/country=<code>` or `/c=<code>`
- Default: `de` (Germany)
- Examples: `us`, `gb`, `fr`, `ch`, etc.
- Standard: Uses ISO 3166-1 alpha-2 country codes

#### Administrative Division Parameter
Specifies the state, province, canton, or region within a country for regional holiday lookups. Administrative divisions are geographical subdivisions within a country that have their own regional holidays in addition to national holidays.

**What is an Administrative Division?**
- **United States**: States (e.g., `California`, `Texas`, `NewYork`)
- **Germany**: Federal states/Bundesländer (e.g., `Bayern`, `RheinlandPfalz`, `Berlin`)
- **Switzerland**: Cantons (e.g., `Zurich`, `Geneva`, `Bern`)
- **Canada**: Provinces/Territories (e.g., `Ontario`, `Quebec`, `BritishColumbia`)
- **Austria**: Federal states/Bundesländer (e.g., `Wien`, `Tirol`, `Salzburg`)

**Parameter Aliases:**
- `/administrativedivision=<division>`
- `/state=<division>` (common term in US, Germany, Austria)
- `/bundesland=<division>` (German term for federal state)
- `/land=<division>` (German short form)
- `/kanton=<division>` (Swiss term for canton)
- `/bezirk=<division>` (German term for district)
- `/region=<division>` (general term)
- `/department=<division>` (French term)

**Default:** `RheinlandPfalz` (Rhineland-Palatinate, Germany)

**Examples:**
- United States: `California`, `Texas`, `Florida`
- Germany: `Bayern` (Bavaria), `Hessen`, `Sachsen`
- Switzerland: `Zurich`, `Bern`, `Geneva`

**Why is this important?**
Different regions within the same country often have different public holidays. For example, in Germany, Epiphany (January 6) is a public holiday in Bavaria but not in most other states. The application uses this information to ensure reminder dates don't fall on regional holidays when doctors' offices might be closed.

#### Language Parameter
Specifies the UI language:
- `/language=<lang>` or `/lang=<lang>` or `/l=<lang>`
- Examples: `en-US`, `de-DE`, `fr-FR`

### Example

```bash
PillRefresh.exe /country=us /state=California /lang=en-US
```

## Project Structure

The solution consists of two projects:

### PillRefresh (Console Application)
- **Target Framework**: .NET 10.0
- **Purpose**: Console interface for user interaction
- **Main Components**:
  - `Program.cs`: Entry point and main application logic
  - `Interaction.cs`: Console I/O implementation

### PillRefreshLib (Class Library)
- **Target Frameworks**: .NET 10.0, .NET Framework 4.7.2, .NET Standard 2.0
- **Purpose**: Core calculation and calendar generation logic
- **Main Components**:
  - `PillCalculator.cs`: Core calculation logic
  - `IInteraction.cs`: Interface for user interaction (enables testability and alternative UIs)
  - Resource files: Localized strings for UI messages

## Dependencies

- **Ical.Net** (v5.2.1): iCalendar file generation
- **mitoSoft.Holidays** (v2.0.6): Holiday calendar support for multiple countries and regions

## How It Works

1. **Input Collection**: The application prompts for current pill count and daily dosage
2. **Date Calculation**: Calculates the date when pills will run out: `finalDay = today + floor(pills / dosage) - 1`
3. **Reminder Calculation**: Subtracts the specified number of reminder days from the final day
4. **Date Adjustment**: Moves the reminder date earlier if it falls on:
   - A holiday
   - Saturday (moves to Friday)
   - Sunday (moves to Friday)
   - Monday (moves to Friday to account for potential doctor vacations)
5. **Calendar Event Creation**: Generates an .ics file with:
   - An all-day event on the final day
   - An alarm/reminder on the calculated reminder date
   - The event is marked as "Free" for Outlook compatibility
6. **Auto-Open**: The generated .ics file is automatically opened in the default calendar application

## Development

### Building the Library

The PillRefreshLib project can be built for multiple target frameworks:

```bash
dotnet build PillRefreshLib/PillRefreshLib.csproj -f net10.0
dotnet build PillRefreshLib/PillRefreshLib.csproj -f net472
dotnet build PillRefreshLib/PillRefreshLib.csproj -f netstandard2.0
```

### Automated NuGet Publishing

This repository uses GitHub Actions to automatically publish the PillRefreshLib NuGet package when changes are pushed to the library. The workflow:

- Triggers on pushes to `main` branch that modify `PillRefreshLib/` directory
- Builds the library for all target frameworks
- Creates NuGet package with symbols
- Publishes to NuGet.org automatically

**Setup Requirements:**
1. Add your NuGet API key as a GitHub secret named `NUGET_API_KEY`
2. Update version number in `PillRefreshLib.csproj` before pushing
3. See `.github/workflows/README.md` for detailed setup instructions

### Extending the Application

The `IInteraction` interface allows for alternative implementations beyond console I/O, such as:
- GUI applications (WPF, WinForms, MAUI)
- Web applications (ASP.NET)
- Automated testing scenarios

## Localization

The application includes resource files for localization:
- `Resource.resx`: Default (English) strings
- `Resource.de.resx`: German translations

To add additional languages, create new resource files following the pattern `Resource.<culture>.resx`.

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## Author

Copyright (c) 2022 DJ Doena

## Contributing

Contributions are welcome! Please feel free to submit issues or pull requests.

## Support

For issues, questions, or suggestions, please open an issue on the [GitHub repository](https://github.com/DJDoena/PillRefresh).
