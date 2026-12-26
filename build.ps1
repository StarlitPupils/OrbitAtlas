param()
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (!(Test-Path (Join-Path $framework 'csc.exe'))) {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}
Push-Location $PSScriptRoot
try {
    New-Item -ItemType Directory -Path 'dist' -Force | Out-Null
    $options = @('/nologo','/target:winexe','/optimize+','/platform:anycpu','/codepage:65001','/utf8output',
        '/out:dist\OrbitAtlas.exe','/win32icon:src\orbit.ico','/win32manifest:src\app.manifest',
        '/resource:src\theme.xaml,theme','/resource:src\curriculum.txt,curriculum','/resource:src\research.txt,research',
        '/resource:src\mathematics.txt,mathematics','/resource:src\bridges.txt,bridges',
        '/resource:src\textbooks.txt,textbooks','/resource:src\book-sources.txt,book-sources',
        '/resource:src\physics.txt,physics','/resource:src\physics-links.txt,physics-links')
    foreach ($dll in 'PresentationCore','PresentationFramework','WindowsBase') {
        $options += '/reference:' + (Join-Path $framework "WPF\$dll.dll")
    }
    $options += '/reference:Microsoft.CSharp.dll','/reference:System.Xaml.dll','/reference:System.Xml.Linq.dll','/reference:System.Core.dll','/reference:System.Net.Http.dll','/reference:System.Web.Extensions.dll'
    $enginePayload=@()
    $enginePayload+='/resource:dist\unreal\atlas.cab,atlas.cab','/resource:ENGINE-NOTICES.md,engine-terms','/resource:THIRD-PARTY-NOTICES.txt,engine-licenses'
    & .\build-unreal.ps1 -IfNeeded
    $options+='/define:ORBIT_ENGINE','/resource:dist\unreal\atlas.hash,atlas.hash','/resource:dist\unreal\atlas.index,atlas.index'
    # Only the model, SVG export code, and headless service go into the shipping executable.
    $core = 'AbilityGroups BookAdvisor EngineBundle Frontier LearningEvidence LearningGraph LocalGuide Model OnlineUpdate ReadingEstimate ReadingPlans StudyGroups StudyPlanner StudyRhythm SubjectSharing Textbooks Version Desktop Charts MindMap RouteDiagram RadarChart'
    $sources = @($core.Split(' ') | ForEach-Object { "src\$_.cs" }) + @(Get-ChildItem src\Studio -Filter '*.cs' | ForEach-Object FullName)
    $hostOptions = @($options | Where-Object { $_ -notmatch 'PresentationCore|PresentationFramework|System.Xaml|theme.xaml' })
    & (Join-Path $framework 'csc.exe') @hostOptions @enginePayload /define:STUDIO /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /resource:src\orbit.ico,orbit-icon @sources
    if ($LASTEXITCODE -ne 0) { throw '编译失败' }
    $digest = (Get-FileHash -Algorithm SHA256 -LiteralPath 'dist\OrbitAtlas.exe').Hash.ToLowerInvariant()
    Set-Content -Encoding Ascii -LiteralPath 'dist\program.sha256' -Value $digest
    $installer = @($options | Where-Object { $_ -notmatch '^/out:|^/resource:.+\.txt,' })
    $installer += '/reference:System.Windows.Forms.dll','/define:SETUP','/out:dist\OrbitAtlas-Setup.exe','/resource:dist\OrbitAtlas.exe,desktop','/resource:dist\program.sha256,checksum'
    $shared = @('src\Version.cs','src\Desktop.cs','src\EngineBundle.cs','src\Ui.cs','src\Motion.cs','src\Artwork.cs','setup\Deployment.cs','setup\Setup.cs')
    & (Join-Path $framework 'csc.exe') @installer @shared
    if ($LASTEXITCODE -ne 0) { throw '安装程序编译失败' }
    Get-Item -LiteralPath 'dist\OrbitAtlas.exe','dist\OrbitAtlas-Setup.exe' | Select-Object FullName,Length
} finally { Pop-Location }
