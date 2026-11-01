import * as THREE from 'three';
import { RoomEnvironment } from 'three/examples/jsm/environments/RoomEnvironment.js';
import { EffectComposer } from 'three/examples/jsm/postprocessing/EffectComposer.js';
import { RenderPass } from 'three/examples/jsm/postprocessing/RenderPass.js';
import { UnrealBloomPass } from 'three/examples/jsm/postprocessing/UnrealBloomPass.js';
import { OutputPass } from 'three/examples/jsm/postprocessing/OutputPass.js';
import { createDart } from '../lib/dartModel';
import { ORDER, RADII, scoreAt } from '../lib/score';

const BOARD_R = 226;
const ease = t => 1 - Math.pow(1 - t, 3);
const gauss = () => {
  let u = 0;
  let v = 0;
  while (!u) u = Math.random();
  while (!v) v = Math.random();
  return Math.sqrt(-2 * Math.log(u)) * Math.cos(2 * Math.PI * v);
};

/* ---------------- Texturen ---------------- */
function boardCanvas(size) {
  const c = document.createElement('canvas');
  c.width = c.height = size;
  const g = c.getContext('2d');
  const s = size / 2 / BOARD_R;
  g.translate(size / 2, size / 2);

  g.fillStyle = '#0c0c0c';
  g.beginPath();
  g.arc(0, 0, BOARD_R * s, 0, Math.PI * 2);
  g.fill();

  const ring = (r1, r2, a1, a2, col) => {
    g.fillStyle = col;
    g.beginPath();
    g.arc(0, 0, r2 * s, a1, a2);
    g.arc(0, 0, r1 * s, a2, a1, true);
    g.closePath();
    g.fill();
  };
  const col = { dark: '#161616', light: '#e6d8b8', red: '#c41e27', green: '#0e7a43' };
  ORDER.forEach((n, i) => {
    const a1 = ((-90 + i * 18 - 9) * Math.PI) / 180;
    const a2 = a1 + (18 * Math.PI) / 180;
    const even = i % 2 === 0;
    const single = even ? col.dark : col.light;
    const rc = even ? col.red : col.green;
    ring(RADII.outerBull, RADII.trebleIn, a1, a2, single);
    ring(RADII.trebleIn, RADII.trebleOut, a1, a2, rc);
    ring(RADII.trebleOut, RADII.doubleIn, a1, a2, single);
    ring(RADII.doubleIn, RADII.doubleOut, a1, a2, rc);
  });
  g.fillStyle = col.green;
  g.beginPath();
  g.arc(0, 0, RADII.outerBull * s, 0, Math.PI * 2);
  g.fill();
  g.fillStyle = col.red;
  g.beginPath();
  g.arc(0, 0, RADII.bull * s, 0, Math.PI * 2);
  g.fill();

  // Sisal-Fasern: Rausch-Kachel (ImageData = schnell) über die Spielfläche legen
  g.save();
  g.beginPath();
  g.arc(0, 0, RADII.doubleOut * s, 0, Math.PI * 2);
  g.clip();
  const tile = fiberTile(512);
  g.globalAlpha = 0.55;
  g.fillStyle = g.createPattern(tile, 'repeat');
  g.fillRect(-size / 2, -size / 2, size, size);
  g.restore();

  // Zahlen
  g.fillStyle = '#f2f0ea';
  g.font = `${Math.round(24 * s)}px Anton, Impact, sans-serif`;
  g.textAlign = 'center';
  g.textBaseline = 'middle';
  ORDER.forEach((n, i) => {
    const a = ((-90 + i * 18) * Math.PI) / 180;
    g.save();
    g.translate(Math.cos(a) * 197 * s, Math.sin(a) * 197 * s);
    g.fillText(String(n), 0, 0);
    g.restore();
  });
  return c;
}

