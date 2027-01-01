// node check.js        물리가 맞는지
const C = require('./sim.js'), { T } = C;
let bad = 0;
const ok = (name, yes, note = '') => { if (!yes) bad++; console.log((yes ? '맞음  ' : '틀림  ') + name, note); };
const lone = (x, y) => [{ id: 0, x, y, vx: 0, vy: 0, a: 0, b: 0, c: 0 }], up = Math.PI / 2;
const two = gap => [...lone(0.5, 0.5), { ...lone(0.5, 0.5 + gap)[0], id: 1 }];
const energy = bs => bs.reduce((e, b) => e + (b.vx ** 2 + b.vy ** 2) / 2 + 0.2 * T.R ** 2 * (b.a ** 2 + b.b ** 2 + b.c ** 2), 0);

const ends = [-1, 0, 1].map(sy => { const b = two(0.4); let hit = 0, most = -9, least = 9; C.roll(b, 0, { angle: up, power: 0.45, sy }, (t, h) => { const k = h.find(e => e.kind === 'ball'); if (!k) return; if (!hit) hit = b[0].y; if (h.some(e => e.kind === 'rail')) return false; most = Math.max(most, b[0].y - hit); least = Math.min(least, b[0].y - hit); }); return [most, least]; });
ok('끌어치기는 뒤로 온다', ends[0][1] < -0.1, ends[0][1].toFixed(3));
ok('가운데는 그 사이다', ends[1][0] > 0 && ends[1][0] < ends[2][0], ends[1][0].toFixed(3));
const near = two(0.12); C.roll(near, 0, { angle: up, power: 0.45 }, (t, h) => !h.some(e => e.kind === 'rail'));
ok('가까이서 가운데를 치면 선다 (멀면 가는 동안 구르기 시작한다)', near[0].y - 0.54 < 0.05, (near[0].y - 0.54).toFixed(3));
ok('밀어치기는 따라간다', ends[2][0] > 0.2, ends[2][0].toFixed(3));

const side = sx => { const b = lone(0.5, 1.4); C.roll(b, 0, { angle: up, power: 0.4, sx }, (t, h) => h.length === 0 || b[0].y > 1.2); return b[0].x - 0.5; };
ok('오른쪽 당점은 난간에서 오른쪽으로', side(1) > 0.05, side(1).toFixed(3)); ok('왼쪽은 거울', Math.abs(side(1) + side(-1)) < 1e-6); ok('당점이 없으면 곧게', Math.abs(side(0)) < 1e-9);

const r = C.dice(7); let grew = 0, out = 0, longest = 0, total = 0, N = 400;
const start = Date.now();
for (let i = 0; i < N; i++) {
  const b = C.rack(i % 2 ? 4 : 3); let e = 1e9;
  const s = C.roll(b, 0, { angle: r() * 7, power: r(), sx: r() * 2 - 1, sy: r() * 2 - 1 }, () => { const n = energy(b); if (n > e * (1 + 1e-6)) grew++; e = n; for (const q of b) if (!(q.x >= T.R - 1e-3 && q.x <= 1 - T.R + 1e-3 && q.y >= T.R - 1e-3 && q.y <= T.L - T.R + 1e-3)) out++; });
  longest = Math.max(longest, s.time); total += s.time;
}
ok('힘이 저절로 늘지 않는다', grew === 0, grew); ok('난간을 넘지 않는다', out === 0, out);
ok('같은 샷은 같은 결과', JSON.stringify(C.roll(C.rack(4), 0, { angle: 1.1, power: 0.8, sx: 0.3 })) === JSON.stringify(C.roll(C.rack(4), 0, { angle: 1.1, power: 0.8, sx: 0.3 })));
console.log(`샷 평균 ${(total / N).toFixed(1)}초, 가장 길게 ${longest.toFixed(1)}초, 계산 ${((Date.now() - start) / N).toFixed(2)}ms`);
const b0 = { kind: 'ball', a: 0 }, rl = { kind: 'rail', a: 0 };
ok('사구: 빨간 둘이면 점수', C.judge(4, 0, [{ ...b0, b: 2 }, { ...b0, b: 3 }]).point); ok('사구: 상대 공을 맞히면 무효', !C.judge(4, 0, [{ ...b0, b: 2 }, { ...b0, b: 1 }, { ...b0, b: 3 }]).point);
ok('삼구: 쿠션 셋', C.judge(3, 0, [{ ...b0, b: 1 }, rl, rl, rl, { ...b0, b: 2 }]).point); ok('삼구: 쿠션 둘은 모자람', !C.judge(3, 0, [{ ...b0, b: 1 }, rl, rl, { ...b0, b: 2 }, rl]).point);
process.exit(bad ? 1 : 0);
