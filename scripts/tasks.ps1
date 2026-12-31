#requires -Version 7
param([ValidateSet('ci','build','clean','version','bump','package','verify','release')]$Task, $Part, $Channel)
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot)
. ./scripts/version.ps1
. ./scripts/changelog.ps1
$apiVersion = ([xml](Get-Content -Raw SamsonAI.csproj)).Project.ItemGroup.PackageReference.Where({$_.Include -eq "S1API.Forked"}).Version
$version = (Get-Content -Raw VERSION).TrimEnd([char[]]"`r`n")
$null = Read-Version $version

function Invoke-Build {
    [string[]]$flags = if ($Task -ne 'build') { @('--no-incremental') } else { @() }
    dotnet build ./SamsonAI.csproj -c DualRuntime -p:AutomateLocalDeployment=false @flags
    if ($LASTEXITCODE) { throw 'DualRuntime build failed.' }
}

function Test-Distributions {
    $null = Get-ReleaseNotes $version
    Invoke-Build
    . ./scripts/packages.ps1
    & ./scripts/syntax.ps1
    Test-Packages packages -CompareBuild
    & ./scripts/tests.ps1
}

switch ($Task) {
    version { $version }
    bump {
        $next = Step-Version $version $Part $Channel
        Set-Content VERSION $next -Encoding utf8
        "$version -> $next"
    }
    build { Invoke-Build }
    clean {
        dotnet clean SamsonAI.csproj -c DualRuntime
        if ($LASTEXITCODE) { throw 'Clean failed.' }
        $paths = @('obj/DualRuntime','bin/DualRuntime')
        $paths += Get-ChildItem obj -Directory -ErrorAction SilentlyContinue |
            Where-Object Name -Match '^(pack|test)-[a-f0-9]{8}(-[a-f0-9]{4}){3}-[a-f0-9]{12}$' |
            ForEach-Object { "obj/$($_.Name)" }
        foreach ($path in $paths) {
            if (Test-Path $path) {
                $resolved = (Resolve-Path -LiteralPath $path).Path
                if ($resolved -ne [IO.Path]::GetFullPath($path) -or (Get-Item $path).LinkType -or
                    (Get-Item (Split-Path $path)).LinkType) { throw "Unsafe clean path $path" }
                Remove-Item -LiteralPath $resolved -Force -Recurse
            }
        }
    }
    package {
        Invoke-Build
        . ./scripts/packages.ps1
        New-Packages
    }
    ci {
        $null = Get-ReleaseNotes $version
        if ($env:GITHUB_REF_TYPE -eq "tag") { $null = Read-ReleaseTag $env:GITHUB_REF_NAME $version }
        dotnet restore ./scripts/Validation.proj
        if ($LASTEXITCODE) { throw 'Metadata reader restore failed.' }
        . ./scripts/packages.ps1
        & ./scripts/syntax.ps1
        Test-Packages packages
        & ./scripts/tests.ps1
    }
    verify { Test-Distributions }
    release { . ./scripts/release.ps1 }
}
