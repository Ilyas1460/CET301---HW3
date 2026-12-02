namespace CetContact.Models;
using SQLite;

[Table("ContactPhoneNumber")]
public class ContactPhoneNumber
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    [Indexed]
    public int ContactId { get; set; }
    [MaxLength(30)]
    public string Number { get; set; } = "";
}
