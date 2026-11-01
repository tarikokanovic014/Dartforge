/* Synthetische Sounds über WebAudio – keine Dateien nötig. */
let ctx = null;
let enabled = false;
const listeners = new Set();

export const sound = {
  get enabled() {
    return enabled;
  },
  async toggle() {
    try {
      if (!ctx) ctx = new (window.AudioContext || window.webkitAudioContext)();
      if (ctx.state === 'suspended') await ctx.resume();
      enabled = !enabled;
      if (enabled) sound.thunk(0.6);
    } catch {
      enabled = false;
    }
    listeners.forEach(f => f(enabled));
    return enabled;
  },
  subscribe(f) {
    listeners.add(f);
    return () => listeners.delete(f);
  },

  thunk(power = 1) {
    if (!enabled || !ctx) return;
    try {
      const t = ctx.currentTime;
      // Rauschen = Einschlag ins Sisal
      const len = Math.floor(ctx.sampleRate * 0.09);
      const buf = ctx.createBuffer(1, len, ctx.sampleRate);
      const d = buf.getChannelData(0);
      for (let i = 0; i < len; i++) d[i] = (Math.random() * 2 - 1) * Math.pow(1 - i / len, 3);
      const noise = ctx.createBufferSource();
      noise.buffer = buf;
      const lp = ctx.createBiquadFilter();
      lp.type = 'lowpass';
      lp.frequency.value = 1800;
      const ng = ctx.createGain();
      ng.gain.value = 0.55 * power;
      noise.connect(lp).connect(ng).connect(ctx.destination);
      noise.start(t);

      // Körper = tiefer Schlag
      const osc = ctx.createOscillator();
      osc.type = 'sine';
      osc.frequency.setValueAtTime(170, t);
      osc.frequency.exponentialRampToValueAtTime(55, t + 0.12);
      const og = ctx.createGain();
      og.gain.setValueAtTime(0.7 * power, t);
      og.gain.exponentialRampToValueAtTime(0.001, t + 0.16);
      osc.connect(og).connect(ctx.destination);
      osc.start(t);
      osc.stop(t + 0.2);
    } catch {
      /* egal */
    }
  },

  whoosh() {
    if (!enabled || !ctx) return;
    try {
      const t = ctx.currentTime;
      const len = Math.floor(ctx.sampleRate * 0.25);
      const buf = ctx.createBuffer(1, len, ctx.sampleRate);
      const d = buf.getChannelData(0);
      for (let i = 0; i < len; i++) d[i] = (Math.random() * 2 - 1) * Math.sin((Math.PI * i) / len);
      const src = ctx.createBufferSource();
      src.buffer = buf;
      const bp = ctx.createBiquadFilter();
      bp.type = 'bandpass';
      bp.Q.value = 1.2;
      bp.frequency.setValueAtTime(600, t);
      bp.frequency.exponentialRampToValueAtTime(2600, t + 0.22);
      const g = ctx.createGain();
      g.gain.value = 0.12;
      src.connect(bp).connect(g).connect(ctx.destination);
      src.start(t);
    } catch {
      /* egal */
    }
  },

  fanfare() {
    if (!enabled || !ctx) return;
    try {
      const t = ctx.currentTime;
      [523.25, 659.25, 783.99, 1046.5].forEach((f, i) => {
        const o = ctx.createOscillator();
        o.type = 'triangle';
        o.frequency.value = f;
        const g = ctx.createGain();
        const s = t + i * 0.09;
        g.gain.setValueAtTime(0, s);
        g.gain.linearRampToValueAtTime(0.18, s + 0.02);
        g.gain.exponentialRampToValueAtTime(0.001, s + 0.6);
        o.connect(g).connect(ctx.destination);
        o.start(s);
        o.stop(s + 0.65);
      });
    } catch {
      /* egal */
    }
  }
};
