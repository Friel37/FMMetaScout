// FMMetaScout promo: "The whole save, in seven seconds." 40 s, 1920x1080, drawn in code.
import { clamp, easeInOut, easeOut, film, mix, music, ramp, spring, useFrame } from "raea";
import { createMemo, For, Show } from "solid-js";
import logo from "./logo.svg";
import sans4 from "./fira-sans-400-latin.woff2";
import sans6 from "./fira-sans-600-latin.woff2";
import sans7 from "./fira-sans-700-latin.woff2";
import code4 from "./fira-code-400.woff2";
import code6 from "./fira-code-600.woff2";

const FPS = 30;
const W = 1920;
const H = 1080;
const C = {
  bg: "#0a0f15",
  card: "#0f161f",
  card2: "#16212d",
  line: "#233243",
  lime: "#c2f25c",
  limeHi: "#d6ff7a",
  blue: "#5cb8ff",
  text: "#eef3f8",
  mute: "#8aa0b6",
  ink: "#0c1704",
};
const SANS = "Fira Sans";
const MONO = "Fira Code";

const useT = () => {
  const f = useFrame();
  return () => f() / FPS;
};
/** 0 before a, 1 between, 0 after b, with eased edges. */
const span = (t: number, a: number, b: number, edge = 0.45) =>
  easeInOut(ramp(t, a, a + edge)) * (1 - easeInOut(ramp(t, b - edge, b)));
const hash = (i: number, k: number) => {
  const x = Math.sin(i * 127.1 + k * 311.7) * 43758.5453;
  return x - Math.floor(x);
};
const commas = (n: number) => Math.round(n).toString().replace(/\B(?=(\d{3})+(?!\d))/g, ",");

// ---------- the crowd of dots ----------
const N = 1200;
const HERO = { x: 980, y: 560 };
const COLS = 48;
const GRID = { x: 170, y: 330, gap: 16 };
const dots = Array.from({ length: N }, (_, i) => {
  if (i === 0) return { i, fx: HERO.x, fy: HERO.y, gx: GRID.x, gy: GRID.y, d: 0, rank: 1, tw: 0 };
  let fx = 150 + hash(i, 1) * 1620,
    fy = 160 + hash(i, 2) * 760;
  // keep a little dark room round the hero so it reads alone
  const dx = fx - HERO.x,
    dy = fy - HERO.y,
    r = Math.hypot(dx, dy);
  if (r < 40) {
    fx = HERO.x + (dx / (r || 1)) * 40;
    fy = HERO.y + (dy / (r || 1)) * 40;
  }
  return {
    i,
    fx,
    fy,
    gx: GRID.x + (i % COLS) * GRID.gap,
    gy: GRID.y + Math.floor(i / COLS) * GRID.gap,
    d: hash(i, 3),
    rank: hash(i, 4) * 0.995,
    tw: hash(i, 5) * 6.28,
  };
});

// ---------- the camera (phase 1-2 only) ----------
function camera(t: number) {
  const out = easeInOut(ramp(t, 0.5, 4.4)),
    press = easeOut(ramp(t, 5.15, 5.4)) * (1 - easeInOut(ramp(t, 5.4, 6.6))),
    z = Math.exp(mix(Math.log(7), 0, out)) * (1 + press * 0.12),
    fx = mix(HERO.x, W / 2, out),
    fy = mix(HERO.y, H / 2, out);
  return `translate(${W / 2} ${H / 2}) scale(${z}) translate(${-fx} ${-fy})`;
}

// Phase 3 places
const CB = { x: 560, y: 560 };
const ST = { x: 1360, y: 560 };
const XI_GRID_HOME = { x: GRID.x + 37 * GRID.gap, y: GRID.y };

function heroAt(t: number) {
  const grid = { x: dots[0].gx, y: dots[0].gy };
  const toGrid = easeInOut(ramp(t, 5.6, 6.6));
  let x = mix(HERO.x, grid.x, toGrid),
    y = mix(HERO.y, grid.y, toGrid);
  const toCB = easeInOut(ramp(t, 13.2, 14.4));
  x = mix(x, CB.x, toCB);
  y = mix(y, CB.y, toCB);
  const back = easeInOut(ramp(t, 20.0, 21.2));
  x = mix(x, HERO.x, back);
  y = mix(y, HERO.y, back);
  return { x, y };
}

