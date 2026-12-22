# Verificacao completa do projeto: build, Motor.Tests e AutoTests do Godot.
# Uso: .\verificar.ps1 [-Godot caminho\do\Godot_mono.exe]   (ou variavel GODOT_PATH)
# Sai com codigo 0 somente se tudo passar.
param([string]$Godot = $env:GODOT_PATH)

$ErrorActionPreference = 'Stop'
$raiz = $PSScriptRoot
$jogo = Join-Path $raiz 'AventuraRPG.Godot'

function Stop-Falha([string]$mensagem) {
    Write-Host "FALHOU: $mensagem" -ForegroundColor Red
    exit 1
}

# Executa o Godot headless com limite de tempo e devolve a saida.
# (Start-Process -Wait espera tambem o executavel sem console.)
function Invoke-Godot([string]$argumentos, [int]$limiteSegundos) {
    $saida = [IO.Path]::GetTempFileName()
    $erros = [IO.Path]::GetTempFileName()
    try {
        $p = Start-Process $Godot "--headless --path `"$jogo`" $argumentos" -PassThru -NoNewWindow `
            -RedirectStandardOutput $saida -RedirectStandardError $erros
        $null = $p.Handle   # mantem o ExitCode disponivel no PowerShell 5.1
        if (-not $p.WaitForExit($limiteSegundos * 1000)) {
            $p.Kill()
            Stop-Falha "Godot nao terminou em $limiteSegundos s ($argumentos)"
        }
        $p.WaitForExit()
        $texto = @(Get-Content $saida, $erros -Encoding UTF8)
        return @{ Codigo = $p.ExitCode; Texto = $texto }
    }
    finally { Remove-Item $saida, $erros -ErrorAction SilentlyContinue }
}

if (-not $Godot -or -not (Test-Path $Godot)) {
    Stop-Falha 'Godot 4.7 Mono nao encontrado: use -Godot ou a variavel GODOT_PATH'
}

# O servidor do Godot MCP e so de desenvolvimento (ver PROJECT_CONTEXT.md)
if (Select-String -Path (Join-Path $jogo 'project.godot') -Pattern 'McpInteractionServer' -Quiet) {
    Stop-Falha 'autoload do MCP presente no project.godot (pare o jogo pelo MCP ou remova a linha)'
}

Write-Host '== Build (Motor, Motor.Tests, Godot)'
dotnet build (Join-Path $raiz 'Aventura RPG.sln') --nologo -v quiet -warnaserror
if ($LASTEXITCODE -ne 0) { Stop-Falha 'build' }

Write-Host '== Motor.Tests'
$testes = dotnet run --no-build --project (Join-Path $raiz 'Motor.Tests')
$codigo = $LASTEXITCODE
$testes | Select-String 'FALHA' -CaseSensitive | Select-Object -Unique | ForEach-Object { Write-Host $_ }
Write-Host $testes[-1]
if ($codigo -ne 0) { Stop-Falha 'Motor.Tests' }

Write-Host '== Importacao dos recursos do Godot'
$r = Invoke-Godot '--import' 300
if ($r.Codigo -ne 0) { $r.Texto | Write-Host; Stop-Falha 'importacao' }

Write-Host '== AutoTests do Godot'
$r = Invoke-Godot '--fixed-fps 60' 180
$r.Texto | Select-String 'FALHA |CHECK|ERROR' -CaseSensitive | Select-Object -Unique | ForEach-Object { Write-Host $_ }
if ($r.Codigo -ne 0 -or -not ($r.Texto -match 'TODOS OS CHECKS OK')) { Stop-Falha 'AutoTests' }
# (um teste entrega de proposito um arquivo de preferencias ilegivel)
if ($r.Texto -match '^(SCRIPT )?ERROR' -notmatch 'ConfigFile parse error at .*aventura_autoteste_') { Stop-Falha 'erros do Godot durante os AutoTests' }

Write-Host 'TUDO OK' -ForegroundColor Green
