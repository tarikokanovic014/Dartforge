// Seitenansicht eines Pfeils. Spitze liegt rechts bei x=300 (Mitte y=30).
// Mit transform-origin "100% 50%" dreht er sich um die Spitze.
export default function DartSide({ flight = '#ff2e88', className = '', style }) {
  const grooves = Array.from({ length: 11 }, (_, i) => 168 + i * 7);
  return (
    <svg viewBox="0 0 300 60" className={className} style={style} aria-hidden="true">
      <defs>
        <linearGradient id="ds-metal" x1="0" y1="0" x2="0" y2="1">
          <stop offset="0" stopColor="#9aa1ab" />
          <stop offset="0.35" stopColor="#eef1f5" />
          <stop offset="0.6" stopColor="#59606b" />
          <stop offset="1" stopColor="#2a2e35" />
        </linearGradient>
        <linearGradient id="ds-tung" x1="0" y1="0" x2="0" y2="1">
          <stop offset="0" stopColor="#4a4f58" />
          <stop offset="0.35" stopColor="#c7ccd4" />
          <stop offset="0.65" stopColor="#3a3e46" />
          <stop offset="1" stopColor="#15171b" />
        </linearGradient>
        <linearGradient id="ds-shaft" x1="0" y1="0" x2="0" y2="1">
          <stop offset="0" stopColor="#333" />
          <stop offset="0.4" stopColor="#777" />
          <stop offset="1" stopColor="#0c0c0c" />
        </linearGradient>
      </defs>
      {/* Flight */}
      <path d="M8 30 L22 2 L78 6 L96 30 L78 54 L22 58 Z" fill={flight} opacity="0.92" />
      <path d="M8 30 L96 30" stroke="rgba(0,0,0,.35)" strokeWidth="1.5" />
      {/* Shaft */}
      <path d="M86 26.5 L160 25.5 L160 34.5 L86 33.5 Z" fill="url(#ds-shaft)" />
      <rect x="150" y="24.5" width="6" height="11" rx="1.5" fill="#555" />
      {/* Barrel */}
      <path d="M160 23 C170 20, 230 19.5, 244 22.5 L250 25.5 L250 34.5 L244 37.5 C230 40.5, 170 40, 160 37 Z" fill="url(#ds-tung)" />
      {grooves.map(x => (
        <rect key={x} x={x} y="20.5" width="2.2" height="19" fill="rgba(0,0,0,.45)" />
      ))}
      {/* Spitze */}
      <path d="M250 27.5 L296 29.4 L300 30 L296 30.6 L250 32.5 Z" fill="url(#ds-metal)" />
    </svg>
  );
}
