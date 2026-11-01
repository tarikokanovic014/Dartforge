import { useEffect, useRef } from 'react';
import { gsap } from 'gsap';

/* Zählt 000 → 180, wartet bis die 3D-Szene fertig ist, dann Vorhang auf. */
export default function Preloader({ ready, onDone }) {
  const root = useRef(null);
  const num = useRef(null);
  const bar = useRef(null);

  useEffect(() => {
    const counter = { v: 0 };
    let finished = false;
    const tl = gsap.timeline();
    tl.from('.pl-word span', { yPercent: 110, stagger: 0.04, duration: 0.8, ease: 'expo.out' }, 0);
    tl.to(counter, {
      v: 180,
      duration: 1.9,
      ease: 'power2.inOut',
      onUpdate: () => {
        if (num.current) num.current.textContent = String(Math.round(counter.v)).padStart(3, '0');
        if (bar.current) bar.current.style.transform = `scaleX(${counter.v / 180})`;
      }
    }, 0.1);

    const minTime = new Promise(r => tl.eventCallback('onComplete', r));
    Promise.all([minTime, ready]).then(() => {
      if (finished) return;
      finished = true;
      const out = gsap.timeline({ onComplete: onDone });
      out
        .to(num.current, { scale: 1.15, color: '#ff3b3b', duration: 0.25, ease: 'power2.out' })
        .to('.pl-inner', { yPercent: -30, opacity: 0, duration: 0.6, ease: 'power3.in' }, '+=0.15')
        .to(root.current, { clipPath: 'inset(0 0 100% 0)', duration: 0.9, ease: 'expo.inOut' }, '-=0.25');
    });
    return () => {
      finished = true;
      tl.kill();
    };
  }, [ready, onDone]);

  return (
    <div className="preloader" ref={root}>
      <div className="pl-inner">
        <div className="pl-word">
          {'DARTFORGE'.split('').map((c, i) => (
            <span key={i}>{c}</span>
          ))}
        </div>
        <div className="pl-num" ref={num}>
          000
        </div>
        <div className="pl-bar">
          <i ref={bar} />
        </div>
        <div className="pl-sub">Scheibe wird aufgehängt …</div>
      </div>
    </div>
  );
}
