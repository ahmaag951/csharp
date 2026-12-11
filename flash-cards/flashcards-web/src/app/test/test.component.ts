import { Component, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { CardService } from '../services/card.service';
import { Card } from '../models/card.model';

@Component({
  selector: 'app-test',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './test.component.html',
  styleUrl: './test.component.css'
})
export class TestComponent implements OnInit {
  cards = signal<Card[]>([]);
  index = signal(0);
  flipped = signal(false);
  loading = signal(false);
  error = signal<string | null>(null);

  current = computed(() => this.cards()[this.index()] ?? null);

  constructor(private cardService: CardService) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.cardService.getCards().subscribe({
      next: cards => {
        this.cards.set(this.shuffle(cards));
        this.index.set(0);
        this.flipped.set(false);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Could not load cards. Is the API running on http://localhost:5089?');
        this.loading.set(false);
      }
    });
  }

  flip(): void {
    this.flipped.update(v => !v);
  }

  next(): void {
    if (this.index() < this.cards().length - 1) {
      this.index.update(i => i + 1);
      this.flipped.set(false);
    }
  }

  prev(): void {
    if (this.index() > 0) {
      this.index.update(i => i - 1);
      this.flipped.set(false);
    }
  }

  shuffleDeck(): void {
    this.cards.set(this.shuffle(this.cards()));
    this.index.set(0);
    this.flipped.set(false);
  }

  private shuffle(cards: Card[]): Card[] {
    const copy = [...cards];
    for (let i = copy.length - 1; i > 0; i--) {
      const j = Math.floor(Math.random() * (i + 1));
      [copy[i], copy[j]] = [copy[j], copy[i]];
    }
    return copy;
  }
}
