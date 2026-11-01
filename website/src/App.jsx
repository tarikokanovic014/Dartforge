import { useCallback, useEffect, useRef, useState } from 'react';
import Lenis from 'lenis';
import { gsap } from 'gsap';
import { ScrollTrigger } from 'gsap/ScrollTrigger';
import { MorphSVGPlugin } from 'gsap/MorphSVGPlugin';
import { DrawSVGPlugin } from 'gsap/DrawSVGPlugin';
import { MotionPathPlugin } from 'gsap/MotionPathPlugin';
import { ScrambleTextPlugin } from 'gsap/ScrambleTextPlugin';
import { useGSAP } from '@gsap/react';

import SplitText from './components/SplitText';
import DecryptedText from './components/DecryptedText';
import ScrollVelocity from './components/ScrollVelocity';
import CountUp from './components/CountUp';
import ClickSpark from './components/ClickSpark';

import { BoardScene } from './three/BoardScene';
import { sound } from './lib/sound';
import Preloader from './ui/Preloader';
import Cursor from './ui/Cursor';
import DartSide from './DartSide';
import Bento from './sections/Bento';
import Checkout from './sections/Checkout';
import DartBuilder from './sections/DartBuilder';
import Modes from './sections/Modes';
import './App.css';

gsap.registerPlugin(ScrollTrigger, useGSAP, MorphSVGPlugin, DrawSVGPlugin, MotionPathPlugin, ScrambleTextPlugin);

// Stand des Spiels: done = fertig, sonst als "jetzt" markiert.
const ROADMAP = [
  ['Phase 1', 'Board & Wurfphysik', 'Das Fundament: Scheibe, Flugbahn, Treffererkennung, Bounce-outs.', true],
  ['Phase 2', 'Pfeil-Editor', 'Eigene Pfeile bauen, mit echtem Einfluss auf den Flug.', true],
  ['Phase 3', 'Spielmodi & Stats', '501, Cricket, Around the Clock, Shanghai, Bob\'s 27 und Training, mit Statistiken.', true],
  ['Phase 4', 'Gegen Freunde', 'Lokal bis zu vier Spieler und CPU-Gegner: fertig. Online-Duelle kommen als Nächstes.', false]
];

const isMobile = () => window.matchMedia('(max-width: 799px), (pointer: coarse)').matches;

