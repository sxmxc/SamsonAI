function Invoke-Git {
    $result = git @args
    if ($LASTEXITCODE) { throw "Git failed during $($args[0])." }
    $result
}
function Assert-Clean {
    if (Invoke-Git status --porcelain --untracked-files=all) { throw 'Commit or set aside changes before releasing.' }
}
if ((Invoke-Git rev-parse --is-inside-work-tree) -ne 'true') { throw 'Expected a Git working tree.' }
$branch = Invoke-Git symbolic-ref --quiet HEAD
if (!$branch.StartsWith('refs/heads/', [StringComparison]::Ordinal)) { throw 'Expected a local branch.' }
$head = Invoke-Git rev-parse --verify HEAD
$remote = @(Invoke-Git remote get-url --push --all origin)
if ($remote.Count -ne 1 -or [string]::IsNullOrWhiteSpace($remote[0])) { throw 'Expected one origin push URL.' }
Assert-Clean
$tag = "v$version"
$ref = "refs/tags/$tag"
. "$PSScriptRoot/changelog.ps1"
$null = Get-ReleaseNotes $version
foreach ($runtime in 'Il2cpp','Mono') {
    foreach ($asset in "packages/SamsonAI-$version-$runtime.zip","packages/mods/SamsonAI_$runtime.dll") {
        $tracked = Invoke-Git rev-parse --verify "${head}:$asset"
        if ($tracked -cne (Invoke-Git hash-object --no-filters '--' $asset)) { throw "Commit the exact $asset before release." }
    }
}
function Assert-UnusedTag {
    if ((Invoke-Git tag --list $tag) -or (Invoke-Git ls-remote --refs '--' $remote[0] $ref)) { throw "$tag already exists." }
}
Assert-UnusedTag
Test-Distributions
Assert-Clean
if ((Invoke-Git remote get-url --push --all origin) -cne $remote[0]) { throw 'Push URL changed during verification.' }
Assert-UnusedTag
if ((Invoke-Git rev-parse HEAD) -ne $head -or (Invoke-Git symbolic-ref HEAD) -ne $branch) { throw 'HEAD changed during verification.' }
Invoke-Git tag -a $tag $head -m "SamsonAI $version"
try {
    Invoke-Git -c push.followTags=false push --atomic --no-follow-tags '--' $remote[0] "${branch}:$branch" "${ref}:$ref"
} catch {
    throw "Local annotated $tag exists at $head. Push failed or unconfirmed. Inspect git ls-remote origin $branch $ref and local HEAD. If unchanged and remote tag absent, retry git push --atomic --no-follow-tags origin ${branch}:$branch ${ref}:$ref. No tags were deleted."
}
