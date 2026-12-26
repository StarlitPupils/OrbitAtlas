$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $program = Get-Item -LiteralPath 'dist\OrbitAtlas.exe'
    $tag = $program.VersionInfo.ProductVersion
    if ($tag -notmatch '^v\d+\.\d+\.\d+$') { throw 'Missing product version' }
    # v1.3.14 checks the installer size before offering an in-place upgrade.
    if ((Get-Item -LiteralPath 'dist\OrbitAtlas-Setup.exe').Length -gt 64MB) { throw 'Installer exceeds the updater limit' }
    $app = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($program.FullName))
    foreach ($resource in 'atlas.cab','atlas.index','atlas.hash','engine-terms','engine-licenses') {
        $stream = $app.GetManifestResourceStream($resource)
        if (!$stream) { throw "Missing required payload $resource" }
        try {
            $source = switch ($resource) {
                'engine-terms' { 'ENGINE-NOTICES.md' }
                'engine-licenses' { 'THIRD-PARTY-NOTICES.txt' }
                default { "dist\unreal\$resource" }
            }
            if ((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash -LiteralPath $source).Hash) {
                throw "Rebuild required for $resource"
            }
        } finally { $stream.Dispose() }
    }
    $notes = Get-Item -LiteralPath "releases\$tag.md"
    $zipName = "OrbitAtlas-$tag-windows.zip"
    $zipPath = Join-Path 'dist' $zipName
    Compress-Archive -LiteralPath @($program.FullName, 'README.md', 'README.en.md', 'ENGINE-NOTICES.md', 'THIRD-PARTY-NOTICES.txt',
        'orbitatlas-ue.png', 'orbitatlas-math.png', 'orbitatlas-physics.png', 'orbitatlas-guide.png', 'cross-subject.png', 'distributed-systems.png', 'probability-statistics.png', 'probability-books.png', 'android-development.png', 'android-books.png', 'study-plan.png', 'reading-plan.png', 'topic-progress.png', 'subjects.png', 'assessment.png', 'assessment-detail.png', 'assessment-groups.png', 'assessment-android.png', 'computing-scene.png', 'math-scene.png', 'physics-scene.png', 'textbooks.png') -DestinationPath $zipPath -Force
    # Match the relative release-note links in both offline READMEs.
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::Open((Resolve-Path -LiteralPath $zipPath).Path, [IO.Compression.ZipArchiveMode]::Update)
    try {
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $notes.FullName, "releases/$tag.md")
    } finally { $zip.Dispose() }
    $setupName = "OrbitAtlas-$tag-Setup.exe"
    $setupPath = Join-Path 'dist' $setupName
    if ((Get-Item -LiteralPath 'dist\OrbitAtlas-Setup.exe').VersionInfo.ProductVersion -ne $tag) { throw 'Setup version mismatch' }
    $setup = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Resolve-Path -LiteralPath 'dist\OrbitAtlas-Setup.exe').Path))
    $stream = $setup.GetManifestResourceStream('desktop')
    try {
        $embedded = (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash
        if ($embedded -ne (Get-FileHash -LiteralPath $program.FullName -Algorithm SHA256).Hash) { throw 'Installer payload mismatch' }
    } finally { $stream.Dispose() }
    # Keep each deliverable within 5 MB of the v1.3.8 baseline.
    if ($tag -in @('v1.3.10', 'v1.3.11', 'v1.3.12', 'v1.3.13', 'v1.3.14')) {
        $baseline = @{ 'dist\OrbitAtlas.exe' = 835584; 'dist\OrbitAtlas-Setup.exe' = 922624; $zipPath = 4752875 }
        foreach ($file in $baseline.Keys) {
            $delta = (Get-Item -LiteralPath $file).Length - $baseline[$file]
            if ($delta -gt 5000000) { throw "$file exceeds the v1.3.8 baseline by $delta bytes" }
        }
    }
    Copy-Item -LiteralPath 'dist\OrbitAtlas-Setup.exe' -Destination $setupPath -Force
    $checksums = foreach ($file in @($setupPath, $zipPath)) {
        $digest = (Get-FileHash -Algorithm SHA256 -LiteralPath $file).Hash.ToLowerInvariant()
        "$digest  $(Split-Path -Leaf $file)"
    }
    Set-Content -LiteralPath 'dist\SHA256SUMS.txt' -Encoding Ascii -Value $checksums
    Get-Item -LiteralPath $setupPath,$zipPath,'dist\SHA256SUMS.txt' | Select-Object FullName,Length
} finally { Pop-Location }
