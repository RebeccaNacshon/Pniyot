import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { BulkStatusChangeResult } from '../../../api/models';
import { LabelPipe } from '../../../shared/labels';
import { StatusChip } from '../../../shared/ui/status-chip';

@Component({
  selector: 'app-bulk-result-dialog',
  imports: [MatDialogModule, MatButtonModule, MatIconModule, LabelPipe, StatusChip],
  template: `
    <h2 mat-dialog-title>
      {{ result.succeeded }} מתוך {{ result.requested }} הועברו לסטטוס {{ result.status | label }}
    </h2>
    <mat-dialog-content>
      @if (failures().length) {
        <p>
          {{
            failures().length === 1
              ? 'פנייה אחת לא עודכנה'
              : failures().length + ' פניות לא עודכנו'
          }}. כל השאר נשמרו.
        </p>
        <table class="failures">
          <thead>
            <tr>
              <th>מס׳</th>
              <th>הסיבה</th>
              <th>הסטטוס כעת</th>
            </tr>
          </thead>
          <tbody>
            @for (item of failures(); track item.id) {
              <tr>
                <td>{{ item.id }}</td>
                <td>
                  {{ item.outcome | label }}
                  @if (item.error) {
                    <span class="detail"> – {{ item.error }}</span>
                  }
                </td>
                <td>
                  @if (item.currentStatus) {
                    <app-status-chip [value]="item.currentStatus" />
                  } @else {
                    –
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        @if (hasConflicts()) {
          <p class="hint">
            שורות ש"שונו בינתיים על ידי משתמש אחר" רועננו ברשימה. בדקו אותן ובחרו אותן שוב כדי לנסות
            שוב.
          </p>
        }
      } @else {
        <p>כל הפניות שנבחרו עודכנו.</p>
      }
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-flat-button type="button" mat-dialog-close>סיום</button>
    </mat-dialog-actions>
  `,
  styles: `
    .failures {
      width: 100%;
      border-collapse: collapse;
    }
    th,
    td {
      text-align: start;
      padding: 6px 8px;
      border-bottom: 1px solid var(--mat-sys-outline-variant);
    }
    .detail,
    .hint {
      color: var(--mat-sys-on-surface-variant);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BulkResultDialog {
  protected readonly result = inject<BulkStatusChangeResult>(MAT_DIALOG_DATA);
  protected readonly failures = computed(() =>
    this.result.results.filter((r) => r.outcome !== 'Updated'),
  );
  protected readonly hasConflicts = computed(() =>
    this.failures().some((r) => r.outcome === 'Conflict'),
  );
}
