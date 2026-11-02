import * as THREE from 'three';

/* Pfeil-Modell (Einheit: mm). Spitze bei y=0, der Pfeil wächst entlang +Y. */

export const MATERIALS = {
  w90: { label: 'Tungsten 90%', color: '#9aa0a9', metal: 1, rough: 0.26, density: 0.017 },
  w95: { label: 'Tungsten 95% Black', color: '#26282c', metal: 0.8, rough: 0.34, density: 0.018 },
  blue: { label: 'Blau-PVD', color: '#2d55d8', metal: 0.9, rough: 0.3, density: 0.017 },
  gold: { label: 'Gold-Titan', color: '#d9a93a', metal: 1, rough: 0.22, density: 0.017 },
  brass: { label: 'Messing', color: '#c49a45', metal: 1, rough: 0.3, density: 0.0085 }
};
export const SHAPES = { straight: 'Gerade', torpedo: 'Torpedo', bomb: 'Bomb' };
export const GRIPS = { rings: 'Ringe', shark: 'Shark', smooth: 'Glatt' };
export const TIPS = { steel: 'Steel', swiss: 'Swiss Point' };
export const SHAFTS = { short: ['Kurz', 35], medium: ['Mittel', 41], long: ['Lang', 48] };
export const FLIGHTS = { standard: 'Standard', kite: 'Kite', pear: 'Pear', slim: 'Slim' };
export const PATTERNS = { solid: 'Uni', stripes: 'Streifen', logo: 'Logo', flame: 'Flamme' };
export const FLIGHT_COLORS = [
  ['#ff2e88', 'Pink'],
  ['#e3262f', 'Rot'],
  ['#16a35a', 'Grün'],
  ['#22d3ee', 'Cyan'],
  ['#facc15', 'Gelb'],
  ['#7c3aed', 'Lila'],
  ['#111111', 'Schwarz'],
  ['clear', 'Klar']
];

export const PRESETS = [
  { name: 'Torpedo Pro', cfg: { material: 'w90', shape: 'torpedo', grip: 'shark', weight: 22, tip: 'swiss', shaft: 'medium', flight: 'standard', flightColor: '#e3262f', pattern: 'logo' } },
  { name: 'Stealth', cfg: { material: 'w95', shape: 'straight', grip: 'rings', weight: 24, tip: 'steel', shaft: 'short', flight: 'slim', flightColor: '#ff2e88', pattern: 'solid' } },
  { name: 'Goldfinger', cfg: { material: 'gold', shape: 'bomb', grip: 'rings', weight: 23, tip: 'swiss', shaft: 'medium', flight: 'kite', flightColor: '#111111', pattern: 'flame' } },
  { name: 'Old School', cfg: { material: 'brass', shape: 'bomb', grip: 'smooth', weight: 20, tip: 'steel', shaft: 'long', flight: 'pear', flightColor: '#16a35a', pattern: 'stripes' } },
  { name: 'Ice', cfg: { material: 'blue', shape: 'straight', grip: 'rings', weight: 21, tip: 'swiss', shaft: 'medium', flight: 'standard', flightColor: 'clear', pattern: 'solid' } }
];

/* Pfeile im Stil bekannter Profis – Namen bewusst abgewandelt (nicht die echten Spieler, keine offiziellen Darts).
   Gleiche Pfeile wie im Spiel (DartCatalog.CreateProPresets). */
