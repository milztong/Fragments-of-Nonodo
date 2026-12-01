param(
    [switch]$DownloadModel
)

$projectRoot = Split-Path -Parent $PSScriptRoot
$virtualEnvironment = Join-Path $projectRoot '.venv'
$python = Join-Path $virtualEnvironment 'Scripts\python.exe'
$env:PIP_CACHE_DIR = Join-Path $projectRoot '.model-cache\pip'
$env:HF_HOME = Join-Path $projectRoot '.model-cache\huggingface'

if (-not (Test-Path -LiteralPath $python)) {
    python -m venv $virtualEnvironment
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

& $python -m pip install --upgrade pip
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

& $python -m pip install torch==2.7.0 --index-url https://download.pytorch.org/whl/cu128
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

& $python -m pip install -r (Join-Path $projectRoot 'services\weapon_ai_worker\requirements-sdxl.txt')
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

& $python -c "import torch; assert torch.cuda.is_available(); print(f'PyTorch {torch.__version__}; CUDA {torch.version.cuda}; GPU {torch.cuda.get_device_name(0)}')"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

if ($DownloadModel) {
    & $python -m services.weapon_ai_worker.download_model
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}
