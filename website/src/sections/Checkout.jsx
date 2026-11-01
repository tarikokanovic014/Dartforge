import { useMemo, useRef, useState } from 'react';
import { gsap } from 'gsap';
import { useGSAP } from '@gsap/react';
import Dartboard from '../Dartboard';
import ElectricBorder from '../components/ElectricBorder';
import { checkout } from '../lib/score';

const QUICK = [170, 167, 141, 121, 100, 81, 60, 40, 32];
const BOGEY = [169, 168, 166, 165, 163, 162, 159];

export default function Checkout() {
  const [score, setScore] = useState(121);
  const route = useMemo(() => checkout(score), [score]);
  const root = useRef(null);
  const numRef = useRef(null);
  const prev = useRef(score);

  const set = v => setScore(Math.max(2, Math.min(170, Math.round(v) || 2)));

  useGSAP(
    () => {
      // Zahl hochzählen
      const o = { v: prev.current };
      gsap.to(o, {
        v: score,
        duration: 0.5,
        ease: 'power3.out',
        onUpdate: () => numRef.current && (numRef.current.textContent = Math.round(o.v))
      });
      prev.current = score;
      gsap.fromTo('.co-slot', { y: 20, opacity: 0, rotateX: -60 }, { y: 0, opacity: 1, rotateX: 0, stagger: 0.08, duration: 0.5, ease: 'back.out(2)' });
      gsap.fromTo('.co-board .hl', { opacity: 0 }, { opacity: 1, stagger: 0.12, duration: 0.4 });
      gsap.fromTo('.co-board .hl-marker', { scale: 0, transformOrigin: '50% 50%' }, { scale: 1, stagger: 0.12, duration: 0.5, ease: 'back.out(3)', delay: 0.1 });
    },
    { scope: root, dependencies: [score] }
  );

  useGSAP(
    () => {
      gsap.to('.co-board .hl', { opacity: 0.55, duration: 0.7, repeat: -1, yoyo: true, ease: 'sine.inOut' });
    },
    { scope: root, dependencies: [score], revertOnUpdate: true }
  );

  const darts = route ? route.length : 0;

  return (
    <div className="checkout" ref={root}>
      <div className="co-left">
        <ElectricBorder color="#ff3b3b" speed={0.8} chaos={0.35} borderRadius={26} className="co-eb" intro={false}>
          <div className="co-display">
            <small>Rest</small>
            <div className="co-big" ref={numRef}>
              {score}
            </div>
            <div className="co-controls">
              <button onClick={() => set(score - 1)} aria-label="Minus 1">
                −
              </button>
              <input
                type="range"
                min="2"
                max="170"
                value={score}
                onChange={e => set(+e.target.value)}
                style={{ '--p': `${((score - 2) / 168) * 100}%` }}
                aria-label="Restpunkte"
              />
              <button onClick={() => set(score + 1)} aria-label="Plus 1">
                +
              </button>
            </div>
          </div>
        </ElectricBorder>

        <div className="co-quick">
          {QUICK.map(q => (
            <button key={q} className={q === score ? 'on' : ''} onClick={() => set(q)}>
              {q}
            </button>
          ))}
        </div>

        <div className="co-result">
          {route ? (
            <>
              <div className="co-slots">
                {route.map((d, i) => (
                  <div className={`co-slot r-${d.ring}`} key={`${score}-${i}`}>
                    <small>Pfeil {i + 1}</small>
                    <b>{d.label}</b>
                    <span>{d.value}</span>
                  </div>
                ))}
              </div>
              <p className="co-msg">
                Checkout mit <b>{darts}</b> {darts === 1 ? 'Pfeil' : 'Pfeilen'}. Der letzte muss ein Doppel sein (oder das Bull).
              </p>
            </>
          ) : (
            <p className="co-msg bogey">
              <b>{score}</b> ist eine Bogey-Zahl. Mit drei Pfeilen ist hier kein Finish möglich.
              {BOGEY.includes(score) && ' Stell dir für die nächste Aufnahme einen besseren Rest.'}
            </p>
          )}
        </div>
      </div>

      <div className="co-board">
        <Dartboard highlight={route || []} idPrefix="co" />
      </div>
    </div>
  );
}
