# CetContact

A .NET MAUI contact book built for CET 301 (Homework 3) on top of the instructor's starter project. Contacts are stored in a local SQLite database and can have several phone numbers each.

## Features

- **Unified search:** one search box filters the list as you type across name, email and every phone number.
- **Multiple phone numbers:** add phone numbers to a contact with the Add phone button, and select one in the list and press Remove selected phone to delete it.
- **Input validation with alerts:**
  - The phone field accepts digits only. Other characters are removed and an alert is shown.
  - The email field must look like `user@domain.com`. It is optional, but an invalid value is rejected on save.
  - A name and at least one phone number are required. Duplicate phone numbers on one contact are rejected.
- **Exception handling:** loading, saving, deleting, phone actions, input parsing and state changes are wrapped in try-catch blocks. Failures show a friendly alert and an inline message with a Try again button, and the technical detail goes to the debug output.
- **Create, update, delete:** tap a contact in the list to edit it, then press Update or Delete. Clear resets the form.

## Project structure

```
CetContact/
  Models/       PhoneContact, ContactPhoneNumber (SQLite tables)
  Data/         IContactRepository, CetContactDatabase (async SQLite access)
  Services/     IAlertService, AlertService (user alerts)
  ViewModels/   ContactViewModel (MVVM, CommunityToolkit.Mvvm)
  MainPage.xaml the single page
```

The app follows the MVVM pattern from the course: the page only binds to `ContactViewModel`, which talks to the database through `IContactRepository`.

## Requirements

- .NET 10 SDK
- .NET MAUI workload: `dotnet workload install maui`
- For Android: the Android SDK, a JDK, and either an emulator or a phone with USB debugging

## Running

From the `CetContact` folder (the one that contains `CetContact.csproj`):

```
dotnet run -f net10.0-windows10.0.19041.0
```

This runs the app as a Windows desktop window, which is the quickest way to try it. For Android, start an emulator or connect a phone, then:

```
dotnet build -f net10.0-android -t:Run
```

The project targets Android, iOS and Mac Catalyst, plus Windows when built on Windows. It was developed and run on the Windows target.

## Notes

- The database file `contacts.db3` is created in the app's private data folder on first run. Uninstalling the app or clearing its data deletes it.
- This version stores phone numbers in a separate table. A database created by the starter project's single-phone version will not show its old phone numbers, so start from a clean install if you have old test data.
- See `AI-USAGE.md` for how AI tools were used in this project.