export const PRO_PRESETS = [
  { name: 'Luke Lidler', cfg: { material: 'w95', shape: 'straight', grip: 'rings', weight: 23, tip: 'swiss', shaft: 'short', flight: 'standard', flightColor: '#d9a93a', pattern: 'stripes' } },
  { name: 'Mike van Gerben', cfg: { material: 'w95', shape: 'straight', grip: 'shark', weight: 23, tip: 'swiss', shaft: 'medium', flight: 'standard', flightColor: '#16a35a', pattern: 'stripes' } },
  { name: 'Phil Tayler', cfg: { material: 'w90', shape: 'straight', grip: 'rings', weight: 26, tip: 'steel', shaft: 'medium', flight: 'standard', flightColor: '#111111', pattern: 'solid' } },
  { name: 'Gerwin Preis', cfg: { material: 'blue', shape: 'straight', grip: 'shark', weight: 23, tip: 'swiss', shaft: 'short', flight: 'kite', flightColor: '#22d3ee', pattern: 'solid' } },
  { name: 'Peter Rite', cfg: { material: 'w90', shape: 'torpedo', grip: 'rings', weight: 22, tip: 'swiss', shaft: 'short', flight: 'standard', flightColor: '#16a35a', pattern: 'flame' } },
  { name: 'Luke Humfrey', cfg: { material: 'w90', shape: 'straight', grip: 'rings', weight: 24, tip: 'swiss', shaft: 'medium', flight: 'standard', flightColor: '#1e3a8a', pattern: 'stripes' } },
  { name: 'Mike Smyth', cfg: { material: 'w95', shape: 'straight', grip: 'rings', weight: 23, tip: 'swiss', shaft: 'medium', flight: 'standard', flightColor: '#e3262f', pattern: 'solid' } },
  { name: 'Fallon Shamrock', cfg: { material: 'w90', shape: 'torpedo', grip: 'smooth', weight: 20, tip: 'swiss', shaft: 'medium', flight: 'pear', flightColor: '#ff2e88', pattern: 'solid' } },
  { name: 'Ray van Barnfeld', cfg: { material: 'w90', shape: 'straight', grip: 'smooth', weight: 23, tip: 'steel', shaft: 'medium', flight: 'standard', flightColor: '#ff7a00', pattern: 'solid' } }
];

export const DEFAULT_CFG = PRESETS[0].cfg;

export const POINT_LEN = 32;
export const FLIGHT_LEN = 37;
const FLIGHT_INSET = 14;

function barrelFactor(shape, t) {
  let f;
  if (shape === 'torpedo') {
    f = t < 0.3 ? 0.72 + 0.28 * Math.sin((t / 0.3) * Math.PI * 0.5) : 1 - 0.34 * Math.pow((t - 0.3) / 0.7, 1.4);
  } else if (shape === 'bomb') {
    f = 0.66 + 0.34 * Math.pow(Math.sin(Math.PI * t), 0.6);
  } else {
    f = 1;
  }
  if (t < 0.05) f *= 0.78 + (t / 0.05) * 0.22;
  if (t > 0.95) f *= 1 - ((t - 0.95) / 0.05) * 0.32;
  return f;
}

function barrelDims(cfg) {
  const m = MATERIALS[cfg.material];
  const L = cfg.material === 'brass' ? 44 : 46 + (cfg.weight - 22) * 0.7;
  let mean = 0;
  for (let i = 0; i < 100; i++) mean += barrelFactor(cfg.shape, (i + 0.5) / 100) ** 2;
  mean /= 100;
  const V = (cfg.weight - 3) / m.density;
  const R = Math.min(5.6, Math.max(2.7, Math.sqrt(V / (Math.PI * L * mean))));
  return { L, R };
}

function gripCut(grip, t, y) {
  if (grip === 'rings' && t > 0.14 && t < 0.78) return (y % 2.4) / 2.4 < 0.38 ? 0.36 : 0;
  if (grip === 'shark' && t > 0.1 && t < 0.66) return 0.55 * ((y % 2.2) / 2.2);
  if (grip === 'smooth' && t > 0.2 && t < 0.7) return 0.03 * Math.sin(y * 9);
  return 0;
}

export function buildProfiles(cfg, res = 1) {
  const { L, R } = barrelDims(cfg);
  const V2 = THREE.Vector2;
  const point = [];
  for (let y = 0; y <= POINT_LEN; y += 0.25 / res) {
    let r = y < 7 ? 0.06 + 1.18 * Math.pow(y / 7, 0.75) : 1.24;
    if (cfg.tip === 'swiss' && y > 9 && y < POINT_LEN - 3) r -= y % 1.4 < 0.55 ? 0.18 : 0;
    if (cfg.tip === 'steel' && y > 16 && y < POINT_LEN - 2) r -= y % 0.9 < 0.3 ? 0.08 : 0;
    point.push(new V2(r, y));
  }
  point.push(new V2(0.001, POINT_LEN));

  const barrel = [new V2(0.001, POINT_LEN)];
  const steps = Math.round(600 * res);
  for (let i = 0; i <= steps; i++) {
    const t = i / steps;
    const y = t * L;
    barrel.push(new V2(Math.max(1.3, R * barrelFactor(cfg.shape, t) - gripCut(cfg.grip, t, y)), POINT_LEN + y));
  }
  barrel.push(new V2(0.001, POINT_LEN + L));

  const S = SHAFTS[cfg.shaft][1];
  const s0 = POINT_LEN + L;
  const shaft = [new V2(0.001, s0)];
  for (let i = 0; i <= 120; i++) {
    const t = i / 120;
    let r = 1.95 - 0.35 * t;
    if (t < 0.06) r = 2.3;
    if (Math.abs(t - 0.78) < 0.025) r = 2.15;
    if (t > 0.97) r = 1.45;
    shaft.push(new V2(r, s0 + t * S));
  }
  shaft.push(new V2(0.001, s0 + S));

  return { point, barrel, shaft, L, R, S, flightStart: s0 + S - FLIGHT_INSET, total: POINT_LEN + L + S + FLIGHT_LEN - FLIGHT_INSET };
}

