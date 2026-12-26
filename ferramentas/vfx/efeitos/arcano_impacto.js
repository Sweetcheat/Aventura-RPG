// O orbe que se quebra: o vidro implode, abre-se num selo e solta lascas. Desenhado para o Aventura RPG.
import { Lights, fit } from "../pixelfx/src/core/index.js";
import { Soltas, COR, WHITE, TAU, clamp } from "./_nosso.js";
export const meta = { duration: 0.55, loop: false, options: { altura: 12, semente: 6, cores: "verdete", tamanho: 1, selo: true } };
export function create(o) {
  const C = Array.isArray(o.cores) ? fit(o.cores, 7) : COR[o.cores], s = new Soltas(o.semente), R = s.R, luz = new Lights(), Y = -o.altura;
  luz.add(0, Y, 52 * o.tamanho, C[3], 0.7, 0.34);
  luz.add(0, Y, 18, C[5], 0.6, 0.12);
  for (let i = 0; i < Math.round(14 * o.tamanho); i++) {
    const a = (TAU * i) / Math.round(14 * o.tamanho) + R.range(-0.2, 0.2), v = R.range(60, 150) * o.tamanho;
    s.poe("cisco", { z: o.altura, vx: Math.cos(a) * v, vy: Math.sin(a) * v * 0.7, vz: R.range(20, 110), g: 380, arrasto: 1.5, vida: R.range(0.26, 0.46), tam: i % 3 ? 1 : 2, cor: C });
  }
  for (let i = 0; i < Math.round(9 * o.tamanho); i++) {
    const a = R.range(0, TAU), v = R.range(30, 80) * o.tamanho;
    s.poe("brilho", { z: o.altura, vx: Math.cos(a) * v, vy: Math.sin(a) * v, vz: R.range(0, 30), arrasto: 3, vida: R.range(0.26, 0.46), atraso: R.range(0, 0.08), tam: R.range(1.5, 3.4), cor: C });
  }
  let t = 0;
  return {
    update(dt) { t += dt; s.update(dt); luz.update(dt); },
    draw(p) {
      // o selo dos Alquimistas: dois círculos e dois triângulos que giram, abrindo depressa
      const u = clamp(t / 0.3), Q = 5 + 19 * o.tamanho * (1 - Math.pow(1 - u, 3));
      if (u < 1) {
        const c = u < 0.35 ? C[6] : u < 0.7 ? C[4] : C[3], a = 1.4 - u * 1.1;
        for (let g = 0; g < TAU; g += 0.5 / Q) { p.dot(Math.cos(g) * Q, Y + Math.sin(g) * Q, c, a); if (u > 0.2) p.dot(Math.cos(g) * Q * 0.62, Y + Math.sin(g) * Q * 0.62, C[3], a * 0.8); }
        if (o.selo) for (const g0 of [0, Math.PI]) for (let i = 0; i < 3; i++) {
          const g = g0 + u * 1.2 - Math.PI / 2 + (TAU * i) / 3, h = g + TAU / 3;
          p.line(Math.cos(g) * Q, Y + Math.sin(g) * Q, Math.cos(h) * Q, Y + Math.sin(h) * Q, u < 0.35 ? C[5] : C[3], a * 0.9);
        }
      }
      if (t < 0.05) { p.circle(0, Y, 8 * o.tamanho, C[4]); p.circle(0, Y, 6 * o.tamanho, C[6]); }
      s.draw(p); luz.draw(p);
    },
  };
}
