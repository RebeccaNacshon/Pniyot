import { Injectable } from '@angular/core';
import { MatPaginatorIntl } from '@angular/material/paginator';

@Injectable()
export class HebrewPaginatorIntl extends MatPaginatorIntl {
  override itemsPerPageLabel = 'שורות בעמוד:';
  override nextPageLabel = 'העמוד הבא';
  override previousPageLabel = 'העמוד הקודם';
  override firstPageLabel = 'העמוד הראשון';
  override lastPageLabel = 'העמוד האחרון';

  override getRangeLabel = (page: number, pageSize: number, length: number): string => {
    if (length === 0) return 'אין תוצאות';
    const from = page * pageSize + 1;
    const to = Math.min(length, (page + 1) * pageSize);
    return `${from.toLocaleString('he-IL')}–${to.toLocaleString('he-IL')} מתוך ${length.toLocaleString('he-IL')}`;
  };
}
