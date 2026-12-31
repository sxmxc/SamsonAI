$identity = Get-Content -Raw -LiteralPath Utils/Constants.cs
if ($identity -cnotmatch 'public const string ModAuthor = "([^"]+)";') { throw 'Missing author in Constants.cs.' }
$author = $Matches[1]
$cache = (dotnet nuget locals global-packages --list --force-english-output) -replace "^global-packages: ", ""
if ($LASTEXITCODE) { throw 'Cannot locate the NuGet package cache.' }
$cecil = "$cache/mono.cecil/0.11.6/lib/netstandard2.0/Mono.Cecil.dll"
if (!(Test-Path -LiteralPath $cecil)) {
    dotnet restore ./scripts/Validation.proj
    if ($LASTEXITCODE) { throw 'Cannot restore the metadata reader.' }
}
Add-Type -Path $cecil
$outputs = @{
    Mono = 'bin/DualRuntime/Mono/netstandard2.1/SamsonAI_Mono.dll'
    Il2cpp = 'bin/DualRuntime/Il2Cpp/net6.0/SamsonAI_Il2cpp.dll'
}

function Test-PortableModule($module) {
    $calls = $module.GetType('<Module>').Methods.Body.Instructions.Operand.FullName
    $types = @($module.Types.FullName) + @($module.GetTypeReferences().FullName)
    if ($types -match 'S1InteropEventRepair' -or $calls -match 'EventRepair') {
        throw 'Machine-specific S1Interop event repairs detected. See S1Interop issue #5.'
    }
    # Inspect IL string literals only. The compiler also emits legitimate AuthoringSha256 metadata.
    $code = $module.GetTypes().Methods.Body.Instructions
    $events = $code | Where-Object {
        $_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.Name -match '^(add|remove)_' -and
        $_.Operand.DeclaringType.Namespace -match '^(Il2Cpp|UnityEngine)'
    }
    if ($events) { throw 'Native event usage requires reviewing the S1Interop issue #5 exclusion.' }
    $identities = $code | Where-Object {
        $_.OpCode.Name -eq 'ldstr' -and $_.Operand -match '^(?:[0-9a-f]{64}|[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12})$'
    }
    if ($identities) { throw 'Unexpected embedded hash or module identity. Review generated IL.' }
    $validation = $module.GetType('S1Interop.Compiler.Generated.S1InteropRuntimeCheck').Methods.Body.Instructions.Operand.FullName
    if (!($calls -match 'S1InteropRuntimeCheck::Initialize') -or !($validation -match 'S1InteropRuntimeContract::Validate')) {
        throw 'Missing S1Interop module validation.'
    }
}