function Field() {
  const t = useT();
  return (
    <svg viewBox={`0 0 ${W} ${H}`} style={{ position: "absolute", inset: 0 }}>
      <g transform={camera(t())}>
        {/* faint pitch lines under the crowd */}
        <g
          opacity={0.5 * ramp(t(), 1.2, 3.2) * (1 - ramp(t(), 5.6, 6.6)) + 0.5 * ramp(t(), 20.6, 21.6) * (1 - ramp(t(), 24.0, 24.6))}
          stroke={C.line}
          stroke-width={2}
          fill="none"
        >
          <rect x={140} y={150} width={1640} height={780} rx={6} />
          <line x1={960} y1={150} x2={960} y2={930} />
          <circle cx={960} cy={540} r={110} />
          <rect x={140} y={360} width={200} height={360} />
          <rect x={1580} y={360} width={200} height={360} />
        </g>
        <For each={dots}>
          {(d) => {
            const s = createMemo(() => {
              const tt = t();
              if (d.i === 0) return { x: 0, y: 0, o: 0, r: 0 };
              const go = easeInOut(ramp(tt, 5.6 + d.d * 1.4, 6.6 + d.d * 1.4)),
                back = easeInOut(ramp(tt, 20.3 + d.d * 0.8, 21.1 + d.d * 0.8)),
                k = go * (1 - back);
              let o = ramp(tt, 0.9 + d.d * 1.6, 1.8 + d.d * 1.6) * (0.55 + 0.25 * Math.sin(tt * 2 + d.tw));
              o *= 1 - 0.86 * ramp(tt, 12, 12.8) * (1 - ramp(tt, 20.3, 21.1));
              for (const [at, thr] of [
                [22.0, 0.7],
                [22.8, 0.95],
                [23.6, 0.993],
              ])
                if (d.rank < thr) o *= 1 - ramp(tt, at, at + 0.35);
              o *= 1 - ramp(tt, 24.1, 24.4);
              return { x: mix(d.fx, d.gx, k), y: mix(d.fy, d.gy, k), o, r: mix(2.6, 3.6, k) };
            });
            return (
              <Show when={s().o > 0.003}>
                <circle cx={s().x} cy={s().y} r={s().r} fill={C.blue} opacity={s().o} />
              </Show>
            );
          }}
        </For>
        <Hero />
      </g>
    </svg>
  );
}

function Hero() {
  const t = useT();
  const p = () => heroAt(t());
  const o = () => 1 - ramp(t(), 24.5, 24.9);
  const r = () => 6 + Math.sin(t() * 3) * 1.2;
  return (
    <g opacity={o()}>
      <circle cx={p().x} cy={p().y} r={r() * 3.2} fill={C.lime} opacity={0.12} />
      <circle cx={p().x} cy={p().y} r={r() * 1.8} fill={C.lime} opacity={0.22} />
      <circle cx={p().x} cy={p().y} r={r()} fill={C.limeHi} />
    </g>
  );
}

// ---------- the scout's lens (screen space) ----------
function LensShape(props: { x: number; y: number; s: number; color: string; lock: number }) {
  return (
    <g transform={`translate(${props.x} ${props.y}) scale(${props.s})`}>
      <circle r={46} fill="none" stroke={props.color} stroke-width={6} />
      <circle r={46} fill={props.color} opacity={0.06} />
      <path d="M34 34 L70 70" stroke={props.color} stroke-width={11} stroke-linecap="round" />
      <g opacity={props.lock} stroke={props.color} stroke-width={3}>
        <line x1={-62} y1={0} x2={-52} y2={0} />
        <line x1={52} y1={0} x2={62} y2={0} />
        <line x1={0} y1={-62} x2={0} y2={-52} />
        <line x1={0} y1={52} x2={0} y2={62} />
      </g>
    </g>
  );
}
function Lens() {
  const t = useT();
  const glide = () => easeOut(ramp(t(), 1.8, 3.6));
  const x = () => mix(380, HERO.x, glide()) + Math.sin(glide() * Math.PI) * 40;
  const y = () => mix(860, HERO.y, glide()) - Math.sin(glide() * Math.PI) * 120;
  const press = () => {
    const a = ramp(t(), 5.15, 5.3),
      b = ramp(t(), 5.3, 5.6);
    return 1 - 0.14 * a + 0.14 * easeOut(b);
  };
  const o = () => ramp(t(), 1.8, 2.3) * (1 - ramp(t(), 5.7, 6.1));
  const pulse = () => ramp(t(), 5.25, 6.3);
  return (
    <svg viewBox={`0 0 ${W} ${H}`} style={{ position: "absolute", inset: 0 }}>
      <g opacity={o()}>
        <LensShape x={x()} y={y()} s={press()} color={C.lime} lock={easeOut(ramp(t(), 3.6, 4.0))} />
      </g>
      <Show when={pulse() > 0 && pulse() < 1}>
        <circle
          cx={HERO.x}
          cy={HERO.y}
          r={mix(50, 900, easeOut(pulse()))}
          fill="none"
          stroke={C.lime}
          stroke-width={mix(6, 1, pulse())}
          opacity={1 - pulse()}
        />
      </Show>
    </svg>
  );
}

