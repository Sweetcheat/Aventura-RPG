// O que é comum aos efeitos do Aventura RPG: as cores do jogo e partículas na perspectiva dele.
// O PixelFX desenha de lado, com o chão numa linha. O nosso mundo se vê do alto e do sul: o chão ocupa a tela
// toda, uma área de efeito é um círculo de verdade, e o que voa sobe e volta ao ponto do chão sob ele.
//
// As receitas das partículas (faísca que estica com a velocidade, chama que esfria pela rampa, fumaça em três
// discos) são adaptadas de src/core/sim.js do PixelFX, por sua vez adaptado dos efeitos de código aberto do
// Sprite Fusion (https://www.spritefusion.com/pixel-art-vfx). MIT, Copyright (c) 2026 Patch, Copyright (c) 2026 Hugo Duprez.
import { hex, mix, rand, clamp, Rng, WHITE, TAU } from "../pixelfx/src/core/index.js";

export { WHITE, TAU, clamp };
const rampa = (l) => l.map(hex);
// Do escuro ao claro. O escuro é o contorno arroxeado do jogo, e o claro, o pergaminho: nunca preto nem branco puro
export const COR = {
  fogo: rampa(["#2b1e24", "#5e2320", "#a63a1f", "#dd6420", "#f59a37", "#ffce6a", "#fff0c4"]),
  gelo: rampa(["#232a4a", "#35568a", "#4f8cc0", "#7cc0e0", "#b2e2f0", "#dcf4f8", "#fbffff"]),
  raio: rampa(["#241a3e", "#3b3278", "#5a55b8", "#7f8ee8", "#a9c8ff", "#d8ecff", "#f4fbff", "#ffffff"]),
  verdete: rampa(["#1c2f33", "#215a55", "#2f8a7a", "#55c2a0", "#96ecc6", "#d2fbe4", "#fbfff4"]),
  // mais azul que o rosa dos tiros inimigos (ff7ad8)
  arcano: rampa(["#1e1236", "#3d1f78", "#6234b8", "#8a56e8", "#b78cff", "#dcc6ff", "#f8f2ff"]),
  aco: rampa(["#2b1e24", "#6e5427", "#c9a14e", "#eecb7a", "#f8e6b4", "#fffaea"]),
  cura: rampa(["#24402c", "#3a7a42", "#7fd36a", "#bdf08e", "#ecffc8", "#fffff0"]),
  pedra: rampa(["#2b1e24", "#4d4247", "#786a6c", "#a59690", "#d0c2b0"]),
  po: rampa(["#6b5a4c", "#93806a", "#b8a588", "#d8cbb0"]),
  fumaca: rampa(["#7a6a68", "#5c4e52", "#453a42", "#352b35"]),
};
export const na = (r, t) => r[clamp(Math.floor(t * r.length), 0, r.length - 1)];

