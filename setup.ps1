#requires -Version 7
param([string]$MonoPath, [string]$Il2CppPath, [string]$MonoManaged)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
function Get-SteamLibraryFolders {
    $folders = New-Object System.Collections.Generic.List[string]

    $defaultSteam = Join-Path ${env:ProgramFiles(x86)} "Steam"
    if (Test-Path -LiteralPath $defaultSteam) {
        $folders.Add($defaultSteam)
    }

    $libraryFiles = @(
        Join-Path $defaultSteam "steamapps\libraryfolders.vdf"
    )

    foreach ($libraryFile in $libraryFiles) {
        if (-not (Test-Path -LiteralPath $libraryFile)) {
            continue
        }

        foreach ($line in Get-Content -LiteralPath $libraryFile) {
            if ($line -match '"path"\s+"(?<path>[^"]+)"') {
                $folders.Add($matches.path.Replace("\\", "\"))
            }
        }
    }

    $folders |
        Where-Object { $_ -and (Test-Path -LiteralPath $_) } |
        Select-Object -Unique
}

function Get-ScheduleOneInstalls {
    Get-SteamLibraryFolders |
        ForEach-Object { Join-Path $_ "steamapps\common" } |
        Where-Object { Test-Path -LiteralPath $_ } |
        ForEach-Object {
            Get-ChildItem -LiteralPath $_ -Directory -Filter "Schedule I*" |
                Where-Object { Test-Path -LiteralPath (Join-Path $_.FullName "Schedule I.exe") }
        } |
        Select-Object -ExpandProperty FullName -Unique
}

function Select-InstallPath {
    param(
        [string[]]$Candidates,
        [string[]]$PreferredNamePatterns
    )

    foreach ($pattern in $PreferredNamePatterns) {
        $match = $Candidates | Where-Object { (Split-Path $_ -Leaf) -like $pattern } | Select-Object -First 1
        if ($match) {
            return $match
        }
    }

    return $Candidates | Select-Object -First 1
}


if (!(Test-Path local.build.props)) {
    $installs = @(Get-ScheduleOneInstalls)
    if (!$Il2CppPath) { $Il2CppPath = Select-InstallPath $installs @('*public*','Schedule I') }
    if (!$Il2CppPath) { throw 'Specify -Il2CppPath or copy example.build.props to local.build.props.' }
    if (!$MonoPath) { $MonoPath = $Il2CppPath }
    [xml]$props = Get-Content -Raw example.build.props
    $group = $props.Project.PropertyGroup
    $group.LocalMonoDeploymentPath = $MonoPath
    $group.LocalIl2CppDeploymentPath = $Il2CppPath
    if ($MonoManaged) { $group.MonoAssembliesPath = $MonoManaged }
    else { $group.MonoAssembliesPath = '$(LocalMonoDeploymentPath)\Schedule I_Data\Managed' }
    $props.Save("$PSScriptRoot/local.build.props")
}
dotnet tool restore
if ($LASTEXITCODE) { throw 'Local compiler restore failed.' }
dotnet restore SamsonAI.csproj
if ($LASTEXITCODE) { throw 'Project restore failed.' }
dotnet msbuild SamsonAI.csproj -t:ValidateCompilerPaths,S1InteropCompilerValidate -p:S1InteropCompilerRuntime=Il2Cpp
if ($LASTEXITCODE) { throw 'Check the reference paths in local.build.props.' }
dotnet msbuild SamsonAI.csproj -t:S1InteropPrepareGameReferences -p:PrepareEditorReferences=true
if ($LASTEXITCODE) { throw 'Could not prepare Mono editor references.' }
