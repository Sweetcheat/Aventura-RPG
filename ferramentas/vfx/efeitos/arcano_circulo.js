// Círculo de conjuração: o Sigilo que já está no piso da Cabana e no Jardim (World/Ambiente.cs), agora sob os pés de
// quem conjura, com runas que acendem em volta. Achatado como ele (0,8). Desenhado para o Aventura RPG.
import { cycle } from "../pixelfx/src/core/index.js";
import { COR, WHITE, TAU } from "./_nosso.js";
export const meta = { duration: 1.6, loop: true, options: { raio: 27 } };
const RUNAS = [["#.#", ".#.", "#.#"], ["###", "#..", "#.."], [".#.", "###", ".#."], ["#..", "##.", "#.#"], ["###", ".#.", "###"], ["#.#", "###", "..#"]];
export function drawBack(p, t, o) {
  const C = COR.verdete, f = t / meta.duration, Q = o.raio, K = 0.8;
  const roda = (r, c, a = 1) => { for (let g = 0; g < TAU; g += 0.45 / r) p.dot(Math.cos(g) * r, Math.sin(g) * r * K, c, a); };
  const forma = (lados, r, giro, c) => { for (let i = 0; i < lados; i++) { const g = giro + (TAU * i) / lados, h = g + TAU / lados; p.line(Math.cos(g) * r, Math.sin(g) * r * K, Math.cos(h) * r, Math.sin(h) * r * K, c); } };
  p.ellipse(0, 0, Q, Q * K, C[1], 0.28);
  roda(Q, C[4]); roda(Q - 1, C[2]); roda(Q * 0.76, C[3]);
  const giro = (f * TAU) / 3 - Math.PI / 2; // um terço de volta fecha o laço
  forma(3, Q * 0.76, giro, C[4]); forma(3, Q * 0.76, giro + Math.PI, C[4]);
  forma(4, Q * 0.36, -(f * TAU) / 4, C[5]);
  for (let i = 0; i < 12; i++) {
    const g = (TAU * i) / 12 + (f * TAU) / 12 * -2, x = Math.cos(g) * Q * 0.88, y = Math.sin(g) * Q * 0.88 * K, aceso = (((i / 12 - f) % 1) + 1) % 1;
    RUNAS[i % 6].forEach((l, j) => [...l].forEach((c, k) => { if (c === "#") p.px(Math.round(x) + k - 1, Math.round(y) + j - 1, aceso < 0.2 ? C[6] : aceso < 0.5 ? C[4] : C[3]); }));
    if (aceso < 0.25) p.glow(x, y, 8, C[4], 0.4 * (1 - aceso * 4));
  }
  p.glow(0, 0, Q * 1.5, C[3], 0.24 + 0.05 * Math.sin(f * TAU));
}
export function draw(p, t, o) {
  const C = COR.verdete, Q = o.raio;
  cycle(t, meta.duration, 12, 2, (g) => g.range(0.5, 0.9), (idade, vida, r) => {
    const a = r.range(0, TAU), u = idade / vida, y = Math.sin(a) * Q * 0.8 - idade * r.range(22, 40), x = Math.cos(a) * Q;
    p.px(x, y, u < 0.5 ? C[6] : C[4]); p.dot(x, y + 1, C[3], 1 - u); p.dot(x, y + 2, C[2], 1 - u);
    p.glow(x, y, 4, C[4], 0.35 * (1 - u));
  });
}
