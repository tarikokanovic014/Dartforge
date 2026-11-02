import { ORDER, RADII, targetPoint } from './lib/score';

// 2D-Dartboard (SVG, y nach unten). highlight = [{ring:'T'|'D'|'S'|'B'|'OB', n}]
const C = { dark: '#141414', light: '#efe3c4', red: '#d7262e', green: '#16804a', wire: '#b9bec7' };
const rad = d => (d * Math.PI) / 180;
const pt = (r, a) => [r * Math.cos(rad(a)), r * Math.sin(rad(a))];

function sector(r1, r2, a1, a2) {
  const [x1, y1] = pt(r2, a1);
  const [x2, y2] = pt(r2, a2);
  const [x3, y3] = pt(r1, a2);
  const [x4, y4] = pt(r1, a1);
  return `M${x1} ${y1} A${r2} ${r2} 0 0 1 ${x2} ${y2} L${x3} ${y3} A${r1} ${r1} 0 0 0 ${x4} ${y4}Z`;
}

function hlPaths(h) {
  if (h.ring === 'B') return [{ circle: RADII.bull }];
  if (h.ring === 'OB') return [{ ring: [RADII.bull, RADII.outerBull] }];
  const i = ORDER.indexOf(h.n);
  const a1 = -90 + i * 18 - 9;
  const a2 = a1 + 18;
  if (h.ring === 'T') return [{ d: sector(RADII.trebleIn, RADII.trebleOut, a1, a2) }];
  if (h.ring === 'D') return [{ d: sector(RADII.doubleIn, RADII.doubleOut, a1, a2) }];
  return [{ d: sector(RADII.outerBull, RADII.trebleIn, a1, a2) }, { d: sector(RADII.trebleOut, RADII.doubleIn, a1, a2) }];
}

export default function Dartboard({ className = '', style, highlight = [], numbers = true, idPrefix = 'db' }) {
  return (
    <svg viewBox="-226 -226 452 452" className={className} style={style} aria-label="Dartscheibe">
      <defs>
        <radialGradient id={`${idPrefix}-shade`} cx="50%" cy="45%" r="60%">
          <stop offset="0%" stopColor="#fff" stopOpacity="0.06" />
          <stop offset="70%" stopColor="#000" stopOpacity="0" />
          <stop offset="100%" stopColor="#000" stopOpacity="0.45" />
        </radialGradient>
        <filter id={`${idPrefix}-glow`} x="-50%" y="-50%" width="200%" height="200%">
          <feGaussianBlur stdDeviation="5" result="b" />
          <feMerge>
            <feMergeNode in="b" />
            <feMergeNode in="SourceGraphic" />
          </feMerge>
        </filter>
      </defs>

      <circle r="225.5" fill="#0b0b0b" />
      {ORDER.map((n, i) => {
        const a1 = -90 + i * 18 - 9;
        const a2 = a1 + 18;
        const even = i % 2 === 0;
        const single = even ? C.dark : C.light;
        const ring = even ? C.red : C.green;
        return (
          <g key={n}>
            <path d={sector(RADII.outerBull, RADII.trebleIn, a1, a2)} fill={single} />
            <path d={sector(RADII.trebleIn, RADII.trebleOut, a1, a2)} fill={ring} />
            <path d={sector(RADII.trebleOut, RADII.doubleIn, a1, a2)} fill={single} />
            <path d={sector(RADII.doubleIn, RADII.doubleOut, a1, a2)} fill={ring} />
          </g>
        );
      })}
      <circle r={RADII.outerBull} fill={C.green} />
      <circle r={RADII.bull} fill={C.red} />

      {highlight.length > 0 && <circle r={RADII.doubleOut} fill="#000" opacity="0.55" />}
      {highlight.map((h, k) => (
        <g key={`${h.ring}${h.n}${k}`} className="hl" filter={`url(#${idPrefix}-glow)`}>
          {hlPaths(h).map((p, j) =>
            p.circle ? (
              <circle key={j} r={p.circle} fill="#fff" />
            ) : p.ring ? (
              <circle key={j} r={(p.ring[0] + p.ring[1]) / 2} fill="none" stroke="#fff" strokeWidth={p.ring[1] - p.ring[0]} />
            ) : (
              <path key={j} d={p.d} fill="#fff" />
            )
          )}
        </g>
      ))}

      <g stroke={C.wire} strokeWidth="0.9" fill="none" opacity="0.8">
        {[RADII.bull, RADII.outerBull, RADII.trebleIn, RADII.trebleOut, RADII.doubleIn, RADII.doubleOut].map(r => (
          <circle key={r} r={r} />
        ))}
        {ORDER.map((_, i) => {
          const a = -90 + i * 18 - 9;
          const [x1, y1] = pt(RADII.outerBull, a);
          const [x2, y2] = pt(RADII.doubleOut, a);
          return <line key={i} x1={x1} y1={y1} x2={x2} y2={y2} />;
        })}
      </g>

      {numbers &&
        ORDER.map((n, i) => {
          const a = -90 + i * 18;
          const [x, y] = pt(196, a);
          return (
            <text key={n} x={x} y={y} fill="#e8e8e8" fontSize="26" fontFamily="Anton, Impact, sans-serif" textAnchor="middle" dominantBaseline="central">
              {n}
            </text>
          );
        })}

      {highlight.map((h, k) => {
        const [x, y] = targetPoint(h.ring, h.n);
        const dup = highlight.slice(0, k).filter(o => o.ring === h.ring && o.n === h.n).length;
        // Position (äußere Gruppe) und Pop-Animation (innere Gruppe .hl-marker) sind getrennt: GSAP merkt sich
        // die Transformation des animierten Elements. Läge die Position darauf, blieben die Marker nach einem
        // Wechsel des Restes an der alten Stelle stehen (z. B. Marker 1 auf der 7 statt auf T18).
        return (
          <g key={`m${k}-${h.ring}${h.n}`} transform={`translate(${x + dup * 26} ${-y - dup * 6})`}>
            <g className="hl-marker">
              <circle r="15" fill="#ff3b3b" stroke="#fff" strokeWidth="2.5" />
              <text fontSize="17" fill="#fff" textAnchor="middle" dominantBaseline="central" fontFamily="Anton, Impact, sans-serif">
                {k + 1}
              </text>
            </g>
          </g>
        );
      })}

      <circle r="225.5" fill={`url(#${idPrefix}-shade)`} pointerEvents="none" />
    </svg>
  );
}
