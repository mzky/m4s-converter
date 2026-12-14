$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$project = Join-Path $root "M4SConverter.csproj"
$dist = Join-Path $root "dist"

dotnet build $project -c Release
if ($LASTEXITCODE -ne 0) {
    throw "GUI build failed with exit code $LASTEXITCODE"
}

$buildDir = Join-Path $root "bin\Release\net48"
New-Item -ItemType Directory -Force -Path $dist | Out-Null
Copy-Item (Join-Path $buildDir "M4SConverter.exe") $dist -Force
Copy-Item (Join-Path $buildDir "M4SConverter.exe.config") $dist -Force

$exe = Join-Path $dist "M4SConverter.exe"
$info = Get-Item $exe
Write-Output ("Built: {0} ({1:N0} bytes)" -f $info.FullName, $info.Length)
