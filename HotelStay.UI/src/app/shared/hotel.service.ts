import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface HotelRoom {
  roomType: string;
  perNightRate: number;
  totalPrice: number;
  cancellationPolicy: string;
  providerName: string;
  amenities?: string[];
  starRating?: number;
}

@Injectable({ providedIn: 'root' })
export class HotelService {
  private base = '';
  constructor(private http: HttpClient) { }

  search(destination: string, checkIn: Date, checkOut: Date, roomType: string | null): Observable<HotelRoom[]> {
    let params = new HttpParams()
      .set('destination', destination)
      .set('checkIn', checkIn.toISOString().slice(0,10))
      .set('checkOut', checkOut.toISOString().slice(0,10));
    if (roomType) params = params.set('roomType', roomType);
    return this.http.get<HotelRoom[]>(`${this.base}/hotels/search`, { params });
  }

  book(payload: any) {
    return this.http.post(`${this.base}/hotels/book`, payload);
  }

  status(reference: string) {
    return this.http.get(`${this.base}/hotels/booking/${reference}`);
  }
}