// Partículas soltas no mundo: (x, y) no chão, z a altura. A tela vê (x, y - z)
export class Soltas {
  constructor(semente) { this.R = new Rng(semente); this.lista = []; this.t = 0; }
  // tipo: faisca, chama, fumaca, cisco (quica e para), brasa (sobe a esmo), brilho (pisca)
  poe(tipo, q) { this.lista.push({ tipo, x: 0, y: 0, z: 0, vx: 0, vy: 0, vz: 0, tam: 1, atraso: 0, g: 0, arrasto: 0, ...q, max: q.vida, id: this.R.next() * 100 }); }
  update(dt) {
    this.t += dt;
    for (let i = this.lista.length - 1; i >= 0; i--) {
      const q = this.lista[i];
      if (q.atraso > 0) { q.atraso -= dt; continue; }
      if ((q.vida -= dt) <= 0) {
        this.lista.splice(i, 1);
        if (q.vira) this.poe("fumaca", { x: q.x, y: q.y, z: q.z, vx: q.vx * 0.3, vy: q.vy * 0.3, vz: 14, vida: this.R.range(0.25, 0.5), tam: q.tam * 0.9, arrasto: 2, cor: q.vira });
        continue;
      }
      if (q.tipo === "brasa") { q.vx += Math.cos(this.t * 6 + q.id) * 60 * dt; q.vz += 18 * dt; }
      const a = Math.exp(-q.arrasto * dt);
      q.vx *= a; q.vy *= a; q.vz = q.vz * a - q.g * dt;
      q.x += q.vx * dt; q.y += q.vy * dt; q.z += q.vz * dt;
      if (q.z < 0) {
        q.z = 0;
        if (q.g && q.vz < -40) { q.vz *= -0.4; q.vx *= 0.6; q.vy *= 0.6; } else { q.vz = 0; if (q.g) q.vx = q.vy = 0; }
      }
    }
  }
  // lado: "atras" ou "frente" do centro (quem está ao norte passa por trás de quem conjura); nada, todos
  draw(p, lado) {
    for (const q of [...this.lista].sort((a, b) => a.y - b.y)) {
      if (q.atraso > 0 || (lado && (q.y < 0 ? "atras" : "frente") !== lado)) continue;
      const k = q.vida / q.max, u = 1 - k, x = q.x, y = q.y - q.z, C = q.cor, n = C.length;
      if (q.tipo === "faisca") {
        const sy = q.vy - q.vz, v = Math.hypot(q.vx, sy) || 1, L = Math.min(8, 1 + v * 0.028) * q.tam, c = C[Math.max(1, n - 1 - Math.floor(u * 4))];
        p.line(x - (q.vx / v) * L, y - (sy / v) * L, x - (q.vx / v) * L * 0.4, y - (sy / v) * L * 0.4, C[Math.max(1, n - 4)]);
        p.line(x - (q.vx / v) * L * 0.4, y - (sy / v) * L * 0.4, x, y, c);
        p.glow(x, y, 3, c, 0.35 * k);
      } else if (q.tipo === "chama") {
        const calor = Math.min(0.99, Math.pow(u, 0.7) + (q.id % 1) * 0.08), i = n - 1 - Math.floor(calor * (n - 1)), r = q.tam * (0.6 + 0.4 * Math.min(1, u * 7)) * (1 - u * 0.5);
        p.circle(x, y, r, C[Math.max(1, i - 2)]);
        p.circle(x - r * 0.16, y - r * 0.22, r * 0.74, C[Math.max(1, i)]);
        if (r > 2.2) p.circle(x - r * 0.28, y - r * 0.34, r * 0.34, C[Math.min(n - 1, i + 1)]);
        if (i > 2) p.glow(x, y, r * 2.2 + 2, C[i], 0.13 * k);
      } else if (q.tipo === "fumaca") {
        const r = q.tam * (0.7 + Math.min(1, u * 2.5) * 0.4 + u * 0.4), a = Math.min(1, u * 10) * Math.min(1, k * 2) * 0.62, c = na(C, u);
        p.disc(x, y, r, c, a * 0.6);
        p.disc(x + r * 0.06, y + r * 0.08, r * 0.7, c, a * 0.7);
        if (u < 0.5) p.disc(x - r * 0.24, y - r * 0.32, r * 0.45, mix(c, WHITE, 0.2), a * 0.5 * (1 - u * 2));
      } else if (q.tipo === "cisco") {
        if (k < 0.3 && Math.sin(this.t * 50 + q.id) < 0) continue;
        const T = q.tam;
        if (T < 1.5) { p.px(x, y, C[n - 2]); continue; }
        for (let j = 0; j < T; j++) for (let i = 0; i < T; i++) p.px(x + i, y + j - T, i + j < T - 1 ? C[n - 1] : i + j > T ? C[1] : C[n - 3]);
      } else if (q.tipo === "brasa") {
        if (k < 0.3 && Math.sin(this.t * 40 + q.id) < 0) continue;
        const c = C[Math.max(2, n - 1 - Math.floor(u * 4))];
        p.px(x, y, c);
        if (q.tam > 1 && k > 0.4) p.px(x, y + 1, C[Math.max(1, n - 4)]);
        p.glow(x, y, 4, c, 0.3 * k);
      } else {
        const T = Math.round(q.tam * Math.min(1, k * 2.5) * (0.6 + 0.4 * Math.sin(this.t * 22 + q.id)));
        for (let d = 1; d <= T; d++) for (const [i, j] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) p.px(x + i * d, y + j * d, C[n - (d > T / 2 ? 3 : 2)]);
        p.px(x, y, C[n - 1]);
        p.glow(x, y, 3 + T * 2, C[n - 3], 0.35 * k);
      }
    }
  }
}

// Um anel no chão, com a frente clara e o rastro escuro para dentro. falha: quanto dele já se desfez (0 a 1)
export function anel(p, raio, largura, C, falha = 0, K = 1) {
  const n = C.length;
  p.each(-raio - 1, -raio * K - 1, raio + 1, raio * K + 1, (x, y, sx, sy) => {
    const d = raio - Math.hypot(x, y / K);
    if (d < 0 || d > largura) return;
    const a = Math.atan2(y, x), u = d / (largura * (1 - falha * 0.75)), r = 0.5 + 0.28 * Math.sin(a * 3 + 1) + 0.22 * Math.sin(a * 7 + 4);
    if (u > 1 || r < falha || (u > 0.55 && rand(sx, sy, 3) < u - 0.3)) return;
    p.put(sx, sy, u < 0.3 ? C[n - 1] : u < 0.6 ? C[n - 2] : C[n - 3]);
  });
}

// Uma mancha no chão com a borda irregular, que some em grãos
export function mancha(p, raio, C, forca, semente, K = 1) {
  if (forca <= 0) return;
  p.each(-raio - 4, -raio * K - 4, raio + 4, raio * K + 4, (x, y, sx, sy) => {
    const a = Math.atan2(y, x), d = Math.hypot(x, y / K) / (raio * (0.84 + 0.16 * Math.sin(a * 5 + semente) * Math.sin(a * 3 - semente * 2)));
    if (d < 1) p.put(sx, sy, d < 0.45 ? C[0] : C[1], forca * Math.min(1, (1 - d) * 2.4));
  });
}

// Rachaduras que saem do centro: ramos tortos, cada ponto com a distância que andou
export function rachas(R, raio, ramos) {
  const saida = [];
  const cresce = (x, y, a, falta, d, fundo) => {
    const pts = [[x, y, d]];
    for (; falta > 0; falta -= 1.5) {
      a += R.range(-0.38, 0.38); x += Math.cos(a) * 1.5; y += Math.sin(a) * 1.5; d += 1.5;
      pts.push([x, y, d]);
      if (fundo < 2 && falta > 6 && R.chance(0.08)) cresce(x, y, a + R.sign() * R.range(0.5, 1.1), falta * R.range(0.3, 0.6), d, fundo + 1);
    }
    saida.push(pts);
  };
  for (let i = 0; i < ramos; i++) cresce(0, 0, (TAU * i) / ramos + R.range(-0.25, 0.25), raio * R.range(0.65, 0.95), 0, 0);
  return saida;
}
