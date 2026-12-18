param([switch]$Test, [switch]$UI)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $project = Join-Path $PSScriptRoot 'src/DLsiteOrganizer.csproj'
    $tools = Join-Path $PSScriptRoot 'artifacts/tools'
    New-Item $tools -ItemType Directory -Force | Out-Null
    $expected = @{
        '7z.exe' = 'DC0493429FE28136FCB177A0E77C9875CBB3B0BFF5F2F8EEBA4DF302E98CEF76'
        '7z.dll' = '500DB9EB17F3C21B729BA41DD02ECFE1823DA05028C7E4BA129084CC74CC364E'
    }
    if (!(Test-Path engine/7z.exe) -or !(Test-Path engine/7z.dll)) {
        $downloads = @{
            '7zr.exe' = 'e80db2dad715a6c5adabe292d31ed54e11f4e9b99ca349827b50573b175891bc'
            '7z2606-x64.exe' = '9b697f65ecc2d9b0152f5ee96d72dde522a7827690349d9307935dacf40f42ec'
        }
        foreach ($file in $downloads.Keys) {
            Invoke-WebRequest "https://github.com/ip7z/7zip/releases/download/26.06/$file" -OutFile "$tools/$file"
            if ((Get-FileHash "$tools/$file").Hash -ne $downloads[$file]) { throw "Bad SHA256: $file" }
        }
        & "$tools/7zr.exe" e "$tools/7z2606-x64.exe" -oengine -y 7z.exe 7z.dll
        if ($LASTEXITCODE) { throw 'Engine setup failed' }
    }
    foreach ($file in $expected.Keys) {
        if ((Get-FileHash "engine/$file").Hash -ne $expected[$file]) { throw "Bad SHA256: $file" }
    }
    if ($Test -or $UI) {
        $sandbox = Join-Path $PSScriptRoot ('artifacts/test-' + [guid]::NewGuid())
        New-Item $sandbox -ItemType Directory | Out-Null
        python tests/fixtures.py $sandbox
        if ($LASTEXITCODE) { throw 'Test fixture setup failed' }
        $entries = @('Tests')
        if ($UI) { $entries += 'UiRunner' }
        foreach ($entry in $entries) {
            dotnet publish $project -c $entry -p:DefineConstants=TEST "-p:StartupObject=Organizer.$entry" -o "artifacts/$entry"
            if ($LASTEXITCODE) { throw 'Test build failed' }
            $report = if ($entry -eq 'Tests') { 'results.txt' } else { 'ui-result.txt' }
            $env:LIVE = '0'
            $proc = Start-Process "$PSScriptRoot/artifacts/$entry/DLsiteOrganizer.exe" -WorkingDirectory $sandbox -WindowStyle Hidden -PassThru -Wait
            $result = @(Get-Content "$sandbox/$report")
            $result
            if ($proc.ExitCode -or $result[-1] -notin @('ALL OK','PASS')) { throw "$entry failed" }
        }
    }
    dotnet publish $project -c Release -p:DefineConstants=RELEASE -p:StartupObject=Organizer.MainWindow -o artifacts/publish
    if ($LASTEXITCODE) { throw 'Publish failed' }
} finally { Pop-Location }
