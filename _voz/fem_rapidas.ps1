Add-Type -AssemblyName System.Speech
$raiz = Split-Path -Parent $MyInvocation.MyCommand.Path
$falas = Get-Content -Raw -Encoding UTF8 (Join-Path $raiz "femininas_rapidas.json") | ConvertFrom-Json
$saida = Join-Path $raiz "fem"
New-Item -ItemType Directory -Force -Path $saida | Out-Null
$s = New-Object System.Speech.Synthesis.SpeechSynthesizer
$s.SelectVoice("Microsoft Maria Desktop")
$jeito = @{ "Celestina" = @("+5%", "+8%"); "Lira" = @("+25%", "+12%"); "Hilda" = @("-12%", "-18%") }
$n = 0
foreach ($p in $falas.PSObject.Properties) {
  $id = $p.Name; $f = $p.Value
  $pitch = "+0%"; $rate = "+0%"
  if ($jeito.ContainsKey($f.quem)) { $pitch = $jeito[$f.quem][0]; $rate = $jeito[$f.quem][1] }
  else { $h = [Math]::Abs($f.quem.GetHashCode()) % 4; $pitch = @("-8%", "+0%", "+10%", "+18%")[$h] }
  $texto = [System.Security.SecurityElement]::Escape($f.texto)
  $ssml = "<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='pt-BR'><voice name='Microsoft Maria Desktop'><prosody pitch='$pitch' rate='$rate'>$texto</prosody></voice></speak>"
  $s.SetOutputToWaveFile((Join-Path $saida "$id.wav"))
  $s.SpeakSsml($ssml)
  $n++
}
$s.SetOutputToNull()
"ok $n"