export function flightShape(type) {
  const s = new THREE.Shape();
  const F = FLIGHT_LEN;
  if (type === 'slim') {
    s.moveTo(0, 0); s.lineTo(10.5, 18); s.lineTo(10.5, F); s.lineTo(0, F);
  } else if (type === 'kite') {
    s.moveTo(0, 0); s.lineTo(18, 25); s.lineTo(12, F); s.lineTo(0, F);
  } else if (type === 'pear') {
    s.moveTo(0, 0); s.quadraticCurveTo(4, 14, 15, 20); s.quadraticCurveTo(19, 28, 13, F); s.lineTo(0, F);
  } else {
    s.moveTo(0, 0); s.lineTo(17.5, 19); s.lineTo(17.5, F); s.lineTo(0, F);
  }
  return s;
}

/* Flight-Textur: 256px = 40mm */
const texCache = new Map();
export function flightTexture(color, pattern) {
  const key = color + pattern;
  if (texCache.has(key)) return texCache.get(key);
  const c = document.createElement('canvas');
  c.width = c.height = 256;
  const g = c.getContext('2d');
  const base = color === 'clear' ? '#ffffff' : color;
  g.fillStyle = base;
  g.fillRect(0, 0, 256, 256);
  const dark = color === '#111111';
  const ink = dark ? '#ff3b3b' : color === 'clear' ? '#ff3b3b' : '#0b0b0b';
  if (pattern === 'stripes') {
    g.fillStyle = ink;
    for (let i = -256; i < 512; i += 46) {
      g.beginPath();
      g.moveTo(i, 256); g.lineTo(i + 22, 256); g.lineTo(i + 22 + 256, 0); g.lineTo(i + 256, 0);
      g.fill();
    }
  } else if (pattern === 'logo') {
    // Bullseye-Logo + Schriftzug
    g.save();
    g.translate(64, 150);
    [[34, ink], [24, base], [15, ink], [7, dark ? '#fff' : '#e3262f']].forEach(([r, col]) => {
      g.fillStyle = col;
      g.beginPath();
      g.arc(0, 0, r, 0, Math.PI * 2);
      g.fill();
    });
    g.restore();
    g.save();
    g.translate(30, 232);
    g.rotate(-Math.PI / 2);
    g.fillStyle = ink;
    g.font = '30px Anton, Impact, sans-serif';
    g.fillText('FORGE', 0, 0);
    g.restore();
    g.fillStyle = ink;
    g.fillRect(0, 210, 256, 10);
  } else if (pattern === 'flame') {
    const grad = g.createLinearGradient(0, 256, 0, 40);
    grad.addColorStop(0, '#ff3b1f');
    grad.addColorStop(0.5, '#ffb020');
    grad.addColorStop(1, 'rgba(255,220,80,0)');
    g.fillStyle = grad;
    g.beginPath();
    g.moveTo(0, 256);
    for (let x = 0; x <= 256; x += 8) {
      const h = 120 + Math.sin(x * 0.07) * 50 + Math.sin(x * 0.19) * 30;
      g.lineTo(x, 256 - h);
    }
    g.lineTo(256, 256);
    g.fill();
  }
  // leichte Druck-Struktur
  g.globalAlpha = 0.06;
  for (let i = 0; i < 1500; i++) {
    g.fillStyle = Math.random() > 0.5 ? '#fff' : '#000';
    g.fillRect(Math.random() * 256, Math.random() * 256, 1.5, 1.5);
  }
  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  tex.wrapS = tex.wrapT = THREE.RepeatWrapping;
  tex.repeat.set(1 / 40, 1 / 40);
  tex.anisotropy = 4;
  texCache.set(key, tex);
  return tex;
}

