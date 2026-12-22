# Exporta o jogo para Windows. Uso: .\exportar.ps1 [-Destino pasta] [-Godot caminho] [-SoPacote]
# Trabalha numa copia temporaria so com os arquivos versionados pelo Git: os
# packs de terceiros e o servidor MCP nem chegam a exportacao. O resultado e
# local (a pasta 'exportado' e ignorada pelo Git); nada e publicado.
# -SoPacote: gera so o pacote de dados (.pck), que dispensa os templates.
param([string]$Destino, [string]$Godot = $env:GODOT_PATH, [switch]$SoPacote)

$ErrorActionPreference = 'Stop'
$raiz = $PSScriptRoot
if (-not $Destino) { $Destino = Join-Path $raiz 'exportado' }
$Destino = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Destino)

function Stop-Falha([string]$mensagem) {
    Write-Host "FALHOU: $mensagem" -ForegroundColor Red
    exit 1
}

if (-not $Godot -or -not (Test-Path $Godot)) { Stop-Falha 'Godot 4.7 Mono nao encontrado: use -Godot ou a variavel GODOT_PATH' }
if (-not $SoPacote) {
    # "4.7.2.stable.mono.official.abc123" -> pasta "4.7.2.stable.mono"
    $versao = (& $Godot.Replace('.exe', '_console.exe') --version | Select-Object -Last 1) -replace '\.official.*$', ''
    $modelo = Join-Path $env:APPDATA "Godot\export_templates\$versao\windows_release_x86_64.exe"
    if (-not (Test-Path $modelo)) {
        Stop-Falha "templates de exportacao ausentes ($modelo). No Godot: Editor > Gerenciar Modelos de Exportacao"
    }
}

$copia = Join-Path ([IO.Path]::GetTempPath()) "aventura-exportar-$PID"
$jogo = Join-Path $copia 'AventuraRPG.Godot'

function Invoke-Godot([string]$argumentos) {
    $saida = Join-Path $copia 'saida.log'; $erros = Join-Path $copia 'erros.log'
    $p = Start-Process $Godot "--headless --path `"$jogo`" $argumentos" -PassThru -NoNewWindow -RedirectStandardOutput $saida -RedirectStandardError $erros
    $null = $p.Handle
    if (-not $p.WaitForExit(300000)) { $p.Kill(); Stop-Falha "tempo esgotado ($argumentos)" }
    $p.WaitForExit()
    $texto = @(Get-Content $saida, $erros -Encoding UTF8)
    if ($p.ExitCode -ne 0 -or ($texto -match '^(SCRIPT )?ERROR')) { $texto | Write-Host; Stop-Falha "Godot ($argumentos)" }
    return $texto
}

try {
    foreach ($arquivo in (git -C $raiz -c core.quotepath=off ls-files -- Motor AventuraRPG.Godot)) {
        $alvo = Join-Path $copia $arquivo
        $null = New-Item -ItemType Directory -Force (Split-Path $alvo)
        Copy-Item -LiteralPath (Join-Path $raiz $arquivo) $alvo
    }
    if (Select-String -Path (Join-Path $jogo 'project.godot') -Pattern 'McpInteractionServer' -Quiet) { Stop-Falha 'autoload do MCP presente no project.godot' }

    # O exportador .NET do Godot exige uma solucao com o nome do projeto
    # (do SDK 10 em diante o formato padrao e .slnx; os anteriores nao tem --format)
    $solucao = Join-Path $jogo 'AventuraRPG.Godot.sln'
    dotnet new sln -n AventuraRPG.Godot -o $jogo --format sln | Out-Null
    if (-not (Test-Path $solucao)) { dotnet new sln -n AventuraRPG.Godot -o $jogo | Out-Null }
    if (-not (Test-Path $solucao)) { Stop-Falha 'criacao da solucao' }
    dotnet sln $solucao add (Join-Path $jogo 'AventuraRPG.Godot.csproj') | Out-Null
    if ($LASTEXITCODE -ne 0) { Stop-Falha 'criacao da solucao' }
    dotnet build (Join-Path $jogo 'AventuraRPG.Godot.csproj') --nologo -v quiet
    if ($LASTEXITCODE -ne 0) { Stop-Falha 'build' }

    $null = Invoke-Godot '--import'
    $null = New-Item -ItemType Directory -Force $Destino
    if ($SoPacote) { $texto = Invoke-Godot "--export-pack Windows `"$Destino\AventuraRPG.pck`"" }
    else { $texto = Invoke-Godot "--export-release Windows `"$Destino\AventuraRPG.exe`"" }
    if ($texto -match 'Storing File: res://(assets/packs|mcp_)|Armazenando Arquivo: res://(assets/packs|mcp_)') { Stop-Falha 'arquivo proibido no pacote' }

    # Licencas que acompanham o jogo (exigidas pelo Godot e pelo .NET)
    $avisos = Join-Path (Split-Path (Get-Command dotnet).Source) 'ThirdPartyNotices.txt'
    if (-not (Test-Path $avisos)) { Stop-Falha "avisos de licenca do .NET ausentes: $avisos" }
    Copy-Item (Join-Path $raiz 'LICENCAS.txt') $Destino
    Copy-Item $avisos (Join-Path $Destino 'LICENCAS-DOTNET.txt')
    Get-ChildItem $Destino | ForEach-Object { Write-Host ("{0,12:N0}  {1}" -f $_.Length, $_.Name) }
    Write-Host "Exportado em $Destino" -ForegroundColor Green
}
finally { Remove-Item $copia -Recurse -Force -ErrorAction SilentlyContinue }
