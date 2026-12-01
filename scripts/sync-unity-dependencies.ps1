param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug"
)

$ErrorActionPreference = "Stop"

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$applicationProject = Join-Path $repositoryRoot "src\Game.Application\Game.Application.csproj"
$contentProject = Join-Path $repositoryRoot "src\Game.Content\Game.Content.csproj"
$generationProject = Join-Path $repositoryRoot "src\Game.Generation\Game.Generation.csproj"
$dotnetHome = Join-Path $repositoryRoot ".dotnet-home"
$nugetPackages = Join-Path $repositoryRoot ".nuget-packages"
$pluginDirectory = Join-Path $repositoryRoot "client\UnityClient\Assets\Plugins\Managed"

$env:DOTNET_CLI_HOME = $dotnetHome
$env:NUGET_PACKAGES = $nugetPackages

dotnet build $applicationProject --configuration $Configuration --no-restore --disable-build-servers -m:1
if ($LASTEXITCODE -ne 0) {
    throw "The game assemblies could not be built."
}

dotnet build $contentProject --configuration $Configuration --no-restore --disable-build-servers -m:1
if ($LASTEXITCODE -ne 0) {
    throw "The content assembly could not be built."
}

dotnet build $generationProject --configuration $Configuration --no-restore --disable-build-servers -m:1
if ($LASTEXITCODE -ne 0) {
    throw "The generation assembly could not be built."
}

New-Item -ItemType Directory -Force -Path $pluginDirectory | Out-Null

$assemblies = @(
    "Game.Domain",
    "Game.Application",
    "Game.Content",
    "Game.Generation"
)

foreach ($assembly in $assemblies) {
    $outputDirectory = Join-Path $repositoryRoot "src\$assembly\bin\$Configuration\netstandard2.1"
    Copy-Item -Force -LiteralPath (Join-Path $outputDirectory "$assembly.dll") -Destination $pluginDirectory
    Copy-Item -Force -LiteralPath (Join-Path $outputDirectory "$assembly.pdb") -Destination $pluginDirectory
}

Write-Host "Unity dependencies synchronized to $pluginDirectory"
