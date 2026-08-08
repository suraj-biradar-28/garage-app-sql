import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule],
  template: `
    <div class="auth-page">
      <mat-card class="auth-form">
        <mat-card-header>
          <mat-card-title>Create Account</mat-card-title>
        </mat-card-header>
        <mat-card-content>
          <mat-form-field appearance="outline" class="full-width">
            <mat-label>Full name</mat-label>
            <input matInput [(ngModel)]="name" />
          </mat-form-field>

          <mat-form-field appearance="outline" class="full-width">
            <mat-label>Phone</mat-label>
            <input matInput [(ngModel)]="phone" />
          </mat-form-field>

          <mat-form-field appearance="outline" class="full-width">
            <mat-label>Email</mat-label>
            <input matInput type="email" [(ngModel)]="email" />
          </mat-form-field>

          <mat-form-field appearance="outline" class="full-width">
            <mat-label>Password</mat-label>
            <input matInput type="password" [(ngModel)]="password" />
          </mat-form-field>

          <mat-form-field appearance="outline" class="full-width">
            <mat-label>I am a</mat-label>
            <mat-select [(ngModel)]="role">
              <mat-option value="Customer">Customer</mat-option>
              <mat-option value="GarageOwner">Garage Owner</mat-option>
            </mat-select>
          </mat-form-field>

          <button mat-raised-button color="primary" class="full-width" (click)="submit()" [disabled]="loading">
            {{ loading ? 'Creating...' : 'Create Account' }}
          </button>
          <p class="error" *ngIf="error">{{ error }}</p>
          <p class="switch">Already have an account? <a routerLink="/login">Log in</a></p>
        </mat-card-content>
      </mat-card>
    </div>
  `,
  styles: [`
    .auth-page { display: flex; justify-content: center; padding: 60px 16px; }
    .auth-form { width: 100%; max-width: 380px; }
    .full-width { width: 100%; margin-bottom: 8px; }
    .error { color: #c62828; }
    .switch { text-align: center; }
  `]
})
export class RegisterComponent {
  name = '';
  phone = '';
  email = '';
  password = '';
  role = 'Customer';
  loading = false;
  error = '';

  constructor(private auth: AuthService, private router: Router) {}

  submit(): void {
    this.loading = true;
    this.error = '';
    this.auth.register({ name: this.name, phone: this.phone, email: this.email, password: this.password, role: this.role }).subscribe({
      next: res => {
        this.loading = false;
        if (res.role === 'GarageOwner') this.router.navigate(['/owner']);
        else this.router.navigate(['/']);
      },
      error: err => {
        this.loading = false;
        this.error = err?.error ?? 'Could not create account.';
      }
    });
  }
}
