import { TestBed } from '@angular/core/testing';
import { StatusColumns3d } from './status-columns-3d';

describe('StatusColumns3d', () => {
  it('without WebGL (as in jsdom) stays hidden and throws nothing', async () => {
    const fixture = TestBed.createComponent(StatusColumns3d);
    fixture.componentRef.setInput('rows', [
      { status: 'New', count: 10 },
      { status: 'Completed', count: 30 },
    ]);
    await fixture.whenStable();

    const canvas: HTMLCanvasElement = fixture.nativeElement.querySelector('canvas');
    expect(canvas.getAttribute('aria-hidden')).toBe('true');
    expect(canvas.classList.contains('ready')).toBe(false);
  });
});