// ---------- phase 2: the export card ----------
function ExportCard() {
  const t = useT();
  const p = () => easeInOut(ramp(t(), 6.0, 9.4));
  const o = () => span(t(), 5.8, 12.2, 0.5);
  const R = 118,
    L = 2 * Math.PI * R;
  const secs = () => (p() < 1 ? (p() * 7).toFixed(1) + " s" : "~7 seconds");
  return (
    <div
      style={{
        position: "absolute",
        left: "1120px",
        top: "300px",
        width: "620px",
        height: "440px",
        background: C.card,
        border: `1px solid ${C.line}`,
        "border-radius": "18px",
        opacity: o(),
        translate: `${mix(40, 0, easeOut(ramp(t(), 5.8, 6.5)))}px 0px`,
      }}
    >
      <svg viewBox="0 0 620 440" style={{ position: "absolute", inset: 0 }}>
        <circle cx={170} cy={220} r={R} fill="none" stroke={C.card2} stroke-width={16} />
        <circle
          cx={170}
          cy={220}
          r={R}
          fill="none"
          stroke={C.lime}
          stroke-width={16}
          stroke-linecap="round"
          stroke-dasharray={`${L * p()} ${L}`}
          transform="rotate(-90 170 220)"
        />
      </svg>
      <div
        style={{
          position: "absolute",
          left: "52px",
          top: "190px",
          width: "236px",
          "text-align": "center",
          "font-family": MONO,
          "font-size": p() < 1 ? "44px" : "34px",
          "font-weight": 600,
          color: p() < 1 ? C.text : C.lime,
        }}
      >
        {secs()}
      </div>
      <div
        style={{
          position: "absolute",
          left: "330px",
          top: "120px",
          "font-family": MONO,
          color: C.mute,
          "font-size": "28px",
        }}
      >
        READING FM27
      </div>
      <div style={{ position: "absolute", left: "330px", top: "170px", "font-family": MONO, color: C.text, "font-size": "46px", "font-weight": 600 }}>
        {commas(256000 * p())}
      </div>
      <div style={{ position: "absolute", left: "330px", top: "226px", "font-family": SANS, color: C.mute, "font-size": "30px" }}>players</div>
      <div style={{ position: "absolute", left: "330px", top: "270px", "font-family": MONO, color: C.text, "font-size": "46px", "font-weight": 600 }}>
        {commas(67000 * p())}
      </div>
      <div style={{ position: "absolute", left: "330px", top: "326px", "font-family": SANS, color: C.mute, "font-size": "30px" }}>staff</div>
    </div>
  );
}

