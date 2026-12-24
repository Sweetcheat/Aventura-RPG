// Explosão de fogo: um clarão curto, chamas que correm pelo chão até o raio e esfriam em fumaça, brasas que sobem
// e uma mancha chamuscada. Desenhada para o Aventura RPG; as partículas, ver _nosso.js.
import { Lights } from "../pixelfx/src/core/index.js";
import { Soltas, COR, WHITE, TAU, clamp, anel, mancha } from "./_nosso.js";
export const meta = { duration: 0.8, loop: false, options: { raio: 38, semente: 3 } };
export function create(o) {
  const C = COR.fogo, s = new Soltas(o.semente), R = s.R, luz = new Lights(), Q = o.raio;
  luz.add(0, -8, Q * 1.9, C[4], 0.75, 0.42);
  luz.add(0, -8, Q * 0.8, C[5], 0.5, 0.14);
  // duas levas: a coroa que corre pelo chão, com chamas que se encostam, e o corpo, que sobe
  for (let i = 0; i < 34; i++) {
    const a = (TAU * i) / 34 + R.range(-0.16, 0.16), v = Q * R.range(3.4, 5);
    s.poe("chama", { x: Math.cos(a) * 6, y: Math.sin(a) * 6, z: 3, vx: Math.cos(a) * v, vy: Math.sin(a) * v, vz: R.range(4, 26), arrasto: 6, vida: R.range(0.2, 0.36), tam: R.range(5, 7.5), cor: C, vira: R.chance(0.3) && COR.fumaca });
  }
  for (let i = 0; i < 14; i++) {
    const a = R.range(0, TAU), v = Q * R.range(0.8, 3.8);
    s.poe("chama", { x: 0, y: 0, z: R.range(2, 10), vx: Math.cos(a) * v, vy: Math.sin(a) * v, vz: R.range(20, 75), arrasto: 5, vida: R.range(0.18, 0.36), tam: R.range(5.5, 8.5), cor: C, atraso: R.range(0, 0.05), vira: R.chance(0.55) && COR.fumaca });
  }
  for (let i = 0; i < 20; i++) {
    const a = R.range(0, TAU), v = R.range(70, 190);
    s.poe("faisca", { z: 6, vx: Math.cos(a) * v, vy: Math.sin(a) * v, vz: R.range(60, 190), g: 420, arrasto: 1.2, vida: R.range(0.35, 0.7), cor: C });
  }
  for (let i = 0; i < 16; i++) {
    const a = R.range(0, TAU), d = R.range(4, Q * 0.8);
    s.poe("brasa", { x: Math.cos(a) * d, y: Math.sin(a) * d, z: R.range(2, 10), vz: R.range(18, 46), arrasto: 0.6, vida: R.range(0.4, 0.75), atraso: R.range(0.08, 0.24), tam: R.chance(0.4) ? 2 : 1, cor: C });
  }
  let t = 0;
  return {
    update(dt) { t += dt; s.update(dt); luz.update(dt); },
    drawBack(p) {
      mancha(p, Q * 0.72 * Math.min(1, t / 0.1), [C[0], C[0]], 0.5 * clamp((0.8 - t) / 0.4), 2);
      if (t < 0.2) anel(p, Q * (1 - Math.pow(1 - t / 0.2, 3)), 6, C, t / 0.2);
    },
    draw(p) {
      if (t < 0.045) { p.circle(0, -7, 13, C[4]); p.circle(0, -7, 11, C[5]); p.circle(0, -7, 8, C[6]); }
      s.draw(p); luz.draw(p);
    },
  };
}
