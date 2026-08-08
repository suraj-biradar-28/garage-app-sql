import { Injectable } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from './auth.service';

export interface AvailabilityUpdate {
  garageId: number;
  available: number;
  total: number;
}

@Injectable({ providedIn: 'root' })
export class RealtimeService {
  private connection?: signalR.HubConnection;
  availabilityChanged$ = new Subject<AvailabilityUpdate>();
  customerArrived$ = new Subject<{ bookingId: number; customerName: string; bookingNumber: string }>();

  constructor(private auth: AuthService) {}

  connect(): void {
    if (this.connection) return;

    this.connection = new signalR.HubConnectionBuilder()
      .withUrl(environment.hubUrl, { accessTokenFactory: () => this.auth.token ?? '' })
      .withAutomaticReconnect()
      .build();

    this.connection.on('AvailabilityChanged', (data: AvailabilityUpdate) => this.availabilityChanged$.next(data));
    this.connection.on('CustomerArrived', (data: { bookingId: number; customerName: string; bookingNumber: string }) =>
      this.customerArrived$.next(data));

    this.connection.start().catch(err => console.error('SignalR connection failed', err));
  }

  joinGarageGroup(garageId: number): void {
    this.connection?.invoke('JoinGarageGroup', garageId).catch(err => console.error(err));
  }

  leaveGarageGroup(garageId: number): void {
    this.connection?.invoke('LeaveGarageGroup', garageId).catch(err => console.error(err));
  }
}
