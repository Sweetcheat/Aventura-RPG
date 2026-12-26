// Barreira arcana: uma casca facetada em volta do corpo, quase toda contorno, para que se veja quem está dentro.
// Desenhado para o Aventura RPG.
import { COR, TAU } from "./_nosso.js";
export const meta = { duration: 1.2, loop: true, options: { largo: 17, alto: 22, meio: 15 } };
const LADOS = 8;
function gomos(o, giro) {
  // oito gomos entre a base e o topo; cos > 0 é a metade da frente
  return Array.from({ length: LADOS }, (_, i) => { const a = giro + (TAU * i) / LADOS; return { s: Math.sin(a), c: Math.cos(a) }; });
}
function casca(p, t, o, frente) {
  const C = COR.arcano, f = t / meta.duration, Y = -o.meio;
  for (const { s, c } of gomos(o, (f * TAU) / LADOS)) {
    if (c > 0 !== frente) continue;
    for (let v = -1; v <= 1; v += 0.04) {
      if (frente && Math.abs(v - (1 - 2 * f)) > 0.3) continue; // só junto da faixa: inteiros, seriam uma gaiola
      const k = Math.sqrt(1 - v * v), x = s * o.largo * k, y = Y + v * o.alto + c * 3 * k;
      p.dot(x, y, frente ? C[4] : C[2], frente ? 0.5 : 0.7);
    }
  }
  // a faixa que sobe
  const v = 1 - 2 * f, k = Math.sqrt(Math.max(0, 1 - v * v));
  for (let g = 0; g < TAU; g += 0.05) if (Math.cos(g) > 0 === frente) p.dot(Math.sin(g) * o.largo * k, Y + v * o.alto + Math.cos(g) * 5 * k, frente ? C[5] : C[3], 0.9 * Math.min(1, k * 1.6));
}
export function drawBack(p, t, o) {
  const C = COR.arcano;
  for (let g = 0; g < TAU; g += 0.03) p.dot(Math.cos(g) * o.largo * 0.95, Math.sin(g) * 7, C[3], 0.8);
  casca(p, t, o, false);
}
export function draw(p, t, o) {
  const C = COR.arcano, Y = -o.meio;
  casca(p, t, o, true);
  for (let g = 0; g < TAU; g += 0.025) {
    const x = Math.cos(g) * o.largo, y = Y + Math.sin(g) * o.alto, aceso = Math.sin(g * 3 - (t / meta.duration) * TAU) > 0.75;
    p.px(x, y, aceso ? C[6] : C[4]);
    if (aceso) p.dot(Math.cos(g) * (o.largo - 1), Y + Math.sin(g) * (o.alto - 1), C[5], 0.8);
  }
  p.glowRing(0, Y, o.largo + 2, 7, C[3], 0.3);
}
