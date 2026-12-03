using System.Diagnostics;

namespace CetContact.Services;

public class AlertService : IAlertService
{
    public async Task ShowAsync(string title, string message)
    {
        try
        {
            var page = Application.Current?.Windows.FirstOrDefault()?.Page;
            if (page == null)
                return;

            await page.DisplayAlertAsync(title, message, "OK");
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
        }
    }
}
