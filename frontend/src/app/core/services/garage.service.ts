import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CallResponse, GarageCard, GarageDashboard, GarageDetail } from '../models/models';

export interface CreateGarageRequest {
  garageName: string;
  phone: string;
  address: string;
  city: string;
  state: string;
  pincode: string;
  latitude: number;
  longitude: number;
}

@Injectable({ providedIn: 'root' })
export class GarageService {
  constructor(private http: HttpClient) {}

  nearby(latitude: number, longitude: number, radius = 15): Observable<GarageCard[]> {
    return this.http.get<GarageCard[]>(`${environment.apiUrl}/garages/nearby`, {
      params: { latitude, longitude, radius }
    });
  }

  call(garageId: number): Observable<CallResponse> {
    return this.http.post<CallResponse>(`${environment.apiUrl}/garages/${garageId}/call`, {});
  }

  ownerDashboard(garageId: number): Observable<GarageDashboard> {
    return this.http.get<GarageDashboard>(`${environment.apiUrl}/garages/${garageId}/dashboard`);
  }

  createGarage(payload: CreateGarageRequest): Observable<GarageDetail> {
    return this.http.post<GarageDetail>(`${environment.apiUrl}/garages`, payload);
  }

  myGarages(): Observable<GarageDetail[]> {
    return this.http.get<GarageDetail[]>(`${environment.apiUrl}/garages/mine`);
  }

  updateGarage(garageId: number, payload: Partial<{ garageName: string; phone: string; address: string; isOpen: boolean }>): Observable<GarageDetail> {
    return this.http.patch<GarageDetail>(`${environment.apiUrl}/garages/${garageId}`, payload);
  }
}
