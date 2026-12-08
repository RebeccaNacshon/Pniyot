import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { RequestDto } from '../../../api/models';
import { RequestsApi } from '../data-access/requests-api';
import { RequestsStore } from '../data-access/requests-store';
import { StatusChangeDialog } from './status-change-dialog';

const request: RequestDto = {
  id: 7,
  title: 'Work permit',
  organizationName: 'Org',
  status: 'New',
  priority: 'High',
  assignedTo: null,
  createdAt: '2026-01-01T00:00:00Z',
  updatedAt: '2026-01-01T00:00:00Z',
  version: 10,
};
const workflow = {
  New: ['InProgress', 'Completed'],
  InProgress: ['Waiting', 'Completed'],
  Waiting: ['InProgress', 'Completed'],
  Completed: [],
} as const;

describe('StatusChangeDialog', () => {
  const store = {
    workflow: signal<typeof workflow | null>(workflow),
    allowedFrom: (s: keyof typeof workflow) => [...workflow[s]],
    isFinal: (s: keyof typeof workflow) => workflow[s].length === 0,
    workflowFailed: signal(false),
    loadWorkflow: vi.fn(),
    changeStatus: vi.fn(),
    replaceItem: vi.fn(),
    reload: vi.fn(),
  };
  const api = { get: vi.fn() };
  const dialogRef = { close: vi.fn() };

  const render = async () => {
    TestBed.configureTestingModule({
      imports: [StatusChangeDialog],
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: request },
        { provide: MatDialogRef, useValue: dialogRef },
        { provide: RequestsStore, useValue: store },
        { provide: RequestsApi, useValue: api },
      ],
    });
    const fixture = TestBed.createComponent(StatusChangeDialog);
    await fixture.whenStable();
    return fixture;
  };
  const text = (el: HTMLElement) => el.textContent?.replace(/\s+/g, ' ') ?? '';
  const choose = async (fixture: Awaited<ReturnType<typeof render>>, status: string) => {
    const radio = [...(fixture.nativeElement as HTMLElement).querySelectorAll('mat-radio-button')]
      .find((r) => text(r as HTMLElement).includes(status))!
      .querySelector('input') as HTMLInputElement;
    radio.click();
    await fixture.whenStable();
  };
  const submit = async (fixture: Awaited<ReturnType<typeof render>>) => {
    const buttons = [
      ...(fixture.nativeElement as HTMLElement).querySelectorAll('mat-dialog-actions button'),
    ];
    (buttons[buttons.length - 1] as HTMLButtonElement).click();
    await fixture.whenStable();
  };

  beforeEach(() => vi.clearAllMocks());

  it('offers only transitions the workflow allows', async () => {
    const fixture = await render();
    const options = [
      ...(fixture.nativeElement as HTMLElement).querySelectorAll('mat-radio-button'),
    ].map((r) => text(r as HTMLElement).trim());
    expect(options).toEqual(['בטיפול', 'הושלמה']);
  });

  it('says the transitions are loading instead of calling the status final', async () => {
    store.workflow.set(null);
    try {
      const fixture = await render();
      const content = text(fixture.nativeElement as HTMLElement);
      expect(content).toContain('טוען את המעברים המותרים');
      expect(content).not.toContain('סופי');
    } finally {
      store.workflow.set(workflow);
    }
  });

  it('warns that a final status cannot be changed afterwards', async () => {
    const fixture = await render();
    expect(text(fixture.nativeElement)).not.toContain('סטטוס סופי');

    await choose(fixture, 'הושלמה');

    expect(text(fixture.nativeElement)).toContain('"הושלמה" הוא סטטוס סופי');
  });

  it('closes with the updated request on success', async () => {
    const updated = { ...request, status: 'InProgress' as const, version: 11 };
    store.changeStatus.mockReturnValue(of(updated));
    const fixture = await render();

    await choose(fixture, 'בטיפול');
    await submit(fixture);

    expect(store.changeStatus).toHaveBeenCalledWith(request, 'InProgress');
    expect(dialogRef.close).toHaveBeenCalledWith(updated);
  });

  it('on 409 loads the latest version, explains what changed and lets the user choose again', async () => {
    const latest = { ...request, status: 'InProgress' as const, version: 11 };
    store.changeStatus.mockReturnValue(
      throwError(
        () => new HttpErrorResponse({ status: 409, error: { status: 409, title: 'Conflict' } }),
      ),
    );
    api.get.mockReturnValue(of(latest));
    const fixture = await render();

    await choose(fixture, 'הושלמה');
    await submit(fixture);

    const el = fixture.nativeElement as HTMLElement;
    expect(api.get).toHaveBeenCalledWith(7);
    expect(store.replaceItem).toHaveBeenCalledWith(latest);
    expect(dialogRef.close).not.toHaveBeenCalled();
    expect(text(el)).toContain('העביר את הפנייה מהסטטוס "חדשה" לסטטוס "בטיפול"');
    expect(text(el)).toContain('החלה על הגרסה העדכנית');
    expect(
      [...el.querySelectorAll('mat-radio-button')].map((r) => text(r as HTMLElement).trim()),
    ).toEqual(['ממתינה', 'הושלמה']);
  });

  it('on 422 shows which transitions are allowed', async () => {
    store.changeStatus.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 422,
            error: {
              status: 422,
              title: 'Transition not allowed',
              detail: 'Status cannot change.',
              allowedStatuses: ['InProgress', 'Completed'],
            },
          }),
      ),
    );
    const fixture = await render();

    await choose(fixture, 'בטיפול');
    await submit(fixture);

    expect(text(fixture.nativeElement)).toContain('אפשר לעבור אל: בטיפול, הושלמה');
  });
});
