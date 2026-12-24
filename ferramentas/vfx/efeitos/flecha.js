// Impacto de flecha: pequeno, seco e do lado certo. Um arco leve cada segundo não pode acender a tela. Desenhado para
// o Aventura RPG.
import { Lights } from "../pixelfx/src/core/index.js";
import { Soltas, COR, clamp } from "./_nosso.js";
export const meta = { duration: 0.3, loop: false, options: { altura: 11, rumo: 0, semente: 2 } };
export function create(o) {
  const C = COR.aco, D = COR.po.slice().reverse(), s = new Soltas(o.semente), R = s.R, luz = new Lights(), a = o.rumo, Y = -o.altura;
  luz.add(0, Y, 16, C[4], 0.3, 0.08);
  for (let i = 0; i < 7; i++) { // lascas da haste: voltam
    const g = a + Math.PI + R.range(-0.9, 0.9), v = R.range(30, 100);
    s.poe("cisco", { z: o.altura, vx: Math.cos(g) * v, vy: Math.sin(g) * v, vz: R.range(20, 90), g: 480, vida: R.range(0.16, 0.29), tam: 1, cor: COR.po });
  }
  for (let i = 0; i < 3; i++) s.poe("fumaca", { z: o.altura, vx: -Math.cos(a) * 30 + R.range(-20, 20), vy: -Math.sin(a) * 30 + R.range(-20, 20), vz: 8, arrasto: 5, vida: R.range(0.16, 0.27), tam: R.range(1.6, 2.6), cor: D });
  let t = 0;
  return {
    update(dt) { t += dt; s.update(dt); luz.update(dt); },
    draw(p) {
      s.draw(p);
      const u = clamp(t / 0.1);
      if (u < 1) for (const g of [-0.75, 0, 0.75]) { // três riscos que se abrem no rumo dela
        const L = (g ? 9 : 14) * (0.6 + u * 0.6), c = Math.cos(a + g), q = Math.sin(a + g);
        p.line(c * L * u, Y + q * L * u, c * L, Y + q * L, u < 0.5 ? C[5] : C[3]);
      }
      if (t < 0.035) p.circle(0, Y, 3, C[5]);
      luz.draw(p);
    },
  };
}
