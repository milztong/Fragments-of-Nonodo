param(
    [ValidateRange(1, 100000)]
    [int]$Steps = 800,

    [ValidateSet(2, 4, 8, 16, 32, 64)]
    [int]$Rank = 8,

    [switch]$Resume
)

$projectRoot = Split-Path -Parent $PSScriptRoot
$python = Join-Path $projectRoot '.venv\Scripts\python.exe'
$oneHanded = Join-Path $projectRoot 'training\weapon-lora\prepared\one-handed-sword-v1'
$greatsword = Join-Path $projectRoot 'training\weapon-lora\prepared\greatsword-v1'
$featureCache = Join-Path $projectRoot 'training\weapon-lora\cache'
$output = Join-Path $projectRoot 'services\weapon_ai_worker\models\scrlweapon-sdxl-lora-v1'
$env:HF_HOME = Join-Path $projectRoot '.model-cache\huggingface'

if (-not (Test-Path -LiteralPath $python)) {
    throw 'The local AI environment is missing. Run scripts/setup-ai-worker.ps1 first.'
}
if (-not (Test-Path -LiteralPath $oneHanded) -or -not (Test-Path -LiteralPath $greatsword)) {
    throw 'The prepared sword datasets are missing. Generate and prepare them first.'
}

$arguments = @(
    '-m',
    'services.weapon_ai_worker.train_weapon_lora',
    $oneHanded,
    $greatsword,
    '--output', $output,
    '--feature-cache', $featureCache,
    '--steps', $Steps,
    '--checkpoint-steps', 100,
    '--gradient-accumulation', 1,
    '--learning-rate', '0.0001',
    '--rank', $Rank,
    '--seed', 1701,
    '--snr-gamma', '5.0'
)
if ($Resume) {
    $arguments += '--resume'
}

Push-Location $projectRoot
try {
    & $python @arguments
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}
finally {
    Pop-Location
}
