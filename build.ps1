param(
    [string]$OutputPath = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csproj = Join-Path $root 'src\RobloxAccountManager.csproj'

# Locate MSBuild via vswhere first, then common Visual Studio install paths
$msbuild = $null
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
if (Test-Path $vswhere) {
    $msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\amd64\MSBuild.exe' | Select-Object -First 1
    if (-not $msbuild) {
        $msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
    }
}
if (-not $msbuild -or -not (Test-Path $msbuild)) {
    $candidates = @(
        'C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\amd64\MSBuild.exe',
        'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\amd64\MSBuild.exe',
        'C:\Program Files\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\amd64\MSBuild.exe'
    )
    $msbuild = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
}
if (-not $msbuild) {
    throw 'MSBuild.exe not found. Please install Visual Studio or Visual Studio Build Tools.'
}

$argsList = @(
    $csproj,
    '/t:Rebuild',
    '/p:Configuration=Release',
    '/p:Platform=x64',
    '/p:UseSharedCompilation=false',
    '/nr:false',
    '/v:minimal'
)

# Fallback when .NET Framework 4.8 Developer/Targeting Pack is not installed
$refAsm = "${env:ProgramFiles(x86)}\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8\mscorlib.dll"
if (-not (Test-Path $refAsm)) {
    $argsList += '/p:FrameworkPathOverride=C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
}

if (-not [string]::IsNullOrWhiteSpace($OutputPath)) {
    $argsList += "/p:OutputPath=$OutputPath"
}

Write-Host "Using MSBuild: $msbuild"
& $msbuild @argsList
if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE"
}

$targetDir = if ([string]::IsNullOrWhiteSpace($OutputPath)) { Join-Path $root 'dist' } else { Join-Path (Join-Path $root 'src') $OutputPath }
$exe = Join-Path $targetDir 'Roblox Multi Tab.exe'
Write-Host "Build succeeded: $exe ($([math]::Round((Get-Item $exe).Length / 1KB, 1)) KB)"
