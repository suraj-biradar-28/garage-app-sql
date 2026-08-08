import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatCardModule } from '@angular/material/card';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { AdminService } from '../../core/services/admin.service';
import { AdminBookingRow, AdminGarageRow, AdminStats, AdminUserRow } from '../../core/models/models';

@Component({
  selector: 'app-admin-dashboard',
  standalone: true,
  imports: [CommonModule, MatToolbarModule, MatCardModule, MatTableModule, MatButtonModule],
  template: `
    <mat-toolbar color="primary"><span>Admin Dashboard</span></mat-toolbar>

    <div class="page-container wide">
      <div class="stats" *ngIf="stats">
        <mat-card class="stat"><span>{{ stats.totalGarages }}</span>Total Garages</mat-card>
        <mat-card class="stat"><span>{{ stats.activeGarages }}</span>Active Garages</mat-card>
        <mat-card class="stat"><span>{{ stats.totalCustomers }}</span>Total Customers</mat-card>
        <mat-card class="stat"><span>{{ stats.todaysBookings }}</span>Today's Bookings</mat-card>
        <mat-card class="stat"><span>{{ stats.activeServices }}</span>Active Services</mat-card>
        <mat-card class="stat"><span>{{ stats.completedServices }}</span>Completed Services</mat-card>
        <mat-card class="stat"><span>{{ stats.averageRating }}</span>Average Rating</mat-card>
      </div>

      <h3>Garages Pending Approval</h3>
      <table mat-table [dataSource]="pendingGarages" class="mat-elevation-z1 full-width" *ngIf="pendingGarages.length > 0">
        <ng-container matColumnDef="name"><th mat-header-cell *matHeaderCellDef>Garage</th><td mat-cell *matCellDef="let g">{{ g.garageName }}</td></ng-container>
        <ng-container matColumnDef="owner"><th mat-header-cell *matHeaderCellDef>Owner</th><td mat-cell *matCellDef="let g">{{ g.ownerName }}</td></ng-container>
        <ng-container matColumnDef="city"><th mat-header-cell *matHeaderCellDef>City</th><td mat-cell *matCellDef="let g">{{ g.city }}</td></ng-container>
        <ng-container matColumnDef="action"><th mat-header-cell *matHeaderCellDef></th><td mat-cell *matCellDef="let g"><button mat-raised-button color="primary" (click)="approve(g)">Approve</button></td></ng-container>
        <tr mat-header-row *matHeaderRowDef="pendingCols"></tr>
        <tr mat-row *matRowDef="let row; columns: pendingCols;"></tr>
      </table>
      <p *ngIf="pendingGarages.length === 0" class="empty">No garages awaiting approval.</p>

      <h3>All Garages</h3>
      <table mat-table [dataSource]="allGarages" class="mat-elevation-z1 full-width">
        <ng-container matColumnDef="name"><th mat-header-cell *matHeaderCellDef>Garage</th><td mat-cell *matCellDef="let g">{{ g.garageName }}</td></ng-container>
        <ng-container matColumnDef="city"><th mat-header-cell *matHeaderCellDef>City</th><td mat-cell *matCellDef="let g">{{ g.city }}</td></ng-container>
        <ng-container matColumnDef="rating"><th mat-header-cell *matHeaderCellDef>Rating</th><td mat-cell *matCellDef="let g">★ {{ g.averageRating.toFixed(1) }}</td></ng-container>
        <ng-container matColumnDef="completed"><th mat-header-cell *matHeaderCellDef>Completed</th><td mat-cell *matCellDef="let g">{{ g.completedServices }}</td></ng-container>
        <ng-container matColumnDef="status"><th mat-header-cell *matHeaderCellDef>Status</th><td mat-cell *matCellDef="let g">{{ g.isActive ? 'Active' : 'Disabled' }}</td></ng-container>
        <ng-container matColumnDef="action">
          <th mat-header-cell *matHeaderCellDef></th>
          <td mat-cell *matCellDef="let g">
            <button mat-stroked-button color="warn" *ngIf="g.isActive" (click)="disable(g)">Disable</button>
            <button mat-stroked-button color="primary" *ngIf="!g.isActive" (click)="enable(g)">Enable</button>
          </td>
        </ng-container>
        <tr mat-header-row *matHeaderRowDef="allGaragesCols"></tr>
        <tr mat-row *matRowDef="let row; columns: allGaragesCols;"></tr>
      </table>

      <h3>Recent Bookings</h3>
      <table mat-table [dataSource]="bookings" class="mat-elevation-z1 full-width">
        <ng-container matColumnDef="number"><th mat-header-cell *matHeaderCellDef>Booking</th><td mat-cell *matCellDef="let b">{{ b.bookingNumber }}</td></ng-container>
        <ng-container matColumnDef="customer"><th mat-header-cell *matHeaderCellDef>Customer</th><td mat-cell *matCellDef="let b">{{ b.customerName }}</td></ng-container>
        <ng-container matColumnDef="garage"><th mat-header-cell *matHeaderCellDef>Garage</th><td mat-cell *matCellDef="let b">{{ b.garageName }}</td></ng-container>
        <ng-container matColumnDef="status"><th mat-header-cell *matHeaderCellDef>Status</th><td mat-cell *matCellDef="let b">{{ b.status }}</td></ng-container>
        <tr mat-header-row *matHeaderRowDef="bookingCols"></tr>
        <tr mat-row *matRowDef="let row; columns: bookingCols;"></tr>
      </table>

      <h3>Users</h3>
      <table mat-table [dataSource]="users" class="mat-elevation-z1 full-width">
        <ng-container matColumnDef="name"><th mat-header-cell *matHeaderCellDef>Name</th><td mat-cell *matCellDef="let u">{{ u.name }}</td></ng-container>
        <ng-container matColumnDef="role"><th mat-header-cell *matHeaderCellDef>Role</th><td mat-cell *matCellDef="let u">{{ u.role }}</td></ng-container>
        <ng-container matColumnDef="status"><th mat-header-cell *matHeaderCellDef>Status</th><td mat-cell *matCellDef="let u">{{ u.isActive ? 'Active' : 'Disabled' }}</td></ng-container>
        <ng-container matColumnDef="action"><th mat-header-cell *matHeaderCellDef></th><td mat-cell *matCellDef="let u"><button mat-stroked-button color="warn" *ngIf="u.isActive" (click)="disableUser(u)">Disable</button></td></ng-container>
        <tr mat-header-row *matHeaderRowDef="userCols"></tr>
        <tr mat-row *matRowDef="let row; columns: userCols;"></tr>
      </table>
    </div>
  `,
  styles: [`
    .wide { max-width: 900px; }
    .stats { display: flex; flex-wrap: wrap; gap: 12px; margin-bottom: 24px; }
    .stat { flex: 1 1 140px; padding: 12px; text-align: center; }
    .stat span { display: block; font-size: 1.5em; font-weight: 700; }
    table { margin-bottom: 24px; }
    .full-width { width: 100%; }
    .empty { color: #666; }
  `]
})
export class AdminDashboardComponent implements OnInit {
  stats: AdminStats | null = null;
  pendingGarages: AdminGarageRow[] = [];
  allGarages: AdminGarageRow[] = [];
  bookings: AdminBookingRow[] = [];
  users: AdminUserRow[] = [];

