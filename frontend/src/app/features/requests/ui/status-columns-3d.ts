import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  effect,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { RequestStatus } from '../../../api/models';
import type { StatusColumnsScene } from './status-columns-scene';

export interface StatusCount {
  status: RequestStatus;
  count: number;
}

@Component({
  selector: 'app-status-columns-3d',
  template: `<canvas #canvas aria-hidden="true" [class.ready]="ready()"></canvas>`,
  host: { '[class.unsupported]': 'unsupported()' },
  styles: `
    :host {
      display: block;
      height: 150px;
    }
    :host(.unsupported) {
      display: none;
    }
    canvas {
      display: block;
      width: 100%;
      height: 100%;
      opacity: 0;
      transition: opacity 300ms ease-out;
    }
    canvas.ready {
      opacity: 1;
    }
    @media (prefers-reduced-motion: reduce) {
      canvas {
        transition: none;
      }
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StatusColumns3d {
  readonly rows = input.required<readonly StatusCount[]>();
  readonly rendered = output<void>();

  private readonly canvas = viewChild.required<ElementRef<HTMLCanvasElement>>('canvas');
  protected readonly ready = signal(false);
  protected readonly unsupported = signal(false);

  private scene?: StatusColumnsScene;
  private destroyed = false;

  constructor() {
    inject(DestroyRef).onDestroy(() => {
      this.destroyed = true;
      this.scene?.dispose();
    });

    afterNextRender(() => void this.init());

    effect(() => {
      const rows = this.rows();
      this.scene?.setRows(rows);
    });
  }

  private async init(): Promise<void> {
    if (!supportsWebGl()) {
      this.unsupported.set(true);
      return;
    }
    try {
      const { StatusColumnsScene } = await import('./status-columns-scene');
      if (this.destroyed) return;
      const reduceMotion = matchMedia('(prefers-reduced-motion: reduce)').matches;
      this.scene = new StatusColumnsScene(this.canvas().nativeElement, reduceMotion);
      this.scene.setRows(this.rows());
      this.ready.set(true);
      this.rendered.emit();
    } catch {
      this.unsupported.set(true);
    }
  }
}

function supportsWebGl(): boolean {
  try {
    const gl = document.createElement('canvas').getContext('webgl2');
    gl?.getExtension('WEBGL_lose_context')?.loseContext();
    return !!gl;
  } catch {
    return false;
  }
}
