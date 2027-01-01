// node bots.js <4|3> <none|pull|push> <판>     같은 손의 둘이 붙어 점수와 이어치기를 잰다. 사람이 아니라 견주는 자다.
const C = require('./sim.js');
const [mode, how, games] = [+process.argv[2], process.argv[3], +process.argv[4]];
const look = { cuts: 14, around: mode === 3 ? 60 : 16, hand: { angle: 0.014, power: 0.09, spin: 0.1 } };
let shots = 0, points = 0, turns = 0, first = 0, paws = 0; const runs = [], lens = [], rnd = C.dice(11);
for (let g = 0; g < games; g++) {
  const b = C.rack(mode), score = [0, 0], seat = [0, 3], goal = mode === 4 ? 5 : 3; let who = g % 2, began = who, n = 0, run = 0;
  while (Math.max(...score) < goal && n < 120) {
    const shot = C.shake(C.finish(C.think(mode, b, who, look, rnd)), look.hand, rnd);
    const { point } = C.judge(mode, who, C.roll(b, who, shot).hits); n++; shots++;
    if (point) { score[who]++; points++; run++; }
    for (const s of [who, 1 - who]) { const p = C.pawTarget(b, seat[s], how); if (p) { paws++; Object.assign(b[p.id], { x: p.x, y: p.y }); } }
    if (!point) { runs.push(run); run = 0; turns++; seat[who] = C.bestSeat(mode, b, seat[who], seat[1 - who]); who = 1 - who; }
  }
  if (score[began] >= goal) first++; lens.push(n);
}
const pct = x => (100 * x).toFixed(0) + '%';
console.log(`${mode}구 ${how}: 샷마다 점수 ${pct(points / shots)}, 한 판 ${(shots / games).toFixed(1)}샷 (길면 ${Math.max(...lens)}), 셋 넘는 이어치기 ${pct(runs.filter(r => r >= 3).length / runs.length)}, 가장 길게 ${Math.max(...runs)}, 샷마다 앞발 ${(paws / shots).toFixed(2)}, 먼저 친 쪽 승 ${pct(first / games)}`);
