param([switch]$Desktop,[switch]$Unreal,[switch]$Resources)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (!(Test-Path -LiteralPath $compiler)) { $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
    & $compiler /nologo /codepage:65001 /out:dist\Regression.exe /reference:dist\OrbitAtlas.exe tests\Regression.cs
    if ($LASTEXITCODE -ne 0) { throw 'Regression build failed' }
    & .\dist\Regression.exe
    if ($LASTEXITCODE -ne 0) { throw 'Regression failed' }
    & $compiler /nologo /codepage:65001 /define:SETUP /out:dist\UpdateRegression.exe /reference:System.Net.Http.dll /reference:System.Web.Extensions.dll /reference:Microsoft.CSharp.dll /resource:dist\OrbitAtlas.exe,desktop /resource:dist\program.sha256,checksum src\Version.cs src\Desktop.cs src\OnlineUpdate.cs setup\Deployment.cs tests\UpdateRegression.cs
    if ($LASTEXITCODE -ne 0) { throw 'Update regression build failed' }
    & .\dist\UpdateRegression.exe
    if ($LASTEXITCODE -ne 0) { throw 'Update regression failed' }
    if ($Desktop -or $Unreal -or $Resources) {
        & $compiler /nologo /codepage:65001 /out:dist\OrbitAtlas.Checks.exe /reference:dist\OrbitAtlas.exe /reference:System.Web.Extensions.dll /reference:System.Windows.Forms.dll /reference:System.Drawing.dll tests\StudioRegression.cs tests\SlateRegression.cs tests\ResourceProbe.cs
        if ($LASTEXITCODE) { throw 'Studio integration build failed' }
    }
    if ($Desktop) {
        & .\dist\OrbitAtlas.Checks.exe --desktop (Join-Path $PSScriptRoot ('dist\test-studio-'+[guid]::NewGuid().ToString('N')))
        if ($LASTEXITCODE) { throw 'Desktop integration failed' }
    }
    if ($Unreal) {
        $profilePath=Join-Path $PSScriptRoot ('dist\test-ue-'+[guid]::NewGuid().ToString('N'))
        Write-Output "UE test profile $profilePath"
        & .\dist\OrbitAtlas.Checks.exe --slate $profilePath
        if ($LASTEXITCODE) { throw 'UE integration failed' }
    }
    if ($Resources) {
        $profilePath=Join-Path $PSScriptRoot ('dist\test-perf-'+[guid]::NewGuid().ToString('N'))
        Write-Output "UE resource test profile $profilePath"
        & .\dist\OrbitAtlas.Checks.exe --bench $profilePath
        if ($LASTEXITCODE) { throw 'Resource probe failed' }
    }
} finally { Pop-Location }
