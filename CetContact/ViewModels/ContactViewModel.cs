using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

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
    [NotifyCanExecuteChangedFor(nameof(RemovePhoneCommand))]
    private string? _selectedPhone;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SaveButtonText))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    private int _editingId;

    public string SaveButtonText => EditingId == 0 ? "Add" : "Update";

    partial void OnSelectedContactChanged(PhoneContact? value)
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

    partial void OnNewPhoneChanged(string value)
    {
        if (string.IsNullOrEmpty(value) || value.All(char.IsAsciiDigit))
            return;

        NewPhone = new string(value.Where(char.IsAsciiDigit).ToArray());
        _ = _alerts.ShowAsync("Invalid phone number", "Phone numbers can only contain digits (0-9).");
    }

    partial void OnSearchTextChanged(string value)
        => LoadCommand.Execute(null);

    private bool Matches(PhoneContact contact) =>
        (contact.Name?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false)
        || (contact.Email?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false)
        || contact.Phones.Any(p => p.Number.Contains(SearchText, StringComparison.OrdinalIgnoreCase));

    [RelayCommand]
    private async Task LoadAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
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
        finally { IsBusy = false; }
    }

    private async Task<bool> CommitPendingPhoneAsync()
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

    [RelayCommand]
    private async Task AddPhoneAsync()
    {
        await CommitPendingPhoneAsync();
    }

    private bool CanRemovePhone() => SelectedPhone is not null;

    [RelayCommand(CanExecute = nameof(CanRemovePhone))]
    private void RemovePhone()
    {
        if (SelectedPhone is null) return;

        Phones.Remove(SelectedPhone);
        SelectedPhone = null;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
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

    private bool CanDelete() => EditingId != 0;

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task DeleteAsync()
    {
        await _repository.DeleteAsync(EditingId);
        Clear();
        await LoadAsync();
    }

    [RelayCommand]
    private void Clear()
    {
        SelectedContact = null;
        EditingId = 0;
        Name = "";
        Email = "";
        NewPhone = "";
        SelectedPhone = null;
        Phones.Clear();
    }
}
