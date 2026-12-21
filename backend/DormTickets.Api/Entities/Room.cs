namespace DormTickets.Api.Entities;

public class Room
{
    public int Id { get; set; }
    public int BuildingId { get; set; }
    public string Number { get; set; } = string.Empty;
    public int Floor { get; set; }

    public Building Building { get; set; } = null!;
    public ICollection<User> Residents { get; set; } = new List<User>();
    public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
}
