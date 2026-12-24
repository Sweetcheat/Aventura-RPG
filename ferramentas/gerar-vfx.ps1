# Gera as folhas dos efeitos visuais experimentais a partir de ferramentas/vfx/efeitos/*.js.
# Uso: .\ferramentas\gerar-vfx.ps1 [nome ou padrao] [-Amostras]
#   -Amostras: tambem folhas de quadros e GIFs em ferramentas/vfx/amostras (os GIFs pedem o ffmpeg)
# Precisa de Node 18 ou mais novo e do Git; sem npm e sem instalar nada. O PixelFX vem do repositorio
# oficial, na revisao fixada abaixo, para uma pasta ignorada pelo Git. O jogo nunca o usa: so os PNG.
param([string]$Nome = '*', [switch]$Amostras)
$ErrorActionPreference = 'Stop'
$revisao = '5294518ce7c72e48b6100a744596e0acf57f2826' # 0.3.1; ao mudar, rever LICENSE e NOTICE.md

$pasta = Join-Path $PSScriptRoot 'vfx\pixelfx'
if (-not (Test-Path (Join-Path $pasta '.git'))) {
    git clone --quiet --no-checkout https://github.com/patch-gg/pixelfx $pasta
    if ($LASTEXITCODE -ne 0) { throw 'nao foi possivel obter o PixelFX' }
    git -C $pasta checkout --quiet --detach $revisao
}
if ((git -C $pasta rev-parse HEAD) -ne $revisao) { throw "o PixelFX em $pasta nao esta na revisao $revisao" }
if (git -C $pasta status --porcelain) { throw "o PixelFX em $pasta foi alterado: os nossos efeitos ficam em vfx\efeitos" }

$argumentos = @((Join-Path $PSScriptRoot 'vfx\gerar.mjs'), $Nome)
if ($Amostras) { $argumentos += '--amostras' }
node @argumentos
if ($LASTEXITCODE -ne 0) { throw 'a geracao falhou' }
