using CetContact.Models;
namespace CetContact.Data;
using SQLite;

public class CetContactDatabase : IContactRepository
{
    private const SQLiteOpenFlags Flags =
        SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache;

    private readonly string _databasePath = Path.Combine(FileSystem.AppDataDirectory, "contacts.db3");
    private readonly SemaphoreSlim _gate = new(1, 1);
    private SQLiteAsyncConnection? _connection;

    private async Task<SQLiteAsyncConnection> ConnectAsync()
    {
        if (_connection is not null) return _connection;
        await _gate.WaitAsync();
        try
        {
            if (_connection is not null) return _connection;
            var connection = new SQLiteAsyncConnection(_databasePath, Flags);
            await connection.CreateTableAsync<PhoneContact>();
            await connection.CreateTableAsync<ContactPhoneNumber>();
            _connection = connection;
            return _connection;
        }
        finally { _gate.Release(); }
    }

    public async Task<IReadOnlyList<PhoneContact>> GetAllAsync()
    {
        var db = await ConnectAsync();
        var contacts = await db.Table<PhoneContact>()
                               .OrderBy(c => c.Name)
                               .ToListAsync();
        var phones = await db.Table<ContactPhoneNumber>().ToListAsync();
        var phonesByContact = phones
            .GroupBy(p => p.ContactId)
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var contact in contacts)
            contact.Phones = phonesByContact.TryGetValue(contact.Id, out var list) ? list : [];

        return contacts;
    }

    public async Task<int> SaveAsync(PhoneContact contact, IEnumerable<string> phoneNumbers)
    {
        var db = await ConnectAsync();
        var numbers = phoneNumbers.ToList();

        await db.RunInTransactionAsync(connection =>
        {
            if (contact.Id == 0)
            {
                connection.Insert(contact);
            }
            else
            {
                connection.Update(contact);
                connection.Execute("DELETE FROM ContactPhoneNumber WHERE ContactId = ?", contact.Id);
            }

            foreach (var number in numbers)
                connection.Insert(new ContactPhoneNumber { ContactId = contact.Id, Number = number });
        });

        return contact.Id;
    }

    public async Task DeleteAsync(int id)
    {
        var db = await ConnectAsync();
        await db.RunInTransactionAsync(connection =>
        {
            connection.Execute("DELETE FROM ContactPhoneNumber WHERE ContactId = ?", id);
            connection.Delete<PhoneContact>(id);
        });
    }
}
