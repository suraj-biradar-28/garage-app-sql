import { Component, OnDestroy, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Subscription } from 'rxjs';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatChipsModule } from '@angular/material/chips';
import { GarageService, CreateGarageRequest } from '../../core/services/garage.service';
import { BookingService } from '../../core/services/booking.service';
import { RealtimeService } from '../../core/services/realtime.service';
import { GarageDashboard, GarageDetail } from '../../core/models/models';
import { LocationPickerComponent, PickedLocation } from '../../shared/location-picker/location-picker.component';

@Component({
  selector: 'app-garage-dashboard',
  standalone: true,
  imports: [CommonModule, FormsModule, MatToolbarModule, MatCardModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatChipsModule, LocationPickerComponent],
  template: `
    <mat-toolbar color="primary"><span>Garage Dashboard</span></mat-toolbar>

    <div class="page-container">
      <!-- Onboarding form, shown if the owner has no garage yet -->
      <mat-card class="onboarding" *ngIf="!loadingGarages && myGarages.length === 0">
        <mat-card-header><mat-card-title>Register your garage</mat-card-title></mat-card-header>
        <mat-card-content>
          <p class="hint">Four service slots are created automatically - you can't add a 5th or 6th.</p>

          <mat-form-field appearance="outline" class="full-width">
            <mat-label>Garage name</mat-label>
            <input matInput [(ngModel)]="form.garageName" />
          </mat-form-field>
          <mat-form-field appearance="outline" class="full-width">
            <mat-label>Phone</mat-label>
            <input matInput [(ngModel)]="form.phone" />
          </mat-form-field>

          <app-location-picker
            [initialLatitude]="19.0760" [initialLongitude]="72.8777" [initialZoom]="5"
            (locationPicked)="onLocationPicked($event)">
          </app-location-picker>

          <mat-form-field appearance="outline" class="full-width">
            <mat-label>Address</mat-label>
            <input matInput [(ngModel)]="form.address" placeholder="Auto-filled from the map above - editable" />
          </mat-form-field>
          <mat-form-field appearance="outline" class="full-width">
            <mat-label>City</mat-label>
            <input matInput [(ngModel)]="form.city" />
          </mat-form-field>
          <mat-form-field appearance="outline" class="full-width">
            <mat-label>State</mat-label>
            <input matInput [(ngModel)]="form.state" />
          </mat-form-field>
          <mat-form-field appearance="outline" class="full-width">
            <mat-label>Pincode</mat-label>
            <input matInput [(ngModel)]="form.pincode" />
          </mat-form-field>

          <button mat-raised-button color="primary" class="full-width" (click)="createGarage()" [disabled]="creating">
            {{ creating ? 'Submitting...' : 'Submit for approval' }}
          </button>
          <p class="error" *ngIf="error">{{ error }}</p>
        </mat-card-content>
      </mat-card>

      <div *ngIf="selectedGarage && !dashboard" class="status">Loading slots...</div>

      <mat-card *ngIf="myGarages.length > 0 && !dashboard && !selectedGarage">
        <mat-card-content>
          <p *ngFor="let g of myGarages">
            <strong>{{ g.garageName }}</strong> &mdash;
            {{ g.isApproved ? 'Approved' : 'Pending admin approval' }}
            <button mat-button color="primary" (click)="openDashboard(g)">View Slots</button>
          </p>
        </mat-card-content>
      </mat-card>

      <div class="slots" *ngIf="dashboard">
        <h3>{{ dashboard.garageName }}</h3>
        <mat-chip-set class="summary-chips">
          <mat-chip color="primary" [highlighted]="true">Available: {{ dashboard.available }}</mat-chip>
          <mat-chip color="warn" [highlighted]="true">Engaged: {{ dashboard.engaged }}</mat-chip>
          <mat-chip>Total: {{ dashboard.total }}</mat-chip>
        </mat-chip-set>

        <mat-card class="slot-card" *ngFor="let slot of dashboard.slots" [class]="slot.status.toLowerCase()">
          <mat-card-content>
            <div class="slot-header">Slot {{ slot.slotNumber }} &mdash; {{ slot.status }}</div>

            <div *ngIf="slot.status !== 'FREE'" class="slot-body">
              <div>{{ slot.customerName }}</div>
              <div class="booking-number">{{ slot.bookingNumber }}</div>
              <div class="booking-status">{{ slot.bookingStatus }}</div>

              <button mat-raised-button color="primary" *ngIf="slot.bookingStatus === 'ARRIVED'" (click)="confirmArrival(slot.bookingId!)">
                CONFIRM ARRIVAL
              </button>
              <button mat-raised-button color="accent" *ngIf="slot.status === 'ENGAGED'" (click)="completeService(slot.bookingId!)">
                SERVICE COMPLETED
              </button>
            </div>
          </mat-card-content>
        </mat-card>
      </div>
    </div>
  `,
  styles: [`
    .full-width { width: 100%; margin-bottom: 8px; }
    .half-width { width: calc(50% - 4px); margin-bottom: 8px; }
    .half-width:first-of-type { margin-right: 8px; }
    .hint { color: #666; font-size: 0.9em; }
    .error { color: #c62828; }
    .summary-chips { margin-bottom: 12px; }
    .slot-card { margin-bottom: 10px; }
    .slot-card.free { background: #f1f8f2; }
    .slot-card.reserved { background: #fff8e1; }
    .slot-card.engaged { background: #ffebee; }
    .slot-header { font-weight: 700; margin-bottom: 6px; }
    .booking-number, .booking-status { color: #666; font-size: 0.9em; }
    .status { color: #666; padding: 24px 0; text-align: center; }
    .slot-body button { margin-top: 8px; margin-right: 8px; }
  `]
})
export class GarageDashboardComponent implements OnInit, OnDestroy {
  myGarages: GarageDetail[] = [];
  loadingGarages = true;
  selectedGarage: GarageDetail | null = null;
  dashboard: GarageDashboard | null = null;
  creating = false;
  error = '';
  private sub = new Subscription();

