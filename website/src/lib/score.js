export const ORDER = [20, 1, 18, 4, 13, 6, 10, 15, 2, 17, 3, 19, 7, 16, 8, 11, 14, 9, 12, 5];
export const RADII = { bull: 6.35, outerBull: 15.9, trebleIn: 99, trebleOut: 107, doubleIn: 162, doubleOut: 170 };

/* Punktzahl für eine Trefferstelle in mm, y zeigt nach OBEN. */
export function scoreAt(x, y) {
  const r = Math.hypot(x, y);
  if (r <= RADII.bull) return { label: 'BULL', value: 50, ring: 'B', n: 25 };
  if (r <= RADII.outerBull) return { label: '25', value: 25, ring: 'OB', n: 25 };
  if (r > RADII.doubleOut) return { label: 'MISS', value: 0, ring: 'X', n: 0 };
  const deg = (Math.atan2(y, x) * 180) / Math.PI;
  const idx = (((Math.round((90 - deg) / 18) % 20) + 20) % 20);
  const n = ORDER[idx];
  if (r >= RADII.trebleIn && r <= RADII.trebleOut) return { label: `T${n}`, value: n * 3, ring: 'T', n };
  if (r >= RADII.doubleIn) return { label: `D${n}`, value: n * 2, ring: 'D', n };
  return { label: `${n}`, value: n, ring: 'S', n };
}

/* Zielpunkt (Mitte eines Feldes), y nach oben */
export function targetPoint(ring, n) {
  if (ring === 'B') return [0, 0];
  if (ring === 'OB') return [0, 11];
  const idx = ORDER.indexOf(n);
  const a = ((90 - idx * 18) * Math.PI) / 180;
  const r = ring === 'T' ? 103 : ring === 'D' ? 166 : ring === 'SI' ? 58 : 134;
  return [Math.cos(a) * r, Math.sin(a) * r];
}

/* ---------------- Checkout ----------------
   Gleiche Logik wie im Spiel (Assets/DartGame/Scripts/Gameplay/Checkout.cs, Double Out):
   jede Route bekommt "Kosten", die günstigste gewinnt. Große Triples zum Stellen (T20 zuerst),
   Lieblingsdoppel zum Finish (D20, D16, dann D10 ...). 140 = T20 T20 D10, 170 = T20 T20 Bull. */
const seg = (ring, n) => {
  if (n === 25) return ring === 'D' ? { label: 'BULL', value: 50, ring: 'B', n: 25, mult: 2 } : { label: '25', value: 25, ring: 'OB', n: 25, mult: 1 };
  const mult = ring === 'T' ? 3 : ring === 'D' ? 2 : 1;
  return { label: `${ring === 'S' ? '' : ring}${n}`, value: n * mult, ring, n, mult };
};
const SEGMENTS = [];
for (let n = 20; n >= 1; n--) SEGMENTS.push(seg('T', n));
for (let n = 20; n >= 1; n--) SEGMENTS.push(seg('S', n));
for (let n = 20; n >= 1; n--) SEGMENTS.push(seg('D', n));
SEGMENTS.push(seg('S', 25), seg('D', 25));

const POPULAR = new Set([20, 19, 18, 17, 16]);
function setupCost(h) {
  if (h.n === 25) return h.mult === 2 ? 3.2 : 2.4;
  if (h.mult === 1) return 0.2 + (POPULAR.has(h.n) ? 0 : 0.05);
  if (h.mult === 3) return h.n === 20 ? 1.0 : h.n === 19 ? 1.05 : POPULAR.has(h.n) ? 1.1 : 1.4;
  return 2.2; // Doppel als Stellpfeil sind Verschwendung
}
function finishCost(f) {
  if (f.n === 25) return 2.4;
  switch (f.n) {
    case 20: case 16: return 1.0;
    case 10: return 1.05;
    case 8: case 18: case 12: return 1.15;
    case 4: case 14: case 6: return 1.3;
    case 3: case 1: return 1.7;
    default: return 1.5;
  }
}
const FINISHES = SEGMENTS.filter(s => s.mult === 2);
const DART = 1.5; // Zwei-Pfeil-Finish (T20 Bull) schlägt Drei-Pfeil-Finish (T20 18 D16)

const cache = new Map();
export function checkout(score) {
  if (cache.has(score)) return cache.get(score);
  let best = null;
  let bestCost = Infinity;
  const consider = (darts, cost) => {
    if (cost < bestCost) {
      bestCost = cost;
      best = darts;
    }
  };
  if (score >= 2 && score <= 170) {
    for (const f of FINISHES) if (f.value === score) consider([f], finishCost(f) + DART);
    for (const a of SEGMENTS) {
      const rest = score - a.value;
      if (rest <= 0) continue;
      for (const f of FINISHES) if (f.value === rest) consider([a, f], setupCost(a) + finishCost(f) + 2 * DART);
    }
    for (const a of SEGMENTS) {
      const restA = score - a.value;
      if (restA <= 1) continue;
      for (const b of SEGMENTS) {
        const restB = restA - b.value;
        if (restB <= 0) continue;
        // Symmetrische Kosten: bei Gleichstand bleibt die zuerst gefundene Reihenfolge (T20 vor T19, Triple vor Single).
        for (const f of FINISHES) if (f.value === restB) consider([a, b, f], setupCost(a) + setupCost(b) + finishCost(f) + 3 * DART);
      }
    }
  }
  cache.set(score, best);
  return best;
}
