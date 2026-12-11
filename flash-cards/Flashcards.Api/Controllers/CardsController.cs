using Flashcards.Api.Data;
using Flashcards.Api.Dtos;
using Flashcards.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Flashcards.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CardsController : ControllerBase
{
    private readonly AppDbContext _db;

    public CardsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CardDto>>> GetCards([FromQuery] string? deck)
    {
        var query = _db.Cards.AsQueryable();
        if (!string.IsNullOrWhiteSpace(deck))
        {
            query = query.Where(c => c.Deck == deck);
        }

        var cards = await query
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => ToDto(c))
            .ToListAsync();

        return Ok(cards);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CardDto>> GetCard(int id)
    {
        var card = await _db.Cards.FindAsync(id);
        if (card is null)
        {
            return NotFound();
        }

        return Ok(ToDto(card));
    }

    [HttpGet("random")]
    public async Task<ActionResult<CardDto>> GetRandomCard([FromQuery] string? deck)
    {
        var query = _db.Cards.AsQueryable();
        if (!string.IsNullOrWhiteSpace(deck))
        {
            query = query.Where(c => c.Deck == deck);
        }

        var card = await query
            .OrderBy(_ => EF.Functions.Random())
            .FirstOrDefaultAsync();

        if (card is null)
        {
            return NotFound();
        }

        return Ok(ToDto(card));
    }

    [HttpPost]
    public async Task<ActionResult<CardDto>> CreateCard(CardInputDto input)
    {
        var card = new Card
        {
            Question = input.Question.Trim(),
            Answer = input.Answer.Trim(),
            Deck = string.IsNullOrWhiteSpace(input.Deck) ? "Default" : input.Deck.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _db.Cards.Add(card);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetCard), new { id = card.Id }, ToDto(card));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateCard(int id, CardInputDto input)
    {
        var card = await _db.Cards.FindAsync(id);
        if (card is null)
        {
            return NotFound();
        }

        card.Question = input.Question.Trim();
        card.Answer = input.Answer.Trim();
        card.Deck = string.IsNullOrWhiteSpace(input.Deck) ? "Default" : input.Deck.Trim();

        await _db.SaveChangesAsync();

        return Ok(ToDto(card));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteCard(int id)
    {
        var card = await _db.Cards.FindAsync(id);
        if (card is null)
        {
            return NotFound();
        }

        _db.Cards.Remove(card);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    private static CardDto ToDto(Card c) =>
        new(c.Id, c.Question, c.Answer, c.Deck, c.CreatedAt);
}
