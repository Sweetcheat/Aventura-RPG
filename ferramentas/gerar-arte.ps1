# Gera os PNGs da arte original do jogo a partir dos arquivos de texto em
# ferramentas/arte/*.txt (pixel art escrita como texto, versionável).
# Uso: .\ferramentas\gerar-arte.ps1 [nome ou padrão]    (grava em AventuraRPG.Godot/assets/arte/)
#
# Formato do .txt:
#   - linhas "<letra> <rrggbb>" definem a paleta ('.' é sempre transparente);
#   - "---" começa um quadro; as linhas seguintes são os pixels;
#   - vários quadros ficam lado a lado no PNG, na ordem do arquivo;
#   - linhas começando com '#' são comentários.
param([string]$Nome = '*')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$raiz = Split-Path $PSScriptRoot -Parent
$destino = Join-Path $raiz 'AventuraRPG.Godot/assets/arte'
New-Item -ItemType Directory -Force $destino | Out-Null

foreach ($arquivo in Get-ChildItem (Join-Path $PSScriptRoot "arte/$Nome.txt")) {
    # Dicionário (e não @{}): as letras da paleta diferenciam maiúsculas de minúsculas
    $paleta = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
    $paleta['.'] = [System.Drawing.Color]::Transparent
    $quadros = @()
    $atual = $null
    foreach ($linha in Get-Content $arquivo -Encoding UTF8) {
        if ($linha -match '^#' -or ($linha.Trim() -eq '' -and $null -eq $atual)) { continue }
        if ($linha -eq '---') { $atual = New-Object System.Collections.ArrayList; $quadros += , $atual; continue }
        if ($null -eq $atual) {
            $letra, $hex = $linha -split '\s+'
            $paleta[$letra] = [System.Drawing.ColorTranslator]::FromHtml("#$hex")
            continue
        }
        if ($linha.Trim() -ne '') { [void]$atual.Add($linha) }
    }

    $altura = $quadros[0].Count
    $largura = $quadros[0][0].Length
    foreach ($quadro in $quadros) {
        if ($quadro.Count -ne $altura -or ($quadro | Where-Object { $_.Length -ne $largura })) {
            throw "$($arquivo.Name): todos os quadros precisam ter ${largura}x$altura"
        }
    }

    $png = New-Object System.Drawing.Bitmap ($largura * $quadros.Count), $altura
    for ($q = 0; $q -lt $quadros.Count; $q++) {
        for ($y = 0; $y -lt $altura; $y++) {
            for ($x = 0; $x -lt $largura; $x++) {
                $letra = [string]$quadros[$q][$y][$x]
                if (-not $paleta.ContainsKey($letra)) { throw "$($arquivo.Name): cor '$letra' fora da paleta" }
                $png.SetPixel($q * $largura + $x, $y, $paleta[$letra])
            }
        }
    }
    $saida = Join-Path $destino ($arquivo.BaseName + '.png')
    $png.Save($saida, [System.Drawing.Imaging.ImageFormat]::Png)
    $png.Dispose()
    Write-Host "$($arquivo.Name) -> assets/arte/$($arquivo.BaseName).png ($($quadros.Count) x ${largura}x$altura)"
}
