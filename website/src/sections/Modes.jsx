import { useRef } from 'react';
import { gsap } from 'gsap';
import { ScrollTrigger } from 'gsap/ScrollTrigger';
import { useGSAP } from '@gsap/react';

const CRICKET = [
  ['20', 3],
  ['19', 3],
  ['18', 2],
  ['17', 1],
  ['16', 0],
  ['15', 2],
  ['B', 1]
];
const Mark = ({ n }) => (
  <svg viewBox="0 0 24 24" className="mark">
    {n >= 1 && <line x1="5" y1="19" x2="19" y2="5" />}
    {n >= 2 && <line x1="5" y1="5" x2="19" y2="19" />}
    {n >= 3 && <circle cx="12" cy="12" r="10" />}
  </svg>
);

export default function Modes() {
  const root = useRef(null);

  useGSAP(
    () => {
      const track = root.current.querySelector('.modes-track');
      const dist = () => track.scrollWidth - window.innerWidth;
      const tween = gsap.to(track, {
        x: () => -dist(),
        ease: 'none',
        scrollTrigger: {
          trigger: root.current,
          pin: true,
          scrub: 0.8,
          end: () => '+=' + dist(),
          invalidateOnRefresh: true
        }
      });

      // Karten-Animationen innerhalb des Horizontal-Scrolls
      gsap.utils.toArray('.mode-card', root.current).forEach(card => {
        gsap.from(card.querySelector('.mc-vis'), {
          scale: 0.7,
          opacity: 0,
          rotate: -6,
          ease: 'power2.out',
          scrollTrigger: { trigger: card, containerAnimation: tween, start: 'left 90%', end: 'left 45%', scrub: true }
        });
      });

      // 501 Countdown
      const c = { v: 501 };
      const el = root.current.querySelector('.cd-num');
      ScrollTrigger.create({
        trigger: root.current.querySelector('.m-501'),
        containerAnimation: tween,
        start: 'left 70%',
        onEnter: () => {
          gsap.fromTo(c, { v: 501 }, {
            v: 0,
            duration: 2.6,
            ease: 'steps(9)',
            onUpdate: () => (el.textContent = Math.round(c.v))
          });
        }
      });

      // Uhr – Zahlen leuchten nacheinander
      gsap.fromTo('.clock-n', { opacity: 0.25, color: '#8d8b93', scale: 0.8 }, {
        opacity: 1,
        color: '#22d3ee',
        scale: 1.15,
        stagger: 0.12,
        ease: 'none',
        scrollTrigger: { trigger: '.m-clock', containerAnimation: tween, start: 'left 80%', end: 'right 30%', scrub: true }
      });
    },
    { scope: root }
  );

  return (
    <section className="modes" id="modi" ref={root}>
      <div className="modes-track">
        <div className="modes-intro">
          <span className="kicker">05 · Spielmodi</span>
          <h2>
            Game on.
            <br />
            Egal wie.
          </h2>
          <p className="muted">Vom Klassiker bis zum Training. Scroll weiter, die Modi laufen seitwärts durch.</p>
          <div className="modes-arrow">→</div>
        </div>

        <article className="mode-card m-501" style={{ '--c': '#ff3b3b' }}>
          <span className="mc-tag">Hauptmodus</span>
          <div className="mc-vis">
            <div className="cd-num">501</div>
            <div className="cd-sub">DOUBLE OUT</div>
          </div>
          <h3>501</h3>
          <p>Der Klassiker. Von 501 runter auf genau null, der letzte Pfeil muss ein Doppel sein. Für zwischendurch auch als 301.</p>
        </article>

        <article className="mode-card m-cricket" style={{ '--c': '#16a35a' }}>
          <div className="mc-vis cricket">
            {CRICKET.map(([n, m]) => (
              <div className="cr-row" key={n}>
                <Mark n={m} />
                <b>{n}</b>
                <Mark n={Math.max(0, m - 1)} />
              </div>
            ))}
          </div>
          <h3>Cricket</h3>
          <p>15 bis 20 und Bull jeweils dreimal treffen, um sie zu schließen. Danach punktest du, wo der Gegner noch offen ist.</p>
        </article>

        <article className="mode-card m-clock" style={{ '--c': '#22d3ee' }}>
          <div className="mc-vis clock">
            {Array.from({ length: 20 }, (_, i) => {
              const a = (i / 20) * Math.PI * 2 - Math.PI / 2;
              return (
                <span key={i} className="clock-n" style={{ left: `${50 + Math.cos(a) * 42}%`, top: `${50 + Math.sin(a) * 42}%` }}>
                  {i + 1}
                </span>
              );
            })}
            <b className="clock-center">1 → 20</b>
          </div>
          <h3>Around the Clock</h3>
          <p>Triff alle Zahlen von 1 bis 20 der Reihe nach. Perfekt zum Aufwärmen und für die Präzision.</p>
        </article>

        <article className="mode-card m-shanghai" style={{ '--c': '#ff2e88' }}>
          <div className="mc-vis shanghai">
            <div className="sh s">
              S<small>×1</small>
            </div>
            <div className="sh d">
              D<small>×2</small>
            </div>
            <div className="sh t">
              T<small>×3</small>
            </div>
            <div className="sh-eq">= SHANGHAI!</div>
          </div>
          <h3>Shanghai</h3>
          <p>Jede Runde eine neue Zahl. Single, Double und Triple in derselben Aufnahme gewinnen das Spiel sofort.</p>
        </article>

        <article className="mode-card m-bobs" style={{ '--c': '#a78bfa' }}>
          <div className="mc-vis bobs">
            <div className="bobs-start">27</div>
            <div className="bobs-list">
              {['D1', 'D2', 'D3', '…', 'D20', 'BULL'].map(d => (
                <span key={d}>{d}</span>
              ))}
            </div>
          </div>
          <h3>Bob&apos;s 27</h3>
          <p>Du startest mit 27 Punkten und gehst alle Doppel durch. Treffer bringen Punkte, Fehlwürfe kosten welche.</p>
        </article>

        <div className="modes-end">
          <span>+ Trainingsmodus</span>
          <span>+ Gegen Freunde</span>
        </div>
      </div>
    </section>
  );
}
