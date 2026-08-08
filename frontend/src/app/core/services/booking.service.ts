import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { BookingResponse, TrackResponse } from '../models/models';

@Injectable({ providedIn: 'root' })
export class BookingService {
  constructor(private http: HttpClient) {}

  book(garageId: number, latitude: number, longitude: number): Observable<BookingResponse> {
    return this.http.post<BookingResponse>(`${environment.apiUrl}/bookings`, {
      garageId,
      customerLatitude: latitude,
      customerLongitude: longitude
    });
  }

  track(bookingId: number, latitude?: number, longitude?: number): Observable<TrackResponse> {
    const params: Record<string, number> = {};
    if (latitude !== undefined) params['lat'] = latitude;
    if (longitude !== undefined) params['lng'] = longitude;
    return this.http.get<TrackResponse>(`${environment.apiUrl}/bookings/${bookingId}/track`, { params });
  }

  arrive(bookingId: number, latitude: number, longitude: number): Observable<{ status: string }> {
    return this.http.post<{ status: string }>(`${environment.apiUrl}/bookings/${bookingId}/arrive`, {
      customerLatitude: latitude,
      customerLongitude: longitude
    });
  }

  confirmArrival(bookingId: number): Observable<{ status: string }> {
    return this.http.post<{ status: string }>(`${environment.apiUrl}/bookings/${bookingId}/confirm-arrival`, {});
  }

  complete(bookingId: number): Observable<{ status: string; completedServices: number }> {
    return this.http.post<{ status: string; completedServices: number }>(`${environment.apiUrl}/bookings/${bookingId}/complete`, {});
  }

  review(bookingId: number, rating: number, comment?: string): Observable<{ garageRating: number }> {
    return this.http.post<{ garageRating: number }>(`${environment.apiUrl}/bookings/${bookingId}/review`, {
      bookingId, rating, comment
    });
  }
}