// ---------- phase 3: positional meta ----------
const CB_W = [0.92, 0.86, 0.8, 0.42, 0.3, 0.24];
const ST_W = [0.26, 0.34, 0.48, 0.9, 0.86, 0.8];
function Zone(props: { x: number; y: number; label: string; weights: number[]; meta: number; pa: number; on: number; t: number }) {
  const bar = () => easeOut(ramp(props.t, 15.0, 16.4));
  const wt = () => easeOut(ramp(props.t, 14.4, 15.4));
  return (
    <g opacity={props.on}>
      <circle cx={props.x} cy={props.y} r={120} fill={C.lime} opacity={0.07} />
      <circle cx={props.x} cy={props.y} r={120} fill="none" stroke={C.lime} stroke-width={2} stroke-dasharray="8 8" />
      {/* weight strip above */}
      <For each={props.weights}>
        {(w, i) => (
          <rect
            x={props.x - 84 + i() * 30}
            y={props.y - 160 - 70 * w * wt()}
            width={18}
            height={70 * w * wt()}
            rx={3}
            fill={C.blue}
            opacity={0.85}
          />
        )}
      </For>
      {/* meta bars below */}
      <rect x={props.x - 150} y={props.y + 160} width={300} height={14} rx={7} fill={C.card2} />
      <rect x={props.x - 150} y={props.y + 160} width={300 * props.meta * bar()} height={14} rx={7} fill={C.lime} />
      <rect x={props.x - 150} y={props.y + 220} width={300} height={14} rx={7} fill={C.card2} />
      <rect x={props.x - 150} y={props.y + 220} width={300 * props.pa * bar()} height={14} rx={7} fill={C.blue} />
    </g>
  );
}
function ZoneLabels(props: { x: number; label: string; on: number }) {
  const lab = (top: number, text: string, color: string, size = 28, font = MONO) => (
    <div
      style={{
        position: "absolute",
        left: `${props.x - 150}px`,
        top: `${top}px`,
        width: "300px",
        "font-family": font,
        "font-size": `${size}px`,
        color,
      }}
    >
      {text}
    </div>
  );
  return (
    <div style={{ position: "absolute", inset: 0, opacity: props.on }}>
      {lab(560 - 260, `${props.label} weights`, C.mute, 28)}
      {lab(560 + 128, "Meta", C.lime)}
      {lab(560 + 188, "PA Meta", C.blue)}
    </div>
  );
}
function MetaScene() {
  const t = useT();
  const rise = () => easeOut(ramp(t(), 12.2, 13.2));
  const fold = () => easeInOut(ramp(t(), 19.8, 20.6));
  const zones = () => easeOut(ramp(t(), 13.2, 14.0)) * (1 - ramp(t(), 19.6, 20.1));
  const stDot = () => easeInOut(ramp(t(), 13.4, 14.6));
  const o = () => rise() * (1 - fold());
  return (
    <>
      <svg viewBox={`0 0 ${W} ${H}`} style={{ position: "absolute", inset: 0 }}>
        <g
          opacity={o()}
          transform={`translate(0 ${mix(70, 0, rise())}) translate(960 560) scale(1 ${1 - fold()}) translate(-960 -560)`}
          stroke={C.line}
          stroke-width={2.5}
          fill="none"
        >
          <rect x={200} y={210} width={1520} height={700} rx={8} fill={C.card} fill-opacity={0.55} />
          <line x1={960} y1={210} x2={960} y2={910} />
          <circle cx={960} cy={560} r={100} />
          <rect x={200} y={380} width={190} height={360} />
          <rect x={1530} y={380} width={190} height={360} />
        </g>
        <Zone x={CB.x} y={CB.y} label="CB" weights={CB_W} meta={0.78} pa={0.9} on={zones()} t={t()} />
        <Zone x={ST.x} y={ST.y} label="ST" weights={ST_W} meta={0.72} pa={0.84} on={zones()} t={t()} />
        <g opacity={zones()}>
          <circle cx={mix(XI_GRID_HOME.x, ST.x, stDot())} cy={mix(XI_GRID_HOME.y, ST.y, stDot())} r={13} fill={C.blue} opacity={0.2} />
          <circle cx={mix(XI_GRID_HOME.x, ST.x, stDot())} cy={mix(XI_GRID_HOME.y, ST.y, stDot())} r={7} fill={C.blue} />
        </g>
      </svg>
      <ZoneLabels x={CB.x} label="CB" on={zones() * easeOut(ramp(t(), 14.4, 15.0))} />
      <ZoneLabels x={ST.x} label="ST" on={zones() * easeOut(ramp(t(), 14.4, 15.0))} />
    </>
  );
}

