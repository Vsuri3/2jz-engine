# Fills the web page's part gallery and build log, and makes small copies of the pictures.
# Usage: make-page.ps1 -Out <folder>   (the folder then holds 2jz.html, 2jz.js, models and images)
param([Parameter(Mandatory)][string]$Out, [string]$Icons = '')
$root = Split-Path $PSScriptRoot
Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Force "$Out\models", "$Out\images\2jz" | Out-Null
$codec = [Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object MimeType -eq 'image/jpeg'
$q = New-Object Drawing.Imaging.EncoderParameters 1; $q.Param[0] = New-Object Drawing.Imaging.EncoderParameter ([Drawing.Imaging.Encoder]::Quality), 84L
function Save-Small($from, $to, $max) {
  $b = [Drawing.Image]::FromFile($from); $k = [Math]::Min(1.0, [double]$max / [Math]::Max($b.Width, $b.Height)); $w = [int]($b.Width * $k); $h = [int]($b.Height * $k)
  $s = New-Object Drawing.Bitmap $w, $h; $g = [Drawing.Graphics]::FromImage($s); $g.Clear([Drawing.Color]::White); $g.InterpolationMode = 'HighQualityBicubic'; $g.DrawImage($b, 0, 0, $w, $h)
  $s.Save($to, $codec, $q); $g.Dispose(); $s.Dispose(); $b.Dispose(); "$w $h"
}
$enc = New-Object Text.UTF8Encoding $false
$model = [IO.File]::ReadAllText("$root\web\jz-model.js")
$parts = foreach ($m in [regex]::Matches($model, '"id":"(\d\d)_([^"]+)","title":"([^"]+)","about":"[^"]+","mat":"[^"]+","qty":(\d+)')) {
  $id = $m.Groups[1].Value + '_' + $m.Groups[2].Value; $size = (Save-Small "$root\images\parts\$id.png" "$Out\images\2jz\$id.jpg" 360) -split ' '
  '        <li><button type="button" data-part="{0}" aria-pressed="false"><img src="images/2jz/{1}.jpg" width="{2}" height="{3}" loading="lazy" alt=""><span><b>{4}</b><small>{5}</small></span></button></li>' -f $m.Groups[2].Value, $id, $size[0], $size[1], $m.Groups[3].Value, $(if ($m.Groups[4].Value -eq '1') { 'One in the engine' } else { $m.Groups[4].Value + ' in the engine' })
}
$steps = @(
  @(1, 'step_01', 'Pistons and rods', 'Three rings, a pin and a rod for each piston. Six identical sets.'),
  @(2, 'step_02', 'Cylinder block', 'Everything else bolts to this.'),
  @(3, 'step_03', 'Main bearings', 'Seven half shells and the thrust washers, seen from below.'),
  @(4, 'step_04', 'Crankshaft', 'Laid into its bearings, still upside down.'),
  @(5, 'step_05', 'Main caps', 'The other half of each bearing, bolted on.'),
  @(6, 'step_06', 'Pistons go in', 'From the top, with each rod bolted around its crank throw.'),
  @(7, 'step_07', 'Covers, pans and flywheel', 'The bottom half is closed.'),
  @(8, 'step_08', 'Head gasket', '1 mm thick, with a hole for every cylinder, bolt and coolant passage.'),
  @(9, 'step_09', 'Cylinder head', 'All 24 valves are already in it. 14 bolts hold it down.'),
  @(10, 'step_10', 'Camshafts', 'Two of them, each held by seven caps.'),
  @(11, 'step_11', 'Timing belt', 'Set so cylinder 1 is at the top and about to fire.'),
  @(12, 'step_12', 'Spark plugs and coils', 'Down the middle, between the cams.'),
  @(13, 'step_13', 'Cam covers', 'They seal the oil in around the cams.'),
  @(14, 'step_14', 'Manifolds and turbos', 'And it is finished.'))
$pieces = 0; foreach ($m in [regex]::Matches($model, '"qty":(\d+)')) { $pieces += [int]$m.Groups[1].Value }
$list = foreach ($s in $steps) {
  $size = (Save-Small "$root\images\assembly\$($s[1]).png" "$Out\images\2jz\$($s[1]).jpg" 760) -split ' '
  '        <li><img src="images/2jz/{0}.jpg" width="{1}" height="{2}" loading="lazy" alt="{3}"><h3>{4}. {3}</h3><p>{5}</p><button type="button" data-goto="{4}">Show this step in 3D</button></li>' -f $s[1], $size[0], $size[1], $s[2], $s[0], $s[3]
}
$page = [IO.File]::ReadAllText("$root\web\2jz.template.html").Replace('<!--PARTS-->', ($parts -join "`n")).Replace('<!--STEPS-->', ($list -join "`n")).Replace('<!--ICONS-->', $Icons).Replace('<!--PIECES-->', [string]$pieces)
foreach ($n in 'numbers', 'checks', 'limits') { $page = $page.Replace("<!--$($n.ToUpper())-->", [IO.File]::ReadAllText("$root\web\text\$n.html").TrimEnd()) }
[IO.File]::WriteAllText("$Out\2jz.html", $page, $enc)
[IO.File]::WriteAllText("$Out\models\2jz.js", $model, $enc)
Copy-Item "$root\web\2jz.js" "$Out\2jz.js"; Copy-Item "$root\web\images\card.jpg" "$Out\images\2jz\card.jpg"
"$($parts.Count) parts, $pieces pieces, $($list.Count) steps, page $([int]((Get-Item "$Out\2jz.html").Length / 1KB)) KB, model $([int]($model.Length / 1KB)) KB, images $([int]((Get-ChildItem "$Out\images\2jz" | Measure-Object Length -Sum).Sum / 1KB)) KB"
