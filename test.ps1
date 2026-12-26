param([switch]$Desktop,[switch]$Unreal)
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
    if ($Desktop) {
        $wpf = Join-Path (Split-Path -Parent $compiler) 'WPF'
        & $compiler /nologo /codepage:65001 /out:dist\DesktopRegression.exe /reference:dist\OrbitAtlas.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "/reference:$wpf\WindowsBase.dll" "/reference:$wpf\PresentationCore.dll" "/reference:$wpf\PresentationFramework.dll" /reference:System.Xaml.dll tests\DesktopRegression.cs
        if ($LASTEXITCODE -ne 0) { throw 'Desktop regression build failed' }
        & .\dist\DesktopRegression.exe
        if ($LASTEXITCODE -ne 0) { throw 'Desktop regression failed' }
    }
    if ($Unreal) {
        $wpf = Join-Path (Split-Path -Parent $compiler) 'WPF'
        & $compiler /nologo /codepage:65001 /out:dist\UnrealRegression.exe /reference:dist\OrbitAtlas.exe /reference:System.Web.Extensions.dll "/reference:$wpf\WindowsBase.dll" "/reference:$wpf\PresentationCore.dll" "/reference:$wpf\PresentationFramework.dll" /reference:System.Xaml.dll tests\UnrealRegression.cs
        if ($LASTEXITCODE) { throw 'UE integration test build failed' }
        $profilePath=Join-Path $PSScriptRoot ('dist\test-ue-'+[guid]::NewGuid().ToString('N'))
        Write-Output "UE test profile $profilePath"
        & .\dist\UnrealRegression.exe $profilePath
        if ($LASTEXITCODE) { throw 'UE integration test failed' }
    }
} finally { Pop-Location }
