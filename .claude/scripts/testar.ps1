# Testes do rpg-tester: roda em uma copia temporaria do projeto, com os dados
# de usuario do Godot isolados. Nunca altera o repositorio nem o save real.
#   testar.ps1                     verificar.ps1 completo
#   testar.ps1 -SemPacks           idem, sem os packs de arte (como um clone novo)
#   testar.ps1 -Cenario x.gd       roda o jogo com janela e o cenario dado; as
#                                  imagens vao para OS.get_environment("AVENTURA_SAIDA")
param([switch]$SemPacks, [string]$Cenario)

$ErrorActionPreference = 'Stop'
$raiz = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$base = Join-Path ([IO.Path]::GetTempPath()) 'aventura-testes'
$sessao = Join-Path $base (Get-Date -Format 'yyyyMMdd-HHmmss-fff')
$copia = Join-Path $sessao 'projeto'
$saida = Join-Path $sessao 'saida'
$null = New-Item -ItemType Directory -Force $copia, $saida, (Join-Path $sessao 'appdata')

if (-not $env:GODOT_PATH -or -not (Test-Path $env:GODOT_PATH)) {
    Write-Host 'FALHOU: defina GODOT_PATH'; exit 1
}
if ($Cenario -and -not (Test-Path $Cenario)) {
    Write-Host "FALHOU: cenario inexistente: $Cenario"; exit 1
}

# .godot: cache de importacao e build; a copia reimporta do zero, como um clone
$excluir = @('.git', '.vs', '.claude', '.godot', 'Backup', 'bin', 'obj')
if ($SemPacks) { $excluir += 'packs' }
robocopy $raiz $copia /E /XD $excluir /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { Write-Host 'FALHOU: copia do projeto'; exit 1 }

$env:APPDATA = Join-Path $sessao 'appdata'
$codigo = 1
try {
    if (-not $Cenario) {
        powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $copia 'verificar.ps1')
        $codigo = $LASTEXITCODE
    }
    else {
        $jogo = Join-Path $copia 'AventuraRPG.Godot'
        Copy-Item $Cenario (Join-Path $jogo 'cenario_teste.gd')
        $config = Join-Path $jogo 'project.godot'
        $texto = [IO.File]::ReadAllText($config)
        $texto = $texto.Replace('[display]', "[autoload]`n`nCenarioTeste=`"*res://cenario_teste.gd`"`n`n[display]")
        [IO.File]::WriteAllText($config, $texto)   # UTF-8 sem BOM
        dotnet build (Join-Path $jogo 'AventuraRPG.Godot.csproj') --nologo -v quiet
        if ($LASTEXITCODE -ne 0) { Write-Host 'FALHOU: build'; exit 1 }

        $env:AVENTURA_SAIDA = $saida
        $log = Join-Path $saida 'log.txt'
        $erros = Join-Path $saida 'erros.txt'
        foreach ($argumentos in "--headless --path `"$jogo`" --import", "--path `"$jogo`"") {
            $p = Start-Process $env:GODOT_PATH $argumentos -PassThru -NoNewWindow `
                -RedirectStandardOutput $log -RedirectStandardError $erros
            $null = $p.Handle
            if (-not $p.WaitForExit(180000)) { $p.Kill(); Write-Host 'FALHOU: tempo esgotado (o cenario chama get_tree().quit()?)'; exit 1 }
            $p.WaitForExit()
            $codigo = $p.ExitCode
            if ($codigo -ne 0) { break }   # importacao falhou: nao roda o jogo
        }
        Get-Content $log, $erros -Encoding UTF8
        Write-Host "Imagens e log: $saida"
    }
}
finally { Remove-Item $copia -Recurse -Force -ErrorAction SilentlyContinue }
Write-Host "codigo de saida: $codigo"
exit $codigo