// ---------- phase 4: filter chips and the player card ----------
const CHIPS = [
  { at: 21.8, text: "Position · CB" },
  { at: 22.6, text: "Age · U21" },
  { at: 23.4, text: "Wonderkids" },
];
function Chips() {
  const t = useT();
  return (
    <div
      style={{
        position: "absolute",
        left: "0px",
        top: "70px",
        width: `${W}px`,
        display: "flex",
        "justify-content": "center",
        gap: "18px",
        opacity: 1 - easeInOut(ramp(t(), 24.2, 24.7)),
      }}
    >
      <For each={CHIPS}>
        {(c) => (
          <div
            style={{
              padding: "12px 26px",
              "border-radius": "999px",
              border: `2px solid ${C.lime}`,
              background: C.card2,
              color: C.text,
              "font-family": MONO,
              "font-size": "28px",
              opacity: easeOut(ramp(t(), c.at, c.at + 0.2)),
              scale: `${mix(1.35, 1, spring(Math.max(0, t() - c.at), { stiffness: 260, damping: 16 }))}`,
            }}
          >
            {c.text}
          </div>
        )}
      </For>
    </div>
  );
}
const HIDDEN = [
  { name: "Consistency", v: 0.84 },
  { name: "Important matches", v: 0.76 },
  { name: "Injury proneness", v: 0.18 },
];
function PlayerCard() {
  const t = useT();
  const grow = () => spring(Math.max(0, t() - 24.3), { stiffness: 140, damping: 15 });
  const o = () => ramp(t(), 24.3, 24.6) * (1 - easeInOut(ramp(t(), 27.9, 28.4)));
  const count = () => easeOut(ramp(t(), 24.7, 25.8));
  const curve = () => easeInOut(ramp(t(), 25.1, 26.5));
  const reveal = () => easeOut(ramp(t(), 25.7, 26.6));
  const s = () => mix(0.03, 1, clamp(grow(), 0, 1.2)) * mix(1, 0.85, ramp(t(), 27.9, 28.4));
  return (
    <div
      style={{
        position: "absolute",
        left: "580px",
        top: "250px",
        width: "760px",
        height: "460px",
        background: C.card,
        border: `1px solid ${C.line}`,
        "border-radius": "20px",
        opacity: o(),
        scale: `${s()}`,
        "box-shadow": "0px 30px 80px rgba(0,0,0,0.55)",
      }}
    >
      <div style={{ position: "absolute", left: "36px", top: "30px", display: "flex", "align-items": "center", gap: "14px" }}>
        <div style={{ width: "18px", height: "18px", "border-radius": "9px", background: C.limeHi }} />
        <div style={{ "font-family": SANS, "font-weight": 600, "font-size": "32px", color: C.text }}>Centre-back · 19</div>
      </div>
      <div
        style={{
          position: "absolute",
          right: "36px",
          top: "28px",
          padding: "6px 18px",
          "border-radius": "999px",
          border: `2px solid ${C.lime}`,
          color: C.lime,
          "font-family": MONO,
          "font-size": "28px",
          opacity: easeOut(ramp(t(), 26.4, 26.7)),
          scale: `${mix(1.4, 1, easeOut(ramp(t(), 26.4, 26.7)))}`,
        }}
      >
        watch
      </div>
      <div style={{ position: "absolute", left: "36px", top: "96px", display: "flex", gap: "40px", "align-items": "baseline" }}>
        <div style={{ "font-family": MONO, "font-size": "28px", color: C.mute }}>CA</div>
        <div style={{ "font-family": MONO, "font-size": "64px", "font-weight": 600, color: C.text }}>{Math.round(131 * count())}</div>
        <div style={{ "font-family": MONO, "font-size": "28px", color: C.mute }}>PA</div>
        <div style={{ "font-family": MONO, "font-size": "64px", "font-weight": 600, color: C.lime }}>{Math.round(172 * count())}</div>
      </div>
      {/* growth curve */}
      <div style={{ position: "absolute", left: "36px", top: "214px", "font-family": MONO, "font-size": "26px", color: C.mute }}>GROWTH</div>
      <svg viewBox="0 0 320 170" style={{ position: "absolute", left: "36px", top: "252px", width: "320px", height: "170px" }}>
        <rect x={0} y={0} width={320} height={170} rx={10} fill={C.card2} />
        <path
          d="M16 150 C 80 140, 110 120, 150 96 S 240 40, 304 22"
          fill="none"
          stroke={C.lime}
          stroke-width={5}
          stroke-linecap="round"
          pathLength={1}
          stroke-dasharray={`${curve()} 1`}
        />
      </svg>
      {/* hidden attributes */}
      <div style={{ position: "absolute", left: "400px", top: "214px", "font-family": MONO, "font-size": "26px", color: C.mute }}>HIDDEN</div>
      <For each={HIDDEN}>
        {(h, i) => (
          <div style={{ position: "absolute", left: "400px", top: `${256 + i() * 56}px`, width: "324px" }}>
            <div style={{ "font-family": SANS, "font-size": "26px", color: C.text }}>{h.name}</div>
            <div style={{ position: "absolute", left: "0px", top: "32px", width: "324px", height: "10px", "border-radius": "5px", background: C.card2 }} />
            <div
              style={{
                position: "absolute",
                left: "0px",
                top: "32px",
                width: `${324 * h.v * reveal()}px`,
                height: "10px",
                "border-radius": "5px",
                background: i() === 2 ? C.blue : C.lime,
              }}
            />
          </div>
        )}
      </For>
    </div>
  );
}

