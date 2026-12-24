#nullable enable

using System.Collections.Generic;

namespace Demo.ServiceBooking;

public sealed class BookingAccount
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public DateTime CreationTime { get; set; }
    public Guid? CreatorId { get; set; }
    public Guid? CreatorPositionId { get; set; }
    public DateTime? LastModificationTime { get; set; }
    public Guid? LastModifierId { get; set; }
    public Guid? LastModifierPositionId { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletionTime { get; set; }
    public Guid? DeleterId { get; set; }
    public Guid? DeleterPositionId { get; set; }
    public string FirstNameSearch { get; set; } = string.Empty;
    public string LastNameSearch { get; set; } = string.Empty;
    public string PhoneSearch { get; set; } = string.Empty;
    public ICollection<Business> Businesses { get; } = new List<Business>();
    public ICollection<Booking> Bookings { get; } = new List<Booking>();
}
