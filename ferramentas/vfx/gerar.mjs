// Desenha cada efeito de efeitos.mjs e grava, para o Godot, uma folha por camada e um índice (efeitos.json).
//   node gerar.mjs [nome ou padrão com *] [--amostras]
// Três camadas, e não uma imagem só: o que fica no chão, a cor e a luz. O Godot soma a luz de verdade; achatada
// em alfa, como na exportação do próprio PixelFX, ela vira um véu cinzento sobre um chão claro.
import { mkdirSync, writeFileSync, readFileSync, existsSync, rmSync, copyFileSync } from "node:fs";
import { spawnSync } from "node:child_process";
import { join, dirname } from "node:path";
import { fileURLToPath } from "node:url";
import { createFrame, clearFrame, createFx, painterFor, composite, rgb } from "./pixelfx/src/core/index.js";
import { encodePNG } from "./pixelfx/tools/lib/png.mjs";
import { efeitos } from "./efeitos.mjs";

const AQUI = dirname(fileURLToPath(import.meta.url));
const JOGO = join(AQUI, "../../AventuraRPG.Godot/assets/efeitos"), LABORATORIO = join(AQUI, "../../AventuraRPG.Godot/Experimentos/vfx"), AMOSTRAS = join(AQUI, "amostras");
const args = process.argv.slice(2), amostras = args.includes("--amostras"), padrao = args.find((a) => !a.startsWith("--")) ?? "*";
const serve = (nome) => new RegExp("^" + padrao.replace(/\*/g, ".*") + "$").test(nome);
const M = 170; // meia tela de rascunho; o recorte vem depois
const CAMADAS = ["chao", "cor", "luz"];

// A luz em degraus com pontilhado: um halo liso destoa da pixel art
const BAYER = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5].map((v) => (v + 0.5) / 16);
const DEGRAUS = 7;
function emDegraus(luz, w) {
  for (let i = 0; i < luz.length; i++) {
    const l = luz[i] & 0xffffff;
    if (!l) continue;
    const c = [l & 255, (l >>> 8) & 255, l >>> 16], m = Math.max(...c), x = i % w, y = (i / w) | 0;
    const n = Math.floor(Math.pow(m / 255, 0.8) * DEGRAUS + BAYER[((y & 3) << 2) | (x & 3)] * 0.55);
    const k = n <= 0 ? 0 : (Math.pow(Math.min(1, n / DEGRAUS), 1.25) * 255) / m;
    luz[i] = k ? rgb(...c.map((v) => Math.min(255, v * k))) : 0;
  }
}

// Um projétil gira inteiro. Um impacto só muda de rumo: as faíscas continuam caindo para baixo
function quadros(e, angulo) {
  const meta = e.modulo.meta, dur = e.dura ?? meta.duration, n = Math.max(1, Math.round(dur * e.fps));
  const fx = createFx(e.modulo, { ...e.opcoes, x: M, y: M, ...(meta.loop ? { angle: angulo } : { rumo: angulo }) }), lista = [];
  if (!meta.loop) fx.update(1 / 120);
  for (let i = 0; i < n; i++) {
    if (i > 0) fx.update(1 / e.fps);
    const atras = createFrame(M * 2, M * 2), frente = createFrame(M * 2, M * 2);
    fx.draw(atras, "back");
    fx.draw(frente, "front");
    const luz = frente.light;
    for (let j = 0; j < luz.length; j++) {
      const a = atras.light[j], b = luz[j];
      if (a) luz[j] = rgb(Math.min(255, (a & 255) + (b & 255)), Math.min(255, ((a >>> 8) & 255) + ((b >>> 8) & 255)), Math.min(255, ((a >>> 16) & 255) + ((b >>> 16) & 255)));
    }
    if (e.cauda) for (let j = 0; j < luz.length; j++) {
      // a cauda acaba em grãos: comprida, cobriria os vizinhos e pesaria nove vezes
      const x = j % (M * 2), y = (j / (M * 2)) | 0, atrasado = -((x - M) * Math.cos(angulo) + (y - M) * Math.sin(angulo)) / e.cauda;
      if (atrasado > 0.55 && (atrasado - 0.55) / 0.45 > BAYER[((y & 3) << 2) | (x & 3)]) luz[j] = frente.color[j] = atras.color[j] = 0;
    }
    emDegraus(luz, M * 2);
    lista.push({ chao: atras.color, cor: frente.color, luz });
  }
  return lista;
}

