// Hook PreToolUse: lista do que cada perfil pode executar. Tudo que não está
// na lista é recusado (código 2). Uso: node restringe.js <principal|reviewer|tester>
const path = require('path');
const os = require('os');

const perfil = process.argv[2];
const equipe = ['rpg-explorer', 'rpg-tester', 'rpg-reviewer'];
const pastaTestes = path.join(os.tmpdir(), 'aventura-testes') + path.sep;

const semOperadores = c => !/[;&|<>`$(){}\r\n]/.test(c);

// Git só de consulta, sem opções que gravam arquivos ou executam programas
const gitConsulta = c =>
  semOperadores(c) &&
  /^git (diff|log|show|status|blame|ls-files)( |$)/.test(c) &&
  !/\s(--output|--ext-diff|--textconv)/.test(c);

// Testes só pelo script que trabalha em uma cópia temporária do projeto
const testes = c =>
  semOperadores(c) &&
  /^powershell -NoProfile -ExecutionPolicy Bypass -File \.claude\/scripts\/testar\.ps1( -SemPacks| -Cenario "?[\w:.\/\\~ -]+\.gd"?)*$/.test(c);

function motivoDaRecusa({ tool_name: ferramenta, tool_input: dados = {} }) {
  if (ferramenta === 'Agent')
    return perfil === 'principal' && equipe.includes(dados.subagent_type)
      ? null : `use apenas ${equipe.join(', ')}`;

  if (ferramenta === 'Bash') {
    const comando = (dados.command || '').trim();
    if (gitConsulta(comando)) return null;
    if (perfil === 'tester' && testes(comando)) return null;
    return perfil === 'tester'
      ? 'permitido: git de consulta e .claude/scripts/testar.ps1, sem encadear comandos'
      : 'permitido: git diff, log, show, status, blame e ls-files, sem encadear comandos';
  }

  if (ferramenta === 'Write' && perfil === 'tester') {
    const destino = path.resolve(dados.file_path || '');
    return destino.toLowerCase().startsWith(pastaTestes.toLowerCase())
      ? null : `cenários só podem ser gravados em ${pastaTestes}`;
  }

  return 'ferramenta fora do perfil';
}

let entrada = '';
process.stdin.on('data', d => (entrada += d));
process.stdin.on('end', () => {
  let motivo;
  try { motivo = motivoDaRecusa(JSON.parse(entrada)); }
  catch (e) { motivo = `entrada inválida (${e.message})`; }
  if (!motivo) process.exit(0);
  console.error(`Recusado: ${motivo}.`);
  process.exit(2);
});
