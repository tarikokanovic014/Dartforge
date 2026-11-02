import { useEffect, useMemo, useRef, useState } from 'react';
import * as THREE from 'three';
import { gsap } from 'gsap';
import { OrbitControls } from 'three/examples/jsm/controls/OrbitControls.js';
import { RoomEnvironment } from 'three/examples/jsm/environments/RoomEnvironment.js';
import {
  MATERIALS, SHAPES, GRIPS, TIPS, SHAFTS, FLIGHTS, PATTERNS, FLIGHT_COLORS, PRESETS, PRO_PRESETS, DEFAULT_CFG,
  createDart, disposeGroup, buildProfiles, centerOfGravity, flightStats
} from '../lib/dartModel';

const pick = o => {
  const k = Object.keys(o);
  return k[Math.floor(Math.random() * k.length)];
};

export default function DartBuilder({ onThrow }) {
  const mountRef = useRef(null);
  const threeRef = useRef(null);
  const [cfg, setCfg] = useState(DEFAULT_CFG);
  const set = (k, v) => setCfg(c => ({ ...c, [k]: v }));

  const prof = useMemo(() => buildProfiles(cfg), [cfg]);
  const cog = useMemo(() => centerOfGravity(cfg, prof), [cfg, prof]);
  const stats = useMemo(() => flightStats(cfg, prof, cog), [cfg, prof, cog]);

  useEffect(() => {
    const el = mountRef.current;
    const renderer = new THREE.WebGLRenderer({ antialias: true, alpha: true });
    renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
    renderer.toneMapping = THREE.ACESFilmicToneMapping;
    renderer.outputColorSpace = THREE.SRGBColorSpace;
    renderer.shadowMap.enabled = true;
    el.appendChild(renderer.domElement);

    const scene = new THREE.Scene();
    const pmrem = new THREE.PMREMGenerator(renderer);
    scene.environment = pmrem.fromScene(new RoomEnvironment(), 0.04).texture;

    const camera = new THREE.PerspectiveCamera(26, 1, 1, 3000);
    camera.position.set(0, 70, 365);

    const key = new THREE.DirectionalLight('#ffffff', 1.6);
    key.position.set(80, 160, 120);
    key.castShadow = true;
    key.shadow.mapSize.set(1024, 1024);
    Object.assign(key.shadow.camera, { left: -120, right: 120, top: 120, bottom: -120, near: 10, far: 600 });
    scene.add(key);
    const rim = new THREE.DirectionalLight('#ff4d6d', 1.6);
    rim.position.set(-120, -40, -100);
    scene.add(rim);

    // Schattenboden
    const floor = new THREE.Mesh(new THREE.PlaneGeometry(800, 800), new THREE.ShadowMaterial({ opacity: 0.35 }));
    floor.rotation.x = -Math.PI / 2;
    floor.position.y = -42;
    floor.receiveShadow = true;
    scene.add(floor);

    const holder = new THREE.Group();
    holder.rotation.z = -Math.PI / 2;
    scene.add(holder);
    const spin = new THREE.Group();
    holder.add(spin);

    const controls = new OrbitControls(camera, renderer.domElement);
    controls.enableZoom = false;
    controls.enablePan = false;
    controls.enableDamping = true;
    controls.rotateSpeed = 0.6;
    controls.minPolarAngle = 0.5;
    controls.maxPolarAngle = 2.2;

    const resize = () => {
      const w = el.clientWidth;
      const h = el.clientHeight;
      renderer.setSize(w, h);
      camera.aspect = w / h;
      // so weit weg, dass ~215 mm in die Breite passen
      const fit = 215 / (camera.aspect * 2 * Math.tan(THREE.MathUtils.degToRad(13)));
      camera.position.setLength(Math.max(360, fit));
      camera.updateProjectionMatrix();
    };
    resize();
    const ro = new ResizeObserver(resize);
    ro.observe(el);

    let visible = true;
    const io = new IntersectionObserver(([e]) => (visible = e.isIntersecting));
    io.observe(el);

    let raf;
    const t0 = performance.now();
    const loop = () => {
      raf = requestAnimationFrame(loop);
      if (!visible) return;
      const t = (performance.now() - t0) / 1000;
      spin.rotation.y += 0.006;
      holder.position.y = Math.sin(t * 1.2) * 3;
      controls.update();
      renderer.render(scene, camera);
    };
    loop();

    threeRef.current = { spin };
    return () => {
      cancelAnimationFrame(raf);
      ro.disconnect();
      io.disconnect();
      controls.dispose();
      renderer.dispose();
      pmrem.dispose();
      el.removeChild(renderer.domElement);
    };
  }, []);

  useEffect(() => {
    const t = threeRef.current;
    if (!t) return;
    const { spin } = t;
    spin.children.slice().forEach(o => {
      spin.remove(o);
      disposeGroup(o);
    });
    const dart = createDart(cfg, { segments: 96, castShadow: true });
    dart.position.y = -dart.userData.prof.total / 2;
    spin.add(dart);
    gsap.fromTo(spin.scale, { x: 0.94, y: 0.94, z: 0.94 }, { x: 1, y: 1, z: 1, duration: 0.6, ease: 'elastic.out(1, 0.5)' });
  }, [cfg]);

  const randomize = () =>
    setCfg({
      material: pick(MATERIALS),
      shape: pick(SHAPES),
      grip: pick(GRIPS),
      weight: 16 + Math.floor(Math.random() * 15),
      tip: pick(TIPS),
      shaft: pick(SHAFTS),
      flight: pick(FLIGHTS),
      flightColor: FLIGHT_COLORS[Math.floor(Math.random() * FLIGHT_COLORS.length)][0],
      pattern: pick(PATTERNS)
    });

  const cogPct = (cog / prof.total) * 100;
  const balance = cogPct < 33 ? 'Front' : cogPct < 40 ? 'Mittig' : 'Hinten';

  // Flugbahn-Vorschau (2,37 m → 300px)
  const path = d => {
    const pts = [];
    for (let i = 0; i <= 30; i++) {
      const x = i / 30;
      const y = 50 - 45 * Math.sin(x * Math.PI * 0.82) + d * 0.28 * x * x;
      pts.push(`${10 + x * 300},${y.toFixed(1)}`);
    }
    return pts.join(' ');
  };

  const Seg = ({ k, opts }) => (
    <div className="seg">
      {Object.entries(opts).map(([v, label]) => (
        <button key={v} className={cfg[k] === v ? 'on' : ''} onClick={() => set(k, v)}>
          {Array.isArray(label) ? label[0] : label}
        </button>
      ))}
    </div>
  );

  const Bar = ({ label, v }) => (
    <div className="bar">
      <span>{label}</span>
      <div className="bar-track">
        <i style={{ transform: `scaleX(${v / 100})` }} />
      </div>
      <b>{Math.round(v)}</b>
    </div>
  );

  return (
    <div className="builder">
      <div className="builder-stage" data-cursor="drag" data-cursor-label="DREHEN">
        <div className="builder-glow" />
        <div ref={mountRef} className="builder-canvas" />
        <div className="builder-hint">Ziehen zum Drehen</div>
        <div className="builder-stats">
          <div>
            <span>Gewicht</span>
            <b>{cfg.weight} g</b>
          </div>
          <div>
            <span>Länge</span>
            <b>{Math.round(prof.total)} mm</b>
          </div>
          <div>
            <span>Barrel Ø</span>
            <b>{(prof.R * 2).toFixed(1)} mm</b>
          </div>
          <div>
            <span>Schwerpunkt</span>
            <b>{balance}</b>
          </div>
        </div>
      </div>

      <div className="builder-panel">
        <div className="presets">
          {PRESETS.map(p => (
            <button key={p.name} onClick={() => setCfg(p.cfg)}>
              {p.name}
            </button>
          ))}
          <button className="dice" onClick={randomize} title="Zufälliger Pfeil">
            🎲 Zufall
          </button>
        </div>
        <div className="presets pros">
          <span className="presets-label">Im Stil der Profis · Namen abgewandelt</span>
          {PRO_PRESETS.map(p => (
            <button key={p.name} onClick={() => setCfg(p.cfg)}>
              {p.name}
            </button>
          ))}
        </div>

        <div className="panel-grid">
          <div className="full">
            <label>Material</label>
            <div className="seg seg-wrap">
              {Object.entries(MATERIALS).map(([v, mm]) => (
                <button key={v} className={cfg.material === v ? 'on' : ''} onClick={() => set('material', v)}>
                  <i style={{ background: mm.color }} />
                  {mm.label}
                </button>
              ))}
            </div>
          </div>
          <div>
            <label>Barrel-Form</label>
            <Seg k="shape" opts={SHAPES} />
          </div>
          <div>
            <label>Grip</label>
            <Seg k="grip" opts={GRIPS} />
          </div>
          <div className="full">
            <label>
              Gewicht <em>{cfg.weight} g</em>
            </label>
            <input
              type="range"
              min="16"
              max="30"
              step="1"
              value={cfg.weight}
              onChange={e => set('weight', +e.target.value)}
              style={{ '--p': `${((cfg.weight - 16) / 14) * 100}%` }}
              aria-label="Gewicht"
            />
          </div>
          <div>
            <label>Spitze</label>
            <Seg k="tip" opts={TIPS} />
          </div>
          <div>
            <label>Shaft</label>
            <Seg k="shaft" opts={SHAFTS} />
          </div>
          <div className="full">
            <label>Flight</label>
            <Seg k="flight" opts={FLIGHTS} />
          </div>
          <div className="full">
            <label>Design</label>
            <Seg k="pattern" opts={PATTERNS} />
          </div>
          <div className="full swatches">
            {FLIGHT_COLORS.map(([c, n]) => (
              <button
                key={c}
                title={n}
                aria-label={n}
                className={cfg.flightColor === c ? 'on' : ''}
                onClick={() => set('flightColor', c)}
                style={{ background: c === 'clear' ? 'linear-gradient(135deg,#fff5,#fff1 50%,#fff4)' : c }}
              />
            ))}
          </div>
        </div>

        <div className="flight-preview">
          <div className="fp-head">
            <span>Flugbahn-Vorschau</span>
            <em>Fall: {Math.round(stats.drop)} mm</em>
          </div>
          <svg viewBox="0 0 320 110">
            <line x1="10" y1="100" x2="310" y2="100" stroke="#ffffff20" />
            <rect x="306" y="20" width="6" height="70" rx="2" fill="#1c1c1f" stroke="#ffffff30" />
            <polyline points={path(118)} fill="none" stroke="#ffffff30" strokeDasharray="4 4" strokeWidth="1.5" />
            <polyline points={path(stats.drop)} fill="none" stroke="#ff3b3b" strokeWidth="2.5" strokeLinecap="round" style={{ transition: 'all .4s' }} />
            <text x="12" y="14" className="svg-lbl">
              — Standard 22 g
            </text>
          </svg>
          <Bar label="Stabilität" v={stats.stability} />
          <Bar label="Tempo" v={stats.speed} />
          <Bar label="Grip" v={stats.grip} />
          <p className="fp-note">Grobe Vorschau. Im Spiel berechnet die Physik-Engine den Flug genau.</p>
        </div>

        <button className="btn-primary throw-btn" onClick={() => onThrow?.(cfg)}>
          Diesen Pfeil werfen <span>↑</span>
        </button>
      </div>
    </div>
  );
}
