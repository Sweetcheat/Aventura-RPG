// Bloqueio: a face do escudo acende num arco voltado para o golpe e devolve as faíscas. O azul é o mesmo do arco no
// chão (Efeitos.Escudo). Desenhado para o Aventura RPG.
import { Lights } from "../pixelfx/src/core/index.js";
import { Soltas, COR, WHITE, clamp, TAU } from "./_nosso.js";
import { hex } from "../pixelfx/src/core/index.js";
export const meta = { duration: 0.4, loop: false, options: { altura: 12, distancia: 13, rumo: 0, semente: 7 } };
const AZUL = ["#2f4468", "#6f98c8", "#a9cdf0", "#e4f3ff"].map(hex);
export function create(o) {
  const C = COR.aco, s = new Soltas(o.semente), R = s.R, luz = new Lights(), a = o.rumo, ca = Math.cos(a), sa = Math.sin(a), X = ca * o.distancia, Y = sa * o.distancia;
  luz.add(X, Y - o.altura, 30, AZUL[2], 0.5, 0.16);
  // as faíscas correm pela face do escudo, e só algumas voltam a quem golpeou
  for (let i = 0; i < 18; i++) {
    const lado = i % 3 === 0 ? R.range(-0.4, 0.4) : R.sign() * R.range(0.8, 1.45), g = a + lado, v = R.range(90, 230);
    s.poe("faisca", { x: X, y: Y, z: o.altura, vx: Math.cos(g) * v, vy: Math.sin(g) * v, vz: R.range(20, 110), g: 520, arrasto: 2.4, vida: R.range(0.16, 0.36), cor: C });
  }
  let t = 0;
  return {
    update(dt) { t += dt; s.update(dt); luz.update(dt); },
    draw(p) {
      const u = clamp(t / 0.2), abre = 0.95 - u * 0.15, r = 20 + u * 4;
      if (u < 1) for (let g = -abre; g <= abre; g += 0.02) {
        const v = Math.abs(g) / abre, w = 3.4 * (1 - v * v) * (1 - u * 0.75);
        for (let e = 0; e <= w; e += 0.5) {
          const c = e < 0.8 ? (u < 0.4 ? AZUL[3] : AZUL[2]) : e < 2 ? AZUL[2] : AZUL[1];
          p.dot(Math.cos(a + g) * (r - e), Math.sin(a + g) * (r - e) - o.altura, c, 1.25 - u);
        }
      }
      if (t < 0.06) { const L = t < 0.03 ? 9 : 6; for (let i = 0; i < 4; i++) { const g = a + Math.PI / 4 + (TAU * i) / 4; p.line(X, Y - o.altura, X + Math.cos(g) * L, Y - o.altura + Math.sin(g) * L, C[4]); } p.circle(X, Y - o.altura, 3.4, C[5]); }
      s.draw(p); luz.draw(p);
    },
  };
}