function fiberTile(size) {
  const c = document.createElement('canvas');
  c.width = c.height = size;
  const g = c.getContext('2d');
  const img = g.createImageData(size, size);
  const d = img.data;
  for (let i = 0; i < d.length; i += 4) {
    const v = Math.random();
    const light = v > 0.55;
    d[i] = d[i + 1] = d[i + 2] = light ? 255 : 0;
    d[i + 3] = light ? (v - 0.55) * 90 : (0.55 - v) * 120;
  }
  g.putImageData(img, 0, 0);
  return c;
}

function noiseCanvas(size, base, amount) {
  const c = document.createElement('canvas');
  c.width = c.height = size;
  const g = c.getContext('2d');
  g.fillStyle = base;
  g.fillRect(0, 0, size, size);
  const img = g.getImageData(0, 0, size, size);
  const d = img.data;
  const a = amount * 255;
  for (let i = 0; i < d.length; i += 4) {
    const n = (Math.random() - 0.5) * a;
    d[i] += n;
    d[i + 1] += n;
    d[i + 2] += n;
  }
  g.putImageData(img, 0, 0);
  return c;
}

function surroundCanvas(size) {
  const c = noiseCanvas(size, '#121214', 0.12);
  const g = c.getContext('2d');
  const s = size / 2 / 440;
  g.translate(size / 2, size / 2);
  g.strokeStyle = '#ff3b3b';
  g.lineWidth = 6 * s;
  g.globalAlpha = 0.85;
  g.beginPath();
  g.arc(0, 0, 395 * s, 0, Math.PI * 2);
  g.stroke();
  g.globalAlpha = 0.5;
  g.fillStyle = '#ff3b3b';
  g.font = `${Math.round(22 * s)}px Anton, Impact, sans-serif`;
  g.textAlign = 'center';
  const txt = 'DARTFORGE  ✦  ';
  const chars = (txt + txt + txt).split('');
  chars.forEach((ch, i) => {
    const a = -Math.PI / 2 + (i / chars.length) * Math.PI * 2;
    g.save();
    g.rotate(a + Math.PI / 2);
    g.fillText(ch, 0, -415 * s);
    g.restore();
  });
  return c;
}

/* ---------------- Szene ---------------- */
export class BoardScene {
  constructor(container, { onScore, onImpact, mobile = false } = {}) {
    this.container = container;
    this.onScore = onScore;
    this.onImpact = onImpact;
    this.mobile = mobile;
    this.state = {
      camX: -270, camY: 20, camZ: 1150,
      lookX: -270, lookY: 0, lookZ: 0,
      p1: 0, p2: 0, p3: 0,
      led: 1,
      hero: 1,
      introZ: 0,
      introY: 0
    };
    this.mouse = { x: 0, y: 0, sx: 0, sy: 0 };
    this.running = true;
    this.flying = [];
    this.stuck = [];
    this.t0 = performance.now();
    this._init();
  }

  _init() {
    const dpr = Math.min(window.devicePixelRatio || 1, this.mobile ? 1.5 : 1.75);
    const r = (this.renderer = new THREE.WebGLRenderer({ antialias: true, powerPreference: 'high-performance' }));
    r.setPixelRatio(dpr);
    r.setClearColor('#070708');
    r.toneMapping = THREE.ACESFilmicToneMapping;
    r.toneMappingExposure = 0.95;
    r.outputColorSpace = THREE.SRGBColorSpace;
    r.shadowMap.enabled = true;
    r.shadowMap.type = THREE.PCFShadowMap;
    this.container.appendChild(r.domElement);

    const scene = (this.scene = new THREE.Scene());
    scene.fog = new THREE.Fog('#070708', 2600, 5200);
    const pmrem = new THREE.PMREMGenerator(r);
    scene.environment = pmrem.fromScene(new RoomEnvironment(), 0.04).texture;
    scene.environmentIntensity = 0.35;
    this.pmrem = pmrem;

    this.camera = new THREE.PerspectiveCamera(32, 1, 5, 8000);
    this.look = new THREE.Vector3();

    this._buildBoard();
    this._buildLights();
    this._buildScripted();

    this.composer = new EffectComposer(r);
    this.composer.addPass(new RenderPass(scene, this.camera));
    this.bloom = new UnrealBloomPass(new THREE.Vector2(512, 512), 0.4, 0.2, 0.95);
    this.composer.addPass(this.bloom);
    this.composer.addPass(new OutputPass());

    this.resize();
    this._ro = new ResizeObserver(() => this.resize());
    this._ro.observe(this.container);
    this._onMove = e => {
      this.mouse.x = (e.clientX / window.innerWidth) * 2 - 1;
      this.mouse.y = (e.clientY / window.innerHeight) * 2 - 1;
    };
    window.addEventListener('pointermove', this._onMove);
    this._loop = this._loop.bind(this);
    this._raf = requestAnimationFrame(this._loop);
  }

