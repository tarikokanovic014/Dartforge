import { useRef } from 'react';
import { gsap } from 'gsap';
import { useGSAP } from '@gsap/react';
import SpotlightCard from '../components/SpotlightCard';
import Dartboard from '../Dartboard';
import { checkout } from '../lib/score';

const loopST = trigger => ({ trigger, start: 'top bottom', end: 'bottom top', toggleActions: 'play pause resume pause' });

const BARRELS = {
  Gerade: 'M10 40 C12 26 20 24 40 24 L210 24 C222 24 228 28 232 34 L232 46 C228 52 222 56 210 56 L40 56 C20 56 12 54 10 40 Z',
  Torpedo: 'M10 40 C14 22 30 16 70 16 L120 18 C170 22 210 28 232 34 L232 46 C210 52 170 58 120 62 L70 64 C30 64 14 58 10 40 Z',
  Bomb: 'M10 40 C14 30 40 22 80 16 C110 12 140 12 170 16 C205 22 226 30 232 36 L232 44 C226 50 205 58 170 64 C140 68 110 68 80 64 C40 58 14 50 10 40 Z'
};

const ROUTES = [170, 121, 100, 81, 64, 40].map(s => [s, checkout(s).map(d => d.label).join(' · ')]);

export default function Bento() {
  const root = useRef(null);

  useGSAP(
    () => {
      // 1 – Flugbahn
      const fl = gsap.timeline({ repeat: -1, repeatDelay: 0.6, scrollTrigger: loopST('.b-physics') });
      fl.set('.fp-dart', { opacity: 1 })
        .fromTo('.fp-trail', { drawSVG: '0% 0%' }, { drawSVG: '0% 100%', duration: 1.1, ease: 'power1.in' }, 0)
        .to('.fp-dart', { motionPath: { path: '.fp-path', align: '.fp-path', alignOrigin: [1, 0.5], autoRotate: true }, duration: 1.1, ease: 'power1.in' }, 0)
        .fromTo('.fp-hit', { scale: 0, opacity: 1, transformOrigin: '50% 50%' }, { scale: 3, opacity: 0, duration: 0.5 }, 1.1)
        .to('.fp-board', { x: 3, duration: 0.05, repeat: 3, yoyo: true }, 1.1)
        .to('.fp-trail', { opacity: 0, duration: 0.4 }, 1.6)
        .set('.fp-trail', { opacity: 1 }, 2.1);

      // 2 – Barrel-Morph
      const names = Object.keys(BARRELS);
      const mo = gsap.timeline({ repeat: -1, scrollTrigger: loopST('.b-editor') });
      names.forEach((n, i) => {
        const next = names[(i + 1) % names.length];
        mo.to('.bm-shape', { morphSVG: BARRELS[next], duration: 0.9, ease: 'expo.inOut' }, '+=1.1').to(
          '.bm-name',
          { scrambleText: { text: next.toUpperCase(), chars: 'X01T2D', speed: 0.6 }, duration: 0.8 },
          '<'
        );
      });

      // 3 – Board-Maß
      const bm = gsap.timeline({ repeat: -1, repeatDelay: 0.4, scrollTrigger: loopST('.b-board') });
      bm.fromTo('.dim-line', { drawSVG: '50% 50%' }, { drawSVG: '0% 100%', duration: 0.9, ease: 'power3.out' })
        .fromTo('.dim-label', { opacity: 0, y: 8 }, { opacity: 1, y: 0, duration: 0.4 }, '-=0.3')
        .to('.dim-group', { rotation: '+=72', svgOrigin: '0 0', duration: 1.2, ease: 'expo.inOut' }, '+=1');

      // 4 – Steuerung
      const ct = gsap.timeline({ repeat: -1, repeatDelay: 0.5, scrollTrigger: loopST('.b-control') });
      ct.fromTo('.pw-fill', { scaleX: 0 }, { scaleX: 0.86, duration: 1.2, ease: 'power2.in' })
        .fromTo('.pw-release', { opacity: 0, scale: 0.6 }, { opacity: 1, scale: 1, duration: 0.25, ease: 'back.out(3)' })
        .to('.rt-reticle', { scale: 0.6, duration: 0.15 }, '<')
        .to('.rt-reticle', { scale: 1, duration: 0.5, ease: 'elastic.out(1,0.4)' })
        .to(['.pw-release'], { opacity: 0, duration: 0.3 }, '+=0.4')
        .set('.pw-fill', { scaleX: 0 });
      gsap.to('.rt-reticle', { x: 6, y: -4, duration: 0.33, repeat: -1, yoyo: true, ease: 'sine.inOut' });
      gsap.to('.rt-reticle', { y: 5, duration: 0.47, repeat: -1, yoyo: true, ease: 'sine.inOut' });

      // 5 – Checkout
      const co = gsap.timeline({ repeat: -1, scrollTrigger: loopST('.b-checkout') });
      ROUTES.forEach(([s, r]) => {
        co.to('.co-score', { scrambleText: { text: String(s), chars: '0123456789', speed: 0.8 }, duration: 0.6 }, '+=1.2').to(
          '.co-route',
          { scrambleText: { text: r, chars: 'TD0123456789', speed: 0.8 }, duration: 0.8 },
          '<'
        );
      });

      // 6 – Statistik
      const st = gsap.timeline({ scrollTrigger: { trigger: '.b-stats', start: 'top 80%' } });
      st.fromTo('.st-line', { drawSVG: '0%' }, { drawSVG: '100%', duration: 2, ease: 'power2.inOut' })
        .fromTo('.st-area', { opacity: 0 }, { opacity: 1, duration: 1 }, 0.8)
        .from('.st-dot', { scale: 0, transformOrigin: '50% 50%', stagger: 0.08, duration: 0.4, ease: 'back.out(3)' }, 0.4);
      gsap.utils.toArray('.st-num').forEach(el => {
        const to = parseFloat(el.dataset.to);
        const dec = +el.dataset.dec || 0;
        const o = { v: 0 };
        st.to(o, { v: to, duration: 1.8, ease: 'power2.out', onUpdate: () => (el.textContent = o.v.toFixed(dec).replace('.', ',')) }, 0.2);
      });
    },
    { scope: root }
  );

  const pts = [52, 58, 55, 63, 61, 68, 66, 74, 71, 79, 77, 84];
  const line = pts.map((v, i) => `${20 + i * 52},${170 - v * 1.6}`).join(' ');

  return (
    <div className="bento" ref={root}>
      <SpotlightCard className="b b-physics" spotlightColor="rgba(255,59,59,.2)">
        <div className="b-txt">
          <span className="b-num">01</span>
          <h3>Echte Wurfphysik</h3>
          <p>Flugbahn, Schwerkraft, Luftwiderstand und Wobble. Wie dein Pfeil fliegt, hängt von Gewicht, Schwerpunkt und Flight ab.</p>
        </div>
        <svg className="b-vis" viewBox="0 0 640 220">
          <defs>
            <pattern id="grid" width="20" height="20" patternUnits="userSpaceOnUse">
              <path d="M20 0H0V20" fill="none" stroke="#ffffff10" />
            </pattern>
          </defs>
          <rect width="640" height="220" fill="url(#grid)" />
          <line x1="20" y1="200" x2="620" y2="200" stroke="#ffffff30" />
          <line x1="44" y1="194" x2="44" y2="206" stroke="#ff3b3b" strokeWidth="3" />
          <text x="44" y="216" className="svg-lbl" textAnchor="middle">OCHE</text>
          <g className="fp-board">
            <rect x="598" y="58" width="12" height="70" rx="3" fill="#1c1c1f" stroke="#ffffff40" />
            <rect x="596" y="88" width="3" height="6" fill="#d7262e" />
          </g>
          <line x1="624" y1="91" x2="624" y2="200" stroke="#ffffff30" strokeDasharray="3 3" />
          <text x="630" y="150" className="svg-lbl" transform="rotate(90 630 150)" textAnchor="middle">173 CM</text>
          <path className="fp-path" d="M70 130 Q330 10 597 91" fill="none" stroke="none" />
          <path className="fp-trail" d="M70 130 Q330 10 597 91" fill="none" stroke="#ff3b3b" strokeWidth="2" strokeDasharray="6 6" />
          <circle className="fp-hit" cx="597" cy="91" r="8" fill="none" stroke="#ff3b3b" strokeWidth="2" />
          <line x1="44" y1="186" x2="604" y2="186" stroke="#ffffff20" />
          <text x="324" y="180" className="svg-lbl" textAnchor="middle">2,37 M</text>
          <g className="fp-dart" opacity="0">
            <path d="M0 4 L8 -2 L22 -1 L26 4 L22 9 L8 10 Z" fill="#ff2e88" />
            <rect x="22" y="2.6" width="20" height="2.8" fill="#333" />
            <rect x="42" y="1" width="16" height="6" rx="2" fill="#b7bcc4" />
            <path d="M58 2.6 L72 4 L58 5.4 Z" fill="#e8ebef" />
          </g>
        </svg>
      </SpotlightCard>

      <SpotlightCard className="b b-editor" spotlightColor="rgba(255,59,59,.2)">
        <svg className="b-vis" viewBox="0 0 242 80">
          <defs>
            <linearGradient id="bm-g" x1="0" y1="0" x2="0" y2="1">
              <stop offset="0" stopColor="#5a5f68" />
              <stop offset="0.35" stopColor="#e6e9ee" />
              <stop offset="0.65" stopColor="#4a4e56" />
              <stop offset="1" stopColor="#16181c" />
            </linearGradient>
          </defs>
          <path className="bm-shape" d={BARRELS.Gerade} fill="url(#bm-g)" />
        </svg>
        <div className="bm-name">GERADE</div>
        <div className="b-txt">
          <span className="b-num">02</span>
          <h3>Pfeil-Editor</h3>
          <p>Barrel, Grip, Gewicht, Spitze, Shaft und Flight. Jede Änderung spürst du im Wurf.</p>
        </div>
      </SpotlightCard>

      <SpotlightCard className="b b-board" spotlightColor="rgba(22,163,90,.22)">
        <div className="b-boardvis">
          <Dartboard className="mini-board" numbers={false} idPrefix="bb" />
          <svg className="dim" viewBox="-226 -226 452 452">
            <g className="dim-group">
              <line className="dim-line" x1="-225" y1="0" x2="225" y2="0" stroke="#fff" strokeWidth="4" />
              <rect className="dim-label" x="-62" y="-26" width="124" height="52" rx="10" fill="#070708" stroke="#fff" strokeWidth="2" />
              <text className="dim-label" x="0" y="2" textAnchor="middle" dominantBaseline="middle" fill="#fff" fontSize="32" fontFamily="Anton">
                451 MM
              </text>
            </g>
          </svg>
        </div>
        <div className="b-txt">
          <span className="b-num">03</span>
          <h3>Turniermaße</h3>
          <p>Treble- und Doppelring exakt nach Regelwerk. Bounce-outs am Draht inklusive.</p>
        </div>
      </SpotlightCard>

      <SpotlightCard className="b b-control" spotlightColor="rgba(255,59,59,.2)">
        <div className="rt-wrap">
          <svg className="rt-reticle" viewBox="-50 -50 100 100">
            <circle r="30" fill="none" stroke="#fff" strokeWidth="2" />
            <circle r="3" fill="#ff3b3b" />
            {[0, 90, 180, 270].map(a => (
              <line key={a} x1="0" y1="-44" x2="0" y2="-34" stroke="#fff" strokeWidth="2" transform={`rotate(${a})`} />
            ))}
          </svg>
          <div className="pw">
            <div className="pw-fill" />
            <div className="pw-zone" />
          </div>
          <div className="pw-release">RELEASE!</div>
        </div>
        <div className="b-txt">
          <span className="b-num">04</span>
          <h3>Zielen &amp; Timing</h3>
          <p>Zielen, ausholen, loslassen. Tempo und Timing deiner Bewegung entscheiden, wo der Pfeil landet.</p>
        </div>
      </SpotlightCard>

      <SpotlightCard className="b b-checkout" spotlightColor="rgba(255,59,59,.2)">
        <div className="co-vis">
          <div className="co-score">170</div>
          <div className="co-route">T20 · T20 · BULL</div>
        </div>
        <div className="b-txt">
          <span className="b-num">05</span>
          <h3>Checkout-Hilfe</h3>
          <p>Zeigt dir den besten Weg zum Finish, von 170 bis Double 1.</p>
        </div>
      </SpotlightCard>

      <SpotlightCard className="b b-stats" spotlightColor="rgba(34,211,238,.18)">
        <div className="b-txt">
          <span className="b-num">06</span>
          <h3>Statistiken</h3>
          <p>3-Dart-Average, Checkout-Quote, Treffer pro Feld. Damit siehst du, wo du besser wirst.</p>
          <div className="st-nums">
            <div>
              <b className="st-num" data-to="84.3" data-dec="1">0</b>
              <small>3-Dart-Avg.</small>
            </div>
            <div>
              <b className="st-num" data-to="41" data-dec="0">0</b>
              <small>Checkout %</small>
            </div>
            <div>
              <b className="st-num" data-to="12" data-dec="0">0</b>
              <small>180er</small>
            </div>
          </div>
          <span className="st-note">Beispielansicht</span>
        </div>
        <svg className="b-vis st-vis" viewBox="0 0 620 190" preserveAspectRatio="none">
          <defs>
            <linearGradient id="st-g" x1="0" y1="0" x2="0" y2="1">
              <stop offset="0" stopColor="#22d3ee" stopOpacity="0.35" />
              <stop offset="1" stopColor="#22d3ee" stopOpacity="0" />
            </linearGradient>
          </defs>
          {[40, 80, 120, 160].map(y => (
            <line key={y} x1="0" x2="620" y1={y} y2={y} stroke="#ffffff10" />
          ))}
          <polygon className="st-area" points={`20,190 ${line} ${20 + 11 * 52},190`} fill="url(#st-g)" />
          <polyline className="st-line" points={line} fill="none" stroke="#22d3ee" strokeWidth="3" strokeLinejoin="round" />
          {pts.map((v, i) => (
            <circle className="st-dot" key={i} cx={20 + i * 52} cy={170 - v * 1.6} r="4.5" fill="#070708" stroke="#22d3ee" strokeWidth="2.5" />
          ))}
        </svg>
      </SpotlightCard>
    </div>
  );
}
