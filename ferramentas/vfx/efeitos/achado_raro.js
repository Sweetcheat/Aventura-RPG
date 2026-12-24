// Item raro no chão: um feixe fino de latão, um anel que respira e centelhas que sobem. Desenhado para o Aventura RPG.
import { cycle } from "../pixelfx/src/core/index.js";
import { COR, WHITE, TAU } from "./_nosso.js";
export const meta = { duration: 1.6, loop: true, options: { altura: 74 } };
export function drawBack(p, t, o) {
  const C = COR.aco, f = t / meta.duration;
  for (const q of [f, (f + 0.5) % 1]) {
    const r = 7 + q * 15;
    for (let g = 0; g < TAU; g += 0.4 / r) p.dot(Math.cos(g) * r, Math.sin(g) * r * 0.5, q < 0.4 ? C[3] : C[2], 1.1 * (1 - q));
  }
  p.glow(0, 0, 30, C[3], 0.3);
}
export function draw(p, t, o) {
  const C = COR.aco, f = t / meta.duration, H = o.altura;
  for (let y = 0; y < H; y++) {
    const u = y / H, w = (4.2 - 2.6 * u) * (0.92 + 0.08 * Math.sin(f * TAU * 2 - y * 0.2)), a = Math.pow(1 - u, 1.2);
    for (let x = -Math.ceil(w); x <= Math.ceil(w); x++) {
      const v = Math.abs(x) / w;
      if (v > 1) continue;
      // faixas que correm para cima
      const faixa = Math.sin(y * 0.22 - f * TAU * 3 + x * 0.5) > 0.35;
      p.blend(x, -y, v < 0.35 ? C[5] : v < 0.7 ? C[4] : C[3], a * (v < 0.35 ? 0.72 : faixa ? 0.55 : 0.28));
    }
    if (y % 5 === 0) p.glow(0, -y, 13, C[3], 0.17 * a);
  }
  cycle(t, meta.duration, 14, 6, (g) => g.range(0.6, 1.1), (idade, vida, r) => {
    const u = idade / vida, x = r.range(-13, 13), y = r.range(-5, 5) - idade * r.range(28, 58);
    p.px(x, y, u < 0.6 ? C[5] : C[3]);
    if (r.chance(0.35) && u > 0.2 && u < 0.55) for (const [i, j] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) p.px(x + i, y + j, C[3]);
    p.glow(x, y, 4, C[4], 0.35 * (1 - u));
  });
}