  _buildBoard() {
    const big = this.mobile ? 2048 : 4096;
    const boardTex = new THREE.CanvasTexture(boardCanvas(big));
    boardTex.colorSpace = THREE.SRGBColorSpace;
    boardTex.anisotropy = this.renderer.capabilities.getMaxAnisotropy();
    const bump = new THREE.CanvasTexture(noiseCanvas(1024, '#808080', 0.9));
    bump.wrapS = bump.wrapT = THREE.RepeatWrapping;
    bump.repeat.set(3, 3);
    this.boardTex = boardTex;

    const board = (this.board = new THREE.Group());
    this.scene.add(board);

    const face = new THREE.Mesh(
      new THREE.CircleGeometry(BOARD_R, 160),
      new THREE.MeshStandardMaterial({ map: boardTex, bumpMap: bump, bumpScale: 2.2, roughness: 0.93, metalness: 0 })
    );
    face.receiveShadow = true;
    board.add(face);

    const body = new THREE.Mesh(
      new THREE.CylinderGeometry(BOARD_R + 1, BOARD_R + 3, 38, 160, 1, true),
      new THREE.MeshStandardMaterial({ color: '#0e0e0e', roughness: 0.7 })
    );
    body.rotation.x = Math.PI / 2;
    body.position.z = -19;
    board.add(body);

    // Spider
    const wireMat = new THREE.MeshStandardMaterial({ color: '#c9cdd3', metalness: 0.9, roughness: 0.42 });
    [RADII.bull, RADII.outerBull, RADII.trebleIn, RADII.trebleOut, RADII.doubleIn, RADII.doubleOut].forEach(rr => {
      const t = new THREE.Mesh(new THREE.TorusGeometry(rr, 0.55, 6, 240), wireMat);
      t.position.z = 0.4;
      t.castShadow = true;
      board.add(t);
    });
    const len = RADII.doubleOut - RADII.outerBull;
    const wires = new THREE.InstancedMesh(new THREE.BoxGeometry(len, 0.9, 0.9), wireMat, 20);
    const m = new THREE.Matrix4();
    const q = new THREE.Quaternion();
    for (let i = 0; i < 20; i++) {
      const a = ((99 - i * 18) * Math.PI) / 180;
      const mid = RADII.outerBull + len / 2;
      q.setFromAxisAngle(new THREE.Vector3(0, 0, 1), a);
      m.compose(new THREE.Vector3(Math.cos(a) * mid, Math.sin(a) * mid, 0.45), q, new THREE.Vector3(1, 1, 1));
      wires.setMatrixAt(i, m);
    }
    wires.castShadow = true;
    board.add(wires);
    // Zahlenring-Draht
    const nr = new THREE.Mesh(new THREE.TorusGeometry(184, 0.7, 6, 240), wireMat);
    nr.position.z = 0.5;
    board.add(nr);

    // Surround
    const surTex = new THREE.CanvasTexture(surroundCanvas(1024));
    surTex.colorSpace = THREE.SRGBColorSpace;
    const sur = new THREE.Mesh(
      new THREE.RingGeometry(BOARD_R + 2, 440, 160),
      new THREE.MeshStandardMaterial({ map: surTex, roughness: 1, color: '#6b6b70' })
    );
    // UV der RingGeometry ist planar – passt für die Canvas-Textur
    sur.position.z = -14;
    sur.receiveShadow = true;
    board.add(sur);
    const surEdge = new THREE.Mesh(
      new THREE.CylinderGeometry(440, 440, 30, 160, 1, true),
      new THREE.MeshStandardMaterial({ color: '#0d0d0f', roughness: 0.9 })
    );
    surEdge.rotation.x = Math.PI / 2;
    surEdge.position.z = -29;
    board.add(surEdge);

    // LED-Ring
    const ledHousing = new THREE.Mesh(
      new THREE.TorusGeometry(300, 14, 24, 220),
      new THREE.MeshStandardMaterial({ color: '#141416', metalness: 0.6, roughness: 0.35 })
    );
    ledHousing.position.z = 60;
    ledHousing.scale.z = 0.7;
    board.add(ledHousing);
    this.ledMat = new THREE.MeshStandardMaterial({ color: '#000', emissive: '#fff4e6', emissiveIntensity: 2.4 });
    const led = new THREE.Mesh(new THREE.TorusGeometry(288, 4.2, 12, 220), this.ledMat);
    led.position.z = 58;
    board.add(led);
    // Halterungen
    for (let i = 0; i < 4; i++) {
      const a = (i * Math.PI) / 2 + Math.PI / 4;
      const arm = new THREE.Mesh(
        new THREE.BoxGeometry(14, 14, 80),
        new THREE.MeshStandardMaterial({ color: '#111', metalness: 0.5, roughness: 0.4 })
      );
      arm.position.set(Math.cos(a) * 300, Math.sin(a) * 300, 20);
      board.add(arm);
    }

    // Wand
    const wallTex = new THREE.CanvasTexture(noiseCanvas(512, '#1a1a1d', 0.18));
    wallTex.wrapS = wallTex.wrapT = THREE.RepeatWrapping;
    wallTex.repeat.set(6, 4);
    wallTex.colorSpace = THREE.SRGBColorSpace;
    const wall = new THREE.Mesh(
      new THREE.PlaneGeometry(9000, 6000),
      new THREE.MeshStandardMaterial({ map: wallTex, roughness: 1, color: '#77777c' })
    );
    wall.position.z = -46;
    wall.receiveShadow = true;
    this.scene.add(wall);
  }

