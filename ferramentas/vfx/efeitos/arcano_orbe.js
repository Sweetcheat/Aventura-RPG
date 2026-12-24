// Orbe arcano em voo: uma conta de vidro verdete, com o miolo que gira e um rastro de centelhas. Desenhado para o
// Aventura RPG; o vidro que engrossa na borda segue o "Arcane orb" do PixelFX, adaptado do Sprite Fusion
// (MIT, Copyright (c) 2026 Patch, Copyright (c) 2026 Hugo Duprez).
import { cycle, hex } from "../pixelfx/src/core/index.js";
import { COR, WHITE, TAU } from "./_nosso.js";
export const meta = { duration: 0.6, loop: true, options: { raio: 6.5, cores: "verdete" } };
export function draw(p, t, o) {
  const C = Array.isArray(o.cores) ? o.cores.map(hex) : COR[o.cores], n = C.length, f = t / meta.duration, Q = o.raio;
  // o rastro: três fios que se torcem, e centelhas que ficam para trás
  for (let i = 0; i < 3; i++)
    for (let d = 3; d < 30; d += 0.5) {
      const u = d / 30, y = Math.sin(d * 0.3 + f * TAU * 2 + (TAU * i) / 3) * (Q - 1.5) * (1 - u * 0.75);
      p.dot(-d, y, u < 0.3 ? C[n - 2] : u < 0.6 ? C[n - 3] : C[n - 4], (1 - u) * 1.15);
    }
  cycle(t, meta.duration, 9, 4, (g) => g.range(0.25, 0.45), (idade, vida, r) => {
    const u = idade / vida, x = -4 - idade * r.range(60, 110), y = r.range(-5, 5) * (1 + u);
    p.px(x, y, u < 0.5 ? C[n - 1] : C[n - 3]);
    if (u < 0.35) for (const [i, j] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) p.px(x + i, y + j, C[n - 3]);
    p.glow(x, y, 4, C[n - 3], 0.3 * (1 - u));
  });
  p.circle(0, 0, Q + 1, C[1]);
  p.circle(0, 0, Q, C[2]);
  for (const s0 of [0, Math.PI])
    for (let u = 0.1; u < 0.95; u += 0.03) {
      const a = f * TAU + s0 + u * 3, r = u * Q * 0.9;
      p.px(Math.cos(a) * r, Math.sin(a) * r, u < 0.5 ? C[n - 1] : C[n - 2]);
    }
  p.ring(0, 0, Q + 0.3, 1, C[n - 3]);
  p.circle(0, 0, 2.3, C[n - 1]);
  p.glow(0, 0, 26, C[n - 3], 0.42);
  p.glow(0, 0, 10, C[n - 2], 0.3);
  p.glowLine(-26, 0, 0, 0, 8, C[n - 4], 0.25);
}
