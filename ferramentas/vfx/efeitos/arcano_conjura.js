// O preparo de um feitiço: a luz corre do chão em volta para quem conjura. Sem selo nem runa: o sinal do piso da
// Cabana é outra coisa, e ninguém o explica. Desenhado para o Aventura RPG.
import { cycle } from "../pixelfx/src/core/index.js";
import { COR, TAU, clamp } from "./_nosso.js";
export const meta = { duration: 0.6, loop: true, options: { raio: 22 } };
export function drawBack(p, t, o) {
  const C = COR.arcano, f = t / meta.duration, Q = o.raio, K = 0.6;
  for (const e of [0, 0.5]) {
    const u = (f + e) % 1, r = Q * (1 - u * 0.75);
    for (let g = 0; g < TAU; g += 0.5 / r) if (Math.sin(g * 6 + u * 9) > -0.3) p.dot(Math.cos(g) * r, Math.sin(g) * r * K, u < 0.5 ? C[3] : C[4], Math.min(1, u * 4) * (1.1 - u));
  }
  p.glow(0, 0, Q * 1.3, C[3], 0.24);
}
export function draw(p, t, o) {
  const C = COR.arcano, Q = o.raio;
  cycle(t, meta.duration, 14, 2, (g) => g.range(0.3, 0.5), (idade, vida, r) => {
    const a = r.range(0, TAU), u = clamp(idade / vida), d = Q * (1 - u * u) * 1.1, x = Math.cos(a) * d, y = Math.sin(a) * d * 0.6 - 14 * u;
    p.px(x, y, u < 0.5 ? C[4] : C[6]); p.dot(x + Math.cos(a) * 2, y + Math.sin(a) * 2, C[3], 0.8); p.glow(x, y, 4, C[3], 0.3);
  });
}