  _buildLights() {
    this.scene.add(new THREE.HemisphereLight('#fff8ee', '#120a0a', 0.25));
    // LED-Ring beleuchtet die Scheibe
    this.ledLights = [];
    for (let i = 0; i < 6; i++) {
      const a = (i / 6) * Math.PI * 2 + Math.PI / 2;
      const l = new THREE.SpotLight('#fff4e6', 9000, 1000, 0.8, 1, 2);
      l.position.set(Math.cos(a) * 280, Math.sin(a) * 280, 75);
      l.target.position.set(-Math.cos(a) * 60, -Math.sin(a) * 60, 0);
      this.scene.add(l, l.target);
      this.ledLights.push(l);
    }
    // Spot von oben für Schatten der Pfeile
    const spot = new THREE.SpotLight('#ffffff', 1700000, 3200, 0.42, 0.8, 2);
    spot.position.set(120, 1300, 1100);
    spot.target.position.set(0, -60, 0);
    spot.castShadow = true;
    spot.shadow.mapSize.set(this.mobile ? 1024 : 2048, this.mobile ? 1024 : 2048);
    spot.shadow.camera.near = 800;
    spot.shadow.camera.far = 2600;
    spot.shadow.bias = -0.0004;
    spot.shadow.radius = 6;
    this.scene.add(spot, spot.target);
    // rotes Kantenlicht von hinten links
    const rim = new THREE.PointLight('#ff3b3b', 60000, 2400, 2);
    rim.position.set(-700, -200, 300);
    this.scene.add(rim);
  }

