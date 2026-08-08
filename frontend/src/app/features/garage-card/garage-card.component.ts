import { Component, EventEmitter, Input, Output } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatChipsModule } from '@angular/material/chips';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { GarageCard } from '../../core/models/models';
import { GarageService } from '../../core/services/garage.service';
import { BookingService } from '../../core/services/booking.service';
import { GeolocationService } from '../../core/services/geolocation.service';
import { NavigationService } from '../../core/services/navigation.service';
import { Router } from '@angular/router';

@Component({
  selector: 'app-garage-card',
  standalone: true,
  imports: [CommonModule, MatCardModule, MatButtonModule, MatIconModule, MatChipsModule, MatProgressSpinnerModule],
  template: `
    <mat-card class="garage-card" [class.full]="garage.isFull">
      <mat-card-header>
        <mat-card-title>{{ garage.garageName }}</mat-card-title>
        <mat-card-subtitle>
          <mat-icon class="star">star</mat-icon> {{ garage.rating.toFixed(1) }}
          &nbsp;&middot;&nbsp; {{ garage.completedServices | number }} completed services
        </mat-card-subtitle>
      </mat-card-header>

      <mat-card-content>
        <mat-chip-set *ngIf="!garage.activeBookingId">
          <mat-chip [color]="garage.isFull ? 'warn' : 'primary'" [highlighted]="true">
            {{ garage.isFull ? 'FULL' : (garage.availableCapacity + ' / ' + garage.totalCapacity + ' Available') }}
          </mat-chip>
        </mat-chip-set>

        <p class="distance">
          <mat-icon inline="true">place</mat-icon> {{ garage.distanceKm }} km
          &nbsp;&nbsp;
          <mat-icon inline="true">directions_car</mat-icon> {{ garage.estimatedMinutes }} min
        </p>

        <p class="error" *ngIf="errorMessage">{{ errorMessage }}</p>
      </mat-card-content>

      <mat-card-actions align="end">
        <a mat-stroked-button color="primary" [href]="'tel:' + garage.phone" (click)="onCallClicked()">
          <mat-icon>call</mat-icon> CALL
        </a>

        <button
          *ngIf="!garage.activeBookingId && garage.callInitiated && garage.canBook"
          mat-raised-button color="primary"
          (click)="onBook()"
          [disabled]="booking">
          <mat-spinner *ngIf="booking" diameter="18" class="inline-spinner"></mat-spinner>
          <span *ngIf="!booking">BOOK</span>
        </button>

        <button
          *ngIf="garage.activeBookingId"
          mat-raised-button color="accent"
          (click)="onTrack()">
          <mat-icon>near_me</mat-icon> TRACK
        </button>
      </mat-card-actions>
    </mat-card>
  `,
  styles: [`
    .garage-card { margin-bottom: 14px; }
    .garage-card.full { opacity: 0.75; }
    .star { color: #f5a623; vertical-align: text-bottom; }
    .distance { color: #555; margin-top: 8px; }
    .error { color: #c62828; margin-top: 8px; }
    .inline-spinner { display: inline-block; }
    mat-card-actions a, mat-card-actions button { margin-left: 8px; }
  `]
})
export class GarageCardComponent {
  @Input({ required: true }) garage!: GarageCard;
  @Output() booked = new EventEmitter<GarageCard>();

  booking = false;
  errorMessage = '';

  constructor(
    private garageService: GarageService,
    private bookingService: BookingService,
    private geo: GeolocationService,
    private nav: NavigationService,
    private router: Router
  ) {}

  /** Clicking CALL both opens the dialer AND registers server-side proof a call happened. */
  onCallClicked(): void {
    this.garageService.call(this.garage.garageId).subscribe({
      next: res => {
        this.garage.callInitiated = res.callInitiated;
        this.garage.canBook = res.canBook;
      },
      error: () => (this.errorMessage = 'Could not register the call. Please try booking again after calling.')
    });
  }

  onBook(): void {
    this.errorMessage = '';
    this.booking = true;
    this.geo.getCurrentPosition().subscribe({
      next: coords => {
        this.bookingService.book(this.garage.garageId, coords.latitude, coords.longitude).subscribe({
          next: result => {
            this.booking = false;
            this.garage.activeBookingId = result.bookingId;
            // Automatic navigation starts immediately after a confirmed booking (spec section 12/37).
            this.nav.startNavigation(result.garage.latitude, result.garage.longitude, coords.latitude, coords.longitude);
            this.booked.emit(this.garage);
            this.router.navigate(['/booking', result.bookingId]);
          },
          error: err => {
            this.booking = false;
            this.errorMessage = err?.error ?? 'Garage became full. Please try another garage.';
            if (err?.status === 409) {
              this.garage.canBook = false;
              this.garage.availableCapacity = 0;
            }
          }
        });
      },
      error: () => {
        this.booking = false;
        this.errorMessage = 'Location permission is required to book and navigate.';
      }
    });
  }

  onTrack(): void {
    if (this.garage.activeBookingId) {
      this.router.navigate(['/booking', this.garage.activeBookingId]);
    }
  }
}
