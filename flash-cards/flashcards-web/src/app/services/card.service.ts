import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Card, CardInput } from '../models/card.model';

@Injectable({ providedIn: 'root' })
export class CardService {
  private readonly baseUrl = 'http://localhost:5089/api/cards';

  constructor(private http: HttpClient) {}

  getCards(deck?: string): Observable<Card[]> {
    const url = deck ? `${this.baseUrl}?deck=${encodeURIComponent(deck)}` : this.baseUrl;
    return this.http.get<Card[]>(url);
  }

  getCard(id: number): Observable<Card> {
    return this.http.get<Card>(`${this.baseUrl}/${id}`);
  }

  createCard(input: CardInput): Observable<Card> {
    return this.http.post<Card>(this.baseUrl, input);
  }

  updateCard(id: number, input: CardInput): Observable<Card> {
    return this.http.put<Card>(`${this.baseUrl}/${id}`, input);
  }

  deleteCard(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