  form: CreateGarageRequest = {
    garageName: '', phone: '', address: '', city: '', state: '', pincode: '', latitude: 0, longitude: 0
  };

  constructor(
    private garageService: GarageService,
    private bookingService: BookingService,
    private realtime: RealtimeService
  ) {}

  ngOnInit(): void {
    this.realtime.connect();
    this.loadGarages();

    this.sub.add(
      this.realtime.customerArrived$.subscribe(() => {
        if (this.selectedGarage) this.refreshDashboard();
      })
    );
    this.sub.add(
      this.realtime.availabilityChanged$.subscribe(update => {
        if (this.selectedGarage && update.garageId === this.selectedGarage.garageId) {
          this.refreshDashboard();
        }
      })
    );
  }

  ngOnDestroy(): void {
    this.sub.unsubscribe();
  }

  loadGarages(): void {
    this.loadingGarages = true;
    this.garageService.myGarages().subscribe({
      next: garages => {
        this.myGarages = garages;
        this.loadingGarages = false;
        if (garages.length === 1) this.openDashboard(garages[0]);
      },
      error: () => (this.loadingGarages = false)
    });
  }

  createGarage(): void {
    if (!this.form.latitude || !this.form.longitude) {
      this.error = "Please pick the garage's location on the map above.";
      return;
    }

    this.creating = true;
    this.error = '';
    this.garageService.createGarage(this.form).subscribe({
      next: () => {
        this.creating = false;
        this.loadGarages();
      },
      error: err => {
        this.creating = false;
        this.error = err?.error ?? 'Could not register garage.';
      }
    });
  }

  /** Fills in coordinates immediately, and address/city/state/pincode once reverse-geocoding resolves - all still editable before submit. */
  onLocationPicked(location: PickedLocation): void {
    this.form.latitude = location.latitude;
    this.form.longitude = location.longitude;
    if (location.address) this.form.address = location.address;
    if (location.city) this.form.city = location.city;
    if (location.state) this.form.state = location.state;
    if (location.postcode) this.form.pincode = location.postcode;
  }

  openDashboard(g: GarageDetail): void {
    this.selectedGarage = g;
    this.realtime.joinGarageGroup(g.garageId);
    this.refreshDashboard();
  }

  refreshDashboard(): void {
    if (!this.selectedGarage) return;
    this.garageService.ownerDashboard(this.selectedGarage.garageId).subscribe(d => (this.dashboard = d));
  }

  confirmArrival(bookingId: number): void {
    this.bookingService.confirmArrival(bookingId).subscribe(() => this.refreshDashboard());
  }

  completeService(bookingId: number): void {
    this.bookingService.complete(bookingId).subscribe(() => this.refreshDashboard());
  }
}
