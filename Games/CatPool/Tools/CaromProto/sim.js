// 사구·삼구 시험판의 공 계산. 화면을 모른다. 길이는 당구대의 폭이 1, 시간은 초, y 는 위로.
// 공마다 속도(x, y)와 회전(a, b = 구름과 끌림, c = 옆회전)을 따로 들고, 미끄러지다가 구르기로 넘어간다.
const Carom = (() => {
  const T = {
    W: 1, L: 1.8, R: 0.04,
    top: 3.6,            // 가장 센 샷의 빠르기
    g: 9.8,
    slide: 0.16,         // 미끄러질 때의 마찰. 끌기와 밀기가 살아나는 거리를 정한다
    roll: 0.036,         // 구를 때
    sideFade: 9,         // 옆회전이 천에서 죽는 빠르기 (rad/s²)
    ball: 0.95, ballRub: 0.05,
    rail: 0.82, railRub: 0.2, railKill: 0.35,
    tip: 0.5,            // 당점의 끝 (반지름의 몫)
    stop: 0.008,
    lap: 0.17, reach: 0.46, shove: 0.3,
  };

  // 앉는 자리 여섯: 긴 난간에 둘씩, 짧은 난간에 하나씩
  const SEATS = [
    { x: 0, y: T.L * 0.27 }, { x: 0, y: T.L * 0.73 }, { x: 0.5, y: T.L },
    { x: 1, y: T.L * 0.73 }, { x: 1, y: T.L * 0.27 }, { x: 0.5, y: 0 },
  ];

  const ball = (id, x, y) => ({ id, x, y, vx: 0, vy: 0, a: 0, b: 0, c: 0 });

  // 사구: 0 흰 공(나), 1 노란 공(상대), 2·3 빨간 공.  삼구: 0, 1, 2
  function rack(mode) {
    return mode === 4
      ? [ball(0, 0.36, 0.36), ball(1, 0.64, T.L - 0.36), ball(2, 0.5, 0.56), ball(3, 0.5, T.L - 0.56)]
      : [ball(0, 0.36, 0.36), ball(1, 0.64, 0.50), ball(2, 0.5, T.L - 0.45)];
  }

  const copy = balls => balls.map(b => ({ ...b }));
  const moving = b => b.vx !== 0 || b.vy !== 0;

  // 큐: 방향 angle, 세기 0–1, 당점 (sx 오른쪽, sy 위) 은 -1..1
  function strike(b, shot) {
    const v = T.top * Math.max(0.03, shot.power), dx = Math.cos(shot.angle), dy = Math.sin(shot.angle);
    let sx = shot.sx || 0, sy = shot.sy || 0;
    const far = Math.hypot(sx, sy);
    if (far > 1) { sx /= far; sy /= far; }
    const k = 2.5 * v * T.tip / T.R;
    b.vx = dx * v; b.vy = dy * v;
    b.a = -dy * k * sy; b.b = dx * k * sy; b.c = k * sx;
  }

  function cloth(b, dt) {
    const R = T.R;
    if (moving(b) || b.a || b.b) {
      const ux = b.vx - R * b.b, uy = b.vy + R * b.a, u = Math.hypot(ux, uy), lose = 3.5 * T.slide * T.g * dt;
      if (u > lose) {
        const ax = -T.slide * T.g * ux / u, ay = -T.slide * T.g * uy / u;
        b.vx += ax * dt; b.vy += ay * dt;
        b.a += 2.5 / R * ay * dt; b.b -= 2.5 / R * ax * dt;
      } else {
        b.vx -= ux * 2 / 7; b.vy -= uy * 2 / 7;
        const v = Math.hypot(b.vx, b.vy), less = v - T.roll * T.g * dt;
        if (less < T.stop) { b.vx = b.vy = b.a = b.b = b.c = 0; return; }
        b.vx *= less / v; b.vy *= less / v;
        b.a = -b.vy / R; b.b = b.vx / R;
      }
    }
    const fade = T.sideFade * dt;
    b.c = Math.abs(b.c) <= fade ? 0 : b.c - Math.sign(b.c) * fade;
  }

  // n 은 공에서 난간 쪽
  function rail(b, nx, ny) {
    const vn = b.vx * nx + b.vy * ny;
    if (vn <= 0) return 0;
    const tx = -ny, ty = nx, slip = b.vx * tx + b.vy * ty + T.R * b.c, most = T.railRub * (1 + T.rail) * vn;
    const j = Math.max(-most, Math.min(most, slip / 3.5));
    b.vx += -(1 + T.rail) * vn * nx - j * tx; b.vy += -(1 + T.rail) * vn * ny - j * ty;
    b.c -= 2.5 * j / T.R;
    // 난간으로 구르던 회전은 대부분 난간에서 죽는다
    const along = b.b * nx - b.a * ny, cut = along * (1 - T.railKill);
    b.b -= cut * nx; b.a += cut * ny;
    return vn;
  }

  function knock(p, q) {
    const dx = q.x - p.x, dy = q.y - p.y, d = Math.hypot(dx, dy);
    if (d >= 2 * T.R || d === 0) return 0;
    const nx = dx / d, ny = dy / d, lap = (2 * T.R - d) / 2 + 1e-7;
    p.x -= nx * lap; p.y -= ny * lap; q.x += nx * lap; q.y += ny * lap;
    const vn = (p.vx - q.vx) * nx + (p.vy - q.vy) * ny;
    if (vn <= 0) return 0;
    const tx = -ny, ty = nx, j = (1 + T.ball) / 2 * vn;
    const slip = (p.vx - q.vx) * tx + (p.vy - q.vy) * ty + T.R * (p.c + q.c), r = Math.max(-T.ballRub * j, Math.min(T.ballRub * j, slip / 7));
    p.vx -= j * nx + r * tx; p.vy -= j * ny + r * ty; q.vx += j * nx + r * tx; q.vy += j * ny + r * ty;
    p.c -= 2.5 * r / T.R; q.c -= 2.5 * r / T.R;
    return vn;
  }

  // 한 걸음. 일어난 일을 hits 에 더한다: {t, kind: 'rail'|'ball', a, b, v}
  function step(balls, t, hits) {
    let fast = 0;
    for (const b of balls) fast = Math.max(fast, Math.hypot(b.vx, b.vy));
    const dt = Math.min(1 / 240, 0.2 * T.R / Math.max(fast, 1e-6));
    for (const b of balls) {
      if (!moving(b) && !b.a && !b.b) continue;
      cloth(b, dt);
      b.x += b.vx * dt; b.y += b.vy * dt;
      for (const [out, nx, ny] of [[T.R - b.x, -1, 0], [b.x - T.W + T.R, 1, 0], [T.R - b.y, 0, -1], [b.y - T.L + T.R, 0, 1]])
        if (out > 0) { b.x -= nx * out; b.y -= ny * out; const v = rail(b, nx, ny); if (v > 0) hits.push({ t: t + dt, kind: 'rail', a: b.id, v }); }
    }
    for (let i = 0; i < balls.length; i++) for (let k = i + 1; k < balls.length; k++) {
      const v = knock(balls[i], balls[k]);
      if (v > 0) hits.push({ t: t + dt, kind: 'ball', a: i, b: k, v });
    }
    return dt;
  }

  const still = balls => balls.every(b => !moving(b) && !b.a && !b.b);

  function roll(balls, cue, shot, each) {
    strike(balls[cue], shot);
    const hits = [];
    let t = 0;
    while (t < 20 && !still(balls)) { t += step(balls, t, hits); if (each && each(t, hits) === false) break; }
    return { hits, time: t };
  }

  // 점수: 사구는 내 공이 빨간 둘을 맞히고 상대 공은 안 맞힘. 삼구는 둘째 공을 맞히기 전에 쿠션 셋.
  function judge(mode, cue, hits) {
    const met = new Set();
    let rails = 0, foul = false, made = false;
    for (const h of hits) {
      if (h.kind === 'rail') { if (h.a === cue) rails++; continue; }
      if (h.a !== cue && h.b !== cue) continue;
      const other = h.a === cue ? h.b : h.a;
      if (mode === 4) {
        if (other === 1 - cue) foul = true; else met.add(other);
        made = met.size === 2;
      } else if (!met.has(other)) {
        met.add(other);
        if (met.size === 2) { made = rails >= 3; break; }
      }
    }
    return { point: made && !foul, foul, met: met.size, rails };
  }

  // 멎은 뒤의 앞발. how: 'pull' 제 앞으로 당긴다 / 'push' 밀어낸다 / 'none'
  function pawTarget(balls, seat, how) {
    if (how === 'none') return null;
    const s = SEATS[seat];
    let best = null, near = T.reach;
    for (const b of balls) {
      const d = Math.hypot(b.x - s.x, b.y - s.y);
      if (d < near && (how === 'push' || d > T.lap + 0.01)) { near = d; best = b; }
    }
    if (!best) return null;
    const ux = (best.x - s.x) / near, uy = (best.y - s.y) / near, far = how === 'pull' ? near - T.lap : T.shove, sign = how === 'pull' ? -1 : 1;
    let go = 0;
    for (let m = 0.005; m <= far + 1e-9; m += 0.005) {
      const x = best.x + sign * ux * m, y = best.y + sign * uy * m;
      if (x < T.R || x > T.W - T.R || y < T.R || y > T.L - T.R) break;
      if (balls.some(o => o !== best && Math.hypot(o.x - x, o.y - y) < 2 * T.R + 0.006)) break;
      go = m;
    }
    return go < 0.01 ? null : { id: best.id, x: best.x + sign * ux * go, y: best.y + sign * uy * go };
  }

  // 상대의 생각. hand: {angle, power, spin} 손의 오차(표준편차). 고른 샷을 오차를 넣어 여러 번 쳐 보고 가장 잘 들어가는 것을 고른다.
  function* think(mode, balls, cue, look, rnd) {
    const me = balls[cue], found = [];
    const aims = balls.filter(b => b.id !== cue && !(mode === 4 && b.id === 1 - cue));
    const angles = [];
    for (const b of aims) {
      const to = Math.atan2(b.y - me.y, b.x - me.x), d = Math.hypot(b.x - me.x, b.y - me.y), wide = Math.asin(Math.min(1, 2 * T.R / d));
      for (let i = 0; i < look.cuts; i++) angles.push(to + wide * 0.96 * (2 * (i + rnd()) / look.cuts - 1));
    }
    for (let i = 0; i < look.around; i++) angles.push(2 * Math.PI * (i + rnd()) / look.around);
    const spins = [[0, 0], [0, 0.7], [0, -0.7], [0.7, 0.2], [-0.7, 0.2]];
    let n = 0;
    for (const angle of angles) for (const power of mode === 4 ? [0.3, 0.5, 0.75] : [0.55, 0.8, 1]) {
      const [sx, sy] = spins[Math.floor(rnd() * spins.length)], shot = { angle, power, sx, sy };
      if (judge(mode, cue, roll(copy(balls), cue, shot).hits).point) found.push(shot);
      if (++n % 12 === 0) yield null;
    }
    let best = null, top = -1;
    for (const shot of found.slice(0, 24)) {
      let good = 0;
      for (let i = 0; i < 8; i++) if (judge(mode, cue, roll(copy(balls), cue, shake(shot, look.hand, rnd)).hits).point) good++;
      if (good > top) { top = good; best = shot; }
      yield null;
    }
    const b = aims[0];
    return best || { angle: Math.atan2(b.y - me.y, b.x - me.x), power: 0.5, sx: 0, sy: 0 };
  }

  const bell = rnd => Math.sqrt(-2 * Math.log(1 - rnd())) * Math.cos(2 * Math.PI * rnd());
  const shake = (s, h, rnd) => ({ angle: s.angle + bell(rnd) * h.angle, power: Math.min(1, Math.max(0.05, s.power * (1 + bell(rnd) * h.power))), sx: s.sx + bell(rnd) * h.spin, sy: s.sy + bell(rnd) * h.spin });
  const finish = g => { let r; do r = g.next(); while (!r.done); return r.value; };
  const dice = seed => () => { seed = seed + 0x6D2B79F5 | 0; let t = Math.imul(seed ^ seed >>> 15, 1 | seed); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };

  // 공이 가장 많이 모인 데에 가까운 빈자리
  function bestSeat(mode, balls, mine, theirs) {
    const want = mode === 4 ? [balls[2], balls[3]] : balls;
    let best = mine, near = 1e9;
    SEATS.forEach((s, i) => { if (i === theirs) return; let d = 0; for (const b of want) d += Math.hypot(b.x - s.x, b.y - s.y); if (d < near) { near = d; best = i; } });
    return best;
  }

  return { T, SEATS, rack, copy, strike, step, still, roll, judge, pawTarget, think, shake, finish, dice, bestSeat };
})();
if (typeof module !== 'undefined') module.exports = Carom;
