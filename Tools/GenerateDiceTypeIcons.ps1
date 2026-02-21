Param(
    [string]$OutputDir = "Assets/Resources/Image/Dice/Type",
    [int]$Size = 256
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

Add-Type -AssemblyName System.Drawing

function New-PointArray {
    param(
        [int]$Corners,
        [float]$CenterX,
        [float]$CenterY,
        [float]$Radius,
        [float]$StartAngle
    )

    $safeCorners = [Math]::Max(3, $Corners)
    $step = 360.0 / $safeCorners
    $points = New-Object System.Drawing.PointF[] $safeCorners
    for ($i = 0; $i -lt $safeCorners; $i++) {
        $angle = ($StartAngle + ($step * $i)) * [Math]::PI / 180.0
        $x = $CenterX + ([Math]::Cos($angle) * $Radius)
        $y = $CenterY + ([Math]::Sin($angle) * $Radius)
        $points[$i] = New-Object System.Drawing.PointF([float]$x, [float]$y)
    }

    return $points
}

function Offset-PointArray {
    param(
        [System.Drawing.PointF[]]$Points,
        [float]$OffsetX,
        [float]$OffsetY
    )

    $out = New-Object System.Drawing.PointF[] $Points.Length
    for ($i = 0; $i -lt $Points.Length; $i++) {
        $out[$i] = New-Object System.Drawing.PointF([float]($Points[$i].X + $OffsetX), [float]($Points[$i].Y + $OffsetY))
    }
    return $out
}

function Get-DiceStyle {
    param([string]$DiceType)
    switch ($DiceType) {
        "D4" { return @{ Corners = 3; Start = -90; Fill = [System.Drawing.Color]::FromArgb(255,239,95,84);  DepthX = 9; DepthY = 9 } }
        "D6" { return @{ Corners = 4; Start = 45;  Fill = [System.Drawing.Color]::FromArgb(255,77,170,255); DepthX = 9; DepthY = 9 } }
        "D8" { return @{ Corners = 8; Start = 22.5;Fill = [System.Drawing.Color]::FromArgb(255,96,204,152); DepthX = 9; DepthY = 10 } }
        "D10"{ return @{ Corners = 10;Start = -90; Fill = [System.Drawing.Color]::FromArgb(255,255,176,64); DepthX = 10; DepthY = 10 } }
        "D12"{ return @{ Corners = 12;Start = -90; Fill = [System.Drawing.Color]::FromArgb(255,196,128,255);DepthX = 10; DepthY = 11 } }
        "D20"{ return @{ Corners = 14;Start = -90; Fill = [System.Drawing.Color]::FromArgb(255,255,121,180);DepthX = 11; DepthY = 11 } }
        "D100"{ return @{ Corners = 16;Start = -90; Fill = [System.Drawing.Color]::FromArgb(255,185,196,210);DepthX = 12; DepthY = 12 } }
        default { return @{ Corners = 4; Start = -90; Fill = [System.Drawing.Color]::FromArgb(255,220,220,220);DepthX = 9; DepthY = 9 } }
    }
}

function Get-PolygonArea {
    param([System.Drawing.PointF[]]$Points)
    $area = 0.0
    for ($i = 0; $i -lt $Points.Length; $i++) {
        $j = ($i + 1) % $Points.Length
        $area += (($Points[$i].X * $Points[$j].Y) - ($Points[$j].X * $Points[$i].Y))
    }
    return ($area * 0.5)
}

function New-DiceIcon {
    param(
        [string]$DiceType,
        [string]$OutputFile,
        [int]$Size
    )

    $style = Get-DiceStyle -DiceType $DiceType
    $centerX = ($Size * 0.5) - 4
    $centerY = ($Size * 0.5) - 4
    $radius = $Size * 0.30

    $top = New-PointArray -Corners $style.Corners -CenterX $centerX -CenterY $centerY -Radius $radius -StartAngle $style.Start

    $bmp = New-Object System.Drawing.Bitmap $Size, $Size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $shadowRect = New-Object System.Drawing.RectangleF(
        [float]($centerX - ($radius * 0.72) + ($style.DepthX * 0.4)),
        [float]($centerY + ($radius * 0.63) + ($style.DepthY * 0.55)),
        [float]($radius * 1.75),
        [float]($radius * 0.62)
    )
    $shadowBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(56, 0, 0, 0))
    $g.FillEllipse($shadowBrush, $shadowRect)
    $shadowBrush.Dispose()

    [single]$depthX = [single]$style.DepthX
    [single]$depthY = [single]$style.DepthY
    $topVisPath = New-Object System.Drawing.Drawing2D.GraphicsPath
    $topVisPath.AddPolygon($top)

    $sideBaseColor = [System.Drawing.Color]::FromArgb(
        255,
        [Math]::Max(0, [int]($style.Fill.R * 0.50)),
        [Math]::Max(0, [int]($style.Fill.G * 0.50)),
        [Math]::Max(0, [int]($style.Fill.B * 0.50))
    )

    $sideEdgePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(180, 22, 28, 40), 2.0)
    $sideEdgePen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round

    for ($i = 0; $i -lt $top.Length; $i++) {
        $j = ($i + 1) % $top.Length
        [System.Drawing.PointF]$p1 = $top[$i]
        [System.Drawing.PointF]$p2 = $top[$j]
        [single]$p1x = [single]$p1.X
        [single]$p1y = [single]$p1.Y
        [single]$p2x = [single]$p2.X
        [single]$p2y = [single]$p2.Y

        $edgeX = $p2x - $p1x
        $edgeY = $p2y - $p1y

        $midShiftX = [single](($p1x + $p2x) * 0.5 + $depthX)
        $midShiftY = [single](($p1y + $p2y) * 0.5 + $depthY)
        if ($topVisPath.IsVisible($midShiftX, $midShiftY)) { continue }

        $quad = [System.Drawing.PointF[]]@(
            (New-Object System.Drawing.PointF($p1x, $p1y)),
            (New-Object System.Drawing.PointF($p2x, $p2y)),
            (New-Object System.Drawing.PointF([single]($p2x + $depthX), [single]($p2y + $depthY))),
            (New-Object System.Drawing.PointF([single]($p1x + $depthX), [single]($p1y + $depthY)))
        )

        $edgeLen = [Math]::Sqrt(($edgeX * $edgeX) + ($edgeY * $edgeY))
        if ($edgeLen -le 0.0001) { $edgeLen = 1.0 }
        $normalX = ($edgeY / $edgeLen)
        $normalY = (-$edgeX / $edgeLen)
        $dot = [Math]::Abs(($normalX * $depthX) + ($normalY * $depthY))
        $light = [Math]::Min(1.0, $dot / ([Math]::Sqrt(($depthX * $depthX) + ($depthY * $depthY)) + 0.0001))
        $shadeMul = 0.88 + ($light * 0.22)
        $sideColor = [System.Drawing.Color]::FromArgb(
            255,
            [Math]::Min(255, [Math]::Max(0, [int]($sideBaseColor.R * $shadeMul))),
            [Math]::Min(255, [Math]::Max(0, [int]($sideBaseColor.G * $shadeMul))),
            [Math]::Min(255, [Math]::Max(0, [int]($sideBaseColor.B * $shadeMul)))
        )

        $sideBrush = New-Object System.Drawing.SolidBrush($sideColor)
        $g.FillPolygon($sideBrush, $quad)
        $sideBrush.Dispose()

        $g.DrawLine($sideEdgePen, [single]($p1x + $depthX), [single]($p1y + $depthY), [single]($p2x + $depthX), [single]($p2y + $depthY))
    }
    $topVisPath.Dispose()
    $sideEdgePen.Dispose()

    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddPolygon($top)
    $bounds = $path.GetBounds()
    $lightColor = [System.Drawing.Color]::FromArgb(
        255,
        [Math]::Min(255, [int]($style.Fill.R * 1.22)),
        [Math]::Min(255, [int]($style.Fill.G * 1.22)),
        [Math]::Min(255, [int]($style.Fill.B * 1.22))
    )
    $darkColor = [System.Drawing.Color]::FromArgb(
        255,
        [Math]::Max(0, [int]($style.Fill.R * 0.80)),
        [Math]::Max(0, [int]($style.Fill.G * 0.80)),
        [Math]::Max(0, [int]($style.Fill.B * 0.80))
    )
    $gradient = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.PointF($bounds.Left, $bounds.Top)),
        (New-Object System.Drawing.PointF($bounds.Right, $bounds.Bottom)),
        $lightColor,
        $darkColor
    )
    $g.FillPath($gradient, $path)
    $gradient.Dispose()

    $saved = $g.Save()
    $g.SetClip($path)
    $hlRect = New-Object System.Drawing.RectangleF(
        [float]($centerX - ($radius * 0.72)),
        [float]($centerY - ($radius * 0.72)),
        [float]($radius * 1.32),
        [float]($radius * 0.92)
    )
    $hlBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(54, 255, 255, 255))
    $g.FillEllipse($hlBrush, $hlRect)
    $hlBrush.Dispose()
    $g.Restore($saved)

    $edgePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 18, 24, 35), 3.0)
    $edgePen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $g.DrawPolygon($edgePen, $top)
    $edgePen.Dispose()

    $rimPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(90, 255, 255, 255), 1.5)
    $rimPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $inner = New-PointArray -Corners $style.Corners -CenterX $centerX -CenterY $centerY -Radius ($radius * 0.76) -StartAngle $style.Start
    $g.DrawPolygon($rimPen, $inner)
    $rimPen.Dispose()

    $path.Dispose()
    $g.Dispose()

    $bmp.Save($OutputFile, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

function Ensure-Meta {
    param(
        [string]$MetaPath,
        [string]$GuidValue
    )

    if (Test-Path $MetaPath) { return }
    $meta = @"
fileFormatVersion: 2
guid: $GuidValue
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {x: 0.5, y: 0.5}
  spritePixelsToUnits: 100
  spriteBorder: {x: 0, y: 0, z: 0, w: 0}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    bones: []
    spriteID: 5e97eb03825dee720800000000000000
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    nameFileIdTable: {}
  mipmapLimitGroupName:
  pSDRemoveMatte: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"@
    [System.IO.File]::WriteAllText($MetaPath, $meta, [System.Text.Encoding]::UTF8)
}

New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null

$diceTypes = @("D4", "D6", "D8", "D10", "D12", "D20", "D100")
foreach ($dice in $diceTypes) {
    $png = Join-Path $OutputDir "$dice.png"
    New-DiceIcon -DiceType $dice -OutputFile $png -Size $Size
    Ensure-Meta -MetaPath "$png.meta" -GuidValue ([Guid]::NewGuid().ToString("N"))
}

Write-Output "Generated dice icons to: $OutputDir"
