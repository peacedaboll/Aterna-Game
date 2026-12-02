# Generate Unity sprite import settings for the new Arama art only.
# Does not modify scenes, existing art, or existing GUIDs.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$artRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../Assets/Art/Arama'))
$templatePath = Join-Path $PSScriptRoot '../../Assets/Images/Arama_Platform.png.meta'
$template = [IO.File]::ReadAllText($templatePath).Replace("`r`n", "`n")
$specs = @(
    @{ Path='Backgrounds/Arama_Sky.png'; Cols=1; Names=@() },
    @{ Path='Backgrounds/Arama_Forest_Mid.png'; Cols=1; Names=@() },
    @{ Path='Backgrounds/Arama_Forest_Near.png'; Cols=1; Names=@() },
    @{ Path='Decor/Arama_Decor_Sheet.png'; Cols=3; Names=@('Arama_Tree','Arama_RuinedArch','Arama_BrokenFence','Arama_CrystalRocks','Arama_Roots','Arama_Pumpkins') },
    @{ Path='Effects/Arama_Effects_Sheet.png'; Cols=2; Names=@('Arama_Fog','Arama_LanternGlow','Arama_Leaf','Arama_MagicMote') },
    @{ Path='Terrain/Arama_Terrain_Sheet.png'; Cols=2; Names=@('Arama_PlatformCap','Arama_PlatformLeft','Arama_PlatformRight','Arama_RockFill') }
)
$report = @()
foreach ($spec in $specs) {
    $path = Join-Path $artRoot $spec.Path
    $bitmap = [Drawing.Bitmap]::new($path)
    $width = $bitmap.Width
    $height = $bitmap.Height
    $transparent = 0
    $partial = 0
    for ($y=0; $y -lt $height; $y+=8) {
        for ($x=0; $x -lt $width; $x+=8) {
            $alpha = $bitmap.GetPixel($x,$y).A
            if ($alpha -eq 0) { $transparent++ }
            elseif ($alpha -lt 255) { $partial++ }
        }
    }
    $bitmap.Dispose()
    if ($spec.Path -notlike '*Sky*' -and $transparent -eq 0) { throw "Missing transparent pixels: $path" }
    $metaPath = "$path.meta"
    $guid = [guid]::NewGuid().ToString('N')
    if (Test-Path -LiteralPath $metaPath) {
        $existing = [IO.File]::ReadAllText($metaPath)
        if ($existing -match '(?m)^guid: (\w+)') { $guid = $Matches[1] }
    }
    $meta = $template -replace '(?m)^guid: \w+', "guid: $guid"
    $meta = $meta -replace 'maxTextureSize: 2048', 'maxTextureSize: 4096'
    $meta = $meta -replace 'textureCompression: 1', 'textureCompression: 0'
    $meta = $meta -replace 'spriteGenerateFallbackPhysicsShape: 1', 'spriteGenerateFallbackPhysicsShape: 0'
    $meta = $meta -replace 'spriteID: [a-f0-9]+', ('spriteID: ' + [guid]::NewGuid().ToString('N'))
    if ($spec.Names.Count -gt 0) {
        $meta = $meta -replace 'spriteMode: 1', 'spriteMode: 2'
        $entries = @()
        $table = @()
        $idTable = @()
        $rows = [int][Math]::Ceiling($spec.Names.Count / $spec.Cols)
        for ($i=0; $i -lt $spec.Names.Count; $i++) {
            $col = $i % $spec.Cols
            $row = [int][Math]::Floor($i / $spec.Cols)
            $x = [int][Math]::Floor($col * $width / $spec.Cols)
            $right = [int][Math]::Floor(($col+1) * $width / $spec.Cols)
            $top = [int][Math]::Floor($row * $height / $rows)
            $bottom = [int][Math]::Floor(($row+1) * $height / $rows)
            $y = $height - $bottom
            $w = $right - $x
            $h = $bottom - $top
            if ($spec.Path -like 'Effects/*') {
                $x = if ($col -eq 0) { 0 } else { 660 }
                $w = if ($col -eq 0) { 660 } else { $width - 660 }
                $y = if ($row -eq 0) { $height - 700 } else { 0 }
                $h = if ($row -eq 0) { 700 } else { $height - 700 }
            }
            if ($spec.Path -like 'Decor/*') {
                $cuts = if ($row -eq 0) { @(0,450,860,$width) } else { @(0,440,860,$width) }
                $x = $cuts[$col]
                $w = $cuts[$col+1] - $x
                $y = if ($row -eq 0) { $height - 750 } else { 0 }
                $h = if ($row -eq 0) { 750 } else { $height - 750 }
            }
            # Terrain artwork has unequal widths; use observed transparent gutters.
            if ($spec.Path -like 'Terrain/*') {
                $cut = if ($row -eq 0) { 800 } else { 650 }
                $x = if ($col -eq 0) { 0 } else { $cut }
                $w = if ($col -eq 0) { $cut } else { $width - $cut }
            }
            $name = $spec.Names[$i]
            $id = 21300000 + $i * 2
            $spriteId = [guid]::NewGuid().ToString('N')
            $entries += @"
    - serializedVersion: 2
      name: $name
      rect:
        serializedVersion: 2
        x: $x
        y: $y
        width: $w
        height: $h
      alignment: 0
      pivot: {x: 0.5, y: 0.5}
      border: {x: 0, y: 0, z: 0, w: 0}
      outline: []
      physicsShape: []
      tessellationDetail: 0
      bones: []
      spriteID: $spriteId
      internalID: $id
      vertices: []
      indices: 
      edges: []
      weights: []
"@
            $table += "      ${name}: $id"
            $idTable += "  - first:`n      213: $id`n    second: $name"
        }
        $meta = $meta.Replace('    sprites: []', "    sprites:`n" + ($entries -join "`n"))
        $meta = $meta.Replace('    nameFileIdTable: {}', "    nameFileIdTable:`n" + ($table -join "`n"))
        $meta = $meta.Replace('  internalIDToNameTable: []', "  internalIDToNameTable:`n" + ($idTable -join "`n"))
    }
    [IO.File]::WriteAllText($metaPath, $meta, [Text.UTF8Encoding]::new($false))
    $report += [PSCustomObject]@{ File=$spec.Path; Width=$width; Height=$height; Sprites=[Math]::Max(1,$spec.Names.Count); TransparentSamples=$transparent; PartialAlphaSamples=$partial }
}
$report | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'arama-validation.json') -Encoding utf8
$report | Format-Table -AutoSize
