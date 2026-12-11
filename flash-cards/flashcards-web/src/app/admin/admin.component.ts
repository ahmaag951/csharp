import { Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { CardService } from '../services/card.service';
import { Card, CardInput } from '../models/card.model';

@Component({
  selector: 'app-admin',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './admin.component.html',
  styleUrl: './admin.component.css'
})
export class AdminComponent implements OnInit {
  cards = signal<Card[]>([]);
  loading = signal(false);
  error = signal<string | null>(null);

  editingId: number | null = null;
  form: CardInput = { question: '', answer: '', deck: 'Default' };

  constructor(private cardService: CardService) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.cardService.getCards().subscribe({
      next: cards => {
        this.cards.set(cards);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Could not load cards. Is the API running on http://localhost:5089?');
        this.loading.set(false);
      }
    });
  }

  save(): void {
    if (!this.form.question.trim() || !this.form.answer.trim()) {
      this.error.set('Question and answer are required.');
      return;
    }

    const payload: CardInput = {
      question: this.form.question.trim(),
      answer: this.form.answer.trim(),
      deck: this.form.deck.trim() || 'Default'
    };

    const request$ = this.editingId
      ? this.cardService.updateCard(this.editingId, payload)
      : this.cardService.createCard(payload);

    request$.subscribe({
      next: () => {
        this.resetForm();
        this.load();
      },
      error: () => this.error.set('Save failed.')
    });
  }

  edit(card: Card): void {
    this.editingId = card.id;
    this.form = { question: card.question, answer: card.answer, deck: card.deck };
    this.error.set(null);
  }

  remove(card: Card): void {
    if (!confirm(`Delete this card?\n\nQ: ${card.question}`)) {
      return;
    }
    this.cardService.deleteCard(card.id).subscribe({
      next: () => this.load(),
      error: () => this.error.set('Delete failed.')
    });
  }

  resetForm(): void {
    this.editingId = null;
    this.form = { question: '', answer: '', deck: 'Default' };
    this.error.set(null);
  }
}
