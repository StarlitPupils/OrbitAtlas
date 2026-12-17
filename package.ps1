$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $program = Get-Item -LiteralPath 'dist\OrbitAtlas.exe'
    $tag = $program.VersionInfo.ProductVersion
    if ($tag -notmatch '^v\d+\.\d+\.\d+$') { throw 'Missing product version' }
    $notes = Get-Item -LiteralPath "releases\$tag.md"
    $zipName = "OrbitAtlas-$tag-windows.zip"
    $zipPath = Join-Path 'dist' $zipName
    Compress-Archive -LiteralPath @($program.FullName, 'README.md', 'README.en.md', 'cross-subject.png', 'distributed-systems.png', 'probability-statistics.png', 'probability-books.png', 'android-development.png', 'android-books.png', 'study-plan.png', 'reading-plan.png', 'topic-progress.png', 'subjects.png', 'computing-scene.png', 'math-scene.png', 'physics-scene.png', 'textbooks.png', $notes.FullName) -DestinationPath $zipPath -Force
    $setupName = "OrbitAtlas-$tag-Setup.exe"
    $setupPath = Join-Path 'dist' $setupName
    if ((Get-Item -LiteralPath 'dist\OrbitAtlas-Setup.exe').VersionInfo.ProductVersion -ne $tag) { throw 'Setup version mismatch' }
    $setup = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Resolve-Path -LiteralPath 'dist\OrbitAtlas-Setup.exe').Path))
    $stream = $setup.GetManifestResourceStream('desktop')
    try {
        $embedded = (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash
        if ($embedded -ne (Get-FileHash -LiteralPath $program.FullName -Algorithm SHA256).Hash) { throw 'Installer payload mismatch' }
    } finally { $stream.Dispose() }
    Copy-Item -LiteralPath 'dist\OrbitAtlas-Setup.exe' -Destination $setupPath -Force
    $checksums = foreach ($file in @($setupPath, $zipPath)) {
        $digest = (Get-FileHash -Algorithm SHA256 -LiteralPath $file).Hash.ToLowerInvariant()
        "$digest  $(Split-Path -Leaf $file)"
    }
    Set-Content -LiteralPath 'dist\SHA256SUMS.txt' -Encoding Ascii -Value $checksums
    Get-Item -LiteralPath $setupPath,$zipPath,'dist\SHA256SUMS.txt' | Select-Object FullName,Length
} finally { Pop-Location }
