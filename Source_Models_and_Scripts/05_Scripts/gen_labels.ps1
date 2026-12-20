Add-Type -AssemblyName System.Drawing

# 生成 6x4 = 24 格商品标签图集，供 Blender 材质使用（一张图集 = 一次 Draw Call）
$cell = 256
$bmp = [System.Drawing.Bitmap]::new(1536, 1024)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit

$colors = @("#C62828", "#1565C0", "#2E7D32", "#EF6C00", "#6A1B9A", "#00838F",
            "#AD1457", "#4E342E", "#F9A825", "#558B2F", "#0277BD", "#D84315",
            "#37474F", "#7B1FA2", "#00695C", "#BF360C", "#4527A0", "#00897B",
            "#C2185B", "#827717", "#5D4037", "#455A64", "#1B5E20", "#B71C1C")
$names = @("苏打", "红茶", "咖啡", "牛奶", "气泡", "果汁",
           "矿泉", "乌龙", "可乐", "酸奶", "柠檬", "麦茶",
           "乳酸", "蜜桃", "抹茶", "可可", "青柠", "桂花",
           "生椰", "白桃", "陈皮", "蜂蜜", "黑加", "轻乳")

$font = [System.Drawing.Font]::new("Microsoft YaHei", [single]58, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$small = [System.Drawing.Font]::new("Microsoft YaHei", [single]15, [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel)
$fmt = [System.Drawing.StringFormat]::new()
$fmt.Alignment = [System.Drawing.StringAlignment]::Center
$fmt.LineAlignment = [System.Drawing.StringAlignment]::Center

for ($i = 0; $i -lt 24; $i++) {
    $cx = [single](($i % 6) * $cell)
    $cy = [single]([math]::Floor($i / 6) * $cell)

    $base = [System.Drawing.ColorTranslator]::FromHtml($colors[$i])
    $br = [System.Drawing.SolidBrush]::new($base)
    $g.FillRectangle($br, $cx, $cy, [single]$cell, [single]$cell)
    $br.Dispose()

    # 下三分之一压暗色带，模拟包装上的信息条
    $band = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(72, 0, 0, 0))
    $g.FillRectangle($band, $cx, $cy + 172, [single]$cell, [single]84)
    $band.Dispose()

    # 主名称
    $p1 = [System.Drawing.PointF]::new($cx + 128, $cy + 96)
    $g.DrawString($names[$i], $font, [System.Drawing.Brushes]::White, $p1, $fmt)

    # 净含量
    $p2 = [System.Drawing.PointF]::new($cx + 128, $cy + 205)
    $g.DrawString("净含量 330mL", $small, [System.Drawing.Brushes]::White, $p2, $fmt)

    # 模拟细文字
    $pen = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(110, 255, 255, 255), [single]3)
    for ($k = 0; $k -lt 3; $k++) {
        $yy = [single]($cy + 232 + $k * 7)
        $g.DrawLine($pen, $cx + 28, $yy, $cx + 228, $yy)
    }
    $pen.Dispose()

    $border = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(45, 0, 0, 0), [single]2)
    $g.DrawRectangle($border, $cx, $cy, [single]($cell - 1), [single]($cell - 1))
    $border.Dispose()
}

$outDir = "D:\CS423期末项目资源\03_Textures"
if (-not (Test-Path $outDir)) { New-Item -ItemType Directory -Path $outDir | Out-Null }
$out = Join-Path $outDir "labels_atlas_24.png"
$bmp.Save($out, [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose()
$bmp.Dispose()
Write-Output "ATLAS_OK $out"
