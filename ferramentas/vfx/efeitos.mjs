// O catálogo: o que cada folha é, de onde veio e com que números sai. Ver ASSETS.md, "Os efeitos visuais experimentais".
//   origem: "pixelfx", o efeito da biblioteca com outras cores e medidas; "adaptado", nosso, com receitas dela;
//   direcional: nove rumos, e o espelho dá os outros; brilho: a cor da luz que cai no cenário;
//   jogo: true, aprovado: vai para AventuraRPG.Godot/assets/efeitos, e na exportação; os outros, só para o laboratório;
//   aceso: false, recebe a luz do lugar (poeira e pedra não brilham no escuro).
import * as bola from "./pixelfx/src/fx/fire/fireball.js";
import * as lanca from "./pixelfx/src/fx/ice/ice-lance.js";
import * as explosao from "./efeitos/fogo_explosao.js";
import * as nova from "./efeitos/gelo_nova.js";
import * as raio from "./efeitos/raio_queda.js";
import * as orbe from "./efeitos/arcano_orbe.js";
import * as estilhaco from "./efeitos/arcano_impacto.js";
import * as circulo from "./efeitos/arcano_circulo.js";
import * as dardo from "./efeitos/arcano_dardo.js";
import * as pulso from "./efeitos/arcano_pulso.js";
import * as barreira from "./efeitos/arcano_barreira.js";
import * as conjura from "./efeitos/arcano_conjura.js";
import * as corte from "./efeitos/corte.js";
import * as martelo from "./efeitos/martelo.js";
import * as bloqueio from "./efeitos/bloqueio.js";
import * as flecha from "./efeitos/flecha.js";
import * as achado from "./efeitos/achado_raro.js";
import * as cura from "./efeitos/cura.js";

const FOGO = ["#2b1e24", "#5e2320", "#a63a1f", "#dd6420", "#f07f2c", "#f59a37", "#ffce6a", "#ffe29a", "#fff0c4"];
const GELO = ["#232a4a", "#35568a", "#4f8cc0", "#6aaed6", "#8fd0e8", "#b2e2f0", "#dcf4f8", "#fbffff"];
export const efeitos = {
  fogo_projetil: { titulo: "Projétil de fogo", familia: "Fogo", origem: "pixelfx", modulo: bola, opcoes: { palette: FOGO, radius: 4 }, fps: 15, direcional: true, cauda: 52, brilho: "ff9a45" },
  fogo_explosao: { titulo: "Explosão de fogo", familia: "Fogo", origem: "adaptado", modulo: explosao, fps: 24, brilho: "ff9a45" },
  gelo_lanca: { titulo: "Lança de gelo", familia: "Gelo", origem: "pixelfx", modulo: lanca, opcoes: { palette: GELO, length: 26 }, fps: 15, direcional: true, cauda: 74, brilho: "8fd0e8" },
  gelo_nova: { titulo: "Explosão de gelo", familia: "Gelo", origem: "adaptado", modulo: nova, fps: 20, brilho: "8fd0e8" },
  gelo_impacto: { titulo: "Impacto de gelo", familia: "Gelo", origem: "adaptado", modulo: nova, opcoes: { raio: 20 }, fps: 20, brilho: "8fd0e8" },
  raio_queda: { titulo: "Relâmpago", familia: "Eletricidade", origem: "adaptado", modulo: raio, fps: 30, brilho: "a9b8ff" },
  arcano_orbe: { titulo: "Orbe arcano", familia: "Arcano", origem: "adaptado", modulo: orbe, fps: 20, direcional: true, brilho: "7fe0b8" },
  arcano_dardo: { jogo: true, titulo: "Dardo do cajado", familia: "Arcano", origem: "adaptado", modulo: dardo, fps: 20, direcional: true, brilho: "a67cff" },
  arcano_estalo: { jogo: true, titulo: "Impacto do dardo", familia: "Arcano", origem: "adaptado", modulo: estilhaco, opcoes: { cores: "arcano", tamanho: 0.45, selo: false }, dura: 0.4, fps: 24, brilho: "a67cff" },
  arcano_orbe_violeta: { jogo: true, titulo: "Orbe arcano, violeta", familia: "Arcano", origem: "adaptado", modulo: orbe, opcoes: { cores: "arcano", raio: 10 }, fps: 20, direcional: true, brilho: "a67cff" },
  arcano_impacto: { titulo: "Impacto arcano", familia: "Arcano", origem: "adaptado", modulo: estilhaco, fps: 24, brilho: "7fe0b8" },
  arcano_impacto_violeta: { jogo: true, titulo: "Impacto arcano, violeta", familia: "Arcano", origem: "adaptado", modulo: estilhaco, opcoes: { cores: "arcano", tamanho: 1.15, selo: false }, fps: 24, brilho: "a67cff" },
  arcano_conjura: { jogo: true, titulo: "Preparo de um feitiço", familia: "Arcano", origem: "adaptado", modulo: conjura, fps: 20, brilho: "a67cff" },
  arcano_pulso: { jogo: true, titulo: "Pulso arcano", familia: "Arcano", origem: "adaptado", modulo: pulso, fps: 24, brilho: "a67cff" },
  arcano_barreira: { jogo: true, titulo: "Barreira arcana", familia: "Arcano", origem: "adaptado", modulo: barreira, fps: 15, brilho: "a67cff" },
  arcano_circulo: { titulo: "Círculo de conjuração", familia: "Arcano", origem: "adaptado", modulo: circulo, fps: 15, brilho: "7fe0b8" },
  corte: { jogo: true, titulo: "Impacto de espada", familia: "Combate físico", origem: "adaptado", modulo: corte, fps: 30, direcional: true, brilho: "f8e6b4" },
  corte_critico: { jogo: true, titulo: "Impacto crítico", familia: "Combate físico", origem: "adaptado", modulo: corte, opcoes: { forte: true }, dura: 0.44, fps: 30, direcional: true, brilho: "f8e6b4" },
  martelo: { jogo: true, titulo: "Impacto de martelo", familia: "Combate físico", origem: "adaptado", modulo: martelo, fps: 24, aceso: false, brilho: "eecb7a" },
  martelo_area: { jogo: true, titulo: "Martelo, em área", familia: "Combate físico", origem: "adaptado", modulo: martelo, opcoes: { raio: 80 }, fps: 24, aceso: false, brilho: "eecb7a" },
  martelo_area_maior: { jogo: true, titulo: "Martelo, em área maior", familia: "Combate físico", origem: "adaptado", modulo: martelo, opcoes: { raio: 108 }, fps: 24, aceso: false, brilho: "eecb7a" },
  bloqueio: { jogo: true, titulo: "Bloqueio de escudo", familia: "Combate físico", origem: "adaptado", modulo: bloqueio, fps: 30, direcional: true, brilho: "a9cdf0" },
  flecha: { titulo: "Impacto de flecha", familia: "Combate físico", origem: "adaptado", modulo: flecha, fps: 30, direcional: true, brilho: "f8e6b4" },
  cura: { jogo: true, titulo: "Recuperação de vida", familia: "Recuperação", origem: "adaptado", modulo: cura, fps: 24, brilho: "a8f08a" },
  achado_raro: { titulo: "Item raro", familia: "Recuperação", origem: "adaptado", modulo: achado, fps: 15, brilho: "eecb7a" },
};
