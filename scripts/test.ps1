param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug'
)

$projectRoot = Split-Path -Parent $PSScriptRoot
$env:DOTNET_CLI_HOME = Join-Path $projectRoot '.dotnet-home'
$env:NUGET_PACKAGES = Join-Path $projectRoot '.nuget-packages'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'

dotnet test (Join-Path $projectRoot 'StickCardRoguelike.sln') `
    --configuration $Configuration `
    --no-restore `
    -m:1 `
    -nodeReuse:false

if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

Push-Location $projectRoot
try {
    $projectPython = Join-Path $projectRoot '.venv\Scripts\python.exe'
    $pythonCommand = if (Test-Path -LiteralPath $projectPython) {
        $projectPython
    }
    else {
        'python'
    }

    & $pythonCommand -m unittest discover -s services/weapon_ai_worker/tests -t . -v
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }

    & $pythonCommand -m unittest discover -s services/campaign_ai_worker/tests -t . -v
    exit $LASTEXITCODE
}
finally {
    Pop-Location
}
