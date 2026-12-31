#requires -Version 7
param([Parameter(Mandatory)][string]$Tag, [Parameter(Mandatory)][string]$Commit,
      [Parameter(Mandatory)][string]$Repository)
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot)
. ./scripts/version.ps1
. ./scripts/changelog.ps1
$version = (Get-Content -Raw VERSION).TrimEnd([char[]]"`r`n")
$parsed = Read-ReleaseTag $Tag $version
& ./scripts/tasks.ps1 ci
$apiVersion = ([xml](Get-Content -Raw SamsonAI.csproj)).Project.ItemGroup.PackageReference.Where({$_.Include -eq 'S1API.Forked'}).Version
$notes = Format-ReleaseNotes $version $apiVersion
$assets = foreach ($runtime in 'Il2cpp','Mono') {
    (Get-Item -LiteralPath "packages/SamsonAI-$version-$runtime.zip").FullName
}

function Invoke-GitHub {
    $result = gh @args
    if ($LASTEXITCODE) { throw "GitHub command failed. Check Releases for an existing release or incomplete draft for $Tag before retrying." }
    $result
}
function Assert-Revision {
    $sha = Invoke-GitHub api "repos/$Repository/commits/refs%2Ftags%2F$Tag" --jq .sha
    if ($sha -cne $Commit) { throw "$Tag no longer matches $Commit." }
}
function Assert-Assets([bool]$Draft) {
    $release = Invoke-GitHub release view $Tag --repo $Repository --json 'assets,isDraft,isPrerelease' | ConvertFrom-Json
    if ($release.isDraft -ne $Draft -or $release.isPrerelease -ne [bool]$parsed.Channel -or
        $release.assets.Count -ne 2) { throw "Unexpected release state for $Tag." }
    foreach ($path in $assets) {
        $file = Get-Item -LiteralPath $path
        $item = @($release.assets | Where-Object name -CEQ $file.Name)
        if ($item.Count -ne 1 -or $item[0].size -ne $file.Length -or $item[0].state -ne 'uploaded') {
            throw "Incomplete upload of $path. Inspect $Tag on GitHub."
        }
    }
}
Assert-Revision
$existing = Invoke-GitHub api "repos/$Repository/releases?per_page=100" --paginate --jq '.[].tag_name'
if ($Tag -cin $existing) { throw "Release or draft for $Tag already exists. Inspect it before retrying." }
$file = New-TemporaryFile
try {
    Set-Content -LiteralPath $file.FullName -Value $notes -Encoding utf8
    $flags = @()
    if ($parsed.Channel) { $flags = @('--prerelease') }
    Invoke-GitHub release create $Tag --repo $Repository --verify-tag --draft --title "SamsonAI $Tag" --notes-file $file.FullName @flags @assets
    Assert-Assets $true
    Assert-Revision
    $latest = !$parsed.Channel
    foreach ($previous in $existing) {
        if ($previous -cmatch '^v(\d+\.\d+\.\d+)$' -and [version]$Matches[1] -gt [version]$version.Split('-')[0]) { $latest = $false }
    }
    Invoke-GitHub release edit $Tag --repo $Repository --draft=false "--latest=$($latest.ToString().ToLowerInvariant())"
    Assert-Assets $false
} finally {
    Remove-Item -LiteralPath $file.FullName
}
