param([string]$Temp)
$ErrorActionPreference = 'Stop'
$path = "$Temp/CHANGELOG.md"
foreach ($bad in 'v1','v1.2','v1.2.3-rc.1','v1.2.3-alpha','v1.2.3-preview.1','v1.2.3+build','version1.2.3','v1.2.4') {
    Assert-Rejected { Read-ReleaseTag $bad 1.2.3 }
}
foreach ($invalid in '## [Unreleased]',"## [1.2.3] - 2026-12-27","## [1.2.3] - 2026-12-27`nA`n## [1.2.3] - 2026-12-27`nB") {
    Set-Content $path $invalid
    Assert-Rejected { Get-ReleaseNotes 1.2.3 $path }
}
Assert-Rejected { Get-ReleaseNotes '1.2.3-rc.1' $path }
foreach ($newline in "`n","`r`n") {
    $body = "### Added${newline}${newline}- [SamsonAI](https://example.org)"
    Set-Content $path (@('## [Unreleased]','Next','## [1.2.3] - 2026-12-27',$body,'## [1.2.2] - 2026-12-01','Old') -join $newline)
    if ((Get-ReleaseNotes 1.2.3 $path) -cne $body) { throw 'Wrong changelog section.' }
}

# Isolate the publisher. The real CI checks are already running in the parent.
$null = New-Item -Type Directory "$Temp/scripts","$Temp/packages"
Copy-Item ./scripts/github-release.ps1,./scripts/version.ps1,./scripts/changelog.ps1 "$Temp/scripts"
Copy-Item ./SamsonAI.csproj $Temp
Set-Content "$Temp/scripts/tasks.ps1" 'if ($args[0] -ne "ci") { throw "Expected CI" }'
$state = @{}
function gh {
    Set-Variable -Scope 1 -Name LASTEXITCODE -Value 0
    if ($args[0] -eq 'api') {
        if ($args[1] -match '/commits/') { return 'checked' }
        return $state.Existing
    }
    if ($args[0] -ne 'release') { throw 'Unexpected gh command' }
    switch ($args[1]) {
        create {
            $state.Args = $args
            $state.Draft = $true
            $state.Notes = Get-Content -Raw $args[[array]::IndexOf($args,'--notes-file')+1]
        }
        view {
            # An unquoted comma list becomes an array that PowerShell expands for native gh.
            if ($args.Count -ne 7 -or $args[5] -cne '--json' -or
                $args[6] -isnot [string] -or $args[6] -cne 'assets,isDraft,isPrerelease') {
                throw 'gh release view expects one comma-separated --json argument.'
            }
            $files = @(foreach ($file in $state.Args[-2..-1]) {
                @{name=(Split-Path $file -Leaf); size=(Get-Item $file).Length; state='uploaded'}
            })
            if ($state.Partial) { $files = @($files[0]) }
            @{isDraft=$state.Draft; isPrerelease=($state.Args -contains '--prerelease'); assets=$files} | ConvertTo-Json -Depth 4
        }
        edit { $state.Edit = $args; $state.Draft = $false }
        default { throw 'Unexpected gh release action' }
    }
}
Push-Location
try {
    $publish = "$Temp/scripts/github-release.ps1"
    foreach ($v in '1.2.3-alpha.2','1.2.3-beta.1','1.2.3') {
        $state.Clear()
        Set-Content "$Temp/VERSION" $v
        Set-Content $path "## [$v] - 2026-12-27`nNotes for $v"
        foreach ($runtime in 'Il2cpp','Mono') { Set-Content "$Temp/packages/SamsonAI-$v-$runtime.zip" fixture }
        & $publish "v$v" checked owner/repo
        $preview = $v -ne '1.2.3'
        if ($state.Args[2] -cne "v$v" -or $state.Args -cnotcontains "SamsonAI v$v" -or
            $state.Args -notcontains '--draft' -or $state.Args -notcontains '--verify-tag' -or
            ($state.Args -contains '--prerelease') -ne $preview -or $state.Draft -or
            ($state.Edit -contains '--latest=false') -ne $preview -or
            $state.Notes -notlike "*Notes for $v*## Installation*S1API.Forked $apiVersion*") {
            throw "Wrong release metadata for $v"
        }
    }
    $state.Existing = 'v2.0.0'
    & $publish v1.2.3 checked owner/repo
    if ($state.Edit -notcontains '--latest=false') { throw 'Maintenance release marked latest.' }
    $state.Clear()
    $state.Existing = 'v1.2.3'
    Assert-Rejected { & $publish v1.2.3 checked owner/repo }
    Assert-Rejected { & $publish v1.2.3 moved owner/repo }
    if ($state.Args) { throw 'Attempted duplicate publication.' }
    $state.Clear()
    $state.Partial = $true
    Assert-Rejected { & $publish v1.2.3 checked owner/repo }
    if (!$state.Draft -or $state.Edit) { throw 'Published an incomplete draft.' }
} finally { Pop-Location }
Write-Host 'Changelog, tag, release notes and simulated GitHub lifecycle tests passed.'

# Exercise the local release command against simulated Git responses. Never
# invoke the user's Git executable, credentials or remotes from a test.
& {
    $probe = @{}
    function Test-Distributions { $probe.Checked = $true }
    function git {
        Set-Variable -Scope 1 -Name LASTEXITCODE -Value 0
        $command = $args -join ' '
        switch -Wildcard ($command) {
            'rev-parse --is-inside-work-tree' { return 'true' }
            'symbolic-ref *' { return 'refs/heads/test' }
            'rev-parse --verify head:*' { return 'blob' }
            'rev-parse *' { return 'head' }
            'hash-object *' { if ($probe.Stale) { return 'old' }; return 'blob' }
            'remote get-url *' { return 'local fixture' }
            'status *' { if ($probe.Dirty) { return 'dirty' }; return }
            'tag --list *' { if ($probe.Local) { return 'taken' }; return }
            'ls-remote *' { if ($probe.Remote) { return 'taken' }; return }
            'tag -a *' { $probe.Tag = $command; return }
            '-c push.followTags=false push *' { $probe.Push = $command; return }
            default { throw "Unexpected Git command $command" }
        }
    }
    foreach ($condition in 'Dirty','Stale','Local','Remote') {
        $probe.Clear()
        $probe[$condition] = $true
        Assert-Rejected { & "$PSScriptRoot/release.ps1" }
        if ($probe.Tag -or $probe.Push) { throw "Unsafe release for $condition." }
    }
    $probe.Clear()
    & "$PSScriptRoot/release.ps1"
    $ref = "refs/tags/v$version"
    if (!$probe.Checked -or $probe.Tag -cne "tag -a v$version head -m SamsonAI $version" -or
        $probe.Push -cne "-c push.followTags=false push --atomic --no-follow-tags -- local fixture refs/heads/test:refs/heads/test ${ref}:$ref") {
        throw "Incorrect tag or push for $version, got $($probe | ConvertTo-Json -Compress)"
    }
}
Write-Host 'Simulated local release checks passed.'
