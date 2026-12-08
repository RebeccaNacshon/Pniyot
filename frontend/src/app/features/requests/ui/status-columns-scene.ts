import {
  BoxGeometry,
  CylinderGeometry,
  DirectionalLight,
  Group,
  HemisphereLight,
  Material,
  Mesh,
  MeshStandardMaterial,
  PerspectiveCamera,
  Scene,
  WebGLRenderer,
} from 'three';
import { RequestStatus } from '../../../api/models';
import type { StatusCount } from './status-columns-3d';

const COLORS: Record<RequestStatus, number> = {
  New: 0x1e88e5,
  InProgress: 0xfb8c00,
  Waiting: 0x8e24aa,
  Completed: 0x43a047,
};

const MAX_HEIGHT = 2.2;
const SPACING = 1.25;

export class StatusColumnsScene {
  private readonly renderer: WebGLRenderer;
  private readonly scene: Scene;
  private readonly camera: PerspectiveCamera;
  private readonly group: Group;
  private readonly geometry: BoxGeometry;
  private readonly columns = new Map<RequestStatus, Column>();
  private readonly resizeObserver: ResizeObserver;
  private readonly visibilityObserver: IntersectionObserver;
  private frame = 0;
  private visible = true;
  private lastTime = 0;

  constructor(
    private readonly canvas: HTMLCanvasElement,
    private readonly reduceMotion: boolean,
  ) {
    this.renderer = new WebGLRenderer({ canvas, antialias: true, alpha: true });
    this.renderer.setPixelRatio(Math.min(devicePixelRatio, 2));

    this.scene = new Scene();
    this.camera = new PerspectiveCamera(35, 1, 0.1, 100);
    this.camera.position.set(0, 2.4, 6.4);
    this.camera.lookAt(0, 1.05, 0);

    this.scene.add(new HemisphereLight(0xffffff, 0xb0bec5, 2.2));
    const sun = new DirectionalLight(0xffffff, 1.6);
    sun.position.set(3, 6, 4);
    this.scene.add(sun);

    this.group = new Group();
    this.group.rotation.y = -0.3;
    this.scene.add(this.group);

    const base = new Mesh(
      new CylinderGeometry(2.45, 2.45, 0.08, 64),
      new MeshStandardMaterial({ color: 0xeceff1, roughness: 0.9 }),
    );
    base.position.y = -0.04;
    this.group.add(base);

    this.geometry = new BoxGeometry(0.8, 1, 0.8);
    this.geometry.translate(0, 0.5, 0);

    this.resizeObserver = new ResizeObserver(() => this.resize());
    this.resizeObserver.observe(canvas);
    this.visibilityObserver = new IntersectionObserver(([entry]) => {
      this.visible = entry.isIntersecting;
      this.requestFrame();
    });
    this.visibilityObserver.observe(canvas);
    document.addEventListener('visibilitychange', this.onVisibilityChange);

    this.resize();
  }

  setRows(rows: readonly StatusCount[]): void {
    const max = Math.max(1, ...rows.map((r) => r.count));
    const n = rows.length;
    rows.forEach((row, i) => {
      let column = this.columns.get(row.status);
      if (!column) {
        const material = new MeshStandardMaterial({
          color: COLORS[row.status] ?? 0x90a4ae,
          roughness: 0.45,
          metalness: 0.05,
        });
        const mesh = new Mesh(this.geometry, material);
        mesh.scale.y = 0.001;
        this.group.add(mesh);
        column = { mesh, material, target: 0 };
        this.columns.set(row.status, column);
      }
      column.mesh.position.x = ((n - 1) / 2 - i) * SPACING;
      column.target = Math.max(0.04, (row.count / max) * MAX_HEIGHT);
      if (this.reduceMotion) column.mesh.scale.y = column.target;
    });
    this.requestFrame();
  }

  dispose(): void {
    cancelAnimationFrame(this.frame);
    this.resizeObserver.disconnect();
    this.visibilityObserver.disconnect();
    document.removeEventListener('visibilitychange', this.onVisibilityChange);
    this.geometry.dispose();
    this.columns.forEach((c) => c.material.dispose());
    this.group.traverse((o) => {
      if (o instanceof Mesh && o.geometry !== this.geometry) {
        o.geometry.dispose();
        (o.material as Material).dispose();
      }
    });
    this.renderer.dispose();
  }

  private readonly onVisibilityChange = () => this.requestFrame();

  private resize(): void {
    const { clientWidth: w, clientHeight: h } = this.canvas;
    if (!w || !h) return;
    this.renderer.setSize(w, h, false);
    this.camera.aspect = w / h;
    this.camera.updateProjectionMatrix();
    this.requestFrame();
  }

  private requestFrame(): void {
    if (this.frame) return;
    this.frame = requestAnimationFrame((t) => this.tick(t));
  }

  private tick(time: number): void {
    this.frame = 0;
    const dt = this.lastTime ? Math.min((time - this.lastTime) / 1000, 0.1) : 0;
    this.lastTime = time;

    let growing = false;
    for (const c of this.columns.values()) {
      const diff = c.target - c.mesh.scale.y;
      if (Math.abs(diff) > 0.002) {
        c.mesh.scale.y += diff * Math.min(1, dt * 6);
        growing = true;
      } else {
        c.mesh.scale.y = c.target;
      }
    }

    this.renderer.render(this.scene, this.camera);

    const onScreen = this.visible && document.visibilityState === 'visible';
    if (onScreen && growing) this.requestFrame();
    else this.lastTime = 0;
  }
}

interface Column {
  mesh: Mesh;
  material: MeshStandardMaterial;
  target: number;
}
