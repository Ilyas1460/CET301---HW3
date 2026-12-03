using System.Diagnostics;
using CetContact.ViewModels;

namespace CetContact;

public partial class MainPage : ContentPage
{
    private readonly ContactViewModel _viewModel;

    public MainPage(ContactViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        try
        {
            base.OnAppearing();
            await _viewModel.LoadCommand.ExecuteAsync(null);
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
        }
    }
}
