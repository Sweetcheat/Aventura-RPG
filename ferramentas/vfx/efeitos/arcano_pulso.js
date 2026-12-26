// Pulso arcano: a onda sai de quem conjura e para exatamente no raio da habilidade (o de verdade, em pixels do mundo).
// Um chão que se risca de runas soltas e se apaga. Desenhado para o Aventura RPG.
import { Lights } from "../pixelfx/src/core/index.js";
import { Soltas, COR, TAU, clamp, anel } from "./_nosso.js";
export const meta = { duration: 0.55, loop: false, options: { raio: 85, semente: 4 } };
export function create(o) {
  const C = COR.arcano, Q = o.raio, s = new Soltas(o.semente), R = s.R, luz = new Lights();
  luz.add(0, -8, 60, C[3], 0.75, 0.3);
  for (let i = 0; i < 26; i++) {
    const a = (TAU * i) / 26 + R.range(-0.1, 0.1), v = Q * R.range(3.4, 4.6);
    s.poe(i % 3 ? "cisco" : "brilho", { x: Math.cos(a) * 8, y: Math.sin(a) * 8, z: 5, vx: Math.cos(a) * v, vy: Math.sin(a) * v, vz: R.range(5, 45), g: i % 3 ? 260 : 0, arrasto: 4.6, vida: R.range(0.28, 0.5), tam: i % 3 ? R.int(1, 3) : 3, cor: C });
  }
  let t = 0;
  const abre = () => Q * (1 - Math.pow(1 - clamp(t / 0.2), 2.2));
  return {
    update(dt) { t += dt; s.update(dt); luz.update(dt); },
    drawBack(p) {
      const r = abre(), some = clamp((0.55 - t) / 0.3);
      // riscos do centro para fora, que ficam um instante
      for (let i = 0; i < 24; i++) {
        const a = (TAU * i) / 24 + 0.13, de = Q * (0.32 + 0.12 * (i % 3)), ate = Math.min(r, Q * (0.62 + 0.1 * ((i * 7) % 4)));
        for (let d = de; d < ate; d += 0.8) p.dot(Math.cos(a) * d, Math.sin(a) * d, d > ate - 5 ? C[4] : C[2], some * 0.8);
      }
      anel(p, r, 9 * clamp((0.42 - t) / 0.2) + 2, C.slice(0, 7), clamp((t - 0.2) / 0.32));
    },
    draw(p) {
      if (t < 0.07) { p.ring(0, -10, 13 + t * 120, 2, C[5]); p.ring(0, -10, 9 + t * 100, 1, C[4]); }
      if (t < 0.3) p.glowRing(0, 0, abre(), 12, C[3], 0.35 * (1 - t / 0.3));
      s.draw(p); luz.draw(p);
    },
  };
}
