import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA } from '@angular/material/dialog';
import { of } from 'rxjs';
import { RequestDetailsDto, RequestStatus, Workflow } from '../../../api/models';
import { RequestsApi } from '../data-access/requests-api';
import { RequestsStore } from '../data-access/requests-store';
import { RequestDetailsDialog } from './request-details-dialog';

const workflow: Workflow = {
  New: ['InProgress', 'Completed'],
  InProgress: ['Waiting', 'Completed'],
  Waiting: ['InProgress', 'Completed'],
  Completed: [],
};

function details(status: RequestStatus): RequestDetailsDto {
  return {
    id: 7,
    title: 'Work permit',
    organizationName: 'Org',
    description: 'Permit expires next month.',
    status,
    priority: 'High',
    assignedTo: null,
    createdAt: '2026-01-01T00:00:00Z',
    updatedAt: '2026-01-01T00:00:00Z',
    version: 10,
  };
}

describe('RequestDetailsDialog', () => {
  const render = async (status: RequestStatus, loaded: Workflow | null, failed = false) => {
    const store = {
      workflow: signal(loaded),
      workflowFailed: signal(failed),
      allowedFrom: (s: RequestStatus) => loaded?.[s] ?? [],
      canChangeFrom: (s: RequestStatus) => !loaded || (loaded[s] ?? []).length > 0,
      loadWorkflow: vi.fn(),
    };
    TestBed.configureTestingModule({
      imports: [RequestDetailsDialog],
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: { id: 7 } },
        { provide: RequestsStore, useValue: store },
        {
          provide: RequestsApi,
          useValue: { get: () => of(details(status)), history: () => of([]) },
        },
      ],
    });
    const fixture = TestBed.createComponent(RequestDetailsDialog);
    await fixture.whenStable();
    const host = fixture.nativeElement as HTMLElement;
    return {
      note: host.querySelector('.next')?.textContent?.replace(/\s+/g, ' ').trim() ?? '',
      changeButton: [...host.querySelectorAll('button')].find((b) =>
        b.textContent?.includes('שינוי סטטוס'),
      )!,
    };
  };

  it('lists the statuses an open request can move to', async () => {
    const { note, changeButton } = await render('New', workflow);
    expect(note).toBe('אפשר להעביר ל: בטיפול, הושלמה');
    expect(changeButton.disabled).toBe(false);
  });

  it('explains why a completed request cannot change', async () => {
    const { note, changeButton } = await render('Completed', workflow);
    expect(note).toContain('שהוא סופי');
    expect(changeButton.disabled).toBe(true);
  });

  it('says the workflow failed to load instead of showing an empty list', async () => {
    const { note } = await render('New', null, true);
    expect(note).toContain('לא הצלחנו לטעון את המעברים המותרים');
    expect(note).not.toContain('אפשר להעביר ל:');
  });
});
