import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';

@Component({
  selector: 'app-error-state',
  imports: [MatIconModule, MatButtonModule],
  template: `
    <div class="state error" role="alert">
      <mat-icon aria-hidden="true">error</mat-icon>
      <h3>{{ title() }}</h3>
      <p>{{ message() }}</p>
      <button mat-flat-button type="button" (click)="retry.emit()">
        <mat-icon>refresh</mat-icon> לנסות שוב
      </button>
    </div>
  `,
  styleUrl: './state.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ErrorState {
  readonly title = input('לא הצלחנו לטעון את הבקשות');
  readonly message = input.required<string>();
  readonly retry = output<void>();
}
