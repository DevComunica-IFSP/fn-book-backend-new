namespace FnBook.Domain.Entities;

public class NewsInteraction
{
    public Guid UserId { get; set; }
    public Guid NewsId { get; set; }
    public string Type { get; set; } = string.Empty;
    public DateTime Date { get; set; }
}