  _makeDart(cfg) {
    const holder = new THREE.Group();
    const dart = createDart(cfg, { segments: 40, res: 0.6, castShadow: true });
    holder.add(dart);
    holder.userData.dart = dart;
    holder.visible = false;
    this.scene.add(holder);
    return holder;
  }

  _buildScripted() {
    const cfg = { material: 'w90', shape: 'torpedo', grip: 'shark', weight: 22, tip: 'swiss', shaft: 'medium', flight: 'standard', flightColor: '#ff2e88', pattern: 'logo' };
    this.scripted = [
      { target: new THREE.Vector3(-11, 102, 0), side: -1, impacted: false, impactAt: 0 },
      { target: new THREE.Vector3(9, 101, 0), side: 1, impacted: false, impactAt: 0 },
      { target: new THREE.Vector3(-1, 104.5, 0), side: 0, impacted: false, impactAt: 0 }
    ].map((d, i) => {
      d.obj = this._makeDart(cfg);
      d.start = new THREE.Vector3(d.target.x + 70 + (i - 1) * 60, d.target.y - 480, 1700);
      d.spin = i * 0.5;
      return d;
    });
    this.userCfg = { ...cfg, flightColor: '#22d3ee', pattern: 'stripes' };
    this.pool = [this._makeDart(this.userCfg), this._makeDart(this.userCfg), this._makeDart(this.userCfg)];
  }

  setUserDart(cfg) {
    this.userCfg = cfg;
  }

  /* Position des Pfeils auf der Flugbahn bei t ∈ [0,1] */
  _pose(obj, start, target, t, spin, wobbleAmp, now, impactAt) {
    const p = new THREE.Vector3().lerpVectors(start, target, t);
    const arc = 150;
    p.y += arc * 4 * t * (1 - t);
    // Richtung = Ableitung
    const d = new THREE.Vector3().subVectors(target, start);
    d.y += arc * 4 * (1 - 2 * t);
    d.normalize();
    // Pfeil hängt mit dem Heck leicht nach oben (Flugbahn fällt am Ende)
    const back = d.clone().negate();
    const q = new THREE.Quaternion().setFromUnitVectors(new THREE.Vector3(0, 1, 0), back);
    let wob = 0;
    if (t < 1) {
      wob = Math.sin(t * 22) * 0.07 * (1 - t);
    } else if (impactAt) {
      const dt = now - impactAt;
      wob = wobbleAmp * Math.exp(-dt * 8) * Math.sin(dt * 48);
    }
    const qw = new THREE.Quaternion().setFromAxisAngle(new THREE.Vector3(1, 0, 0), wob);
    const qs = new THREE.Quaternion().setFromAxisAngle(new THREE.Vector3(0, 1, 0), spin + (t < 1 ? t * 9 : 9));
    q.multiply(qw).multiply(qs);
    obj.position.copy(p);
    obj.quaternion.copy(q);
  }

  /* ---------- Interaktiver Wurf ---------- */
  throwAt(clientX, clientY) {
    if (this.flying.length) return null;
    if (this.stuck.length >= 3) {
      this.clearUser();
      return 'reset';
    }
    const rect = this.renderer.domElement.getBoundingClientRect();
    const ndc = new THREE.Vector2(((clientX - rect.left) / rect.width) * 2 - 1, -((clientY - rect.top) / rect.height) * 2 + 1);
    const ray = new THREE.Raycaster();
    ray.setFromCamera(ndc, this.camera);
    const hit = new THREE.Vector3();
    if (!ray.ray.intersectPlane(new THREE.Plane(new THREE.Vector3(0, 0, 1), 0), hit)) return null;
    // Hand zittert ein bisschen
    hit.x += gauss() * 7;
    hit.y += gauss() * 7;
    if (Math.hypot(hit.x, hit.y) > 438) return null;

    const obj = this.pool[this.stuck.length];
    const dart = obj.userData.dart;
    if (obj.userData.cfgKey !== JSON.stringify(this.userCfg)) {
      obj.remove(dart);
      const nd = createDart(this.userCfg, { segments: 40, res: 0.6, castShadow: true });
      obj.add(nd);
      obj.userData.dart = nd;
      obj.userData.cfgKey = JSON.stringify(this.userCfg);
    }
    const cam = this.camera.position;
    const start = new THREE.Vector3(cam.x + 90, cam.y - 260, cam.z - 120);
    const f = { obj, start, target: hit.clone(), t0: this._now(), dur: 0.42, spin: Math.random() * 6 };
    obj.visible = true;
    this.flying.push(f);
    return 'throw';
  }