function Test-Assembly($runtime, $file) {
    $asm = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Resolve-Path -LiteralPath $file).Path)
    try {
        $numeric = $version.Split('-')[0] + '.0'
        $attributes = @{}
        foreach ($a in $asm.CustomAttributes) { $attributes[$a.AttributeType.Name] = $a }
        $info = $attributes.MelonInfoAttribute.ConstructorArguments
        if ($asm.Name.Name -cne "SamsonAI_$runtime" -or $asm.Name.Version.ToString() -ne $numeric -or
            $attributes.AssemblyFileVersionAttribute.ConstructorArguments[0].Value -ne $numeric -or
            $attributes.AssemblyInformationalVersionAttribute.ConstructorArguments[0].Value -cne $version -or
            $info[0].Value.FullName -cne 'SamsonAI.Core' -or $info[1].Value -cne 'SamsonAI' -or
            $info[2].Value -cne $version -or $info[3].Value -cne $author -or
            $attributes.MelonGameAttribute.ConstructorArguments[1].Value -cne 'Schedule I') { throw "Wrong metadata in $file" }
        $resources = $asm.MainModule.Resources
        if ($resources.Count -ne 3) { throw "Unexpected embedded resources in $file" }
        foreach ($image in 'icon','orb','veil') {
            $resource = $resources | Where-Object Name -CEQ "SamsonAI.Resources.$image.png"
            $stream = $resource.GetResourceStream()
            try {
                if ((Get-FileHash -InputStream $stream).Hash -cne (Get-FileHash "Resources/$image.png").Hash) {
                    throw "Wrong $image resource in $file"
                }
            } finally { $stream.Dispose() }
        }
        $refs = $asm.MainModule.AssemblyReferences
        if ('OnMyTerms' -in $refs.Name) { throw 'Unexpected dependency on OnMyTerms.' }
        foreach ($name in 'Assembly-CSharp','0Harmony','MelonLoader','UnityEngine.CoreModule','S1API') {
            if ($name -cnotin $refs.Name) { throw "Missing $name in $file" }
        }
        $native = $runtime -eq 'Il2cpp'
        if ($native) { Test-PortableModule $asm.MainModule }
        # MelonLoader 0.7.5 serializes CompatibleDomains as an Int32 after the attribute prolog.
        $domain = [BitConverter]::ToInt32($attributes.MelonPlatformDomainAttribute.GetBlob(), 2)
        if ($domain -ne (1 + [int]$native) -or
            $attributes.MelonGameAttribute.ConstructorArguments[0].Value -cne 'TVGS' -or
            ($refs | Where-Object Name -eq S1API).Version.ToString() -ne ($apiVersion + ".0") -or
            ('S1Interop.Runtime' -in $refs.Name) -ne $native -or ('netstandard' -in $refs.Name) -eq $native -or
            ('Il2CppScheduleOne.Economy.Customer' -in $asm.MainModule.GetTypeReferences().FullName) -ne $native) {
            throw "Wrong runtime references in $file"
        }
    } finally { $asm.Dispose() }
}

function Test-Packages($root, [switch]$CompareBuild) {
    foreach ($runtime in $outputs.Keys) {
        $entry = "mods/SamsonAI_$runtime.dll"
        $file = Join-Path $root $entry
        Test-Assembly $runtime $file
        $hash = (Get-FileHash -LiteralPath $file).Hash
        if ($CompareBuild -and (Get-FileHash -LiteralPath $outputs[$runtime]).Hash -ne $hash) {
            throw "Stale $entry. Run just package after rebuilding the mod."
        }
        $zip = [IO.Compression.ZipFile]::OpenRead("$root/SamsonAI-$version-$runtime.zip")
        try {
            if ($zip.Entries.Count -ne 1 -or $zip.Entries[0].FullName -cne $entry) { throw "Expected only $entry" }
            $stream = $zip.Entries[0].Open()
            try {
                if ((Get-FileHash -InputStream $stream).Hash -ne $hash) { throw "Wrong ZIP contents for $entry" }
            } finally { $stream.Dispose() }
        } finally { $zip.Dispose() }
        if ($root -eq "packages") { Write-Host "Verified $root/$entry and $root/SamsonAI-$version-$runtime.zip" }
    }
}

function New-Packages {
    $stage = New-Item -ItemType Directory -Path "obj/pack-$([guid]::NewGuid())"
    try {
        $null = New-Item -ItemType Directory "$stage/mods"
        foreach ($runtime in $outputs.Keys) {
            Test-Assembly $runtime $outputs[$runtime]
            $entry = "mods/SamsonAI_$runtime.dll"
            Copy-Item -LiteralPath $outputs[$runtime] -Destination "$stage/$entry"
            $zip = [IO.Compression.ZipFile]::Open("$stage/SamsonAI-$version-$runtime.zip",'Create')
            try { $null = [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,"$stage/$entry",$entry) }
            finally { $zip.Dispose() }
        }
        Test-Packages $stage -CompareBuild
        $null = New-Item -ItemType Directory packages/mods -Force
        Copy-Item "$stage/mods/*.dll" packages/mods -Force
        Copy-Item "$stage/*.zip" packages -Force
        Test-Packages packages -CompareBuild
    } finally {
        if ($stage.Parent.FullName -eq (Resolve-Path obj).Path) { Remove-Item -LiteralPath $stage.FullName -Recurse -Force }
    }
}
