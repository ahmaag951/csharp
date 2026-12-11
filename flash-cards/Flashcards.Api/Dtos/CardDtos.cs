using System.ComponentModel.DataAnnotations;

namespace Flashcards.Api.Dtos;

public record CardDto(int Id, string Question, string Answer, string Deck, DateTime CreatedAt);

public class CardInputDto
{
    [Required]
    public string Question { get; set; } = string.Empty;

    [Required]
    public string Answer { get; set; } = string.Empty;

    public string Deck { get; set; } = "Default";
}