/* Fertiges Mesh-Group. Spitze im Ursprung, Pfeil zeigt entlang +Y nach hinten. */
export function createDart(cfg, { res = 1, segments = 64, castShadow = false } = {}) {
  const prof = buildProfiles(cfg, res);
  const m = MATERIALS[cfg.material];
  const group = new THREE.Group();
  const lathe = (pts, mat) => {
    const mesh = new THREE.Mesh(new THREE.LatheGeometry(pts, segments), mat);
    mesh.castShadow = castShadow;
    group.add(mesh);
    return mesh;
  };
  lathe(prof.point, new THREE.MeshStandardMaterial({ color: '#d8dce2', metalness: 1, roughness: 0.18 }));
  lathe(prof.barrel, new THREE.MeshStandardMaterial({ color: m.color, metalness: m.metal, roughness: m.rough }));
  lathe(prof.shaft, new THREE.MeshStandardMaterial({ color: '#141416', metalness: 0.4, roughness: 0.45 }));

  const clear = cfg.flightColor === 'clear';
  const fMat = new THREE.MeshPhysicalMaterial({
    map: flightTexture(cfg.flightColor, cfg.pattern || 'solid'),
    roughness: clear ? 0.1 : 0.62,
    metalness: 0,
    clearcoat: clear ? 0.6 : 0.15,
    envMapIntensity: clear ? 1 : 0.35,
    side: THREE.DoubleSide,
    transparent: clear,
    opacity: clear ? 0.4 : 1
  });
  const geo = new THREE.ShapeGeometry(flightShape(cfg.flight), 24);
  for (let k = 0; k < 4; k++) {
    const wing = new THREE.Mesh(geo, fMat);
    wing.castShadow = castShadow;
    wing.position.y = prof.flightStart;
    wing.rotation.y = (k * Math.PI) / 2 + Math.PI / 4;
    group.add(wing);
  }
  group.userData.prof = prof;
  return group;
}

export function disposeGroup(g) {
  const geos = new Set();
  const mats = new Set();
  g.traverse(o => {
    if (o.geometry) geos.add(o.geometry);
    if (o.material) mats.add(o.material);
  });
  geos.forEach(x => x.dispose());
  mats.forEach(x => x.dispose());
}

/* -------- Physik-Schätzung für die Vorschau -------- */
const FLIGHT_AREA = { standard: 1, kite: 0.93, pear: 0.8, slim: 0.55 };

export function centerOfGravity(cfg, prof) {
  const m = MATERIALS[cfg.material];
  let sum = 0;
  let mass = 0;
  const add = (pts, rho) => {
    for (let i = 1; i < pts.length; i++) {
      const dy = pts[i].y - pts[i - 1].y;
      if (dy <= 0) continue;
      const dm = Math.PI * pts[i].x * pts[i].x * dy * rho;
      mass += dm;
      sum += dm * pts[i].y;
    }
  };
  add(prof.point, 0.0078);
  add(prof.barrel, m.density);
  add(prof.shaft, 0.0012);
  return sum / mass;
}

export function flightStats(cfg, prof, cog) {
  const A = FLIGHT_AREA[cfg.flight];
  const w = cfg.weight;
  const shaftL = prof.S;
  const lever = prof.flightStart + 18 - cog; // Abstand Schwerpunkt → Flight
  // Fallhöhe auf 2,37 m bei gleicher Abwurfgeschwindigkeit (grob)
  const drop = 118 * Math.pow(A, 0.35) * Math.pow(22 / w, 0.55);
  const stability = Math.min(100, Math.max(5, 30 + A * 42 + (lever - 85) * 0.9 + (shaftL - 41) * 0.8));
  const speed = Math.min(100, Math.max(5, 50 + (w - 22) * 3.2 - (A - 0.8) * 45));
  const grip = { shark: 92, rings: 74, smooth: 38 }[cfg.grip] + (cfg.tip === 'swiss' ? 4 : 0);
  return { drop, stability, speed, grip: Math.min(100, grip) };
}
