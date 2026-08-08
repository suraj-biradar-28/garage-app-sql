import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, MatCardModule, MatFormFieldModule, MatInputModule, MatButtonModule],
  template: `
    <div class="auth-page">
      <mat-card class="auth-form">
        <mat-card-header>
          <mat-card-title>Log In</mat-card-title>
        </mat-card-header>
        <mat-card-content>
          <mat-form-field appearance="outline" class="full-width">
            <mat-label>Email</mat-label>
            <input matInput type="email" [(ngModel)]="email" />
          </mat-form-field>

          <mat-form-field appearance="outline" class="full-width">
            <mat-label>Password</mat-label>
            <input matInput type="password" [(ngModel)]="password" (keyup.enter)="submit()" />
          </mat-form-field>

          <button mat-raised-button color="primary" class="full-width" (click)="submit()" [disabled]="loading">
            {{ loading ? 'Logging in...' : 'Log In' }}
          </button>
          <p class="error" *ngIf="error">{{ error }}</p>
          <p class="switch">No account? <a routerLink="/register">Register</a></p>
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
export class LoginComponent {
  email = '';
  password = '';
  loading = false;
  error = '';

  constructor(private auth: AuthService, private router: Router) {}

  submit(): void {
    this.loading = true;
    this.error = '';
    this.auth.login(this.email, this.password).subscribe({
      next: res => {
        this.loading = false;
        if (res.role === 'GarageOwner') this.router.navigate(['/owner']);
        else if (res.role === 'Admin') this.router.navigate(['/admin']);
        else this.router.navigate(['/']);
      },
      error: err => {
        this.loading = false;
        this.error = err?.error ?? 'Invalid credentials.';
      }
    });
  }
}
