namespace Flashcards.Api.Models;

public class Card
{
    public int Id { get; set; }
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public string Deck { get; set; } = "Default";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
