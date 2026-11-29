namespace CustomerDesk.Api.Data;
using CustomerDesk.Api.DTOs;

public class Customer
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsDeleted { get; set; }
    // Data/Customer.cs
    public DateTime? UpdatedAt { get; set; }
    public CustomerDto ToDto() => new(Id, FullName, Email, Phone, CreatedAt, UpdatedAt);
}
