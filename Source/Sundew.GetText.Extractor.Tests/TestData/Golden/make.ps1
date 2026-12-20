<#
.SYNOPSIS
    Writes the golden PO files of this folder again with GNU gettext's msgmerge and msgcat (README.txt, spec 12.5).

.DESCRIPTION
    Runs the probes w1 to w9 on their inputs and writes the outputs listed in outputs.txt (and w8/fzo.po), with LC_ALL=C except for
    w1/m1-locale.po. Then records the version of msgmerge in version.txt. After updating Gettext.Tools, run it and then PoRoundTripTest:
    a difference shows how the new gettext lays out PO files.
    Stops at the first failure with a non-zero exit code.

.PARAMETER Gettext
    The folder of msgmerge and msgcat; by default bin of the newest Gettext.Tools in the NuGet package folder.
#>
[CmdletBinding()]
param(
    [string]$Gettext
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if (-not $Gettext) {
    $packages = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $HOME '.nuget/packages' }
    $newest = Get-ChildItem (Join-Path $packages 'gettext.tools') -Directory |
        Where-Object { $_.Name -notmatch '-' } |
        Sort-Object { [version]$_.Name } |
        Select-Object -Last 1
    if (-not $newest) {
        throw "Gettext.Tools is not in $packages; pass -Gettext."
    }

    $Gettext = Join-Path $newest.FullName 'tools/bin'
}

$suffix = if ($IsWindows -or $env:OS -eq 'Windows_NT') { '.exe' } else { '' }
$msgmerge = Join-Path $Gettext ('msgmerge' + $suffix)
$msgcat = Join-Path $Gettext ('msgcat' + $suffix)

function Invoke-Gettext([string]$Tool, [string[]]$Arguments, [string]$Locale = 'C') {
    $previous = $env:LC_ALL
    try {
        if ($Locale) { $env:LC_ALL = $Locale } else { Remove-Item Env:LC_ALL -ErrorAction SilentlyContinue }
        & $Tool @Arguments
        if ($LASTEXITCODE -ne 0) {
            throw "$Tool $Arguments failed with exit code $LASTEXITCODE."
        }
    }
    finally {
        $env:LC_ALL = $previous
    }
}

Push-Location $PSScriptRoot
try {
    Invoke-Gettext $msgmerge @('--quiet', '--previous', '-o', 'w1/m1.po', 'w1/da.po', 'w1/t.pot')
    Invoke-Gettext $msgmerge @('--quiet', '--previous', '-o', 'w1/m1-locale.po', 'w1/da.po', 'w1/t.pot') -Locale $null
    Invoke-Gettext $msgmerge @('--quiet', '--previous', '-o', 'w1/m2.po', 'w1/m1.po', 'w1/t.pot')
    Invoke-Gettext $msgcat @('-o', 'w1/c1.po', 'w1/m1.po')
    Invoke-Gettext $msgmerge @('--quiet', '--previous', '-o', 'w2/m.po', 'w2/da.po', 'w2/t.pot')
    Invoke-Gettext $msgmerge @('--quiet', '--previous', '-o', 'w2/m2.po', 'w2/m.po', 'w2/t.pot')
    Invoke-Gettext $msgmerge @('--quiet', '--previous', '-o', 'w3/m.po', 'w3/da.po', 'w3/t.pot')
    Invoke-Gettext $msgmerge @('--quiet', '--previous', '-o', 'w5/fm.po', 'w5/f.po', 'w5/f.pot')
    Invoke-Gettext $msgcat @('-o', 'w6/out.po', 'w6/in.po')
    Invoke-Gettext $msgcat @('-o', 'w6/out2.po', 'w6/in2.po')
    Invoke-Gettext $msgcat @('-o', 'w6/out3.po', 'w6/in3.po')
    Invoke-Gettext $msgmerge @('--quiet', '--previous', '-o', 'w7/m.po', 'w7/da.po', 'w7/t.pot')
    Invoke-Gettext $msgcat @('-o', 'w8/out.po', 'w8/in.po')
    Invoke-Gettext $msgcat @('-o', 'w8/bdo.po', 'w8/bd.po')
    Invoke-Gettext $msgcat @('-o', 'w8/nwo.po', 'w8/nw.po')
    Invoke-Gettext $msgcat @('--sort-output', '-o', 'w8/flo.po', 'w8/fl.po')
    Invoke-Gettext $msgcat @('-o', 'w8/allo.po', 'w8/all.po')
    Invoke-Gettext $msgcat @('-o', 'w8/fzo.po', 'w8/fz.po')
    Invoke-Gettext $msgmerge @('--quiet', '--previous', '-o', 'w8/fzm.po', 'w8/fz.po', 'w8/fz.pot')
    Invoke-Gettext $msgmerge @('--quiet', '--previous', '-o', 'w9/m.po', 'w9/da.po', 'w9/t.pot')
    $version = (& $msgmerge --version | Select-Object -First 1)
    Set-Content -Path 'version.txt' -Value $version -Encoding utf8NoBOM
    Write-Host "Wrote the golden files with $version from $Gettext."
}
finally {
    Pop-Location
}
