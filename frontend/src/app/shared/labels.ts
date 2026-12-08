import { Pipe, PipeTransform } from '@angular/core';
import { RequestPriority, RequestStatus, StatusChangeOutcome } from '../api/models';

const LABELS: Record<RequestStatus | RequestPriority | StatusChangeOutcome, string> = {
  New: 'חדשה',
  InProgress: 'בטיפול',
  Waiting: 'ממתינה',
  Completed: 'הושלמה',
  Low: 'נמוכה',
  Medium: 'בינונית',
  High: 'גבוהה',
  Updated: 'עודכנה',
  NotFound: 'לא נמצאה',
  Conflict: 'שונתה בינתיים על ידי משתמש אחר',
  InvalidTransition: 'המעבר אינו מותר',
};

export function label(value: RequestStatus | RequestPriority | StatusChangeOutcome): string {
  return LABELS[value] ?? value;
}

@Pipe({ name: 'label' })
export class LabelPipe implements PipeTransform {
  transform(
    value: RequestStatus | RequestPriority | StatusChangeOutcome | null | undefined,
  ): string {
    return value ? label(value) : '';
  }
}
