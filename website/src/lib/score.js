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

/* ---------------- Checkout ---------------- */
const ALL = [];
for (let n = 20; n >= 1; n--) ALL.push({ label: `T${n}`, value: n * 3, ring: 'T', n, pen: n >= 18 ? 0 : n >= 10 ? 2 : 8 });
for (let n = 20; n >= 1; n--) ALL.push({ label: `${n}`, value: n, ring: 'S', n, pen: 1 });
ALL.push({ label: '25', value: 25, ring: 'OB', n: 25, pen: 3 });
ALL.push({ label: 'BULL', value: 50, ring: 'B', n: 25, pen: 10 });
for (let n = 20; n >= 1; n--) ALL.push({ label: `D${n}`, value: n * 2, ring: 'D', n, pen: 6 });

const DOUBLE_RANK = [20, 16, 8, 18, 12, 10, 4, 14, 2, 6, 19, 17, 15, 13, 11, 9, 7, 5, 3, 1];
const FINISHERS = [
  ...DOUBLE_RANK.map((n, i) => ({ label: `D${n}`, value: n * 2, ring: 'D', n, rank: i })),
  { label: 'BULL', value: 50, ring: 'B', n: 25, rank: 9 }
];
const finByValue = new Map();
FINISHERS.forEach(f => {
  if (!finByValue.has(f.value) || finByValue.get(f.value).rank > f.rank) finByValue.set(f.value, f);
});

const cache = new Map();
export function checkout(score) {
  if (cache.has(score)) return cache.get(score);
  let best = null;
  const consider = (darts, cost) => {
    if (!best || cost < best.cost) best = { darts, cost };
  };
  if (score >= 2 && score <= 170) {
    const f1 = finByValue.get(score);
    if (f1) consider([f1], 100 + f1.rank * 3);
    for (const a of ALL) {
      const r1 = score - a.value;
      const f2 = finByValue.get(r1);
      if (f2) consider([a, f2], 200 + f2.rank * 3 + a.pen);
    }
    if (!best) {
      for (const a of ALL) {
        for (const b of ALL) {
          const f3 = finByValue.get(score - a.value - b.value);
          if (f3) consider([a, b, f3], 300 + f3.rank * 3 + a.pen + b.pen);
        }
      }
    }
  }
  const res = best ? best.darts : null;
  cache.set(score, res);
  return res;
}
