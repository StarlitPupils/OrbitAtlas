param([string]$Engine=$env:UE_57_ROOT,[switch]$IfNeeded)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    $project=(Resolve-Path 'Unreal\OrbitAtlasUE.uproject').Path
    # Cooker logs in Build\Windows\FileOpenOrder are generated, not build inputs.
    $source=@(Get-ChildItem -File -Recurse Unreal\Source,Unreal\Config | Sort-Object FullName)
    $source+=Get-Item -LiteralPath 'Unreal\Build\Windows\Application.ico'
    $key=(@(Get-FileHash -LiteralPath $project,$PSCommandPath)+@($source|Get-FileHash) | ForEach-Object {$_.Hash}) -join '/'
    $out=New-Item -Path 'dist\unreal' -ItemType Directory -Force
    $stamp=Join-Path $out.FullName 'input.txt'
    $cab=Join-Path $out.FullName 'atlas.cab'
    $hash=Join-Path $out.FullName 'atlas.hash'
    $index=Join-Path $out.FullName 'atlas.index'
    if($IfNeeded -and (Test-Path $stamp) -and (Get-Content $stamp -Raw).Trim() -eq $key -and (Test-Path $cab) -and
        (Test-Path $hash) -and (Test-Path $index) -and (Get-FileHash $cab).Hash -eq (Get-Content $hash -Raw).Trim()){return}
    if(!$Engine){$Engine=(Get-ItemProperty 'HKLM:\SOFTWARE\EpicGames\Unreal Engine\5.7').InstalledDirectory}
    $uat=Join-Path $Engine 'Engine\Build\BatchFiles\RunUAT.bat'
    if(!(Test-Path -LiteralPath $uat)){throw 'Set UE_57_ROOT to the UE_5.7 directory.'}
    New-Item -ItemType Directory -Path 'Unreal\Content' -Force | Out-Null
    # A multi-target UAT call can forward -WaitMutex only to the inner game
    # target. Retry the outer UBT invocation only on confirmed contention.
    for ($attempt=1; $attempt -le 8; $attempt++) {
        $contended=$false
        & $uat BuildCookRun "-project=$project" -targetplatform=Win64 -clientconfig=Shipping -noP4 -unattended -utf8output -build -cook -stage -package -pak -iostore -compressed -nodebuginfo -nocompileuat -map=/Engine/Maps/Entry -NoBootstrapExe -WaitForUATMutex "-ubtargs=-WaitMutex" | ForEach-Object {
            if ($_ -match 'Failed \(ConflictingInstance\)|A conflicting instance of Global\\UnrealBuildTool_Mutex') { $contended=$true }
            Write-Output $_
        }
        if (!$LASTEXITCODE -or !$contended -or $attempt -eq 8) { break }
        Write-Output 'Waiting for another Unreal build to finish...'
        Start-Sleep -Seconds 12
    }
    if($LASTEXITCODE){throw 'UE Shipping build failed'}
    $stage=(Resolve-Path 'Unreal\Saved\StagedBuilds\Windows').Path
    if(!(Test-Path -LiteralPath "$stage\OrbitAtlasUE\Binaries\Win64\OrbitAtlasUE-Win64-Shipping.exe")){throw 'Missing staged application'}
    $payload=Get-ChildItem -LiteralPath "$stage\Engine","$stage\OrbitAtlasUE" -Recurse -File | Sort-Object FullName
    if($payload.Where({$_.Extension -in @('.pdb','.log','.cpp','.h','.uproject','.xml')})){throw 'Unexpected payload file'}
    $ddf=@('.OPTION EXPLICIT','.Set CabinetNameTemplate=atlas.cab','.Set Cabinet=ON','.Set Compress=ON',
        '.Set CompressionType=LZX','.Set CompressionMemory=21','.Set MaxDiskSize=0','.Set MaxCabinetSize=0',
        '.Set DiskDirectoryTemplate=..\..\..\..\dist\unreal','.Set RptFileName=..\..\..\..\dist\unreal\cab.rpt',
        '.Set InfFileName=..\..\..\..\dist\unreal\cab.inf')
    $lines=foreach($file in $payload){
        $name=$file.FullName.Substring($stage.Length+1)
        $ddf+='"'+$name+'" "'+$name+'"'
        (Get-FileHash -LiteralPath $file.FullName).Hash.ToLowerInvariant()+' '+$name
    }
    $recipe=Join-Path $out.FullName 'files.ddf'
    Set-Content -LiteralPath $recipe -Encoding Ascii -Value $ddf
    Push-Location $stage
    try{
        & "$env:WINDIR\System32\makecab.exe" /V1 /F $recipe | Select-Object -Last 8
        if($LASTEXITCODE){throw 'CAB compression failed'}
    }finally{Pop-Location}
    Set-Content -LiteralPath $index -Encoding Ascii -Value $lines
    Set-Content -LiteralPath $hash -Encoding Ascii -Value (Get-FileHash -LiteralPath $cab).Hash.ToLowerInvariant()
    Set-Content -LiteralPath $stamp -Encoding Ascii -Value $key
    Get-Item -LiteralPath $cab | Select-Object FullName,Length
}finally{Pop-Location}