export default function App() {
  const root = useRef(null);
  const canvasWrap = useRef(null);
  const sceneRef = useRef(null);
  const lenisRef = useRef(null);
  const popLayer = useRef(null);
  const [sceneReady, setSceneReady] = useState(false);
  const [intro, setIntro] = useState(false);
  const [hud, setHud] = useState([]);
  const [soundOn, setSoundOn] = useState(false);
  const [toast, setToast] = useState('');

  // Promise für den Preloader
  const readyRef = useRef(null);
  if (!readyRef.current) {
    let resolve;
    const promise = new Promise(r => (resolve = r));
    readyRef.current = { promise, resolve };
  }

  useEffect(() => sound.subscribe(setSoundOn), []);

  /* ---------- Treffer-Popup ---------- */
  const popup = useCallback((text, sub, x, y, cls = '') => {
    const layer = popLayer.current;
    if (!layer) return;
    const el = document.createElement('div');
    el.className = `pop ${cls}`;
    el.innerHTML = `<b>${text}</b>${sub ? `<small>${sub}</small>` : ''}`;
    el.style.left = `${x}px`;
    el.style.top = `${y}px`;
    layer.appendChild(el);
    gsap
      .timeline({ onComplete: () => el.remove() })
      .fromTo(el, { scale: 0.3, opacity: 0, yPercent: -50, xPercent: -50 }, { scale: 1, opacity: 1, duration: 0.35, ease: 'back.out(3)' })
      .to(el, { y: -70, opacity: 0, duration: 0.9, ease: 'power2.in' }, '+=0.5');
  }, []);

  /* ---------- 3D-Szene ---------- */
  useEffect(() => {
    let cancelled = false;
    let scene;
    (async () => {
      try {
        await Promise.race([document.fonts.load('400 40px Anton'), new Promise(r => setTimeout(r, 2500))]);
      } catch {
        /* weiter ohne */
      }
      if (cancelled) return;
      let hits = [];
      scene = new BoardScene(canvasWrap.current, {
        mobile: isMobile(),
        onImpact: () => sound.thunk(0.9),
        onScore: (res, pos, count) => {
          sound.thunk(1);
          hits = count === 1 ? [res] : [...hits, res];
          setHud([...hits]);
          const cls = res.ring === 'T' ? 'treble' : res.ring === 'B' ? 'bull' : res.value === 0 ? 'miss' : '';
          popup(res.label, res.value ? `+${res.value}` : 'daneben', pos.x, pos.y - 30, cls);
          if (count === 3) {
            const total = hits.reduce((a, b) => a + b.value, 0);
            if (total === 180) {
              sound.fanfare();
              popup('180!', 'ONE HUNDRED AND EIGHTY', window.innerWidth / 2, window.innerHeight / 2, 'huge');
              gsap.fromTo(scene.state, { led: 2.6 }, { led: 1, duration: 1.4, ease: 'power2.out' });
            } else if (total >= 100) {
              popup('TON!', `${total} Punkte`, window.innerWidth / 2, window.innerHeight * 0.42, 'big');
            }
          }
        }
      });
      scene.state.introZ = 1100;
      scene.state.introY = 320;
      sceneRef.current = scene;
      requestAnimationFrame(() => requestAnimationFrame(() => {
        if (cancelled) return;
        setSceneReady(true);
        readyRef.current.resolve();
      }));
    })();
    return () => {
      cancelled = true;
      scene?.dispose();
    };
  }, [popup]);

  /* ---------- Lenis ---------- */
  useEffect(() => {
    window.history.scrollRestoration = 'manual';
    window.scrollTo(0, 0);
    const lenis = new Lenis({ lerp: 0.085 });
    lenisRef.current = lenis;
    lenis.stop();
    lenis.on('scroll', ScrollTrigger.update);
    const tick = t => lenis.raf(t * 1000);
    gsap.ticker.add(tick);
    gsap.ticker.lagSmoothing(0);
    return () => {
      gsap.ticker.remove(tick);
      lenis.destroy();
    };
  }, []);

  const go = target => lenisRef.current?.scrollTo(target, { duration: 1.8 });

  const onPreloaderDone = useCallback(() => {
    setIntro(true);
    lenisRef.current?.start();
    ScrollTrigger.refresh();
  }, []);

  /* ---------- Hero-Intro ---------- */
  useGSAP(
    () => {
      if (!intro) return;
      gsap.from('.hero .reveal', { y: 40, opacity: 0, stagger: 0.1, duration: 1.1, ease: 'power3.out', delay: 0.35 });
      gsap.from('.nav', { y: -80, opacity: 0, duration: 1, ease: 'expo.out', delay: 0.2 });
      gsap.from('.hero-hud', { x: 60, opacity: 0, duration: 1, ease: 'expo.out', delay: 0.9 });
      const s = sceneRef.current?.state;
      if (s) gsap.to(s, { introZ: 0, introY: 0, duration: 2.8, ease: 'expo.out' });
    },
    { dependencies: [intro], scope: root }
  );

  /* ---------- Scroll-Choreografie ---------- */
  useGSAP(
    () => {
      const scene = sceneRef.current;
      if (!sceneReady || !scene) return;
      const S = scene.state;
      const mm = gsap.matchMedia();

      gsap.to('.progress', { scaleX: 1, ease: 'none', scrollTrigger: { start: 0, end: 'max', scrub: true } });

      mm.add({ desk: '(min-width: 800px)', mob: '(max-width: 799px)' }, ctx => {
        const F = ctx.conditions.desk
          ? {
              hero: { camX: -280, camY: 20, camZ: 1150, lookX: -280, lookY: 0 },
              throw: { camX: -110, camY: 110, camZ: 1060, lookX: -250, lookY: 10 },
              close: { camX: -170, camY: 0, camZ: 560, lookX: 10, lookY: 72 }
            }
          : {
              hero: { camX: 0, camY: -235, camZ: 2150, lookX: 0, lookY: -235 },
              throw: { camX: 70, camY: 120, camZ: 1750, lookX: 0, lookY: 150 },
              close: { camX: -100, camY: 0, camZ: 780, lookX: 0, lookY: 70 }
            };
        gsap.set(S, { ...F.hero, hero: 1, p1: 0, p2: 0, p3: 0, led: 1 });

        gsap.to(S, {
          ...F.throw,
          hero: 0,
          ease: 'none',
          scrollTrigger: { trigger: '.hero', start: 'top top', end: 'bottom top', scrub: true }
        });
        gsap.to('.hero-content', {
          yPercent: -25,
          opacity: 0,
          ease: 'none',
          scrollTrigger: { trigger: '.hero', start: 'top top', end: '80% top', scrub: true }
        });

        const slots = gsap.utils.toArray('.slot');
        const totals = gsap.utils.toArray('.total-n');
        const tl = gsap.timeline({
          defaults: { ease: 'none' },
          scrollTrigger: { trigger: '.throw', start: 'top top', end: '+=3800', pin: true, scrub: 0.8 }
        });
        tl.from('.throw-head', { opacity: 0, y: 60, duration: 0.5 }, 0);
        [0, 1, 2].forEach(i => {
          const at = 0.5 + i * 1.25;
          tl.to(S, { [`p${i + 1}`]: 1, duration: 0.9 }, at)
            .fromTo(slots[i], { opacity: 0.15, scale: 0.7 }, { opacity: 1, scale: 1, duration: 0.25, ease: 'back.out(3)' }, at + 0.9)
            .to(totals[i], { opacity: 1, duration: 0.05 }, at + 0.92)
            .to(i === 0 ? '.total-0' : totals[i - 1], { opacity: 0, duration: 0.05 }, at + 0.92)
            .fromTo('.throw-flash', { opacity: 0 }, { opacity: 0.18, duration: 0.06, yoyo: true, repeat: 1 }, at + 0.9);
        });
        tl.to('.throw-head', { opacity: 0, x: -80, duration: 0.6 }, 4.3)
          .to(S, { ...F.close, duration: 1.4, ease: 'power2.inOut' }, 4.3)
          .to(S, { led: 2.4, duration: 0.12 }, 5.65)
          .to(S, { led: 1.25, duration: 0.6 }, 5.8)
          .fromTo('.big180', { scale: 0.4, opacity: 0 }, { scale: 1, opacity: 1, duration: 0.6, ease: 'back.out(2)' }, 5.65)
          .fromTo('.big180-sub', { opacity: 0, y: 30 }, { opacity: 1, y: 0, duration: 0.4 }, 6)
          .add(() => {
            if (tl.scrollTrigger?.direction === 1) sound.fanfare();
          }, 5.7)
          .to({}, { duration: 0.8 });
      });

      // 3D-Szene pausieren, sobald sie verdeckt ist
      ScrollTrigger.create({
        trigger: '.marquee',
        start: 'bottom top',
        onEnter: () => {
          scene.setRunning(false);
          canvasWrap.current.style.visibility = 'hidden';
        },
        onLeaveBack: () => {
          scene.setRunning(true);
          canvasWrap.current.style.visibility = 'visible';
        }
      });

      // allgemeine Einblendungen
      gsap.utils.toArray('.fade-up').forEach(el => {
        gsap.from(el, { y: 70, opacity: 0, duration: 1.1, ease: 'power3.out', scrollTrigger: { trigger: el, start: 'top 86%' } });
      });
      gsap.from('.bento > *', {
        y: 90,
        opacity: 0,
        stagger: 0.08,
        duration: 1,
        ease: 'power3.out',
        scrollTrigger: { trigger: '.bento', start: 'top 82%' }
      });
      gsap.from('.road-item', { y: 60, opacity: 0, stagger: 0.12, duration: 0.9, ease: 'power3.out', scrollTrigger: { trigger: '.road', start: 'top 80%' } });
      gsap.from('.road-line-fill', { scaleX: 0, ease: 'none', scrollTrigger: { trigger: '.road', start: 'top 75%', end: 'bottom 55%', scrub: true } });

      // Finale: Pfeil fliegt ins O
      const fin = gsap.timeline({ scrollTrigger: { trigger: '.final', start: 'top 65%' } });
      fin
        .from('.gameon .ch', { yPercent: 115, stagger: 0.05, duration: 1, ease: 'expo.out' })
        .from('.go-o svg', { scale: 0, rotate: -180, duration: 0.9, ease: 'back.out(1.6)' }, 0.3)
        .fromTo('.go-dart', { x: '-60vw', y: '40vh', scale: 3, rotate: -10, opacity: 0 }, { x: 0, y: 0, scale: 1, rotate: -32, opacity: 1, duration: 0.7, ease: 'power2.in' }, 0.9)
        .add(() => sound.thunk(1), 1.6)
        .fromTo('.go-ring', { scale: 0.2, opacity: 1 }, { scale: 2.6, opacity: 0, duration: 0.6, ease: 'power2.out' }, 1.6)
        .to('.gameon', { x: 8, duration: 0.05, repeat: 3, yoyo: true }, 1.6)
        .from('.final .reveal-f', { y: 30, opacity: 0, stagger: 0.1, duration: 0.8, ease: 'power3.out' }, 1.4);

      // Alle Trigger (auch die aus den Unter-Komponenten) in Seitenreihenfolge neu berechnen
      ScrollTrigger.sort();
      ScrollTrigger.refresh();
    },
    { dependencies: [sceneReady], scope: root }
  );

  /* ---------- Interaktion ---------- */
  const onHeroClick = e => {
    if (e.target.closest('button, a, .hero-hud')) return;
    const scene = sceneRef.current;
    if (!scene || !intro) return;
    const r = scene.throwAt(e.clientX, e.clientY);
    if (r === 'reset') setHud([]);
    if (r === 'throw') sound.whoosh();
  };

  const throwMyDart = cfg => {
    const scene = sceneRef.current;
    if (!scene) return;
    scene.setUserDart(cfg);
    scene.clearUser();
    setHud([]);
    go(0);
    setToast('Dein Pfeil ist geladen. Klick auf die Scheibe und wirf!');
    setTimeout(() => setToast(''), 4200);
  };

  const total = hud.reduce((a, b) => a + b.value, 0);

  return (
    <>
      <div className="scene-wrap" ref={canvasWrap} />
      <div className="pop-layer" ref={popLayer} />
      <Cursor />
      {!intro && <Preloader ready={readyRef.current.promise} onDone={onPreloaderDone} />}
      {toast && <div className="toast">{toast}</div>}

      <ClickSpark sparkColor="#ff3b3b" style={{ height: 'auto' }}>
        <div ref={root} className="site">
          <div className="progress" />
          <div className="grain" />

          {/* ---------- NAV ---------- */}
          <nav className="nav">
            <button className="logo" onClick={() => go(0)}>
              <Bull /> DARTFORGE
            </button>
            <div className="nav-links">
              <button onClick={() => go('#wurf')}>Wurf</button>
              <button onClick={() => go('#features')}>Features</button>
              <button onClick={() => go('#checkout')}>Checkout</button>
              <button onClick={() => go('#editor')}>Editor</button>
              <button onClick={() => go('#modi')}>Modi</button>
            </div>
            <div className="nav-right">
              <button className={`sound ${soundOn ? 'on' : ''}`} onClick={() => sound.toggle()} aria-label="Sound an/aus" title="Sound">
                <i />
                <i />
                <i />
                <i />
                <span>{soundOn ? 'Sound an' : 'Sound aus'}</span>
              </button>
              <span className="pill">
                <i /> Spielbereit · v1.0
              </span>
            </div>
          </nav>

          {/* ---------- HERO ---------- */}
          <header className="hero" onClick={onHeroClick} data-cursor="throw" data-cursor-label="KLICK = WURF">
            <div className="hero-shade" />
            <div className="hero-content">
              <div className="reveal eyebrow">
                <span className="dot" /> Ein Unity-Spiel · Steel-Tip
              </div>
              <h1 className="hero-title">
                {intro ? (
                  <>
                    <SplitText text="DART" tag="span" effect="rise" trigger="load" delay={70} duration={1.1} textAlign="left" className="ht-line" />
                    <SplitText text="FORGE" tag="span" effect="rise" trigger="load" delay={70} duration={1.1} textAlign="left" className="ht-line outline" hoverEffect="wave" />
                  </>
                ) : (
                  <span style={{ visibility: 'hidden' }}>DART</span>
                )}
              </h1>
              <p className="reveal tagline">
                {intro && (
                  <DecryptedText text="Schmiede deinen Pfeil. Wirf die 180." animateOn="view" sequential speed={32} characters="0123456789T20×▲◆" encryptedClassName="enc" />
                )}
              </p>
              <p className="reveal lead">
                Ein ultrarealistisches Dartspiel, in dem du deine Pfeile selbst baust: Gewicht, Barrel, Grip und Flights. Jede Entscheidung verändert, wie dein Pfeil fliegt.
              </p>
              <div className="reveal ctas">
                <button className="btn-primary" onClick={() => go('#editor')}>
                  Pfeil bauen <span>→</span>
                </button>
                <button className="btn-ghost" onClick={() => go('#wurf')}>
                  Wurf ansehen
                </button>
              </div>
            </div>

            <div className={`hero-hud ${hud.length ? '' : 'idle'}`}>
              <div className="hud-tip">Tipp auf die Scheibe = Wurf</div>
              <div className="hud-head">
                <span>Probewurf</span>
                <em>{hud.length < 3 ? 'Klick auf die Scheibe' : 'Klick = Pfeile ziehen'}</em>
              </div>
              <div className="hud-slots">
                {[0, 1, 2].map(i => (
                  <div key={i} className={`hud-slot ${hud[i] ? 'hit' : ''} ${hud[i]?.ring === 'T' ? 't' : ''}`}>
                    {hud[i] ? hud[i].label : '–'}
                  </div>
                ))}
                <div className="hud-total">
                  <small>Σ</small>
                  {total}
                </div>
              </div>
            </div>

            <div className="scroll-hint">
              <span>Scroll</span>
              <i />
            </div>
          </header>

          {/* ---------- DER WURF ---------- */}
          <section className="throw" id="wurf">
            <div className="throw-flash" />
            <div className="throw-inner">
              <div className="throw-head">
                <span className="kicker">01 · Der Wurf</span>
                <h2>
                  Drei Pfeile.
                  <br />
                  Eine Aufnahme.
                </h2>
                <p className="muted">Scroll weiter und wirf. Alles echtes 3D.</p>
                <div className="scoreboard">
                  {[0, 1, 2].map(i => (
                    <div className="slot" key={i}>
                      <small>Pfeil {i + 1}</small>
                      <b>T20</b>
                    </div>
                  ))}
                  <div className="total">
                    <small>Aufnahme</small>
                    <div className="total-stack">
                      <b className="total-0">0</b>
                      {[60, 120, 180].map(n => (
                        <b key={n} className="total-n">
                          {n}
                        </b>
                      ))}
                    </div>
                  </div>
                </div>
              </div>
            </div>
            <div className="big180">
              <div>180</div>
              <div className="big180-sub">ONE HUNDRED AND EIGHTY!</div>
            </div>
          </section>

          {/* ---------- MARQUEE ---------- */}
          <section className="marquee solid">
            <ScrollVelocity
              texts={['GAME SHOT ✦ ONE HUNDRED AND EIGHTY ✦ ', 'DOUBLE OUT ✦ BULLSEYE ✦ CHECKOUT ✦ ']}
              velocity={60}
              className="mq-text"
              outlineAlternate
              skewWithVelocity={8}
            />
          </section>

          <div className="solid">
            {/* ---------- ZAHLEN ---------- */}
            <section className="numbers fade-up">
              {[
                [451, 'mm', 'Board-Durchmesser'],
                [82, '', 'Trefferfelder'],
                [180, '', 'Maximum pro Aufnahme'],
                [170, '', 'Höchstes Checkout']
              ].map(([n, s, l]) => (
                <div className="num-item" key={l}>
                  <div className="num-big">
                    <CountUp to={n} duration={2.2} />
                    {s && <small>{s}</small>}
                  </div>
                  <div className="num-label">{l}</div>
                </div>
              ))}
            </section>

            {/* ---------- FEATURES ---------- */}
            <section className="section" id="features">
              <div className="section-head fade-up">
                <span className="kicker">02 · Features</span>
                <h2>So echt wie am Oche.</h2>
                <p className="muted">Das alles steckt schon im Spiel.</p>
              </div>
              <Bento />
            </section>

            {/* ---------- CHECKOUT ---------- */}
            <section className="section" id="checkout">
              <div className="section-head fade-up">
                <span className="kicker">03 · Checkout-Rechner</span>
                <h2>Wie komm ich raus?</h2>
                <p className="muted">Stell deinen Rest ein. Der Rechner zeigt dir den Weg und markiert die Felder auf der Scheibe. Genau so soll die Checkout-Hilfe im Spiel funktionieren.</p>
              </div>
              <div className="fade-up">
                <Checkout />
              </div>
            </section>

            {/* ---------- EDITOR ---------- */}
            <section className="section" id="editor">
              <div className="section-head fade-up">
                <span className="kicker">04 · Pfeil-Editor</span>
                <h2>Dein Pfeil. Deine Regeln.</h2>
                <p className="muted">Bau deinen Pfeil zusammen und schau, wie sich die Flugbahn verändert. Dann klick auf „Diesen Pfeil werfen“ und probier ihn oben an der Scheibe aus.</p>
              </div>
              <div className="fade-up">
                <DartBuilder onThrow={throwMyDart} />
              </div>
            </section>
          </div>

          {/* ---------- MODI ---------- */}
          <Modes />

          <div className="solid">
            {/* ---------- ROADMAP ---------- */}
            <section className="section" id="roadmap">
              <div className="section-head fade-up">
                <span className="kicker">06 · Roadmap</span>
                <h2>Gebaut mit Unity.</h2>
                <p className="muted">
                  Board, Physik, Pfeil-Editor und alle Spielmodi sind fertig. Als Nächstes: online gegen Freunde.
                </p>
              </div>
              <div className="road">
                <div className="road-line">
                  <div className="road-line-fill" />
                </div>
                {ROADMAP.map(([p, t, d, done]) => (
                  <div className="road-item" key={p}>
                    <span className={`road-dot ${done ? 'done' : 'now'}`} />
                    <small>
                      {p}
                      <em>{done ? ' · fertig' : ' · jetzt'}</em>
                    </small>
                    <h3>{t}</h3>
                    <p>{d}</p>
                  </div>
                ))}
              </div>
            </section>

            {/* ---------- FINALE ---------- */}
            <section className="final">
              <h2 className="gameon" aria-label="Game on.">
                {'GAME'.split('').map((c, i) => (
                  <span className="ch-wrap" key={i}>
                    <span className="ch">{c}</span>
                  </span>
                ))}
                <span className="ch-gap" />
                <span className="go-o">
                  <svg viewBox="-50 -50 100 100">
                    <circle r="48" fill="#0b0b0b" stroke="#ff3b3b" strokeWidth="4" />
                    <circle r="36" fill="#16804a" />
                    <circle r="28" fill="#efe3c4" />
                    <circle r="18" fill="#d7262e" />
                    <circle r="8" fill="#0b0b0b" />
                  </svg>
                  <span className="go-ring" />
                  <span className="go-dart">
                    <DartSide flight="#ff2e88" />
                  </span>
                </span>
                {'N.'.split('').map((c, i) => (
                  <span className="ch-wrap red" key={i}>
                    <span className="ch">{c}</span>
                  </span>
                ))}
              </h2>
              <p className="muted reveal-f">
                DARTFORGE ist spielbereit. Doppelklick auf das Symbol auf dem Desktop, und ab ans Oche.
              </p>
              <div className="reveal-f final-ctas">
                <button className="btn-primary" onClick={() => go(0)}>
                  Nochmal werfen <span>↑</span>
                </button>
                <button className="btn-ghost" onClick={() => go('#editor')}>
                  Zum Editor
                </button>
              </div>
            </section>

            <footer className="footer">
              <span>
                <Bull /> DARTFORGE
              </span>
              <span>Ein Unity-Projekt von Tarik</span>
              <span>© 2026</span>
            </footer>
          </div>
        </div>
      </ClickSpark>
    </>
  );
}

function Bull() {
  return (
    <svg viewBox="0 0 20 20" width="18" height="18" aria-hidden="true">
      <circle cx="10" cy="10" r="9" fill="none" stroke="#16a35a" strokeWidth="2" />
      <circle cx="10" cy="10" r="5" fill="none" stroke="#efe3c4" strokeWidth="1.5" />
      <circle cx="10" cy="10" r="2.4" fill="#e3262f" />
    </svg>
  );
}
