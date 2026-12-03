using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SQLite;

using CetContact.Data;
using CetContact.Models;
using CetContact.Services;

namespace CetContact.ViewModels;

public partial class ContactViewModel : ObservableObject
{
    private static readonly Regex EmailPattern = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");

    private readonly IContactRepository _repository;
    private readonly IAlertService _alerts;

    public ContactViewModel(IContactRepository repository, IAlertService alerts)
    {
        _repository = repository;
        _alerts = alerts;
    }

    public ObservableCollection<PhoneContact> Contacts { get; } = [];

    public ObservableCollection<string> Phones { get; } = [];

    [ObservableProperty] private PhoneContact? _selectedContact;
    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _statusMessage = "";
    [ObservableProperty] private string _name = "";
    [ObservableProperty] private string _email = "";
    [ObservableProperty] private string _newPhone = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string _errorMessage = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemovePhoneCommand))]
    private string? _selectedPhone;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SaveButtonText))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    private int _editingId;

    public bool HasError => ErrorMessage.Length > 0;

    public string SaveButtonText => EditingId == 0 ? "Add" : "Update";

    partial void OnSelectedContactChanged(PhoneContact? value)
    {
        try
        {
            if (value is null) return;

            EditingId = value.Id;
            Name = value.Name ?? "";
            Email = value.Email ?? "";
            NewPhone = "";
            SelectedPhone = null;

            Phones.Clear();
            foreach (var phone in value.Phones)
                Phones.Add(phone.Number);
        }
        catch (Exception ex)
        {
            _ = ReportErrorAsync("Could not open the selected contact.", ex);
        }
    }

    partial void OnNewPhoneChanged(string value)
    {
        try
        {
            if (string.IsNullOrEmpty(value) || value.All(char.IsAsciiDigit))
                return;

            NewPhone = new string(value.Where(char.IsAsciiDigit).ToArray());
            _ = _alerts.ShowAsync("Invalid phone number", "Phone numbers can only contain digits (0-9).");
        }
        catch (Exception ex)
        {
            _ = ReportErrorAsync("Could not process the phone number.", ex);
        }
    }

    partial void OnSearchTextChanged(string value)
    {
        try
        {
            LoadCommand.Execute(null);
        }
        catch (Exception ex)
        {
            _ = ReportErrorAsync("Could not search your contacts.", ex);
        }
    }

    private async Task ReportErrorAsync(string message, Exception ex)
    {
        Debug.WriteLine(ex);
        ErrorMessage = message;
        await _alerts.ShowAsync("Something went wrong", message);
    }

    private bool Matches(PhoneContact contact) =>
        (contact.Name?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false)
        || (contact.Email?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false)
        || contact.Phones.Any(p => p.Number.Contains(SearchText, StringComparison.OrdinalIgnoreCase));

    [RelayCommand]
    private async Task LoadAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        ErrorMessage = "";
        try
        {
            var all = await _repository.GetAllAsync();
            var shown = string.IsNullOrWhiteSpace(SearchText)
                ? all
                : all.Where(Matches);

            Contacts.Clear();
            foreach (var contact in shown)
                Contacts.Add(contact);

            StatusMessage = $"{Contacts.Count} contacts";
        }
        catch (SQLiteException ex)
        {
            await ReportErrorAsync("Could not open your contacts. Try again.", ex);
        }
        catch (Exception ex)
        {
            await ReportErrorAsync("Something went wrong while loading your contacts. Try again.", ex);
        }
        finally { IsBusy = false; }
    }

    private async Task<bool> CommitPendingPhoneAsync()
    {
        try
        {
            var number = NewPhone.Trim();

            if (number.Length == 0)
            {
                await _alerts.ShowAsync("Missing phone number", "Enter a phone number before adding it.");
                return false;
            }

            if (!number.All(char.IsAsciiDigit))
            {
                await _alerts.ShowAsync("Invalid phone number", "Phone numbers can only contain digits (0-9).");
                return false;
            }

            if (Phones.Contains(number))
            {
                await _alerts.ShowAsync("Duplicate phone number", "This phone number has already been added to the contact.");
                return false;
            }

            Phones.Add(number);
            NewPhone = "";
            return true;
        }
        catch (Exception ex)
        {
            await ReportErrorAsync("Could not add the phone number.", ex);
            return false;
        }
    }

    [RelayCommand]
    private async Task AddPhoneAsync()
    {
        try
        {
            await CommitPendingPhoneAsync();
        }
        catch (Exception ex)
        {
            await ReportErrorAsync("Could not add the phone number.", ex);
        }
    }

    private bool CanRemovePhone() => SelectedPhone is not null;

    [RelayCommand(CanExecute = nameof(CanRemovePhone))]
    private void RemovePhone()
    {
        try
        {
            if (SelectedPhone is null) return;

            Phones.Remove(SelectedPhone);
            SelectedPhone = null;
        }
        catch (Exception ex)
        {
            _ = ReportErrorAsync("Could not remove the phone number.", ex);
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            ErrorMessage = "";

            if (string.IsNullOrWhiteSpace(Name))
            {
                await _alerts.ShowAsync("Missing name", "Name is required.");
                return;
            }

            if (!string.IsNullOrWhiteSpace(NewPhone) && !await CommitPendingPhoneAsync())
                return;

            if (Phones.Count == 0)
            {
                await _alerts.ShowAsync("Missing phone number", "Add at least one phone number.");
                return;
            }

            var email = Email.Trim();
            if (email.Length > 0 && !EmailPattern.IsMatch(email))
            {
                await _alerts.ShowAsync("Invalid email", "Enter a valid email address, for example user@domain.com.");
                return;
            }

            var contact = new PhoneContact
            {
                Id = EditingId,
                Name = Name.Trim(),
                Email = email.Length == 0 ? null : email
            };

            await _repository.SaveAsync(contact, Phones.ToList());
            Clear();
            await LoadAsync();
        }
        catch (SQLiteException ex)
        {
            await ReportErrorAsync("Could not save the contact. Your changes were not stored.", ex);
        }
        catch (Exception ex)
        {
            await ReportErrorAsync("Something went wrong while saving the contact.", ex);
        }
    }

    private bool CanDelete() => EditingId != 0;

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task DeleteAsync()
    {
        try
        {
            ErrorMessage = "";

            await _repository.DeleteAsync(EditingId);
            Clear();
            await LoadAsync();
        }
        catch (SQLiteException ex)
        {
            await ReportErrorAsync("Could not delete the contact. Try again.", ex);
        }
        catch (Exception ex)
        {
            await ReportErrorAsync("Something went wrong while deleting the contact.", ex);
        }
    }

    [RelayCommand]
    private void Clear()
    {
        try
        {
            SelectedContact = null;
            EditingId = 0;
            Name = "";
            Email = "";
            NewPhone = "";
            SelectedPhone = null;
            Phones.Clear();
        }
        catch (Exception ex)
        {
            _ = ReportErrorAsync("Could not clear the form.", ex);
        }
    }
}