// ---------- phase 5: best XI and staff stars ----------
const PITCH = { x: 150, y: 270, w: 820, h: 540 };
const SLOTS: [number, number][] = [
  [0.07, 0.5],
  [0.25, 0.14],
  [0.25, 0.38],
  [0.25, 0.62],
  [0.25, 0.86],
  [0.5, 0.25],
  [0.5, 0.5],
  [0.5, 0.75],
  [0.78, 0.2],
  [0.78, 0.5],
  [0.78, 0.8],
];
const LINKS: [number, number][] = [
  [0, 2], [0, 3], [1, 2], [2, 3], [3, 4], [1, 5], [2, 6], [3, 6], [4, 7], [5, 6], [6, 7], [5, 8], [6, 9], [7, 10], [8, 9], [9, 10],
];
const slot = (i: number) => ({ x: PITCH.x + SLOTS[i][0] * PITCH.w, y: PITCH.y + SLOTS[i][1] * PITCH.h });
const TRAINING = [
  { name: "Attacking – Tactical", v: 4.5 },
  { name: "Attacking – Technical", v: 4 },
  { name: "Defending – Tactical", v: 3.5 },
  { name: "Defending – Technical", v: 4 },
  { name: "Possession – Tactical", v: 3 },
  { name: "Possession – Technical", v: 3.5 },
  { name: "Goalkeeping – Overall", v: 1.5 },
  { name: "Fitness – Overall", v: 2.5 },
  { name: "Set Pieces – Overall", v: 4.5 },
];
const STAR = "M0 -11 L3.2 -3.6 L11 -3.4 L5 1.6 L6.9 9.4 L0 5 L-6.9 9.4 L-5 1.6 L-11 -3.4 L-3.2 -3.6 Z";
function SquadScene() {
  const t = useT();
  const o = () => ramp(t(), 28.2, 28.7) * (1 - easeInOut(ramp(t(), 33.9, 34.6)));
  const pop = (i: number) => spring(Math.max(0, t() - (28.6 + i * 0.11)), { stiffness: 220, damping: 13 });
  const links = () => easeInOut(ramp(t(), 29.6, 30.6));
  const avg = () => easeOut(ramp(t(), 29.4, 31.2));
  const star = (row: number, k: number) => clamp((ramp(t(), 30.4 + row * 0.14, 31.4 + row * 0.14) * TRAINING[row].v - k) * 1, 0, 1);
  return (
    <div style={{ position: "absolute", inset: 0, opacity: o() }}>
      <svg viewBox={`0 0 ${W} ${H}`} style={{ position: "absolute", inset: 0 }}>
        <rect x={PITCH.x} y={PITCH.y} width={PITCH.w} height={PITCH.h} rx={10} fill={C.card} stroke={C.line} stroke-width={2.5} />
        <line x1={PITCH.x + PITCH.w / 2} y1={PITCH.y} x2={PITCH.x + PITCH.w / 2} y2={PITCH.y + PITCH.h} stroke={C.line} stroke-width={2.5} />
        <circle cx={PITCH.x + PITCH.w / 2} cy={PITCH.y + PITCH.h / 2} r={70} fill="none" stroke={C.line} stroke-width={2.5} />
        <For each={LINKS}>
          {([a, b]) => (
            <line
              x1={slot(a).x}
              y1={slot(a).y}
              x2={slot(b).x}
              y2={slot(b).y}
              stroke={C.lime}
              stroke-width={2}
              opacity={0.45}
              pathLength={1}
              stroke-dasharray={`${links()} 1`}
            />
          )}
        </For>
        <For each={SLOTS}>
          {(_, i) => (
            <g transform={`translate(${slot(i()).x} ${slot(i()).y}) scale(${Math.max(0, pop(i()))})`}>
              <circle r={26} fill={C.lime} opacity={0.14} />
              <circle r={14} fill={i() === 2 ? C.limeHi : C.lime} />
            </g>
          )}
        </For>
        {/* staff panel */}
        <rect x={1080} y={270} width={700} height={540} rx={14} fill={C.card} stroke={C.line} stroke-width={1.5} />
        <For each={TRAINING}>
          {(_, row) => (
            <For each={[0, 1, 2, 3, 4]}>
              {(k) => (
                <g transform={`translate(${1520 + k * 46} ${326 + row() * 55})`}>
                  <path d={STAR} fill={C.card2} />
                  <clipPath id={`s${row()}-${k}`}>
                    <rect x={-12} y={-12} width={24 * star(row(), k)} height={24} />
                  </clipPath>
                  <path d={STAR} fill={C.lime} clip-path={`url(#s${row()}-${k})`} />
                </g>
              )}
            </For>
          )}
        </For>
      </svg>
      <For each={TRAINING}>
        {(r, i) => (
          <div style={{ position: "absolute", left: "1112px", top: `${312 + i() * 55}px`, "font-family": SANS, "font-size": "26px", color: C.text }}>
            {r.name}
          </div>
        )}
      </For>
      <div style={{ position: "absolute", left: `${PITCH.x}px`, top: `${PITCH.y + PITCH.h + 30}px`, display: "flex", gap: "20px", "align-items": "baseline" }}>
        <div style={{ "font-family": MONO, "font-size": "28px", color: C.mute }}>Average XI Meta</div>
        <div style={{ "font-family": MONO, "font-size": "44px", "font-weight": 600, color: C.lime }}>{(14.91 * avg()).toFixed(2)}</div>
      </div>
    </div>
  );
}

