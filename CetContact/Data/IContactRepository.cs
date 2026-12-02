using CetContact.Models;
namespace CetContact.Data;

public interface IContactRepository
{
    Task<IReadOnlyList<PhoneContact>> GetAllAsync();
    Task<int> SaveAsync(PhoneContact contact, IEnumerable<string> phoneNumbers);
    Task DeleteAsync(int id);
}
