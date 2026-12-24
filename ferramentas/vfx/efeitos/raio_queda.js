// Relâmpago que cai num ponto: dois golpes de luz e o chão aceso por um instante. O traço do raio usa zigzag() e
// stroke() do PixelFX, adaptados do Sprite Fusion (MIT, Copyright (c) 2026 Hugo Duprez); o resto é nosso.
import { Lights } from "../pixelfx/src/core/index.js";
import { zigzag, stroke, trace } from "../pixelfx/src/fx/lightning/_lib.js";
import { Soltas, COR, WHITE, TAU, clamp, rachas, mancha } from "./_nosso.js";
export const meta = { duration: 0.7, loop: false, options: { altura: 150, raio: 26, semente: 8 } };
export function create(o) {
  const C = COR.raio, s = new Soltas(o.semente), R = s.R, luz = new Lights();
  const x0 = R.range(10, 22), golpes = [[0, 1], [0.13, 0.75]].map(([t, k]) => ({ t, k, raio: zigzag(R, x0, -o.altura, 0, 0, 0.15, 0.5) }));
  const veios = rachas(R, o.raio, 7);
  let t = 0, dados = -1;
  return {
    update(dt) {
      t += dt;
      golpes.forEach((g, i) => {
        if (dados >= i || t < g.t) return;
        dados = i;
        luz.add(0, -10, 74, C[3], 0.7 * g.k, 0.26);
        luz.add(0, -4, 24, C[6], 0.6 * g.k, 0.12);
        for (let j = 0; j < 20 * g.k; j++) {
          const a = R.range(0, TAU), v = R.range(40, 170);
          s.poe("faisca", { z: 2, vx: Math.cos(a) * v, vy: Math.sin(a) * v, vz: R.range(50, 210), g: 480, arrasto: 1.4, vida: R.range(0.22, 0.5), cor: C });
        }
      });
      s.update(dt); luz.update(dt);
    },
    drawBack(p) {
      const some = clamp((0.7 - t) / 0.35), corre = o.raio * clamp(t / 0.09);
      mancha(p, o.raio * 0.5, [C[0], C[1]], 0.5 * some, 4);
      for (const v of veios) for (const [x, y, d] of v) {
        if (d > corre) break;
        const q = t * 3.2 + d / o.raio * 0.8;
        p.dot(x, y, q < 0.5 ? C[7] : q < 0.9 ? C[5] : q < 1.4 ? C[3] : C[1], some);
        if (q < 1 && Math.round(d) % 4 === 0) p.glow(x, y, 6, C[4], 0.3);
      }
    },
    draw(p) {
      const g = golpes[dados];
      if (g) {
        const u = t - g.t;
        if (u < 0.085) stroke(p, g.raio, g.k * (u < 0.035 ? 1 : 0.7), C, 0.95, { hero: u < 0.03, minY: -o.altura + 16 });
        else if (u < 0.19) trace(p, g.raio.paths[0].pts, u < 0.13 ? C[4] : C[2], 1 - (u - 0.085) * 5);
        if (u < 0.06) { p.ellipse(0, -1, 9 * g.k, 6 * g.k, C[4]); p.ellipse(0, -1, 6 * g.k, 4 * g.k, C[7]); }
      }
      s.draw(p); luz.draw(p);
    },
  };
}
