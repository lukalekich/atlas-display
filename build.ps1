# Builds the app and, if Inno Setup is installed, the setup.exe installer.
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

Write-Host "Publishing..." -ForegroundColor Cyan
if (Get-Process AtlasDisplay -ErrorAction SilentlyContinue) {
    throw "Close ATLAS Display before building so the published files are not locked."
}
if (Test-Path publish) { Remove-Item -LiteralPath publish -Recurse -Force }
dotnet publish AtlasDisplay.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

$isccCandidates = @(
    (Join-Path $env:ProgramFiles "Inno Setup 7\ISCC.exe"),
    (Join-Path $env:ProgramFiles "Inno Setup 6\ISCC.exe"),
    (Join-Path ${env:ProgramFiles(x86)} "Inno Setup 7\ISCC.exe"),
    (Join-Path ${env:ProgramFiles(x86)} "Inno Setup 6\ISCC.exe")
) | Where-Object { $_ -and (Test-Path $_) }

if ($isccCandidates) {
    Write-Host "Building installer..." -ForegroundColor Cyan
    $iscc = $isccCandidates | Select-Object -First 1
    & $iscc "AtlasDisplay.iss"
    if ($LASTEXITCODE -ne 0) { throw "Inno Setup compilation failed" }
    Write-Host "Done: installer\output\" -ForegroundColor Green
} else {
    Write-Host "Published to .\publish. Install Inno Setup 6 or 7 (https://jrsoftware.org/isdl.php) and run this script again to get the setup.exe." -ForegroundColor Yellow
}
