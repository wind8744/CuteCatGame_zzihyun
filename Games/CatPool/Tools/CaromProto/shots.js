// 시험판의 물리로 굴린 샷을 줄로 낸다. ../PoolRunner/run.sh carom proto 가 본게임의 Sim 과 견준다.
// 쓰는 법: node shots.js <4|3> <수>. 줄: 공마다 x y, 각도, 세기, 당점 x y, 득점, 멎은 내 공 x y
const C = require('./sim.js'), rnd = C.dice(5), mode = +process.argv[2], n = +process.argv[3];
const apart = list => list.every((p, i) => list.every((q, j) => j <= i || Math.hypot(p.x - q.x, p.y - q.y) > 0.1));
for (let k = 0; k < n; k++) {
  const balls = C.rack(mode);
  do for (const b of balls) { b.x = 0.05 + 0.9 * rnd(); b.y = 0.05 + 1.7 * rnd(); } while (!apart(balls));
  const from = balls.map(b => `${b.x} ${b.y}`).join(' ');
  // 반은 빨간 공 하나를 비껴 겨누고 반은 아무 쪽으로나 친다: 아무 데나 치면 득점이 너무 드물어 견줄 것이 없다
  const red = balls[2], far = Math.hypot(red.x - balls[0].x, red.y - balls[0].y), cut = Math.asin(Math.min(1, 0.08 / far) * (2 * rnd() - 1));
  const aimed = Math.atan2(red.y - balls[0].y, red.x - balls[0].x) + cut;
  const s = { angle: k % 2 ? aimed : rnd() * 2 * Math.PI, power: 0.2 + 0.8 * rnd(), sx: rnd() - 0.5, sy: rnd() - 0.5 };
  const { hits } = C.roll(balls, 0, s);
  console.log([from, s.angle, s.power, s.sx, s.sy, +C.judge(mode, 0, hits).point, balls[0].x, balls[0].y].join(' '));
}
