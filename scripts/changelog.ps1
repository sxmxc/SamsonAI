function Read-ReleaseTag([string]$Tag, [string]$Version) {
    $parsed = Read-Version $Version
    if ($Tag -cne "v$Version") { throw "Tag '$Tag' does not match v$Version." }
    $parsed
}

function Get-ReleaseNotes([string]$Version, [string]$Path = "$PSScriptRoot/../CHANGELOG.md") {
    $null = Read-Version $Version
    $sections = (Get-Content -Raw -LiteralPath $Path) -csplit '(?m)^##[ \t]+'
    $heading = '\A\[' + [regex]::Escape($Version) + '\](?=\s|\z)'
    $entries = @($sections | Select-Object -Skip 1 | Where-Object { $_ -cmatch $heading })
    if ($entries.Count -ne 1) { throw "Expected one [$Version] section in $Path." }
    $title, $body = $entries[0] -split '\r?\n', 2
    if ($title -cnotmatch ' - (\d{4}-\d{2}-\d{2})$') { throw "Missing ISO date for $Version." }
    $null = [datetime]::ParseExact($Matches[1], 'yyyy-MM-dd', [cultureinfo]::InvariantCulture)
    if ([string]::IsNullOrWhiteSpace($body)) { throw "Empty changelog for $Version." }
    $body.Trim()
}

function Format-ReleaseNotes($Version, $ApiVersion) {
    @"
## What's changed

$(Get-ReleaseNotes $Version)

## Installation

This build targets Schedule I 0.4.9f5. Back up your save. Enable SamsonAI in the phone app after setting your preferences.

1. Install [MelonLoader](https://github.com/LavaGang/MelonLoader/releases) (0.7.5 reference).
2. Extract all of [S1API.Forked $ApiVersion](https://github.com/ifBars/S1API/releases/tag/v$ApiVersion) beside Schedule I.exe, including Plugins and UserLibs. IL2CPP needs S1Interop.Runtime.dll.
3. Remove any previous SamsonAI DLL from Mods. Extract **one** ZIP from the table below beside Schedule I.exe.

| Steam branch | Download |
| --- | --- |
| Default (IL2CPP) | SamsonAI-$Version-Il2cpp.zip |
| Alternate (Mono) | SamsonAI-$Version-Mono.zip |

## Compatibility

Automation runs on the host. Joining clients schedule manually. On My Terms is optional. Avoid other auto-accept mods. A rejected counteroffer costs you the request. Check stock yourself and deliver every order. Live co-op and both runtime layouts need playtesting.
"@
}
