import { useEffect, useRef, useState } from 'react';
import { gsap } from 'gsap';

/* Fadenkreuz-Cursor mit leichtem Handzittern. Nur bei Maus. */
export default function Cursor() {
  const el = useRef(null);
  const [label, setLabel] = useState('');
  const [enabled] = useState(() => typeof window !== 'undefined' && window.matchMedia('(pointer: fine)').matches);

  useEffect(() => {
    if (!enabled) return;
    document.documentElement.classList.add('has-cursor');
    const node = el.current;
    const pos = { x: window.innerWidth / 2, y: window.innerHeight / 2 };
    const sm = { x: pos.x, y: pos.y };
    let state = '';
    const setX = gsap.quickSetter(node, 'x', 'px');
    const setY = gsap.quickSetter(node, 'y', 'px');

    const move = e => {
      pos.x = e.clientX;
      pos.y = e.clientY;
    };
    const over = e => {
      const t = e.target.closest?.('[data-cursor], button, a, input, select');
      let next = '';
      let text = '';
      if (t) {
        if (t.matches('button, a, input, select')) next = 'link';
        else next = t.dataset.cursor;
        text = t.dataset.cursorLabel || '';
      }
      if (next !== state) {
        state = next;
        node.dataset.state = state;
      }
      setLabel(text);
    };
    const down = () => gsap.to(node.querySelector('.cur-ring'), { scale: 0.7, duration: 0.12 });
    const up = () => gsap.to(node.querySelector('.cur-ring'), { scale: 1, duration: 0.4, ease: 'elastic.out(1, 0.4)' });
    const leave = () => gsap.to(node, { opacity: 0, duration: 0.2 });
    const enter = () => gsap.to(node, { opacity: 1, duration: 0.2 });

    const tick = () => {
      const t = performance.now() / 1000;
      sm.x += (pos.x - sm.x) * 0.28;
      sm.y += (pos.y - sm.y) * 0.28;
      // Handzittern
      const shake = state === 'throw' ? 2.2 : 0.9;
      const jx = (Math.sin(t * 7.3) + Math.sin(t * 13.1) * 0.6) * shake;
      const jy = (Math.cos(t * 6.1) + Math.sin(t * 11.7) * 0.6) * shake;
      setX(sm.x + jx);
      setY(sm.y + jy);
    };
    gsap.ticker.add(tick);
    window.addEventListener('pointermove', move);
    document.addEventListener('pointerover', over);
    window.addEventListener('pointerdown', down);
    window.addEventListener('pointerup', up);
    document.documentElement.addEventListener('pointerleave', leave);
    document.documentElement.addEventListener('pointerenter', enter);
    return () => {
      document.documentElement.classList.remove('has-cursor');
      gsap.ticker.remove(tick);
      window.removeEventListener('pointermove', move);
      document.removeEventListener('pointerover', over);
      window.removeEventListener('pointerdown', down);
      window.removeEventListener('pointerup', up);
      document.documentElement.removeEventListener('pointerleave', leave);
      document.documentElement.removeEventListener('pointerenter', enter);
    };
  }, [enabled]);

  if (!enabled) return null;
  return (
    <div className="cursor" ref={el} aria-hidden="true">
      <div className="cur-ring">
        <i className="cur-ch ch-t" />
        <i className="cur-ch ch-b" />
        <i className="cur-ch ch-l" />
        <i className="cur-ch ch-r" />
      </div>
      <div className="cur-dot" />
      {label && <div className="cur-label">{label}</div>}
    </div>
  );
}