const cheio = (camada, v) => (camada === "luz" ? v & 0xffffff : v >>> 24);
function limites(todos, camada) {
  let x0 = 1e9, y0 = 1e9, x1 = -1, y1 = -1;
  for (const q of todos) {
    const d = q[camada];
    for (let i = 0; i < d.length; i++) {
      if (!cheio(camada, d[i])) continue;
      const x = i % (M * 2), y = (i / (M * 2)) | 0;
      if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y;
    }
  }
  if (x1 < 0) return null;
  if (camada !== "luz" && (x0 === 0 || y0 === 0 || x1 === M * 2 - 1 || y1 === M * 2 - 1)) throw new Error("o desenho sai da tela de rascunho");
  return { x: x0, y: y0, w: x1 - x0 + 1, h: y1 - y0 + 1 };
}

function pinta(destino, W, ox, oy, q, camada, r) {
  for (let y = 0; y < r.h; y++)
    for (let x = 0; x < r.w; x++) {
      const v = q[camada][(r.y + y) * M * 2 + r.x + x], d = ((oy + y) * W + ox + x) * 4;
      if (!cheio(camada, v)) continue;
      const c = [v & 255, (v >>> 8) & 255, (v >>> 16) & 255];
      // somada, a luz é cor vezes alfa: a cor cheia, e a força no alfa
      const a = camada === "luz" ? Math.max(...c) : v >>> 24;
      for (let i = 0; i < 3; i++) destino[d + i] = camada === "luz" ? Math.round((c[i] * 255) / a) : c[i];
      destino[d + 3] = a;
    }
}

