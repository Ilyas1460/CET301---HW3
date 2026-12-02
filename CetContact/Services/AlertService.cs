namespace CetContact.Services;

public class AlertService : IAlertService
{
    public Task ShowAsync(string title, string message)
    {
        var page = Application.Current?.Windows.FirstOrDefault()?.Page;
        if (page == null)
            return Task.CompletedTask;

        return page.DisplayAlertAsync(title, message, "OK");
    }
}
