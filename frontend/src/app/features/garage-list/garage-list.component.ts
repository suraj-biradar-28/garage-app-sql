import { Component, OnDestroy, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Subscription } from 'rxjs';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { GarageCard } from '../../core/models/models';
import { GarageService } from '../../core/services/garage.service';
import { GeolocationService } from '../../core/services/geolocation.service';
import { RealtimeService } from '../../core/services/realtime.service';
import { AuthService } from '../../core/services/auth.service';
import { GarageCardComponent } from '../garage-card/garage-card.component';
import { Router } from '@angular/router';

@Component({
  selector: 'app-garage-list',
  standalone: true,
  imports: [CommonModule, MatToolbarModule, MatButtonModule, MatIconModule, MatProgressSpinnerModule, GarageCardComponent],
  template: `
    <mat-toolbar color="primary">
      <span>Nearby Garages</span>
      <span class="spacer"></span>
      <button mat-icon-button (click)="logout()" aria-label="Log out">
        <mat-icon>logout</mat-icon>
      </button>
    </mat-toolbar>

    <div class="page-container">
      <div *ngIf="loading" class="status">
        <mat-spinner diameter="32"></mat-spinner>
        <p>Finding garages near you...</p>
      </div>

      <div *ngIf="locationError" class="status error">
        <p>{{ locationError }}</p>
        <button mat-stroked-button color="primary" (click)="loadGarages()">Retry</button>
      </div>

      <app-garage-card
        *ngFor="let g of garages"
        [garage]="g"
        (booked)="onBooked($event)">
      </app-garage-card>

      <div *ngIf="!loading && !locationError && garages.length === 0" class="status">
        No garages found nearby right now.
      </div>
    </div>
  `,
  styles: [`
    .spacer { flex: 1 1 auto; }
    .status { text-align: center; color: #666; padding: 32px 0; }
    .status.error { color: #c62828; }
  `]
})
export class GarageListComponent implements OnInit, OnDestroy {
  garages: GarageCard[] = [];
  loading = false;
  locationError = '';
  private sub = new Subscription();

  constructor(
    private garageService: GarageService,
    private geo: GeolocationService,
    private realtime: RealtimeService,
    private auth: AuthService,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.realtime.connect();
    this.loadGarages();

    this.sub.add(
      this.realtime.availabilityChanged$.subscribe(update => {
        const card = this.garages.find(g => g.garageId === update.garageId);
        if (card) {
          card.availableCapacity = update.available;
          card.totalCapacity = update.total;
          card.isFull = update.available <= 0;
          if (card.isFull) card.canBook = false;
        }
      })
    );
  }

  ngOnDestroy(): void {
    this.garages.forEach(g => this.realtime.leaveGarageGroup(g.garageId));
    this.sub.unsubscribe();
  }

  loadGarages(): void {
    this.loading = true;
    this.locationError = '';

    this.geo.getCurrentPosition().subscribe({
      next: coords => {
        this.garageService.nearby(coords.latitude, coords.longitude).subscribe({
          next: garages => {
            this.garages = garages;
            this.loading = false;
            garages.forEach(g => this.realtime.joinGarageGroup(g.garageId));
          },
          error: () => {
            this.loading = false;
            this.locationError = 'Could not load nearby garages. Please try again.';
          }
        });
      },
      error: () => {
        this.loading = false;
        this.locationError = 'Location permission is required to find nearby garages.';
      }
    });
  }

  onBooked(_garage: GarageCard): void {
    // Booking flow already navigates to /booking/:id from the card component.
  }

  logout(): void {
    this.auth.logout();
    this.router.navigate(['/login']);
  }
}