// Os aprovados e os experimentais, cada grupo com a sua pasta e o seu índice
const daqui = (nome, pasta) => efeitos[nome] && !!efeitos[nome].jogo === (pasta === JOGO), indices = {};
for (const pasta of [JOGO, LABORATORIO]) {
  mkdirSync(pasta, { recursive: true });
  copyFileSync(join(AQUI, "LICENCA-PIXELFX.txt"), join(pasta, "LICENCA-PIXELFX.txt")); // a licença anda com as imagens
  const indice = join(pasta, "efeitos.json");
  indices[pasta] = existsSync(indice) ? JSON.parse(readFileSync(indice, "utf8")) : {};
  for (const nome of Object.keys(indices[pasta])) if (!daqui(nome, pasta)) delete indices[pasta][nome];
}
for (const [nome, e] of Object.entries(efeitos)) {
  if (!serve(nome)) continue;
  const SAIDA = e.jogo ? JOGO : LABORATORIO, dados = indices[SAIDA];
  // direcional: de cima (-90°) para baixo (90°), de 22,5 em 22,5; a outra metade é o espelho
  const angulos = e.direcional ? Array.from({ length: 9 }, (_, i) => ((i - 4) * Math.PI) / 8) : [0];
  const linhas = angulos.map((a) => quadros(e, a)), loop = !!e.modulo.meta.loop, camadas = {};
  // o fim vazio não se grava
  if (!loop) while (linhas.every((qs) => CAMADAS.every((c) => !limites([qs[qs.length - 1]], c)))) linhas.forEach((qs) => qs.pop());
  const todos = linhas.flat(), n = linhas[0].length;
  let bytes = 0;
  for (const camada of CAMADAS) {
    // cada rumo com o seu recorte: deitado, um projétil é largo e baixo; na diagonal, um quadrado
    const arquivo = join(SAIDA, `${nome}_${camada}.png`), recortes = linhas.map((qs) => limites(qs, camada) ?? { x: M, y: M, w: 1, h: 1 });
    if (!limites(todos, camada)) { rmSync(arquivo, { force: true }); continue; }
    // em grade: uma tira só passaria do que uma textura pode ter
    const { w, h } = recortes[0], colunas = e.direcional ? n : Math.min(n, Math.max(1, Math.ceil(Math.sqrt((n * h) / w)))), L = e.direcional ? 1 : Math.ceil(n / colunas);
    let H = 0;
    const rumos = recortes.map((r) => { const topo = H; H += r.h * L; return { topo, x: r.x - M, y: r.y - M, w: r.w, h: r.h }; });
    const W = colunas * Math.max(...recortes.map((r) => r.w)), img = new Uint8ClampedArray(W * H * 4);
    linhas.forEach((qs, l) => qs.forEach((q, i) => pinta(img, W, (i % colunas) * recortes[l].w, rumos[l].topo + ((i / colunas) | 0) * recortes[l].h, q, camada, recortes[l])));
    if (W > 4096 || H > 4096) throw new Error(`${nome}: folha de ${W}x${H}`);
    writeFileSync(arquivo, encodePNG(W, H, img));
    camadas[camada] = { colunas, rumos };
    bytes += W * H * 4;
  }
  // quanto o efeito ilumina em cada quadro, de 0 a 1: serve à luz que cai no cenário
  const soma = linhas[0].map((q) => q.luz.reduce((s, v) => s + Math.max(v & 255, (v >>> 8) & 255, (v >>> 16) & 255), 0)), teto = Math.max(1, ...soma);
  dados[nome] = {
    titulo: e.titulo, familia: e.familia, origem: e.origem, quadros: n, fps: e.fps, loop, direcional: !!e.direcional,
    aceso: e.aceso !== false, cor: e.brilho, memoria: bytes, energia: soma.map((s) => +(s / teto).toFixed(2)), camadas,
  };
  console.log(`${nome.padEnd(20)} ${String(n).padStart(3)} quadros a ${e.fps}  ${(bytes / 1048576).toFixed(1)} MB de textura`);

  if (!amostras) continue;
  mkdirSync(AMOSTRAS, { recursive: true });
  const r = ["cor", "chao", "luz"].map((c) => limites(linhas[e.direcional ? 4 : 0], c)).filter(Boolean);
  const x0 = Math.max(0, Math.min(...r.map((q) => q.x)) - 2), y0 = Math.max(0, Math.min(...r.map((q) => q.y)) - 2);
  const w = Math.min(M * 2, Math.max(...r.map((q) => q.x + q.w)) + 2) - x0, h = Math.min(M * 2, Math.max(...r.map((q) => q.y + q.h)) + 2) - y0;
  // sobre a relva de dia e sobre a mata à noite: o que só funciona no preto não serve
  const fundos = [rgb(112, 128, 62), rgb(30, 34, 40)], mostra = [];
  for (const q of linhas[e.direcional ? 4 : 0]) {
    const img = new Uint8ClampedArray(w * 2 * h * 4);
    fundos.forEach((fundo, f) => {
      const chao = composite({ w: M * 2, h: M * 2, color: q.chao, light: new Uint32Array(M * M * 4) }, new Uint8ClampedArray(M * M * 16), fundo);
      const tudo = composite({ w: M * 2, h: M * 2, color: q.cor, light: q.luz }, new Uint8ClampedArray(M * M * 16), new Uint32Array(chao.buffer));
      for (let y = 0; y < h; y++) img.set(tudo.subarray(((y0 + y) * M * 2 + x0) * 4, ((y0 + y) * M * 2 + x0 + w) * 4), (y * w * 2 + f * w) * 4);
    });
    mostra.push(img);
  }
  const cols = Math.max(1, Math.min(n, Math.floor(1400 / (w * 2 + 4)))), rows = Math.ceil(n / cols), FW = cols * (w * 2 + 4), FH = rows * (h + 4), folha = new Uint8ClampedArray(FW * FH * 4).fill(255);
  mostra.forEach((img, i) => { for (let y = 0; y < h; y++) folha.set(img.subarray(y * w * 8, (y + 1) * w * 8), ((((i / cols) | 0) * (h + 4) + y) * FW + (i % cols) * (w * 2 + 4)) * 4); });
  writeFileSync(join(AMOSTRAS, `${nome}.png`), encodePNG(FW, FH, folha));
  const pausa = loop ? 0 : Math.round(e.fps * 0.4), vazio = mostra[mostra.length - 1];
  const filme = Buffer.concat([...(loop ? [...mostra, ...mostra] : mostra), ...Array(pausa).fill(vazio)].map((i) => Buffer.from(i.buffer)));
  const f = spawnSync("ffmpeg", ["-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgba", "-s", `${w * 2}x${h}`, "-r", String(e.fps), "-i", "-", "-vf", "scale=iw*3:ih*3:flags=neighbor,split[a][b];[a]palettegen[p];[b][p]paletteuse=dither=none", join(AMOSTRAS, `${nome}.gif`)], { input: filme });
  if (f.error) console.log("  (sem ffmpeg: só a folha de quadros)");
}
// na ordem do catálogo, tenha-se gerado tudo ou só um
for (const pasta of [JOGO, LABORATORIO])
  writeFileSync(join(pasta, "efeitos.json"), JSON.stringify(Object.fromEntries(Object.keys(efeitos).filter((n) => indices[pasta][n]).map((n) => [n, indices[pasta][n]])), null, 1) + "\n");
