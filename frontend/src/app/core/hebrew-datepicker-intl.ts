import { Injectable } from '@angular/core';
import { MatDatepickerIntl } from '@angular/material/datepicker';

@Injectable()
export class HebrewDatepickerIntl extends MatDatepickerIntl {
  override calendarLabel = 'לוח שנה';
  override openCalendarLabel = 'פתיחת לוח השנה';
  override closeCalendarLabel = 'סגירת לוח השנה';
  override prevMonthLabel = 'החודש הקודם';
  override nextMonthLabel = 'החודש הבא';
  override prevYearLabel = 'השנה הקודמת';
  override nextYearLabel = 'השנה הבאה';
  override prevMultiYearLabel = '24 השנים הקודמות';
  override nextMultiYearLabel = '24 השנים הבאות';
  override switchToMonthViewLabel = 'בחירת תאריך';
  override switchToMultiYearViewLabel = 'בחירת חודש ושנה';
  override startDateLabel = 'תאריך התחלה';
  override endDateLabel = 'תאריך סיום';
  override comparisonDateLabel = 'טווח להשוואה';

  override formatYearRange(start: string, end: string): string {
    return `${start} – ${end}`;
  }

  override formatYearRangeLabel(start: string, end: string): string {
    return `${start} עד ${end}`;
  }
}