// ---------- the end card ----------
const TILE = 200;
const SC = TILE / 60;
const X0 = 520;
const Y0 = 330;
const LENS_END = { x: X0 + 25 * SC, y: Y0 + 25 * SC };
function EndCard() {
  const t = useT();
  const enter = () => easeInOut(ramp(t(), 34.7, 35.6));
  const tile = () => spring(Math.max(0, t() - 35.6), { stiffness: 150, damping: 15 });
  const swap = () => ramp(t(), 36.3, 36.6);
  const lx = () => mix(960, LENS_END.x, enter());
  const ly = () => mix(1180, LENS_END.y, enter());
  const word = () => easeOut(ramp(t(), 36.3, 37.0));
  const lens = () => (1 - swap()) * ramp(t(), 34.7, 35.0);
  return (
    <>
      <svg viewBox={`0 0 ${W} ${H}`} style={{ position: "absolute", inset: 0 }}>
        <defs>
          <linearGradient id="tileg" x1="0" y1="0" x2="1" y2="1">
            <stop offset="0" stop-color="#d6ff7a" />
            <stop offset=".55" stop-color="#a6e84f" />
            <stop offset="1" stop-color="#2fbf8f" />
          </linearGradient>
        </defs>
        <g opacity={1 - swap()}>
          <rect
            x={X0}
            y={Y0}
            width={TILE}
            height={TILE}
            rx={16 * SC}
            fill="url(#tileg)"
            transform={`translate(${LENS_END.x} ${LENS_END.y}) scale(${Math.max(0, tile())}) translate(${-LENS_END.x} ${-LENS_END.y})`}
          />
        </g>
        <g opacity={lens()}>
          <g transform={`translate(${lx()} ${ly()}) scale(${(12.5 * SC) / 46})`}>
            <circle r={46} fill="none" stroke={ramp(t(), 35.7, 36.0) > 0.5 ? C.ink : C.lime} stroke-width={(4.6 / 12.5) * 46} />
            <circle r={(4.6 / 12.5) * 46} fill={ramp(t(), 35.7, 36.0) > 0.5 ? C.ink : C.lime} />
          </g>
        </g>
      </svg>
      <img
        src={logo}
        style={{
          position: "absolute",
          left: `${X0 - 2 * SC}px`,
          top: `${Y0 - 2 * SC}px`,
          width: `${64 * SC}px`,
          height: `${64 * SC}px`,
          opacity: swap(),
        }}
      />
      <div
        style={{
          position: "absolute",
          left: `${X0 + TILE + 44}px`,
          top: `${Y0 + 38}px`,
          "font-family": SANS,
          "font-weight": 700,
          "font-size": "112px",
          color: C.text,
          opacity: word(),
          translate: `${mix(-30, 0, word())}px 0px`,
        }}
      >
        FMMetaScout
      </div>
      <div
        style={{
          position: "absolute",
          left: "0px",
          top: "640px",
          width: `${W}px`,
          "text-align": "center",
          "font-family": MONO,
          "font-size": "40px",
          color: C.lime,
          opacity: easeOut(ramp(t(), 37.0, 37.6)),
        }}
      >
        github.com/Friel37/FMMetaScout
      </div>
      <div
        style={{
          position: "absolute",
          left: "0px",
          top: "712px",
          width: `${W}px`,
          "text-align": "center",
          "font-family": SANS,
          "font-size": "34px",
          color: C.mute,
          opacity: easeOut(ramp(t(), 37.4, 38.0)),
        }}
      >
        Free · MIT · Windows x64
      </div>
    </>
  );
}

