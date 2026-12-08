import { Injectable, inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';

@Injectable({ providedIn: 'root' })
export class Notifier {
  private readonly snackBar = inject(MatSnackBar);

  success(message: string): void {
    this.snackBar.open(message, 'אישור', { duration: 3000 });
  }

  info(message: string): void {
    this.snackBar.open(message, 'אישור', { duration: 5000 });
  }

  error(message: string): void {
    this.snackBar.open(message, 'סגירה', { duration: 8000, politeness: 'assertive' });
  }
}