  clearUser() {
    this.stuck.forEach(s => (s.obj.visible = false));
    this.stuck = [];
  }

  project(v) {
    const p = v.clone().project(this.camera);
    const rect = this.renderer.domElement.getBoundingClientRect();
    return { x: rect.left + ((p.x + 1) / 2) * rect.width, y: rect.top + ((1 - p.y) / 2) * rect.height };
  }

  _now() {
    return (performance.now() - this.t0) / 1000;
  }

  /* ---------- Loop ---------- */
  _loop() {
    this._raf = requestAnimationFrame(this._loop);
    if (!this.running) return;
    const now = this._now();
    const S = this.state;

    // Kamera + Maus-Parallax
    this.mouse.sx += (this.mouse.x - this.mouse.sx) * 0.05;
    this.mouse.sy += (this.mouse.y - this.mouse.sy) * 0.05;
    const par = Math.min(1, S.camZ / 1100) * (this.mobile ? 0 : 40);
    this.camera.position.set(S.camX + this.mouse.sx * par, S.camY + S.introY - this.mouse.sy * par * 0.6, S.camZ + S.introZ);
    this.look.set(S.lookX, S.lookY, S.lookZ);
    this.camera.lookAt(this.look);

    // LED-Helligkeit
    this.ledMat.emissiveIntensity = 2.4 * S.led;
    this.ledLights.forEach(l => (l.intensity = 9000 * S.led));

    // Geskriptete Würfe (Scroll)
    this.scripted.forEach((d, i) => {
      const t = Math.min(1, Math.max(0, S[`p${i + 1}`]));
      d.obj.visible = t > 0.001;
      if (t >= 1 && !d.impacted) {
        d.impacted = true;
        d.impactAt = now;
        this.onImpact?.(i);
      }
      if (t < 1) d.impacted = false;
      this._pose(d.obj, d.start, d.target, ease(t), d.spin, 0.07, now, d.impacted ? d.impactAt : 0);
    });

    // Eigene Würfe
    this.pool.forEach(o => {
      if (!this.flying.find(f => f.obj === o) && !this.stuck.find(s => s.obj === o)) o.visible = false;
    });
    const hideUser = S.hero < 0.5;
    this.flying = this.flying.filter(f => {
      const t = Math.min(1, (now - f.t0) / f.dur);
      this._pose(f.obj, f.start, f.target, t, f.spin, 0, now, 0);
      f.obj.visible = !hideUser;
      if (t >= 1) {
        f.impactAt = now;
        this.stuck.push(f);
        const res = scoreAt(f.target.x, f.target.y);
        this.onScore?.(res, this.project(f.target), this.stuck.length);
        return false;
      }
      return true;
    });
    this.stuck.forEach(s => {
      this._pose(s.obj, s.start, s.target, 1, s.spin, 0.08, now, s.impactAt);
      s.obj.visible = !hideUser;
    });

    this.composer.render();
  }

  resize() {
    const w = this.container.clientWidth;
    const h = this.container.clientHeight;
    this.renderer.setSize(w, h, false);
    this.composer.setSize(w, h);
    this.camera.aspect = w / h;
    this.camera.updateProjectionMatrix();
  }

  setRunning(v) {
    this.running = v;
  }

  dispose() {
    cancelAnimationFrame(this._raf);
    this._ro.disconnect();
    window.removeEventListener('pointermove', this._onMove);
    this.renderer.dispose();
    this.pmrem.dispose();
    this.renderer.domElement.remove();
  }
}