// ---------- words ----------
type Line = { a: number; b: number; text: string; y: number; size: number; font?: string; color?: string; x?: number; w?: number };
const LINES: Line[] = [
  { a: 1.4, b: 4.9, text: "Who's the best centre-back in your save?", y: 70, size: 64 },
  { a: 5.6, b: 8.9, text: "One click. FM27 stays open.", y: 70, size: 64 },
  { a: 9.0, b: 11.9, text: "256,000 players · 67,000 staff · ~7 seconds", y: 70, size: 56, font: MONO, color: C.lime },
  { a: 9.3, b: 12.3, text: "Local. Read-only. Your data stays on your PC.", y: 900, size: 34, color: C.mute },
  { a: 12.5, b: 16.3, text: "Scored for the job, not one average.", y: 70, size: 64 },
  { a: 16.3, b: 19.9, text: "Positional Meta · PA Meta", y: 70, size: 64, color: C.lime },
  { a: 24.8, b: 27.9, text: "Real CA/PA · Hidden attributes · Growth over time", y: 70, size: 56 },
  { a: 28.6, b: 33.8, text: "Find the best XI", y: 180, size: 54, x: PITCH.x, w: PITCH.w },
  { a: 30.3, b: 33.8, text: "Staff training stars", y: 180, size: 54, x: 1080, w: 700, color: C.lime },
];
function Words() {
  const t = useT();
  return (
    <For each={LINES}>
      {(l) => (
        <div
          style={{
            position: "absolute",
            left: `${l.x ?? 0}px`,
            top: `${l.y}px`,
            width: `${l.w ?? W}px`,
            "text-align": "center",
            "font-family": l.font ?? SANS,
            "font-weight": l.size > 40 ? 600 : 400,
            "font-size": `${l.size}px`,
            color: l.color ?? C.text,
            opacity: span(t(), l.a, l.b),
            translate: `0px ${mix(18, 0, easeOut(ramp(t(), l.a, l.a + 0.5)))}px`,
          }}
        >
          {l.text}
        </div>
      )}
    </For>
  );
}

// ---------- sound ----------
const score = music(40, (T) => {
  const verb = new T.Reverb({ decay: 4, wet: 0.35 }).toDestination();
  const low = new T.Filter(900, "lowpass").connect(verb);
  const pad = new T.PolySynth(T.Synth, {
    oscillator: { type: "fatsawtooth", count: 3, spread: 20 },
    envelope: { attack: 1.4, decay: 0.5, sustain: 0.8, release: 2.5 },
    volume: -24,
  }).connect(low);
  const chords = [
    ["A2", "E3", "C4"],
    ["F2", "C3", "A3"],
    ["C3", "G3", "E4"],
    ["G2", "D3", "B3"],
  ];
  for (let bar = 0; bar < 7; bar++) pad.triggerAttackRelease(chords[bar % 4], 3.8, bar * 4);
  // lift at the XI: the same turn an octave up, brighter
  const bright = new T.PolySynth(T.Synth, {
    oscillator: { type: "triangle" },
    envelope: { attack: 0.6, release: 2 },
    volume: -22,
  }).connect(verb);
  bright.triggerAttackRelease(["A3", "E4", "C5"], 3.6, 28.4);
  bright.triggerAttackRelease(["F3", "C4", "A4"], 3.0, 32.0);
  // resolve
  pad.triggerAttackRelease(["C3", "G3", "E4", "G4"], 4.2, 35.6);
  bright.triggerAttackRelease(["C4", "E4", "G4", "C5"], 4.0, 35.8);

  // the pulse
  const kick = new T.MembraneSynth({ pitchDecay: 0.05, octaves: 4, volume: -14 }).connect(verb);
  for (let s = 4.8; s < 34; s += 0.5) kick.triggerAttackRelease("A1", 0.2, s);
  // the scanner tick
  const tick = new T.Synth({ oscillator: { type: "sine" }, envelope: { attack: 0.001, decay: 0.04, sustain: 0, release: 0.02 }, volume: -26 }).toDestination();
  tick.triggerAttackRelease("E6", 0.03, 3.62);
  for (let s = 6.0; s < 9.4; s += 0.125) tick.triggerAttackRelease(s < 8 ? "A6" : "C7", 0.02, s);
  for (const c of CHIPS) tick.triggerAttackRelease("E6", 0.03, c.at);
  // the press
  const press = new T.MembraneSynth({ pitchDecay: 0.08, octaves: 6, volume: -8 }).connect(verb);
  press.triggerAttackRelease("E1", 0.4, 5.2);
  // the XI arpeggio
  const arp = new T.Synth({ oscillator: { type: "triangle" }, envelope: { attack: 0.005, decay: 0.15, sustain: 0, release: 0.2 }, volume: -22 }).connect(verb);
  const notes = ["A4", "C5", "E5", "C5"];
  for (let s = 28.4, n = 0; s < 34; s += 0.25, n++) arp.triggerAttackRelease(notes[n % 4], 0.12, s);
});

export default film({
  width: W,
  height: H,
  fps: FPS,
  frames: 40 * FPS,
  fonts: [sans4, sans6, sans7, code4, code6],
  view: () => (
    <>
      <div style={{ position: "absolute", inset: 0, background: C.bg }} />
      <MetaScene />
      <Field />
      <ExportCard />
      <Chips />
      <PlayerCard />
      <SquadScene />
      <EndCard />
      <Lens />
      <Words />
      <music src={score} />
    </>
  ),
});
