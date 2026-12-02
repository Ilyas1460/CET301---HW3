namespace CetContact.Models;
using SQLite;

[Table("Contact")]
public class PhoneContact
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    [MaxLength(100)]
    public string? Name { get; set; }
    [MaxLength(200)]
    public string? Email { get; set; }

    [Ignore]
    public List<ContactPhoneNumber> Phones { get; set; } = [];

    [Ignore]
    public string PhoneNumbersText => string.Join(", ", Phones.Select(p => p.Number));
}
