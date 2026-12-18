# Lee dos sprites de reposo según SecuenciaDuelista.Cargar. Solo escribe vistas temporales.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$base = Join-Path $PSScriptRoot '../../Assets/Resources/DuelistaV7'
foreach ($id in 1, 2) {
    $fila = Get-Content -LiteralPath "$base/$id/clips.csv" | Where-Object { $_ -like 'Idle,*' } | Select-Object -First 1
    if (!$fila) { throw "Falta Idle en la apariencia $id" }
    $pagina, $x, $y, $ancho, $alto = [int[]](($fila -split ',')[1..5])
    $atlas = [Drawing.Bitmap]::new("$base/$id/p$pagina.png")
    try {
        $k = $atlas.Width / 2048.0
        $rect = [Drawing.Rectangle]::new($x*$k, $atlas.Height-($y+$alto)*$k, $ancho*$k, $alto*$k)
        $sprite = $atlas.Clone($rect, $atlas.PixelFormat)
        try {
            $archivo = Join-Path ([IO.Path]::GetTempPath()) "BB-Duelista-$id-$([guid]::NewGuid()).png"
            $sprite.Save($archivo, [Drawing.Imaging.ImageFormat]::Png)
            Write-Output $archivo
        } finally { $sprite.Dispose() }
    } finally { $atlas.Dispose() }
}
