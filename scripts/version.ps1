function Read-Version([string]$Value) {
    $n = '(0|[1-9][0-9]*)'
    if ($Value -cnotmatch "\A$n\.$n\.$n(?:-(alpha|beta)\.$n)?\z") { throw "Invalid version '$Value'" }
    [pscustomobject]@{ Major=[bigint]$Matches[1]; Minor=[bigint]$Matches[2]; Patch=[bigint]$Matches[3]
        Channel=$Matches[4]; Number=[bigint]$Matches[5] }
}

function Step-Version($Value, $Part, $Channel) {
    $v = Read-Version $Value
    if ($Channel -and ($Channel -cnotin 'alpha','beta' -or $Part -cnotin 'major','minor','patch')) {
        throw 'Only major, minor and patch take an optional alpha or beta.'
    }
    $number = 1
    switch -CaseSensitive ($Part) {
        major { $v.Major += 1; $v.Minor=0; $v.Patch=0 }
        minor { $v.Minor += 1; $v.Patch=0 }
        patch { $v.Patch += 1 }
        stable { if (!$v.Channel) { throw 'Already stable.' } }
        { $_ -cin 'alpha','beta' } {
            $Channel = $Part
            if (!$v.Channel) { $v.Patch += 1 }
            elseif ($v.Channel -eq $Part) { $number = $v.Number + 1 }
            elseif ($Part -eq 'alpha') { throw 'Cannot regress beta to alpha.' }
        }
        default { throw "Unknown bump '$Part'" }
    }
    $next = "$($v.Major).$($v.Minor).$($v.Patch)"
    if ($Channel) { $next += "-$Channel.$number" }
    $next
}
