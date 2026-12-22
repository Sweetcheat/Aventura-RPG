# Gera a fonte do jogo (TrueType) a partir de ferramentas/fonte/aventura.txt,
# um alfabeto pixel escrito como texto (o formato está no próprio arquivo).
# Cada pixel vale 64 unidades num em de 1024: em 16 px (ou 32, 48...) os traços
# caem exatamente nos pixels da tela.
# Uso: .\ferramentas\gerar-fonte.ps1    (grava AventuraRPG.Godot/assets/fonte/Aventura.ttf)
$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot -Parent
$destino = Join-Path $raiz 'AventuraRPG.Godot/assets/fonte/Aventura.ttf'
$px = 64

# ---- Leitura: cada glifo vira uma lista de pixels (coluna, linha); linha 0 =
# topo das maiúsculas, 10 = primeira abaixo da linha de base
$glifos = [System.Collections.Generic.SortedDictionary[int, object]]::new()
$marcas = @{}
$atual = $null; $marca = $null
function Add-Linha($alvo, [string]$texto) {
    for ($x = 0; $x -lt $texto.Length; $x++) { if ($texto[$x] -eq '#') { [void]$alvo.Pixels.Add(@($x, $alvo.Linha)) } }
    $alvo.Largura = [Math]::Max($alvo.Largura, $texto.Length)
    $alvo.Linha++
}
function New-Glifo([int]$linha) { @{ Pixels = [System.Collections.ArrayList]::new(); Linha = $linha; Largura = 0 } }
foreach ($l in [IO.File]::ReadAllLines((Join-Path $PSScriptRoot 'fonte/aventura.txt'))) {
    if ($l -match '^= (.) (\d+)$') { $atual = New-Glifo ([int]$Matches[2]); $glifos[[int][char]$Matches[1]] = $atual; continue }
    if ($l -match '^~ (\w+)$') { $atual = New-Glifo 0; $marcas[$Matches[1]] = $atual; continue }
    if ($l -match '^\+ (.) (.) (\w+)$') {
        $base = $glifos[[int][char]$Matches[2]]; $m = $marcas[$Matches[3]]
        $novo = New-Glifo 0
        $novo.Largura = [Math]::Max($base.Largura, $m.Largura)
        $recuo = [Math]::Floor(($novo.Largura - $base.Largura) / 2)
        foreach ($p in $base.Pixels) { [void]$novo.Pixels.Add(@(($p[0] + $recuo), $p[1])) }
        $topo = ($base.Pixels | ForEach-Object { $_[1] } | Measure-Object -Minimum).Minimum
        $dy = if ($Matches[3] -eq 'cedilha') { 10 } else { $topo - 3 }
        $dx = [Math]::Floor(($novo.Largura - $m.Largura) / 2)
        foreach ($p in $m.Pixels) { [void]$novo.Pixels.Add(@(($p[0] + $dx), ($p[1] + $dy))) }
        $glifos[[int][char]$Matches[1]] = $novo
        continue
    }
    if ($l -match '^[.#]+$' -and $null -ne $atual) { Add-Linha $atual $l }
}
$glifos[32] = @{ Pixels = @(); Largura = 3 }    # espaço
$glifos[160] = $glifos[32]
$vazio = New-Glifo 0                             # .notdef: um retângulo
foreach ($t in '#####', '#...#', '#...#', '#...#', '#...#', '#...#', '#...#', '#...#', '#...#', '#####') { Add-Linha $vazio $t }

# ---- Escrita big-endian
function Write-U16($s, [int]$v) { $s.WriteByte(($v -shr 8) -band 255); $s.WriteByte($v -band 255) }
function Write-U32($s, [long]$v) { Write-U16 $s (($v -shr 16) -band 65535); Write-U16 $s ($v -band 65535) }

