// O dardo do cajado: uma lasca de luz, comprida e pontuda, com o fio que fica para trás. A forma é o contrário da dos
// tiros dos inimigos, redondos e rosados: lê-se de quem é mesmo sem a cor. Desenhado para o Aventura RPG.
import { COR, TAU } from "./_nosso.js";
export const meta = { duration: 0.4, loop: true, options: { longo: 9, gordo: 3.4 } };
export function draw(p, t, o) {
  const C = COR.arcano, f = t / meta.duration, L = o.longo, G = o.gordo;
  // dois fios que se cruzam, até sumirem
  for (const s of [0, Math.PI])
    for (let d = 4; d < 26; d += 0.5) {
      const u = d / 26;
      p.dot(-d, Math.sin(d * 0.42 + f * TAU + s) * G * (1 - u), u < 0.4 ? C[4] : C[2], 1.1 - u);
    }
  const lasca = (k, c) => p.poly([[L * k, 0], [1, -G * k], [-L * 0.75 * k, 0], [1, G * k]], c);
  lasca(1.22, C[0]); lasca(1, C[3]); lasca(0.68, C[4]);
  p.line(-L * 0.35, 0, L * 0.8, 0, C[6]);
  // uma centelha que corre pelo gume
  const x = -L * 0.6 + f * L * 1.5;
  p.px(x, -G * 0.6 * (1 - Math.abs(x) / L), C[6]);
  p.glow(0, 0, 13, C[3], 0.4);
  p.glowLine(-20, 0, 0, 0, 5, C[2], 0.22);
}
