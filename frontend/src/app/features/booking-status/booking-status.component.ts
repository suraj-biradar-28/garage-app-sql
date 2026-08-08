import { Component, OnDestroy, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { Subscription, interval } from 'rxjs';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatChipsModule } from '@angular/material/chips';
import { BookingService } from '../../core/services/booking.service';
import { GeolocationService } from '../../core/services/geolocation.service';
import { NavigationService } from '../../core/services/navigation.service';
import { TrackResponse } from '../../core/models/models';

const STATUS_LABELS: Record<string, string> = {
  BOOKED: 'Booked',
  ON_THE_WAY: 'On the way',
  ARRIVED: 'Arrived',
  ENGAGED: 'Service in progress',
  SERVICE_COMPLETED: 'Completed',
  CANCELLED: 'Cancelled'
};

@Component({
  selector: 'app-booking-status',
  standalone: true,
  imports: [CommonModule, FormsModule, MatCardModule, MatButtonModule, MatIconModule, MatChipsModule],
  template: `
    <div class="page-container" *ngIf="track">
      <mat-card>
        <mat-card-header>
          <mat-card-title>Booking Confirmed</mat-card-title>
        </mat-card-header>
        <mat-card-content>
          <mat-chip-set>
            <mat-chip color="primary" [highlighted]="true">{{ statusLabel }}</mat-chip>
          </mat-chip-set>

          <div class="info" *ngIf="track.status !== 'SERVICE_COMPLETED'">
            <div><mat-icon inline="true">directions_car</mat-icon> Distance: {{ track.distanceKm }} km</div>
            <div><mat-icon inline="true">schedule</mat-icon> ETA: {{ track.estimatedMinutes }} minutes</div>
          </div>

          <button mat-raised-button color="primary" class="full-width"
                  *ngIf="track.status === 'BOOKED' || track.status === 'ON_THE_WAY'" (click)="openMap()">
            <mat-icon>map</mat-icon> TRACK GARAGE ON MAP
          </button>

          <button mat-stroked-button color="primary" class="full-width" *ngIf="canConfirmArrival" (click)="confirmArrived()">
            I'VE ARRIVED
          </button>
          <p class="hint" *ngIf="nearGarageHint">You appear to have reached the garage.</p>

          <div class="review" *ngIf="track.status === 'SERVICE_COMPLETED' && !reviewSubmitted">
            <h3>How was your experience?</h3>
            <div class="stars">
              <mat-icon *ngFor="let s of [1,2,3,4,5]" (click)="rating = s" [class.active]="s <= rating">star</mat-icon>
            </div>
            <textarea class="full-width" rows="3" [(ngModel)]="comment" placeholder="Tell us more (optional)"></textarea>
            <button mat-raised-button color="primary" class="full-width" (click)="submitReview()" [disabled]="rating === 0">
              SUBMIT REVIEW
            </button>
          </div>

          <p class="thanks" *ngIf="reviewSubmitted">Thanks for your review!</p>
        </mat-card-content>
      </mat-card>
    </div>
  `,
  styles: [`
    .info div { margin: 8px 0; }
    .full-width { width: 100%; margin-top: 12px; }
    .hint { color: #2e7d32; }
    .stars mat-icon { font-size: 2em; height: 1em; width: 1em; color: #ccc; cursor: pointer; }
    .stars mat-icon.active { color: #f5a623; }
    textarea { margin: 12px 0; padding: 8px; }
    .thanks { color: #2e7d32; text-align: center; }
  `]
})
export class BookingStatusComponent implements OnInit, OnDestroy {
  bookingId!: number;
  track?: TrackResponse;
  rating = 0;
  comment = '';
  reviewSubmitted = false;
  nearGarageHint = false;

  private pollSub?: Subscription;

  constructor(
    private route: ActivatedRoute,
    private bookingService: BookingService,
    private geo: GeolocationService,
    private nav: NavigationService
  ) {}

  get statusLabel(): string {
    return this.track ? (STATUS_LABELS[this.track.status] ?? this.track.status) : '';
  }

  get canConfirmArrival(): boolean {
    return !!this.track && (this.track.status === 'BOOKED' || this.track.status === 'ON_THE_WAY');
  }

  ngOnInit(): void {
    this.bookingId = Number(this.route.snapshot.paramMap.get('id'));
    this.poll();
    this.pollSub = interval(8000).subscribe(() => this.poll());
  }

  ngOnDestroy(): void {
    this.pollSub?.unsubscribe();
  }

  private poll(): void {
    this.geo.getCurrentPosition().subscribe(coords => {
      this.bookingService.track(this.bookingId, coords.latitude, coords.longitude).subscribe(t => {
        this.track = t;
        // Client-side hint only - the server independently re-verifies proximity
        // when /arrive is actually called (spec section 16).
        this.nearGarageHint = t.distanceKm * 1000 <= 150;
      });
    });
  }

  openMap(): void {
    if (!this.track) return;
    this.geo.getCurrentPosition().subscribe(coords => {
      this.nav.startNavigation(this.track!.garageLatitude, this.track!.garageLongitude, coords.latitude, coords.longitude);
    });
  }

  confirmArrived(): void {
    this.geo.getCurrentPosition().subscribe({
      next: coords => {
        this.bookingService.arrive(this.bookingId, coords.latitude, coords.longitude).subscribe({
          next: () => this.poll(),
          error: err => alert(err?.error ?? 'You do not appear to be at the garage yet.')
        });
      },
      error: () => alert('Location permission is required to confirm arrival.')
    });
  }

  submitReview(): void {
    this.bookingService.review(this.bookingId, this.rating, this.comment).subscribe(() => {
      this.reviewSubmitted = true;
    });
  }
}
