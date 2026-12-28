$ErrorActionPreference = 'Stop'
$dir = Join-Path $env:LOCALAPPDATA 'AGAM/Flexora/assistant'
New-Item -Type Directory -Path $dir -Force | Out-Null
$source = 'https://huggingface.co/Xenova/all-MiniLM-L6-v2/resolve/main/'
function Install-AssistantAsset($file, $remote, $hash) {
    $target = Join-Path $dir $file
    if ((Test-Path $target) -and (Get-FileHash $target).Hash -eq $hash) { return }
    $tmp = Join-Path $dir ([guid]::NewGuid().ToString())
    Invoke-WebRequest -Uri ($source + $remote) -OutFile $tmp
    if ((Get-FileHash $tmp).Hash -ne $hash) { throw "Unexpected checksum for $file" }
    Move-Item -LiteralPath $tmp -Destination $target -Force
}
Install-AssistantAsset 'vocab.txt' 'vocab.txt' '07ECED375CEC144D27C900241F3E339478DEC958F92FDDBC551F295C992038A3'
Install-AssistantAsset 'model.onnx' 'onnx/model_quantized.onnx' 'AFDB6F1A0E45B715D0BB9B11772F032C399BABD23BFC31FED1C170AFC848BDB1'
Write-Output 'Local assistant ready. Restart the API.'