# Contornos de um glifo: retângulos que cobrem os pixels (trechos iguais em
# linhas seguidas viram um só), no sentido horário do TrueType
function Get-Contorno($glifo) {
    $s = [IO.MemoryStream]::new()
    if ($glifo.Pixels.Count -eq 0) { return , $s.ToArray() }
    $trechos = [ordered]@{}; $prontos = @()
    $linhas = $glifo.Pixels | Group-Object { $_[1] } | Sort-Object { [int]$_.Name }
    foreach ($g in $linhas) {
        $y = [int]$g.Name; $novos = [ordered]@{}
        $xs = @($g.Group | ForEach-Object { $_[0] } | Sort-Object -Unique)
        $i = 0
        while ($i -lt $xs.Count) {
            $j = $i
            while ($j + 1 -lt $xs.Count -and $xs[$j + 1] -eq $xs[$j] + 1) { $j++ }
            $chave = "$($xs[$i]):$($xs[$j] + 1)"
            if ($trechos.Contains($chave) -and $trechos[$chave][3] -eq $y) { $r = $trechos[$chave]; $r[3] = $y + 1 }
            else { $r = @($xs[$i], $y, ($xs[$j] + 1), ($y + 1)); $prontos += , $r }
            $novos[$chave] = $r
            $i = $j + 1
        }
        $trechos = $novos
    }
    # pixels -> unidades (a linha de base fica entre as linhas 9 e 10)
    $caixas = @($prontos | ForEach-Object { , @(($_[0] * $px), ((10 - $_[3]) * $px), ($_[2] * $px), ((10 - $_[1]) * $px)) })
    Write-U16 $s $caixas.Count
    foreach ($k in 0, 1) { Write-U16 $s (($caixas | ForEach-Object { $_[$k] } | Measure-Object -Minimum).Minimum) }
    foreach ($k in 2, 3) { Write-U16 $s (($caixas | ForEach-Object { $_[$k] } | Measure-Object -Maximum).Maximum) }
    for ($c = 0; $c -lt $caixas.Count; $c++) { Write-U16 $s (4 * $c + 3) }
    Write-U16 $s 0
    for ($c = 0; $c -lt 4 * $caixas.Count; $c++) { $s.WriteByte(1) }
    $pontos = foreach ($b in $caixas) { , @($b[0], $b[1]); , @($b[0], $b[3]); , @($b[2], $b[3]); , @($b[2], $b[1]) }
    foreach ($eixo in 0, 1) { $antes = 0; foreach ($p in $pontos) { Write-U16 $s ($p[$eixo] - $antes); $antes = $p[$eixo] } }
    while ($s.Length % 4) { $s.WriteByte(0) }
    return , $s.ToArray()
}

$codigos = @($glifos.Keys)
$todos = @($vazio) + @($codigos | ForEach-Object { $glifos[$_] })
$total = $todos.Count
$glyf = [IO.MemoryStream]::new(); $loca = [IO.MemoryStream]::new(); $hmtx = [IO.MemoryStream]::new()
$maxRet = 1
foreach ($g in $todos) {
    Write-U32 $loca $glyf.Length
    $dados = Get-Contorno $g
    if ($dados.Length) { $glyf.Write($dados, 0, $dados.Length); $maxRet = [Math]::Max($maxRet, $dados[0] * 256 + $dados[1]) }
    Write-U16 $hmtx (($g.Largura + 1) * $px)   # 1 px de espaço entre as letras
    $esquerda = if ($g.Pixels.Count) { ($g.Pixels | ForEach-Object { $_[0] } | Measure-Object -Minimum).Minimum * $px } else { 0 }
    Write-U16 $hmtx $esquerda
}
Write-U32 $loca $glyf.Length

# cmap formato 4: um segmento por caractere
$cmap = [IO.MemoryStream]::new(); $n = $codigos.Count + 1
$pot = [Math]::Floor([Math]::Log($n, 2)); $faixa = 2 * [Math]::Pow(2, $pot)
foreach ($v in 0, 1, 3, 1) { Write-U16 $cmap $v }
Write-U32 $cmap 12
foreach ($v in 4, (16 + 8 * $n), 0, (2 * $n), $faixa, $pot, (2 * $n - $faixa)) { Write-U16 $cmap $v }
foreach ($c in $codigos) { Write-U16 $cmap $c }; Write-U16 $cmap 65535; Write-U16 $cmap 0
foreach ($c in $codigos) { Write-U16 $cmap $c }; Write-U16 $cmap 65535
for ($i = 0; $i -lt $codigos.Count; $i++) { Write-U16 $cmap ($i + 1 - $codigos[$i]) }; Write-U16 $cmap 1
for ($i = 0; $i -lt $n; $i++) { Write-U16 $cmap 0 }

$head = [IO.MemoryStream]::new()
foreach ($v in 65536, 65536, 0, 0x5F0F3CF5) { Write-U32 $head $v }
Write-U16 $head 11; Write-U16 $head 1024
foreach ($v in 0, 3800000000, 0, 3800000000) { Write-U32 $head $v }   # datas fixas: mesma saída a cada geração
foreach ($v in 0, (-3 * $px), (10 * $px), (13 * $px), 0, 8, 2, 1, 0) { Write-U16 $head $v }