  pendingCols = ['name', 'owner', 'city', 'action'];
  allGaragesCols = ['name', 'city', 'rating', 'completed', 'status', 'action'];
  bookingCols = ['number', 'customer', 'garage', 'status'];
  userCols = ['name', 'role', 'status', 'action'];

  constructor(private admin: AdminService) {}

  ngOnInit(): void {
    this.refreshAll();
  }

  refreshAll(): void {
    this.admin.stats().subscribe(s => (this.stats = s));
    this.admin.garages(true).subscribe(g => (this.pendingGarages = g));
    this.admin.garages(false).subscribe(g => (this.allGarages = g));
    this.admin.bookings().subscribe(b => (this.bookings = b));
    this.admin.users().subscribe(u => (this.users = u));
  }

  approve(g: AdminGarageRow): void {
    this.admin.approveGarage(g.garageId).subscribe(() => this.refreshAll());
  }

  disable(g: AdminGarageRow): void {
    this.admin.disableGarage(g.garageId).subscribe(() => this.refreshAll());
  }

  enable(g: AdminGarageRow): void {
    this.admin.enableGarage(g.garageId).subscribe(() => this.refreshAll());
  }

  disableUser(u: AdminUserRow): void {
    this.admin.disableUser(u.userId).subscribe(() => this.refreshAll());
  }
}
