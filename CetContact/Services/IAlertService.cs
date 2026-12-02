namespace CetContact.Services;

public interface IAlertService
{
    Task ShowAsync(string title, string message);
}