$hhea = [IO.MemoryStream]::new(); Write-U32 $hhea 65536
foreach ($v in (13 * $px), (-3 * $px), 0, (11 * $px), 0, 0, (10 * $px), 1, 0, 0, 0, 0, 0, 0, 0, $total) { Write-U16 $hhea $v }
$maxp = [IO.MemoryStream]::new(); Write-U32 $maxp 65536
foreach ($v in $total, (4 * $maxRet), $maxRet, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0) { Write-U16 $maxp $v }
$post = [IO.MemoryStream]::new(); Write-U32 $post 196608
for ($i = 0; $i -lt 7; $i++) { Write-U32 $post 0 }

$os2 = [IO.MemoryStream]::new()
foreach ($v in 4, (6 * $px), 400, 5, 0, 512, 512, 0, 0, 512, 512, 0, 0, $px, (6 * $px), 0) { Write-U16 $os2 $v }
for ($i = 0; $i -lt 10; $i++) { $os2.WriteByte(0) }
foreach ($v in 1, 0, 0, 0) { Write-U32 $os2 $v }
foreach ($b in [Text.Encoding]::ASCII.GetBytes('AVEN')) { $os2.WriteByte($b) }
foreach ($v in 64, $codigos[0], $codigos[-1], (13 * $px), (-3 * $px), 0, (13 * $px), (3 * $px)) { Write-U16 $os2 $v }
Write-U32 $os2 1; Write-U32 $os2 0
foreach ($v in (7 * $px), (10 * $px), 0, 32, 0) { Write-U16 $os2 $v }

$textos = [ordered]@{ 0 = 'Fonte original do projeto Aventura RPG'; 1 = 'Aventura'; 2 = 'Regular'; 3 = 'Aventura RPG 1.0'; 4 = 'Aventura'; 5 = 'Version 1.0'; 6 = 'Aventura-Regular' }
$name = [IO.MemoryStream]::new(); $letras = [IO.MemoryStream]::new()
foreach ($v in 0, $textos.Count, (6 + 12 * $textos.Count)) { Write-U16 $name $v }
foreach ($id in $textos.Keys) {
    $b = [Text.Encoding]::BigEndianUnicode.GetBytes($textos[[object]$id])
    foreach ($v in 3, 1, 1033, $id, $b.Length, $letras.Length) { Write-U16 $name $v }
    $letras.Write($b, 0, $b.Length)
}
$b = $letras.ToArray(); $name.Write($b, 0, $b.Length)

# ---- Arquivo: diretório de tabelas (ordem alfabética) e somas de verificação
function Get-Soma([byte[]]$d) {
    [long]$soma = 0
    for ($i = 0; $i -lt $d.Length; $i += 4) {
        [long]$v = 0
        for ($k = 0; $k -lt 4; $k++) { $v = $v * 256 + $(if ($i + $k -lt $d.Length) { $d[$i + $k] } else { 0 }) }
        $soma = ($soma + $v) -band 4294967295L
    }
    return $soma
}
$tabelas = [ordered]@{ 'OS/2' = $os2; cmap = $cmap; glyf = $glyf; head = $head; hhea = $hhea; hmtx = $hmtx; loca = $loca; maxp = $maxp; name = $name; post = $post }
$ttf = [IO.MemoryStream]::new(); $corpo = [IO.MemoryStream]::new()
Write-U32 $ttf 65536
foreach ($v in 10, 128, 3, 32) { Write-U16 $ttf $v }
$posHead = 0
foreach ($t in $tabelas.Keys) {
    $d = $tabelas[$t].ToArray()
    $inicio = 12 + 16 * 10 + $corpo.Length
    if ($t -eq 'head') { $posHead = $inicio }
    foreach ($c in [Text.Encoding]::ASCII.GetBytes($t)) { $ttf.WriteByte($c) }
    Write-U32 $ttf (Get-Soma $d); Write-U32 $ttf $inicio; Write-U32 $ttf $d.Length
    $corpo.Write($d, 0, $d.Length)
    while ($corpo.Length % 4) { $corpo.WriteByte(0) }
}
$d = $corpo.ToArray(); $ttf.Write($d, 0, $d.Length)
$ajuste = (0xB1B0AFBAL - (Get-Soma $ttf.ToArray())) -band 4294967295L
$ttf.Position = $posHead + 8
Write-U32 $ttf $ajuste
New-Item -ItemType Directory -Force (Split-Path $destino) | Out-Null
[IO.File]::WriteAllBytes($destino, $ttf.ToArray())
Write-Host "aventura.txt -> assets/fonte/Aventura.ttf ($($codigos.Count) caracteres, $($ttf.Length) bytes)"
