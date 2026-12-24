// Explosão de gelo em área: a geada corre pelo chão até o raio verdadeiro e os cristais nascem com a frente dela,
// seguram um instante e se quebram. Desenhada para o Aventura RPG; os cristais usam crystal(), do PixelFX (MIT).
import { crystal, Lights, rand } from "../pixelfx/src/core/index.js";
import { Soltas, COR, WHITE, TAU, clamp, anel } from "./_nosso.js";
export const meta = { duration: 0.85, loop: false, options: { raio: 62, semente: 5 } };
export function create(o) {
  const C = COR.gelo, s = new Soltas(o.semente), R = s.R, luz = new Lights(), Q = o.raio, FRENTE = 0.2;
  const frente = (t) => Q * (1 - Math.pow(1 - clamp(t / FRENTE), 2.2)), quando = (d) => FRENTE * (1 - Math.pow(1 - clamp(d / Q), 1 / 2.2));
  luz.add(0, -4, Q * 1.6, C[3], 0.5, 0.6);
  luz.add(0, -6, 26, C[5], 0.5, 0.16);
  // duas voltas de cristais, e o meio livre: é onde fica quem conjura
  const cristais = [];
  for (const [n, d, h] of [[Math.max(3, Math.round(Q * 0.145)), 0.5, 12], [Math.max(5, Math.round(Q * 0.242)), 0.84, 19]])
    for (let i = 0; i < n; i++) {
      const a = (TAU * (i + R.range(-0.25, 0.25))) / n + d, r = Q * (d + R.range(-0.07, 0.07)), x = Math.cos(a) * r, y = Math.sin(a) * r;
      cristais.push({ x, y, h: h * R.range(0.72, 1.2), w: R.range(5, 7.5), pende: Math.cos(a) * R.range(2, 6), nasce: quando(r), quebra: 0.42 + R.range(0, 0.18), feito: false });
    }
  cristais.sort((a, b) => a.y - b.y);
  for (let i = 0; i < 14 + Q * 0.2; i++) {
    const a = R.range(0, TAU), v = R.range(60, 170);
    s.poe("cisco", { z: 5, vx: Math.cos(a) * v, vy: Math.sin(a) * v, vz: R.range(40, 130), g: 380, arrasto: 1, vida: R.range(0.3, 0.55), tam: R.chance(0.3) ? 2 : 1, cor: C });
  }
  let t = 0;
  const poeCristais = (p, norte) => {
    for (const c of cristais) {
      const u = t - c.nasce;
      if (u < 0 || t > c.quebra || c.y < 0 !== norte) continue;
      const cresce = u < 0.07 ? 0.45 + (u / 0.07) * 0.75 : u < 0.13 ? 1.2 - ((u - 0.07) / 0.06) * 0.2 : 1;
      crystal(p, c.x, c.y, c.h * cresce, c.w, c.pende, [C[0], C[1], C[2], C[3], C[4], C[5], C[6]], { white: u < 0.035, glint: (u - 0.2) * 3 });
    }
  };
  return {
    update(dt) {
      t += dt;
      for (const c of cristais) if (!c.feito && t > c.quebra) {
        c.feito = true;
        for (let i = 0; i < 4; i++) s.poe("cisco", { x: c.x + R.range(-2, 2), y: c.y, z: c.h * R.range(0.2, 0.8), vx: R.range(-34, 34), vy: R.range(-20, 20), vz: R.range(0, 46), g: 330, vida: R.range(0.2, 0.36), tam: i < 2 ? 2 : 1, cor: C });
        s.poe("brilho", { x: c.x, y: c.y, z: c.h * 0.7, vz: 10, vida: 0.24, tam: 2.4, cor: C });
      }
      s.update(dt); luz.update(dt);
    },
    drawBack(p) {
      const f = frente(t), some = clamp((0.85 - t) / 0.4);
      p.each(-f, -f, f, f, (x, y, sx, sy) => {
        const d = Math.hypot(x, y);
        if (d > f) return;
        // a geada fica na borda, que diz até onde o efeito vai; o meio continua à vista, com os avisos que houver nele
        const b = d / Q, g = rand(sx >> 1, sy >> 1, 5) * 0.6 + rand(sx, sy, 5) * 0.4, veio = 0.5 + 0.5 * Math.sin(Math.atan2(y, x) * 13);
        if (g < (b - 0.62 + veio * 0.14) * 1.5) p.put(sx, sy, g < 0.12 ? C[5] : g < 0.3 ? C[4] : C[3], some * 0.85);
      });
      if (t < 0.34) anel(p, f, 5, C, clamp((t - 0.16) / 0.18));
      poeCristais(p, true);
    },
    draw(p) {
      poeCristais(p, false);
      if (t < 0.04) for (let i = 0; i < 8; i++) { const a = (TAU * i) / 8, L = i % 2 ? 11 : 20; p.line(0, -6, Math.cos(a) * L, -6 + Math.sin(a) * L, C[6]); }
      s.draw(p); luz.draw(p);
    },
  };
}
