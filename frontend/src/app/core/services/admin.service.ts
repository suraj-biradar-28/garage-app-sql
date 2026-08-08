import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AdminBookingRow, AdminGarageRow, AdminStats, AdminUserRow } from '../models/models';

@Injectable({ providedIn: 'root' })
export class AdminService {
  constructor(private http: HttpClient) {}

  stats(): Observable<AdminStats> {
    return this.http.get<AdminStats>(`${environment.apiUrl}/admin/stats`);
  }

  garages(pendingOnly = false): Observable<AdminGarageRow[]> {
    return this.http.get<AdminGarageRow[]>(`${environment.apiUrl}/admin/garages`, { params: { pendingOnly } });
  }

  approveGarage(garageId: number): Observable<{ garageId: number; isApproved: boolean }> {
    return this.http.post<{ garageId: number; isApproved: boolean }>(`${environment.apiUrl}/admin/garages/${garageId}/approve`, {});
  }

  disableGarage(garageId: number): Observable<{ garageId: number; isActive: boolean }> {
    return this.http.post<{ garageId: number; isActive: boolean }>(`${environment.apiUrl}/admin/garages/${garageId}/disable`, {});
  }

  enableGarage(garageId: number): Observable<{ garageId: number; isActive: boolean }> {
    return this.http.post<{ garageId: number; isActive: boolean }>(`${environment.apiUrl}/admin/garages/${garageId}/enable`, {});
  }

  users(): Observable<AdminUserRow[]> {
    return this.http.get<AdminUserRow[]>(`${environment.apiUrl}/admin/users`);
  }

  disableUser(userId: number): Observable<{ userId: number; isActive: boolean }> {
    return this.http.post<{ userId: number; isActive: boolean }>(`${environment.apiUrl}/admin/users/${userId}/disable`, {});
  }

  bookings(take = 50): Observable<AdminBookingRow[]> {
    return this.http.get<AdminBookingRow[]>(`${environment.apiUrl}/admin/bookings`, { params: { take } });
  }
}
