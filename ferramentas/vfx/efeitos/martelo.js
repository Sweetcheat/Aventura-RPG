// Impacto de martelo: o chão cede. Um anel de poeira, rachaduras até o raio, pedras que saltam e assentam. Pesado
// pelo volume, e não pelo brilho. Desenhado para o Aventura RPG.
import { Lights } from "../pixelfx/src/core/index.js";
import { Soltas, COR, WHITE, TAU, clamp, anel, rachas } from "./_nosso.js";
export const meta = { duration: 0.8, loop: false, options: { raio: 30, semente: 9 } };
export function create(o) {
  const A = COR.aco, D = COR.pedra, s = new Soltas(o.semente), R = s.R, luz = new Lights(), Q = o.raio, g = Q / 30;
  luz.add(0, -2, Q, A[3], 0.3, 0.1);
  for (let i = 0; i < Math.round(20 * g); i++) {
    const a = (TAU * i) / Math.round(20 * g) + R.range(-0.15, 0.15), v = Q * R.range(3.6, 5);
    s.poe("fumaca", { x: Math.cos(a) * 5, y: Math.sin(a) * 5, z: 1, vx: Math.cos(a) * v, vy: Math.sin(a) * v, vz: R.range(4, 16), arrasto: 5.4, vida: R.range(0.35, 0.65), tam: R.range(3.4, 5.6), cor: COR.po.slice().reverse() });
  }
  for (let i = 0; i < Math.round(15 * g); i++) {
    const a = R.range(0, TAU), v = R.range(20, 90) * g;
    s.poe("cisco", { x: Math.cos(a) * 5, y: Math.sin(a) * 5, z: 2, vx: Math.cos(a) * v, vy: Math.sin(a) * v, vz: R.range(70, 190), g: 560, vida: R.range(0.45, 0.72), tam: R.int(1, 4), cor: D });
  }
  for (let i = 0; i < 9; i++) {
    const a = R.range(0, TAU), v = R.range(80, 190);
    s.poe("faisca", { z: 3, vx: Math.cos(a) * v, vy: Math.sin(a) * v, vz: R.range(30, 110), g: 480, arrasto: 2, vida: R.range(0.14, 0.3), cor: A });
  }
  const fendas = rachas(R, Q, 8);
  let t = 0;
  return {
    update(dt) { t += dt; s.update(dt); luz.update(dt); },
    drawBack(p) {
      const corre = Q * clamp(t / 0.07), some = clamp((0.8 - t) / 0.3);
      for (const f of fendas) for (const [x, y, d] of f) {
        if (d > corre) break;
        p.dot(x, y + 1, D[2], some * 0.7);
        p.dot(x, y, t < 0.09 ? A[4] : D[0], some);
        if (d < Q * 0.45) p.dot(x + 1, y, t < 0.09 ? A[2] : D[0], some);
      }
      if (t < 0.17) anel(p, Q * (1 - Math.pow(1 - t / 0.17, 2.4)), 5, A, clamp((t - 0.03) / 0.14));
    },
    draw(p) {
      if (t < 0.045) { p.ellipse(0, -1, 7, 4, A[3]); p.ellipse(0, -1, 5, 3, A[5]); for (let i = 0; i < 8; i++) { const a = (TAU * i) / 8 + 0.2; p.line(Math.cos(a) * 11, -3 + Math.sin(a) * 8, Math.cos(a) * (i % 2 ? 17 : 24), -3 + Math.sin(a) * (i % 2 ? 13 : 18), A[4]); } }
      s.draw(p); luz.draw(p);
    },
  };
}
