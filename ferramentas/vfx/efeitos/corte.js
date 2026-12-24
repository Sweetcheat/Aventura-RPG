// Impacto de lâmina: um talho fino atravessado ao golpe, que se abre e some, e faíscas para onde ele ia. Desenhado
// para o Aventura RPG. forte: o crítico, com o segundo talho em cruz e o latão.
import { Lights } from "../pixelfx/src/core/index.js";
import { Soltas, COR, WHITE, clamp } from "./_nosso.js";
export const meta = { duration: 0.34, loop: false, options: { altura: 9, forte: false, rumo: 0, semente: 4 } };
function talho(p, y, a, L, larg, de, C) {
  const c = Math.cos(a), s = Math.sin(a);
  for (let d = -L; d <= L; d += 0.4) {
    const u = (d / L + 1) / 2;
    if (u < de) continue;
    const w = larg * Math.sin(Math.PI * Math.pow(u, 0.8)), b = 5 * (1 - (d * d) / (L * L)); // curvo, como o braço o faz
    for (let e = -w; e <= w; e += 0.5) {
      const v = Math.abs(e) / Math.max(0.5, w);
      p.px(c * d - s * (e - b * 0.6), y + s * d + c * (e - b * 0.6), v < 0.45 ? C[5] : v < 0.8 ? C[4] : C[2]);
    }
  }
}
export function create(o) {
  const C = COR.aco, s = new Soltas(o.semente), R = s.R, luz = new Lights(), Y = -o.altura, a = o.rumo, F = o.forte;
  luz.add(0, Y, F ? 46 : 26, C[3], F ? 0.6 : 0.35, F ? 0.2 : 0.12);
  for (let i = 0; i < (F ? 20 : 9); i++) {
    const g = a + R.range(-0.7, 0.7), v = R.range(90, F ? 260 : 190);
    s.poe("faisca", { x: Math.cos(a) * 3, y: Math.sin(a) * 3, z: o.altura, vx: Math.cos(g) * v, vy: Math.sin(g) * v, vz: R.range(10, 90), g: 460, arrasto: 3, vida: R.range(0.14, F ? 0.42 : 0.3), cor: C });
  }
  if (F) for (let i = 0; i < 5; i++) s.poe("brilho", { x: R.range(-14, 14), y: R.range(-6, 6), z: o.altura + R.range(-6, 14), vz: 12, vida: R.range(0.2, 0.36), atraso: R.range(0.04, 0.12), tam: R.range(2, 4), cor: C });
  let t = 0;
  return {
    update(dt) { t += dt; s.update(dt); luz.update(dt); },
    draw(p) {
      const u = clamp(t / (F ? 0.17 : 0.13)), L = F ? 25 : 18;
      if (u < 1) {
        const de = u < 0.4 ? 0 : (u - 0.4) / 0.6, larg = (F ? 3.4 : 2.4) * (u < 0.3 ? 1 : 1 - (u - 0.3) * 0.9);
        talho(p, Y, a + 1.1, L, larg, de, C);
        if (F && t > 0.03) talho(p, Y, a - 1.1, L, larg, de, C);
      }
      if (F && t < 0.07) { for (const [i, j] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) p.line(0, Y, i * 21, Y + j * 21, (v) => (v < 0.6 ? C[5] : C[3])); p.circle(0, Y, 5, C[5]); }
      s.draw(p); luz.draw(p);
    },
  };
}
