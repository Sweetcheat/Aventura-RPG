// Recuperação de vida: um aro que sobe dos pés à cabeça, por trás e pela frente do corpo, e folhas de luz que o
// seguem. O verde é o do número de cura (Estilo.Cura). Desenhado para o Aventura RPG.
import { Lights } from "../pixelfx/src/core/index.js";
import { Soltas, COR, WHITE, TAU, clamp, mancha } from "./_nosso.js";
export const meta = { duration: 0.9, loop: false, options: { semente: 3 } };
export function create(o) {
  const C = COR.cura, s = new Soltas(o.semente), R = s.R, luz = new Lights();
  luz.add(0, -10, 40, C[2], 0.5, 0.7);
  for (let i = 0; i < 16; i++) {
    const a = (TAU * i) / 16 * 3.3, d = R.range(9, 15);
    s.poe(i % 4 ? "brasa" : "brilho", { x: Math.cos(a) * d, y: Math.sin(a) * d * 0.4, z: R.range(0, 6), vz: R.range(26, 52), vida: R.range(0.35, 0.6), atraso: i * 0.022, tam: i % 4 ? 2 : 3, cor: C });
  }
  let t = 0;
  // o aro, metade por trás e metade pela frente
  const aro = (p, norte) => {
    for (const [de, k] of [[0, 1], [0.16, 0.7]]) {
      const u = clamp((t - de) / 0.42);
      if (t < de || u >= 1) continue;
      const z = 36 * (1 - Math.pow(1 - u, 1.8)), r = 15 - 5 * u;
      for (let g = 0; g < TAU; g += 0.03) {
        const q = Math.sin(g);
        if (q < 0 !== norte) continue;
        const x = Math.cos(g) * r, y = q * r * 0.36 - z, c = norte ? C[2] : u < 0.5 ? C[5] : C[4];
        p.dot(x, y, c, (1.3 - u) * k);
        for (let e = 1; e <= (norte ? 1 : 3); e++) p.dot(x, y + e, C[norte ? 1 : 3], (0.9 - e * 0.22 - u * 0.5) * k);
      }
      if (!norte) p.glow(0, -z, r * 1.7, C[3], 0.3 * (1 - u));
    }
  };
  return {
    update(dt) { t += dt; s.update(dt); luz.update(dt); },
    drawBack(p) {
      const f = clamp((0.6 - t) / 0.4);
      if (f > 0) for (let g = 0; g < TAU; g += 0.03) for (const [r, c] of [[17, C[3]], [16, C[2]], [11, C[2]]]) p.dot(Math.cos(g) * r * Math.min(1, 0.5 + t * 5), Math.sin(g) * r * 0.45 * Math.min(1, 0.5 + t * 5), c, f);
      aro(p, true); s.draw(p, "atras");
    },
    draw(p) { aro(p, false); s.draw(p, "frente"); luz.draw(p); },
  };
}
