param($Mono, $Native, $Game)
$ErrorActionPreference = 'Stop'
# The CLI's installation check assumes two fixed Steam layouts. Check the actual inputs here.
foreach ($dir in $Mono, $Native) {
    $file = Join-Path $dir Assembly-CSharp.dll
    if ([Reflection.AssemblyName]::GetAssemblyName($file).Name -cne 'Assembly-CSharp') { throw "Invalid $file" }
    Write-Host "$file SHA256 $((Get-FileHash -LiteralPath $file).Hash)"
}
$config = Get-Content -Raw -LiteralPath "$Game/MelonLoader/Dependencies/Il2CppAssemblyGenerator/Config.cfg"
$hash = (Get-FileHash -LiteralPath "$Game/GameAssembly.dll" -Algorithm SHA512).Hash
if ($config -notmatch ('GameAssemblyHash\s*=\s*"' + $hash + '"')) { throw 'Regenerate IL2CPP references in MelonLoader.' }
function Get-GameVersion($file) {
    $data = [Text.Encoding]::UTF8.GetString([IO.File]::ReadAllBytes($file))
    if ($data -notmatch '\b0\.4\.9(?:f\d+)?\b') { throw "Expected Schedule I 0.4.9 in $file" }
    $Matches[0]
}
$version = Get-GameVersion "$Game/Schedule I_Data/globalgamemanagers"
$metadata = Join-Path (Split-Path $Mono) globalgamemanagers
if (Test-Path -LiteralPath $metadata) {
    $monoVersion = Get-GameVersion $metadata
    if ($monoVersion -ne $version) { throw "Game versions differ ($monoVersion vs $version)." }
    Write-Host "Verified Schedule I $version for Mono and IL2CPP."
} else {
    Write-Host "IL2CPP $version. Mono patch unknown without adjacent globalgamemanagers. Check the source branch."
}
