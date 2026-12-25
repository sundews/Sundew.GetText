<#
.SYNOPSIS
    Packs Sundew.GetText and builds the consumers in Sundew.GetText.Development.SampleConsumers against the package.

.DESCRIPTION
    Proves the package the way a consumer gets it: build/ props and targets, the analyzer path, catalog embedding, netstandard2.1 C# 10
    libraries with and without PolySharp (the polyfills of ModuleInitializerAttribute and CallerArgumentExpressionAttribute), the error
    SGT1003 below C# 10, the count of an interpolated plural, and that a project referencing the package only transitively gets no
    generated Texts. The .po catalogs of App and Lib are compiled by the package's build target (msgfmt -c from Gettext.Tools, which is
    restored from nuget.org) into obj and embedded; a second build runs no msgfmt, and a broken .po fails with SGT2004 at its line. The
    target's tasks come from the packed tasks/netstandard2.0/Sundew.GetText.BuildTask.dll (no inline task), which adds no dependency.
    dotnet build loads them in the build node; Visual Studio's .NET Framework MSBuild, when it is installed, is checked to run them in an
    external task host (TaskHostFactory) when a .po changed and to start none when nothing changed.
    Small libraries prove the edges of the build target: a folder name outside the ANSI code page, a .po outside the project, an error
    msgfmt writes over two lines, a committed .mo that a .po also compiles (SGT2005), and the errors SGT2003, SGT2006, SGT2007 and SGT2008,
    and SGT2009 for a .po that does not exist, is a folder or cannot be read, which fails at once instead of leaving msgfmt waiting. Those that
    also apply to SundewGetTextPoCatalogs=Embed are checked in both modes. A .po whose translations write their own formats builds without
    diagnostics and shows them, a wrong name in it is still SGT2004, and a format for Python is SGT2010 at its line. Another proves that the analyzer gets the project's SundewGetTextAlias
    items: a declared wrapper method needs no #pragma, and its calls are checked. Two applications share a library whose package declares the
    wrapper with Generate="true": each gets a wrapper of its own and shows its own translation, and a call of the library's wrapper instead is
    reported (SGT0012).
    The modes: by default Debug and Release builds embed the .mo files and need gettext. A Directory.Build.props.user as the README shows it
    makes the Debug build embed the .po files and where they lie, without gettext; a continuous integration build leaves the paths out, and
    deleting the file brings the .mo files back, each without a clean.
    Everything is written to artifacts/e2e (deleted at the end); neither the global package folder nor the Local-SPP feed is used.
    Stops at the first failure with a non-zero exit code.

.PARAMETER Configuration
    The configuration to pack and build.

.PARAMETER Keep
    Keeps artifacts/e2e for inspection.
#>
[CmdletBinding()]
param(
    [string]$Configuration = 'Debug',
    [switch]$Keep
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$source = Split-Path -Parent $PSScriptRoot
$e2e = Join-Path $source 'artifacts/e2e'
$feed = Join-Path $e2e 'feed'
$work = Join-Path $e2e 'work'
$packages = Join-Path $e2e 'packages'
$version = '0.0.0-e2e.' + [DateTime]::UtcNow.ToString('yyyyMMddHHmmss')
# Set on the machine of a developer who edits translations, it would replace the default this script checks.
$poCatalogsBefore = $env:SundewGetTextPoCatalogs
$env:SundewGetTextPoCatalogs = $null
$sppPackages = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Sundew.Packaging.Publish/packages'

function Assert([bool]$condition, [string]$message) {
    if (-not $condition) {
        throw "Package test failed: $message"
    }

    Write-Host "ok   $message"
}

function Invoke-Native([string]$description, [scriptblock]$command) {
    Write-Host "---- $description"
    & $command
    if ($LASTEXITCODE -ne 0) {
        throw "Package test failed: $description exited with $LASTEXITCODE"
    }
}

# The names of the files the Sundew.GetText generator wrote under a project's obj folder (EmitCompilerGeneratedFiles).
function Get-GeneratedBySundew([string]$obj) {
    return @(Get-ChildItem $obj -Recurse -File -Filter '*.g.cs' | Where-Object FullName -like '*Sundew.GetText.Generator*' | ForEach-Object Name)
}

# The names of the embedded resources of an assembly, read in another process, so the file is not locked. Base64, so the names reach this process
# whatever the console code page.
function Get-Resources([string]$dll) {
    $names = @(pwsh -NoProfile -Command "[Reflection.Assembly]::LoadFile('$dll').GetManifestResourceNames() | ForEach-Object { [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes(`$_)) }")
    if ($LASTEXITCODE -ne 0) {
        throw "Package test failed: the resources of $dll could not be read"
    }

    return @($names | ForEach-Object { [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($_)) } | Sort-Object)
}

function Get-ResourceText([string]$dll, [string]$name) {
    $text = pwsh -NoProfile -Command "`$s = [Reflection.Assembly]::LoadFile('$dll').GetManifestResourceStream('$name'); `$m = [IO.MemoryStream]::new(); `$s.CopyTo(`$m); [Convert]::ToBase64String(`$m.ToArray())"
    if ($LASTEXITCODE -ne 0) {
        throw "Package test failed: the resource $name of $dll could not be read"
    }

    return [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($text))
}

function Get-SppFiles {
    if (Test-Path $sppPackages) {
        return @(Get-ChildItem $sppPackages -Recurse -File | ForEach-Object FullName)
    }

    return @()
}

$sppBefore = Get-SppFiles
$exitCode = 0
try {
    if (Test-Path $e2e) {
        Remove-Item $e2e -Recurse -Force
    }

    # 1. Pack with a unique version, so no cached copy is reused.
    Invoke-Native "dotnet pack $version" {
        dotnet pack (Join-Path $source 'Sundew.GetText/Sundew.GetText.csproj') -c $Configuration -nodeReuse:false --disable-build-servers -p:SppDisable=true "-p:Version=$version" -o $feed
    }

    # 5. The package contents.
    $nupkg = Join-Path $feed "Sundew.GetText.$version.nupkg"
    Assert (Test-Path $nupkg) "the package Sundew.GetText.$version.nupkg exists"
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [System.IO.Compression.ZipFile]::OpenRead($nupkg)
    try {
        $entries = @($zip.Entries | ForEach-Object FullName)
        $nuspecEntry = $zip.Entries | Where-Object FullName -eq 'Sundew.GetText.nuspec'
        $reader = [System.IO.StreamReader]::new($nuspecEntry.Open())
        try {
            [xml]$nuspec = $reader.ReadToEnd()
        }
        finally {
            $reader.Dispose()
        }

        $generatorPath = Join-Path $e2e 'Sundew.GetText.Generator.dll'
        $generatorEntry = $zip.Entries | Where-Object FullName -eq 'analyzers/dotnet/cs/Sundew.GetText.Generator.dll'
        if ($generatorEntry) {
            [System.IO.Compression.ZipFileExtensions]::ExtractToFile($generatorEntry, $generatorPath, $true)
        }
        $targetsEntry = $zip.Entries | Where-Object FullName -eq 'build/Sundew.GetText.targets'
        $reader = [System.IO.StreamReader]::new($targetsEntry.Open())
        try {
            $targetsText = $reader.ReadToEnd()
        }
        finally {
            $reader.Dispose()
        }

        $taskPath = Join-Path $e2e 'Sundew.GetText.BuildTask.dll'
        $taskEntry = $zip.Entries | Where-Object FullName -eq 'tasks/netstandard2.0/Sundew.GetText.BuildTask.dll'
        if ($taskEntry) {
            [System.IO.Compression.ZipFileExtensions]::ExtractToFile($taskEntry, $taskPath, $true)
        }
    }
    finally {
        $zip.Dispose()
    }

    Assert ($entries -contains 'analyzers/dotnet/cs/Sundew.GetText.Generator.dll') 'the generator is packed in analyzers/dotnet/cs'
    Assert ($entries -contains 'build/Sundew.GetText.props') 'build/Sundew.GetText.props is packed'
    Assert ($entries -contains 'build/Sundew.GetText.targets') 'build/Sundew.GetText.targets is packed'
    Assert (-not ($entries | Where-Object { $_ -like 'buildTransitive/*' })) 'nothing is packed in buildTransitive/'
    $dependencies = @($nuspec.SelectNodes("//*[local-name()='dependency']") | ForEach-Object { $_.GetAttribute('id') })
    Assert (-not ($dependencies | Where-Object { $_ -like '*Generator*' })) "no generator package dependency ($($dependencies -join ', '))"
    Assert (-not ($dependencies -contains 'System.Text.Encoding.CodePages')) "no System.Text.Encoding.CodePages dependency: code pages are opt in ($($dependencies -join ', '))"
    Assert ((@($dependencies | Sort-Object -Unique) -join ',') -eq 'Sundew.Base.Notifications') "the only package dependency is Sundew.Base.Notifications: the task assembly adds none ($($dependencies -join ', '))"

    # The build target's tasks are compiled into tasks/netstandard2.0, which the targets load; no inline task is left to compile at build time.
    Assert ($entries -contains 'tasks/netstandard2.0/Sundew.GetText.BuildTask.dll') 'the build tasks are packed in tasks/netstandard2.0'
    Assert (@($entries | Where-Object { $_ -like 'tasks/*' }).Count -eq 1) "nothing else is packed in tasks/ ($(@($entries | Where-Object { $_ -like 'tasks/*' }) -join ', '))"
    Assert (-not $targetsText.Contains('RoslynCodeTaskFactory')) 'build/Sundew.GetText.targets has no RoslynCodeTaskFactory (inline) task'
    Assert ($targetsText.Contains('$(MSBuildThisFileDirectory)..\tasks\netstandard2.0\Sundew.GetText.BuildTask.dll')) 'build/Sundew.GetText.targets loads the tasks from ..\tasks\netstandard2.0'
    # NU5100 (an assembly outside lib/) is suppressed for the task assembly, so lib/ is checked here: the library and its documentation only.
    $lib = @($entries | Where-Object { $_ -like 'lib/*' })
    $unexpectedLib = @($lib | Where-Object { $_ -notmatch '^lib/[^/]+/Sundew\.GetText\.(dll|xml)$' })
    Assert ($lib.Count -gt 0 -and $unexpectedLib.Count -eq 0) "lib/ holds only Sundew.GetText.dll and Sundew.GetText.xml per target framework ($($unexpectedLib -join ', '))"
    # Only the MSBuild that loads the tasks supplies their references; read in another process, so the file is not locked.
    $taskReferences = @(pwsh -NoProfile -Command "[Reflection.Assembly]::LoadFile('$taskPath').GetReferencedAssemblies() | ForEach-Object { `$_.Name }" | Sort-Object)
    if ($LASTEXITCODE -ne 0) {
        throw "Package test failed: the task assembly's references could not be read"
    }

    Assert (($taskReferences -join ',') -eq 'Microsoft.Build.Framework,Microsoft.Build.Utilities.Core,netstandard') "the task assembly references only netstandard and MSBuild ($($taskReferences -join ', '))"

    # The generator must load in Visual Studio: Roslyn 4.14 at most and no System.Collections.Immutable 11. Read in another process, so the file is not locked.
    $references = pwsh -NoProfile -Command "[Reflection.Assembly]::LoadFile('$generatorPath').GetReferencedAssemblies() | ForEach-Object { `$_.Name + ' ' + `$_.Version }"
    if ($LASTEXITCODE -ne 0) {
        throw "Package test failed: the generator's references could not be read"
    }

    $codeAnalysis = @($references | Where-Object { $_ -like 'Microsoft.CodeAnalysis *' -or $_ -like 'Microsoft.CodeAnalysis.CSharp *' })
    Assert ($codeAnalysis.Count -gt 0 -and -not ($codeAnalysis | Where-Object { $_ -notlike '* 4.14.0.0' })) "the generator references Microsoft.CodeAnalysis 4.14.0.0 ($($codeAnalysis -join ', '))"
    $immutable = @($references | Where-Object { $_ -like 'System.Collections.Immutable *' })
    Assert (-not ($immutable | Where-Object { [version]($_ -split ' ')[1] -ge [version]'10.0.0.0' })) "the generator references System.Collections.Immutable 9.0 at most ($($immutable -join ', '))"

    # 2. A copy of the consumers with a NuGet.config of its own: the folder feed for Sundew.GetText, nuget.org for the rest.
    Copy-Item (Join-Path $source 'Sundew.GetText.Development.SampleConsumers') $work -Recurse
    $nugetConfig = @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <config>
    <add key="globalPackagesFolder" value="$packages" />
  </config>
  <packageSources>
    <clear />
    <add key="e2e" value="$feed" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" protocolVersion="3" />
  </packageSources>
  <packageSourceMapping>
    <clear />
    <packageSource key="e2e">
      <package pattern="Sundew.GetText" />
      <package pattern="Edges.*" />
    </packageSource>
    <packageSource key="nuget.org">
      <package pattern="*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
"@
    Set-Content -Path (Join-Path $work 'NuGet.config') -Value $nugetConfig -Encoding utf8

    # 3. Build and run.
    $properties = @("-p:SundewGetTextVersion=$version", "-p:RestorePackagesPath=$packages", '-p:SppDisable=true')
    $libLog = Join-Path $e2e 'lib.log'
    Invoke-Native 'build Lib (netstandard2.1, C# 10, PolySharp)' {
        dotnet build (Join-Path $work 'Lib/Lib.csproj') -c $Configuration -nodeReuse:false --disable-build-servers -warnaserror @properties "-flp:logfile=$libLog;verbosity=normal"
    }

    $libWarnings = @([regex]::Matches((Get-Content $libLog -Raw), 'warning ([A-Z]+\d+)') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique)
    Assert ($libWarnings.Count -eq 0) "Lib has no warnings ($($libWarnings -join ', '))"
    $libGenerated = @(Get-GeneratedBySundew (Join-Path $work 'Lib/obj'))
    Assert (-not ($libGenerated | Where-Object { $_ -in 'ModuleInitializerAttribute.g.cs', 'CallerArgumentExpressionAttribute.g.cs' })) "Sundew.GetText generates no polyfill for Lib: PolySharp does ($($libGenerated -join ', '))"

    $libNoPolySharpLog = Join-Path $e2e 'libnopolysharp.log'
    Invoke-Native 'build LibNoPolySharp (netstandard2.1, C# 10, no PolySharp)' {
        dotnet build (Join-Path $work 'LibNoPolySharp/LibNoPolySharp.csproj') -c $Configuration -nodeReuse:false --disable-build-servers -warnaserror @properties "-flp:logfile=$libNoPolySharpLog;verbosity=normal"
    }

    $libNoPolySharpWarnings = @([regex]::Matches((Get-Content $libNoPolySharpLog -Raw), 'warning ([A-Z]+\d+)') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique)
    Assert ($libNoPolySharpWarnings.Count -eq 0) "LibNoPolySharp has no warnings ($($libNoPolySharpWarnings -join ', '))"
    $libNoPolySharpGenerated = @(Get-GeneratedBySundew (Join-Path $work 'LibNoPolySharp/obj'))
    foreach ($polyfill in 'ModuleInitializerAttribute.g.cs', 'CallerArgumentExpressionAttribute.g.cs', 'Microsoft.CodeAnalysis.EmbeddedAttribute.g.cs') {
        Assert ($libNoPolySharpGenerated -contains $polyfill) "Sundew.GetText generates $polyfill for LibNoPolySharp"
    }

    # A friend (InternalsVisibleTo) of both libraries cannot bind to their embedded polyfills, so it gets its own.
    $libFriendLog = Join-Path $e2e 'libfriend.log'
    Invoke-Native 'build LibFriend (netstandard2.1, C# 10, no PolySharp, InternalsVisibleTo from Lib and LibNoPolySharp)' {
        dotnet build (Join-Path $work 'LibFriend/LibFriend.csproj') -c $Configuration -nodeReuse:false --disable-build-servers -warnaserror @properties "-flp:logfile=$libFriendLog;verbosity=normal"
    }

    $libFriendWarnings = @([regex]::Matches((Get-Content $libFriendLog -Raw), 'warning ([A-Z]+\d+)') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique)
    Assert ($libFriendWarnings.Count -eq 0) "LibFriend has no warnings ($($libFriendWarnings -join ', '))"
    $libFriendGenerated = @(Get-GeneratedBySundew (Join-Path $work 'LibFriend/obj'))
    foreach ($polyfill in 'ModuleInitializerAttribute.g.cs', 'CallerArgumentExpressionAttribute.g.cs', 'Microsoft.CodeAnalysis.EmbeddedAttribute.g.cs') {
        Assert ($libFriendGenerated -contains $polyfill) "Sundew.GetText generates $polyfill for LibFriend"
    }

    # Below C# 10 the build fails with SGT1003 alone. A non-zero exit code is expected, so this runs outside Invoke-Native.
    $csharp9Log = Join-Path $e2e 'csharp9.log'
    Write-Host '---- build CSharp9 (netstandard2.1, C# 9; expected to fail with SGT1003)'
    dotnet build (Join-Path $work 'CSharp9/CSharp9.csproj') -c $Configuration -nodeReuse:false --disable-build-servers @properties "-flp:logfile=$csharp9Log;verbosity=normal" | Out-Null
    $csharp9ExitCode = $LASTEXITCODE
    $csharp9LogText = Get-Content $csharp9Log -Raw
    Assert ($csharp9ExitCode -ne 0) "the CSharp9 build fails (exit code $csharp9ExitCode)"
    Assert ($csharp9LogText -match 'error SGT1003: Sundew\.GetText requires C# 10 or later') 'CSharp9 reports error SGT1003 (requires C# 10 or later)'
    $csharp9Errors = @([regex]::Matches($csharp9LogText, 'error ([A-Z]+\d+)') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique)
    Assert (($csharp9Errors -join ',') -eq 'SGT1003') "CSharp9 has no other error ($($csharp9Errors -join ', '))"

    $appLog = Join-Path $e2e 'app.log'
    Invoke-Native 'build App (net10.0)' {
        dotnet build (Join-Path $work 'App/App.csproj') -c $Configuration -nodeReuse:false --disable-build-servers -warnaserror @properties "-flp:logfile=$appLog;verbosity=normal"
    }

    # The build target compiled each .po with msgfmt -c into obj; nothing was written next to the .po.
    $compiled = @(Select-String -Path $libLog, $appLog -Pattern 'Sundew\.GetText: msgfmt -c (.+) -> (.+)$' | ForEach-Object { [IO.Path]::GetFileName($_.Matches[0].Groups[1].Value.Trim()) } | Sort-Object -Unique)
    Assert (($compiled -join ',') -eq 'App.po,Lib.po') "the Lib and App builds compiled Lib.po and App.po with msgfmt ($($compiled -join ', '))"
    $appMo = Join-Path $work "App/obj/$Configuration/net10.0/SundewGetText/Locales/da/App.mo"
    $libMo = Join-Path $work "Lib/obj/$Configuration/netstandard2.1/SundewGetText/Locales/da/Lib.mo"
    Assert ((Test-Path $appMo) -and (Test-Path $libMo)) 'the compiled .mo files are in obj (SundewGetText/Locales/da)'
    Assert (-not (Get-ChildItem $work -Recurse -File -Filter '*.mo' | Where-Object FullName -notmatch '[\\/]obj[\\/]|[\\/]bin[\\/]')) 'no .mo is written next to a .po'
    # Gettext.Tools is restored for App, so its msgunfmt is there; the check is never skipped.
    $msgunfmt = Join-Path $packages 'gettext.tools/1.0.0/tools/bin/msgunfmt.exe'
    Assert (Test-Path $msgunfmt) "msgunfmt is restored with Gettext.Tools ($msgunfmt)"
    $appMoPo = Join-Path $e2e 'App.msgunfmt.po'
    $lcAll = $env:LC_ALL
    try {
        $env:LC_ALL = 'C'
        Invoke-Native 'msgunfmt App.mo' {
            & $msgunfmt $appMo -o $appMoPo
        }
    }
    finally {
        $env:LC_ALL = $lcAll
    }

    $appMoText = [IO.File]::ReadAllText($appMoPo).Replace("`r`n", "`n")
    Assert ($appMoText.Contains("msgctxt `"Menu`"`nmsgid `"Open`"`nmsgstr `"Åbn menu`"")) 'msgunfmt of App.mo holds the Danish texts of App.po'
    Assert (-not $appMoText.Contains('{done} of {total} file')) 'App.mo leaves out the untranslated entries'

    # Incremental: a second build runs no msgfmt.
    $appLog2 = Join-Path $e2e 'app2.log'
    Invoke-Native 'build App again (incremental)' {
        dotnet build (Join-Path $work 'App/App.csproj') -c $Configuration -nodeReuse:false --disable-build-servers -warnaserror @properties "-flp:logfile=$appLog2;verbosity=normal"
    }

    Assert (-not (Select-String -Path $appLog2 -Pattern 'Sundew\.GetText: msgfmt -c' -Quiet)) 'the second build runs no msgfmt'

    Invoke-Native 'run App' {
        dotnet run --project (Join-Path $work 'App/App.csproj') -c $Configuration --no-build
    }

    Invoke-Native 'build Indirect (net10.0, App only)' {
        dotnet build (Join-Path $work 'Indirect/Indirect.csproj') -c $Configuration -nodeReuse:false --disable-build-servers -warnaserror @properties
    }

    Invoke-Native 'run Indirect' {
        dotnet run --project (Join-Path $work 'Indirect/Indirect.csproj') -c $Configuration --no-build
    }

    $indirectGenerated = @(Get-ChildItem (Join-Path $work 'Indirect/obj') -Recurse -File -Filter '*.g.cs' | Where-Object FullName -like '*Sundew.GetText.Generator*')
    Assert (-not ($indirectGenerated | Where-Object Name -eq 'Texts.g.cs')) "no Texts.g.cs is generated for Indirect ($($indirectGenerated.Count) generated files)"

    # 4. The catalog is embedded in App.dll under its relative path, and no satellite assembly is built.
    $appOutput = Join-Path $work "App/bin/$Configuration/net10.0"
    Assert (-not (Test-Path (Join-Path $appOutput 'da'))) 'App has no da/ satellite folder'
    $appDll = Join-Path $appOutput 'App.dll'
    $resources = pwsh -NoProfile -Command "[Reflection.Assembly]::LoadFile('$appDll').GetManifestResourceNames()"
    if ($LASTEXITCODE -ne 0) {
        throw "Package test failed: the resources of App.dll could not be read"
    }

    Assert (@($resources) -contains 'Sundew.GetText.Catalogs/Locales/da/App.mo') "App.dll embeds Sundew.GetText.Catalogs/Locales/da/App.mo ($($resources -join ', '))"
    $embedded = pwsh -NoProfile -Command "`$s = [Reflection.Assembly]::LoadFile('$appDll').GetManifestResourceStream('Sundew.GetText.Catalogs/Locales/da/App.mo'); `$m = [IO.MemoryStream]::new(); `$s.CopyTo(`$m); [Convert]::ToBase64String(`$m.ToArray())"
    Assert ($embedded -eq [Convert]::ToBase64String([IO.File]::ReadAllBytes($appMo))) 'the embedded App.mo is the one msgfmt compiled into obj'
    $libDll = Join-Path $appOutput 'Lib.dll'
    $libResources = pwsh -NoProfile -Command "[Reflection.Assembly]::LoadFile('$libDll').GetManifestResourceNames()"
    Assert (@($libResources) -contains 'Sundew.GetText.Catalogs/Locales/da/Lib.mo') "Lib.dll embeds Sundew.GetText.Catalogs/Locales/da/Lib.mo ($($libResources -join ', '))"

    # 4a. Where the tasks run. .NET MSBuild loads them in the build node; .NET Framework MSBuild (Visual Studio), whose reused nodes bind the
    # task assembly by its simple name and would go on running an older package's tasks, runs them with TaskHostFactory.
    $coreFactory = @(dotnet msbuild (Join-Path $work 'App/App.csproj') -nologo -nodeReuse:false --disable-build-servers -getProperty:_SundewGetTextTaskFactory @properties)
    Assert ($LASTEXITCODE -eq 0 -and ($coreFactory -join '') -eq 'AssemblyTaskFactory') "dotnet build loads the tasks in the build node (_SundewGetTextTaskFactory is '$($coreFactory -join '')')"
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
    $frameworkMSBuild = if (Test-Path $vswhere) { @(& $vswhere -latest -prerelease -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe') | Select-Object -First 1 } else { $null }
    $frameworkMSBuildSkip = 'was not found'
    if ($frameworkMSBuild) {
        # The .NET SDK that global.json selects names the oldest MSBuild that can use it (minimumMSBuildVersion); an older Visual Studio cannot
        # build App at all, so it is skipped like a missing one.
        $sdkBinPath = @(dotnet msbuild (Join-Path $work 'App/App.csproj') -nologo -nodeReuse:false --disable-build-servers -getProperty:MSBuildBinPath @properties) -join ''
        $minimumFile = Join-Path $sdkBinPath 'minimumMSBuildVersion'
        $minimumMSBuild = if (Test-Path $minimumFile) { [version](Get-Content $minimumFile -TotalCount 1).Trim() } else { [version]'0.0' }
        $foundMSBuild = [version][regex]::Match((@(& $frameworkMSBuild -version -nologo) -join ' '), '\d+\.\d+(?:\.\d+){0,2}').Value
        if ($foundMSBuild -lt $minimumMSBuild) {
            $frameworkMSBuildSkip = "$foundMSBuild is older than $minimumMSBuild, which the .NET SDK in $sdkBinPath needs"
            $frameworkMSBuild = $null
        }
    }

    if ($frameworkMSBuild) {
        $appPo = Join-Path $work 'App/Locales/da/App.po'
        (Get-Item $appPo).LastWriteTimeUtc = [DateTime]::UtcNow
        $vsLog = Join-Path $e2e 'app-msbuild-exe.log'
        Invoke-Native "build App with $frameworkMSBuild (.NET Framework MSBuild, App.po touched)" {
            & $frameworkMSBuild (Join-Path $work 'App/App.csproj') -nologo -nodeReuse:false -p:UseSharedCompilation=false -p:Configuration=$Configuration @properties "-flp:logfile=$vsLog;verbosity=detailed;Encoding=UTF-8" | Out-Null
        }

        $vsText = Get-Content $vsLog -Raw -Encoding utf8
        Assert ($vsText -match "(?m)^\s*Sundew\.GetText: msgfmt -c .*App\.po -> ") '.NET Framework MSBuild compiles the touched App.po'
        Assert ($vsText -match 'Launching task "(?:Sundew\.GetText\.BuildTask\.)?SundewGetTextMsgfmt" from assembly "[^"]*\\tasks\\netstandard2\.0\\Sundew\.GetText\.BuildTask\.dll" in an external task host with a runtime of "CLR4"') '.NET Framework MSBuild runs the packed tasks with TaskHostFactory (an external CLR4 task host)'
        $vsLog2 = Join-Path $e2e 'app-msbuild-exe2.log'
        Invoke-Native 'build App again with .NET Framework MSBuild (incremental)' {
            & $frameworkMSBuild (Join-Path $work 'App/App.csproj') -nologo -nodeReuse:false -p:UseSharedCompilation=false -p:Configuration=$Configuration @properties "-flp:logfile=$vsLog2;verbosity=detailed;Encoding=UTF-8" | Out-Null
        }

        $vsText2 = Get-Content $vsLog2 -Raw -Encoding utf8
        Assert (-not ($vsText2 -match 'Sundew\.GetText: msgfmt -c' -or $vsText2 -match 'in an external task host')) 'an unchanged build with .NET Framework MSBuild starts no task host and runs no msgfmt'
    }
    else {
        Write-Host "skip .NET Framework MSBuild (Visual Studio) $frameworkMSBuildSkip, so its TaskHostFactory is not checked"
    }

    # 4b. A broken .po fails the build with SGT2004 at its file and line, and leaves no .mo behind.
    $broken = Join-Path $work 'AppBroken'
    Copy-Item (Join-Path $work 'App') $broken -Recurse -Exclude 'bin', 'obj'
    Remove-Item (Join-Path $broken 'bin'), (Join-Path $broken 'obj') -Recurse -Force -ErrorAction SilentlyContinue
    Rename-Item (Join-Path $broken 'App.csproj') 'AppBroken.csproj'
    $brokenPo = Join-Path $broken 'Locales/da/App.po'
    $poText = [IO.File]::ReadAllText($brokenPo)
    Assert ($poText.Contains('msgstr[1] "{count} filer"')) 'App.po has the plural to break'
    [IO.File]::WriteAllText($brokenPo, $poText.Replace('msgstr[1] "{count} filer"', 'msgstr[1] "{amount} filer"'))
    $brokenLine = ([IO.File]::ReadAllLines($brokenPo) | Select-String -SimpleMatch '{amount} filer').LineNumber
    $brokenLog = Join-Path $e2e 'appbroken.log'
    Write-Host '---- build AppBroken (a python-brace-format hole msgfmt -c rejects; expected to fail with SGT2004)'
    dotnet build (Join-Path $broken 'AppBroken.csproj') -c $Configuration -nodeReuse:false --disable-build-servers @properties "-flp:logfile=$brokenLog;verbosity=normal" | Out-Null
    $brokenExitCode = $LASTEXITCODE
    $brokenText = Get-Content $brokenLog -Raw
    Assert ($brokenExitCode -ne 0) "the AppBroken build fails (exit code $brokenExitCode)"
    $sgt2004 = [regex]::Match($brokenText, 'App\.po\((\d+)(,\d+)?\): error SGT2004: msgfmt -c: ([^\r\n]+)')
    Assert ($sgt2004.Success) "AppBroken reports error SGT2004 at App.po(<line>) ($($sgt2004.Value))"
    Assert ([int]$sgt2004.Groups[1].Value -gt 0 -and [Math]::Abs([int]$sgt2004.Groups[1].Value - $brokenLine) -le 4) "the SGT2004 line $($sgt2004.Groups[1].Value) is at the broken entry (line $brokenLine)"
    $brokenErrors = @([regex]::Matches($brokenText, 'error ([A-Z]+\d+)') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique)
    Assert (($brokenErrors -join ',') -eq 'SGT2004') "AppBroken has no other error ($($brokenErrors -join ', '))"
    Assert (-not (Get-ChildItem (Join-Path $broken 'obj') -Recurse -File -Filter 'App.mo' -ErrorAction SilentlyContinue)) 'no App.mo is left in obj after the failed check'

    # 4c. The edges of the build target, each in a library of its own: a folder name outside the ANSI code page, a .po outside the
    # project on its own and with a Link, an error msgfmt splits over two lines, SGT2005, and the errors SGT2003, SGT2006, SGT2007, SGT2008
    # and SGT2009.
    $edges = Join-Path $work 'Edges'
    $shared = Join-Path $work 'Shared'
    $poHeader = "msgid `"`"`nmsgstr `"`"`n`"Language: da\n`"`n`"Content-Type: text/plain; charset=UTF-8\n`"`n`"Plural-Forms: nplurals=2; plural=(n != 1);\n`"`n`n"
    $utf8 = [Text.UTF8Encoding]::new($false)
    function New-Edges([string]$name, [string]$items) {
        $folder = Join-Path $edges $name
        New-Item -ItemType Directory -Force $folder | Out-Null
        $project = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Sundew.GetText" Version="`$(SundewGetTextVersion)" />
    <PackageReference Include="Gettext.Tools" Version="1.0.0" PrivateAssets="all" />
$items
  </ItemGroup>
</Project>
"@
        [IO.File]::WriteAllText((Join-Path $folder "$name.csproj"), $project, $utf8)
        return $folder
    }

    function New-Po([string]$path, [string]$entries) {
        New-Item -ItemType Directory -Force (Split-Path -Parent $path) | Out-Null
        [IO.File]::WriteAllText($path, $poHeader + $entries, $utf8)
    }

    function Build-Edges([string]$name, [string[]]$extra = @()) {
        $log = Join-Path $e2e "edges-$name.log"
        Write-Host "---- build Edges/$name"
        dotnet build (Join-Path $edges "$name/$name.csproj") -c $Configuration -nodeReuse:false --disable-build-servers @properties @extra "-flp:logfile=$log;verbosity=normal" | Out-Null
        return [pscustomobject]@{ ExitCode = $LASTEXITCODE; Text = (Get-Content $log -Raw -Encoding utf8) }
    }

    function Get-Errors([string]$text) {
        return (@([regex]::Matches($text, '(?:error|warning) ([A-Z]+\d+)') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique) -join ',')
    }

    $open = "msgid `"Open`"`nmsgstr `"Åbn`"`n"
    New-Po (Join-Path $shared 'da/Shared.po') $open
    New-Po (Join-Path $shared 'de/Shared.po') "msgid `"Open`"`nmsgstr `"Öffnen`"`n"

    $folder = New-Edges 'Folders' "    <SundewGetTextPo Include=`"..\..\Shared\da\Shared.po`" Link=`"Locales\da\Shared.po`" />"
    New-Po (Join-Path $folder 'Översættelser 翻訳/da/Folders.po') $open
    $result = Build-Edges 'Folders'
    Assert ($result.ExitCode -eq 0 -and (Get-Errors $result.Text) -eq '') "Edges/Folders builds without diagnostics ($(Get-Errors $result.Text))"
    $foldersDll = Join-Path $folder "bin/$Configuration/net10.0/Folders.dll"
    $foldersResources = @(Get-Resources $foldersDll)
    Assert ($foldersResources -contains 'Sundew.GetText.Catalogs/Översættelser 翻訳/da/Folders.mo') "a .po in a folder outside the ANSI code page is compiled and embedded ($($foldersResources -join ', '))"
    Assert ($foldersResources -contains 'Sundew.GetText.Catalogs/Locales/da/Shared.mo') "a .po outside the project is embedded at its Link ($($foldersResources -join ', '))"

    # Kept for Edges/Shadow: the build with Embed deletes the compiled .mo files from obj.
    Copy-Item (Join-Path $folder "obj/$Configuration/net10.0/SundewGetText/Locales/da/Shared.mo") (Join-Path $e2e 'Shared.mo')
    $result = Build-Edges 'Folders' @('-p:SundewGetTextPoCatalogs=Embed')
    Assert ($result.ExitCode -eq 0 -and (Get-Errors $result.Text) -eq '') "Edges/Folders builds without diagnostics with Embed ($(Get-Errors $result.Text))"
    $foldersResources = @(Get-Resources $foldersDll)
    Assert (($foldersResources -join '|') -eq 'Sundew.GetText.Catalogs/Locales/da/Shared.po|Sundew.GetText.Catalogs/Översættelser 翻訳/da/Folders.po|Sundew.GetText.CatalogSources') "Embed embeds the same .po files under the same paths ($($foldersResources -join ', '))"
    $sources = Get-ResourceText $foldersDll 'Sundew.GetText.CatalogSources'
    Assert ($sources.Contains((Join-Path $folder 'Översættelser 翻訳\da\Folders.po') + '|Översættelser 翻訳/da/Folders.po') -and $sources.Contains((Join-Path $shared 'da\Shared.po') + '|Locales/da/Shared.po')) "Embed says where the .po files lie ($($sources.Trim() -replace '\r?\n', ' ; '))"

    $folder = New-Edges 'Outside' "    <SundewGetTextPo Include=`"..\..\Shared\da\Shared.po`" />"
    $result = Build-Edges 'Outside'
    Assert ($result.ExitCode -eq 0 -and (Get-Errors $result.Text) -eq 'SGT2001') "a .po outside the project without a Link gives warning SGT2001 ($(Get-Errors $result.Text))"
    $result = Build-Edges 'Outside' @('-p:SundewGetTextPoCatalogs=Embed')
    Assert ($result.ExitCode -eq 0 -and (Get-Errors $result.Text) -eq 'SGT2001' -and $result.Text.Contains("is embedded as 'Shared.po'")) "and with Embed ($(Get-Errors $result.Text))"

    $folder = New-Edges 'TwoNames' "    <SundewGetTextPo Include=`"..\..\Shared\da\Shared.po;..\..\Shared\de\Shared.po`" />"
    $result = Build-Edges 'TwoNames'
    Assert ($result.ExitCode -ne 0 -and (Get-Errors $result.Text) -eq 'SGT2008') "two .po embedded under one name give error SGT2008 ($(Get-Errors $result.Text))"
    $result = Build-Edges 'TwoNames' @('-p:SundewGetTextPoCatalogs=Embed')
    Assert ($result.ExitCode -ne 0 -and (Get-Errors $result.Text) -eq 'SGT2008') "and with Embed ($(Get-Errors $result.Text))"

    $folder = New-Edges 'BadLink' "    <SundewGetTextPo Include=`"..\..\Shared\da\Shared.po`" Link=`"..\Locales\da\Shared.po`" />"
    $result = Build-Edges 'BadLink'
    Assert ($result.ExitCode -ne 0 -and (Get-Errors $result.Text) -eq 'SGT2007') "a Link that goes up gives error SGT2007 ($(Get-Errors $result.Text))"
    $result = Build-Edges 'BadLink' @('-p:SundewGetTextPoCatalogs=Embed')
    Assert ($result.ExitCode -ne 0 -and (Get-Errors $result.Text) -eq 'SGT2007') "and with Embed ($(Get-Errors $result.Text))"

    $folder = New-Edges 'NoTools' ''
    New-Po (Join-Path $folder 'Locales/da/NoTools.po') $open
    $result = Build-Edges 'NoTools' @('-p:GettextToolsDir=' + (Join-Path $e2e 'no-such-folder'))
    Assert ($result.ExitCode -ne 0 -and (Get-Errors $result.Text) -eq 'SGT2003') "a GettextToolsDir that does not exist gives error SGT2003 ($(Get-Errors $result.Text))"

    $folder = New-Edges 'TwoLines' ''
    $twoLinesPo = Join-Path $folder 'Locales/da/TwoLines.po'
    New-Po $twoLinesPo "msgid `"{0} file`"`nmsgid_plural `"{0} files`"`nmsgstr[0] `"{0} fil`"`nmsgstr[1] `"{0} filer`"`n"
    [IO.File]::WriteAllText($twoLinesPo, [IO.File]::ReadAllText($twoLinesPo).Replace('nplurals=2; plural=(n != 1)', 'nplurals=3; plural=(n == 1 ? 0 : n == 2 ? 1 : 2)'), $utf8)
    $result = Build-Edges 'TwoLines'
    $twoLines = @([regex]::Matches($result.Text, 'TwoLines\.po\((\d+)\): error SGT2004: ([^\r\n\[]+)') | ForEach-Object { $_.Groups[1].Value + ': ' + $_.Groups[2].Value.Trim() } | Sort-Object -Unique)
    Assert ($result.ExitCode -ne 0 -and $twoLines.Count -eq 1 -and $twoLines[0] -match '^9: .*nplurals = 3.*only 2 plural forms \(see also line 2\)$') "an error msgfmt writes over two lines is one SGT2004 at the entry ($($twoLines -join ' | '))"

    # A translation with its own format and width: the check passes, the .mo has them and they are shown. A format for Python and a width that is
    # not a number are warning SGT2010 at their lines when the .po is compiled. Where the project makes it an error, the next build reports it
    # again; -warnaserror on the command line fails the build too, but MSBuild does not tell the task, so the .mo is written.
    $folder = New-Edges 'Formats' "  </ItemGroup>`n  <PropertyGroup>`n    <OutputType>Exe</OutputType>`n  </PropertyGroup>`n  <ItemGroup>"
    [IO.File]::WriteAllText((Join-Path $folder 'Program.cs'), "using System;`nusing System.Globalization;`nusing Sundew.GetText;`nLocalizationManager.Default.Culture = CultureInfo.GetCultureInfo(`"da`");`nvar price = 1234.6;`nvar n = 2;`nConsole.WriteLine(L(`$`"{price:N2} each`") + `"|`" + LN(`$`"{n} file, {price:N2} kB`", `$`"{n} files, {price:N2} kB`", n));`n", $utf8)
    $formatsPo = Join-Path $folder 'Locales/da/Formats.po'
    $formatsMo = Join-Path $folder "obj/$Configuration/net10.0/SundewGetText/Locales/da/Formats.mo"
    $formats = "#. Format: {price:N2}`n#, python-brace-format`nmsgid `"{price} each`"`nmsgstr `"{price,8:N0} stk`"`n`n#, python-brace-format`nmsgid `"{n} file, {price} kB`"`nmsgid_plural `"{n} files, {price} kB`"`nmsgstr[0] `"{n} fil, {price} kB`"`nmsgstr[1] `"{n:N1} filer, {price:0.000} kB`"`n"
    New-Po $formatsPo $formats
    $result = Build-Edges 'Formats' @('-warnaserror')
    Assert ($result.ExitCode -eq 0 -and (Get-Errors $result.Text) -eq '') "a .po whose translations write their own formats builds without diagnostics ($(Get-Errors $result.Text))"
    Assert ([Text.Encoding]::UTF8.GetString([IO.File]::ReadAllBytes($formatsMo)).Contains('{price,8:N0} stk')) 'its .mo has the formats'
    $output = @(dotnet (Join-Path $folder "bin/$Configuration/net10.0/Formats.dll")) -join ''
    Assert ($LASTEXITCODE -eq 0 -and $output -eq '   1.235 stk|2,0 filer, 1234,600 kB') "and they are shown ($output)"
    $written = (Get-Item $formatsMo).LastWriteTimeUtc
    $result = Build-Edges 'Formats' @('-warnaserror')
    Assert ($result.ExitCode -eq 0 -and -not ($result.Text -match 'Sundew\.GetText: msgfmt -c') -and (Get-Item $formatsMo).LastWriteTimeUtc -eq $written) 'an unchanged build with such a .po runs no msgfmt'

    New-Po $formatsPo ($formats.Replace('{price,8:N0}', '{pris,8:N0}'))
    $result = Build-Edges 'Formats'
    Assert ($result.ExitCode -ne 0 -and (Get-Errors $result.Text) -eq 'SGT2004' -and $result.Text -match "Formats\.po\(10\): error SGT2004: msgfmt -c: [^\r\n]*'price'") "a wrong name beside a format is still error SGT2004 at its line ($([regex]::Match($result.Text, 'Formats\.po\(\d+\): error SGT2004: [^\r\n]+').Value))"

    New-Po $formatsPo ($formats.Replace('{price,8:N0}', '{price:.2f}').Replace('{price:0.000}', '{price,x}'))
    $result = Build-Edges 'Formats' @('-warnaserror')
    Assert ($result.ExitCode -ne 0 -and (Get-Errors $result.Text) -eq 'SGT2010' -and $result.Text.Contains('error SGT2010')) "with -warnaserror a format for Python fails the build with SGT2010 ($(Get-Errors $result.Text))"
    Remove-Item $formatsMo -ErrorAction SilentlyContinue
    foreach ($property in 'WarningsAsErrors=SGT2010', 'WarningsAsErrors=SGT2010', 'MSBuildTreatWarningsAsErrors=true', 'MSBuildTreatWarningsAsErrors=true') {
        $result = Build-Edges 'Formats' @("-p:$property")
        Assert ($result.ExitCode -ne 0 -and (Get-Errors $result.Text) -eq 'SGT2010' -and $result.Text.Contains('error SGT2010') -and -not (Test-Path $formatsMo)) "with $property in the project a build, and the next one, reports error SGT2010 and leaves no .mo ($(Get-Errors $result.Text))"
    }

    $result = Build-Edges 'Formats' @('-p:TreatWarningsAsErrors=true')
    Assert ($result.ExitCode -eq 0 -and (Get-Errors $result.Text) -eq 'SGT2010' -and (Test-Path $formatsMo) -and $result.Text -match "Formats\.po\(10\): warning SGT2010: the format '\.2f' of \{price\}" -and $result.Text -match "Formats\.po\(16\): warning SGT2010: the width 'x' of \{price\}") "with TreatWarningsAsErrors alone a format for Python and a width that is not a number are warning SGT2010 at their lines ($([regex]::Match($result.Text, 'warning SGT2010: [^\r\n]+').Value))"
    Remove-Item $formatsMo
    $result = Build-Edges 'Formats' @('-warnaserror', '-p:NoWarn=SGT2010')
    Assert ($result.ExitCode -eq 0 -and (Get-Errors $result.Text) -eq '' -and (Test-Path $formatsMo)) "NoWarn hides SGT2010 ($(Get-Errors $result.Text))"

    $folder = New-Edges 'Shadow' "    <SundewGetTextCatalog Include=`"Locales\**\*.mo`" />"
    New-Po (Join-Path $folder 'Locales/da/Shadow.po') $open
    Copy-Item (Join-Path $e2e 'Shared.mo') (Join-Path $folder 'Locales/da/Shadow.mo')
    $result = Build-Edges 'Shadow'
    Assert ($result.ExitCode -eq 0 -and (Get-Errors $result.Text) -eq 'SGT2005') "a committed .mo that a .po also compiles gives warning SGT2005 ($(Get-Errors $result.Text))"

    $result = Build-Edges 'Shadow' @('-p:SundewGetTextPoCatalogs=Embed')
    $shadowResources = @(Get-Resources (Join-Path $folder "bin/$Configuration/net10.0/Shadow.dll"))
    Assert ($result.ExitCode -eq 0 -and (Get-Errors $result.Text) -eq 'SGT2005' -and ($shadowResources -join '|') -eq 'Sundew.GetText.Catalogs/Locales/da/Shadow.po|Sundew.GetText.CatalogSources') "and with Embed, which leaves the .mo out ($(Get-Errors $result.Text); $($shadowResources -join ', '))"

    $result = Build-Edges 'Shadow' @('-p:SundewGetTextPoCatalogs=Embedded')
    Assert ($result.ExitCode -ne 0 -and (Get-Errors $result.Text) -eq 'SGT2006') "SundewGetTextPoCatalogs=Embedded, which is no mode, gives error SGT2006 ($(Get-Errors $result.Text))"

    # A .po that does not exist (a typo in the item) or cannot be read (locked by another process) is SGT2009 at once; msgfmt, which waits
    # on stdin until it is closed, is not started (it used to wait for its 300 second timeout and then report SGT2004).
    $folder = New-Edges 'Missing' "    <SundewGetTextPo Include=`"Locales\da\Missing.po`" />"
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $result = Build-Edges 'Missing'
    $watch.Stop()
    Assert ($result.ExitCode -ne 0 -and (Get-Errors $result.Text) -eq 'SGT2009') "a .po that does not exist gives error SGT2009 ($(Get-Errors $result.Text))"
    Assert ($result.Text -match "Missing\.po\s*: error SGT2009: The catalog '[^']*Missing\.po' does not exist") "SGT2009 says the catalog does not exist, at the .po ($([regex]::Match($result.Text, 'error SGT2009: [^\r\n]+').Value))"
    Assert ($watch.Elapsed.TotalSeconds -lt 120) "the build with a missing .po fails fast ($([int]$watch.Elapsed.TotalSeconds) s, msgfmt's timeout is 300 s)"
    $result = Build-Edges 'Missing' @('-p:SundewGetTextPoCatalogs=Embed')
    Assert ($result.ExitCode -ne 0 -and (Get-Errors $result.Text) -eq 'SGT2009' -and $result.Text -match "Missing\.po\s*: error SGT2009: The catalog '[^']*Missing\.po' does not exist") "and with Embed ($(Get-Errors $result.Text))"

    $folder = New-Edges 'FolderPo' "    <SundewGetTextPo Include=`"Locales\da\FolderPo.po`" />"
    New-Item -ItemType Directory -Force (Join-Path $folder 'Locales/da/FolderPo.po') | Out-Null
    $result = Build-Edges 'FolderPo'
    Assert ($result.ExitCode -ne 0 -and (Get-Errors $result.Text) -eq 'SGT2009') "a SundewGetTextPo that names a folder gives error SGT2009 ($(Get-Errors $result.Text))"
    Assert ($result.Text -match "FolderPo\.po\s*: error SGT2009: The catalog '[^']*FolderPo\.po' is a folder, not a \.po file") "SGT2009 says the catalog is a folder, at the item's path ($([regex]::Match($result.Text, 'error SGT2009: [^\r\n]+').Value))"
    $result = Build-Edges 'FolderPo' @('-p:SundewGetTextPoCatalogs=Embed')
    Assert ($result.ExitCode -ne 0 -and (Get-Errors $result.Text) -eq 'SGT2009' -and $result.Text -match "FolderPo\.po\s*: error SGT2009: The catalog '[^']*FolderPo\.po' is a folder, not a \.po file") "and with Embed ($(Get-Errors $result.Text))"

    # Locked: built once, so a .mo exists; then the .po changes and is locked: SGT2009, and the stale .mo is deleted, not embedded.
    $folder = New-Edges 'Locked' ''
    $lockedPo = Join-Path $folder 'Locales/da/Locked.po'
    $lockedMo = Join-Path $folder "obj/$Configuration/net10.0/SundewGetText/Locales/da/Locked.mo"
    New-Po $lockedPo $open
    $result = Build-Edges 'Locked'
    Assert ($result.ExitCode -eq 0 -and (Get-Errors $result.Text) -eq '' -and (Test-Path $lockedMo)) "Edges/Locked builds its .mo while the .po can be read ($(Get-Errors $result.Text))"
    (Get-Item $lockedPo).LastWriteTimeUtc = [DateTime]::UtcNow.AddMinutes(1)
    $lock = [IO.File]::Open($lockedPo, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::None)
    try {
        $watch = [Diagnostics.Stopwatch]::StartNew()
        $result = Build-Edges 'Locked'
        $watch.Stop()
    }
    finally {
        $lock.Dispose()
    }

    Assert ($result.ExitCode -ne 0 -and (Get-Errors $result.Text) -eq 'SGT2009') "a .po that cannot be read gives error SGT2009 ($(Get-Errors $result.Text))"
    Assert ($result.Text -match "Locked\.po\s*: error SGT2009: The catalog '[^']*Locked\.po' cannot be read: \S") "SGT2009 says the catalog cannot be read and why, at the .po ($([regex]::Match($result.Text, 'error SGT2009: [^\r\n]+').Value))"
    Assert ($watch.Elapsed.TotalSeconds -lt 120) "the build with a locked .po fails fast ($([int]$watch.Elapsed.TotalSeconds) s)"
    Assert (-not (Test-Path $lockedMo)) 'the stale .mo of a .po that cannot be read is deleted'
    $result = Build-Edges 'Locked'
    Assert ($result.ExitCode -eq 0 -and (Get-Errors $result.Text) -eq '' -and (Test-Path $lockedMo)) "once the .po can be read again, the next build compiles it ($(Get-Errors $result.Text))"

    # 4d. The project's own wrapper methods: the build targets give the SundewGetTextAlias items to the analyzer, so a wrapper needs no #pragma
    # and its calls are checked. An unchanged build does not compile again, and a changed alias does. Aliases that cannot be used, with
    # characters that end a value in the compiler's options, do not hide the others and are not reported here (sgx does). An alias may have its
    # shape first, and several items with one Include all count.
    $folder = New-Edges 'Aliases' "    <SundewGetTextAlias Include=`"Bad(x)#`" As=`"L;LC`" />`n    <SundewGetTextAlias Include=`"NoAs`" />`n    <SundewGetTextAlias Include=`"Tr`" As=`"L`" />`n    <SundewGetTextAlias Include=`"TrN`"><As>`n      LN`n    </As></SundewGetTextAlias>`n    <SundewGetTextAlias Include=`"L`" As=`"Translate`" />`n    <SundewGetTextAlias Include=`"L`" As=`"Say`" />`n    <SundewGetTextAlias Include=`"LC`" As=`"TrC`" />"
    $strings = "using Sundew.GetText;`npublic static class Strings`n{`n    public static LocalizedText Tr(LocalizeFormat text) => L(text);`n    public static LocalizedPlural TrN(string one, string many, long n) => LN(one, many, n);`n    public static LocalizedText Translate(string text) => L(text);`n    public static LocalizedText Say(string text) => L(text);`n    public static LocalizedText TrC(string context, string text) => LC(context, text);`n    public static object Run(string name, long n) => new object[] { Tr(`$`"Hello {name}`"), TrN(`"One file`", `"{0} files`", n) };`n"
    $stringsFile = Join-Path $folder 'Strings.cs'
    [IO.File]::WriteAllText($stringsFile, $strings + "}`n", $utf8)
    $result = Build-Edges 'Aliases'
    Assert ($result.ExitCode -eq 0 -and (Get-Errors $result.Text) -eq '') "the wrappers of a project are accepted without a #pragma ($(Get-Errors $result.Text))"
    $aliasesDll = Join-Path $folder "obj/$Configuration/net10.0/Aliases.dll"
    $written = (Get-Item $aliasesDll).LastWriteTimeUtc
    $result = Build-Edges 'Aliases'
    Assert ($result.ExitCode -eq 0 -and (Get-Item $aliasesDll).LastWriteTimeUtc -eq $written) 'an unchanged build with aliases does not compile again'
    [IO.File]::WriteAllText($stringsFile, $strings + "    public static object Wrong(string name) => new object[] { Tr(L(name).Text + name), Say(name) };`n    public static object WrongPlural(long n) => TrN(`"One file`", `"{0} of {1} files`", n);`n}`n", $utf8)
    # The projects here treat warnings as errors, which would hide the severity.
    $result = Build-Edges 'Aliases' @('-p:TreatWarningsAsErrors=false')
    Assert ((Get-Errors $result.Text) -eq 'SGT0001,SGT0003' -and $result.Text.Contains("'text' of 'Tr'") -and $result.Text.Contains("'text' of 'Say'")) "the calls of the wrappers are checked ($(Get-Errors $result.Text))"
    Assert ($result.ExitCode -ne 0 -and $result.Text.Contains('error SGT0003') -and $result.Text.Contains('warning SGT0001')) 'a plural with a placeholder without a value fails the build, and the other rules warn'
    [IO.File]::WriteAllText($stringsFile, $strings + "}`n", $utf8)
    $aliasesProject = Join-Path $folder 'Aliases.csproj'
    [IO.File]::WriteAllText($aliasesProject, [IO.File]::ReadAllText($aliasesProject).Replace('Include="Tr" As="L"', 'Include="Other" As="L"'), $utf8)
    $result = Build-Edges 'Aliases'
    Assert ((Get-Errors $result.Text) -eq 'SGT0001' -and $result.Text -match 'Strings\.cs\(4,\d+\): (?:error|warning) SGT0001') "without its alias the wrapper is reported again ($(Get-Errors $result.Text))"

    # 4e. Two applications share a library with a wrapper of its own, Strings.Tr. The library's package declares the alias with Generate in its
    # build file, so the applications write nothing: each gets a Tr that uses its own catalog. One of them has an alias in Directory.Build.props
    # as well. Escaped to ASCII, so the output does not depend on the console code page.
    $folder = New-Edges 'Wrappers' "    <None Include=`"Edges.Wrappers.props`" Pack=`"true`" PackagePath=`"build`" />`n  </ItemGroup>`n  <PropertyGroup>`n    <PackageId>Edges.Wrappers</PackageId>`n    <Version>`$(SundewGetTextVersion)</Version>`n  </PropertyGroup>`n  <ItemGroup>`n    <SundewGetTextAlias Include=`"Tr`" As=`"L`" />"
    [IO.File]::WriteAllText((Join-Path $folder 'Edges.Wrappers.props'), "<Project>`n  <ItemGroup>`n    <SundewGetTextAlias Include=`"Tr;TrX`" As=`"L`" Generate=`"true`" />`n  </ItemGroup>`n</Project>`n", $utf8)
    [IO.File]::WriteAllText((Join-Path $folder 'Strings.cs'), "namespace Wrappers;`nusing Sundew.GetText;`npublic static class Strings`n{`n    public static LocalizedText Tr(string text) => L(text);`n    public static LocalizedText Own() => Tr(`"Library text`");`n}`n", $utf8)
    New-Po (Join-Path $folder 'Locales/da/Wrappers.po') "msgid `"Library text`"`nmsgstr `"Fra biblioteket`"`n"
    Invoke-Native 'pack Edges/Wrappers' {
        dotnet pack (Join-Path $folder 'Wrappers.csproj') -c $Configuration -nodeReuse:false --disable-build-servers @properties -o $feed
    }

    $use = "using System;`nusing System.Globalization;`nusing Sundew.GetText;`n"
    $run = "LocalizationManager.Default.Culture = CultureInfo.GetCultureInfo(`"da`");`nvar name = `"Ann`";`nvar n = 3;`nConsole.WriteLine(string.Join(`"|`", Tr(`"Open`"), Tr(`$`"Hello {name}`"), TrX(`"Open`"), TrN(`$`"{n} file`", `$`"{n} files`", n), Wrappers.Strings.Own()));`n"
    foreach ($app in @(@('Orders', 'Vis ordre'), @('Stock', 'Vis lager'))) {
        $name, $translation = $app
        $wrapperN = '<SundewGetTextAlias Include="LN" As="TrN" Generate="True" />'
        $folder = New-Edges $name "    <PackageReference Include=`"Edges.Wrappers`" Version=`"`$(SundewGetTextVersion)`" />`n    $(if ($name -eq 'Orders') { $wrapperN })`n  </ItemGroup>`n  <PropertyGroup>`n    <OutputType>Exe</OutputType>`n  </PropertyGroup>`n  <ItemGroup>"
        if ($name -eq 'Stock') {
            [IO.File]::WriteAllText((Join-Path $folder 'Directory.Build.props'), "<Project>`n  <Import Project=`"`$([MSBuild]::GetPathOfFileAbove('Directory.Build.props', '`$(MSBuildThisFileDirectory)../'))`" />`n  <ItemGroup>`n    $wrapperN`n  </ItemGroup>`n</Project>`n", $utf8)
        }

        [IO.File]::WriteAllText((Join-Path $folder 'Program.cs'), $use + $run, $utf8)
        New-Po (Join-Path $folder "Locales/da/$name.po") "msgid `"Open`"`nmsgstr `"$translation`"`n`nmsgid `"Hello {name}`"`nmsgstr `"Hej {name}`"`n`nmsgid `"{n} file`"`nmsgid_plural `"{n} files`"`nmsgstr[0] `"{n} fil`"`nmsgstr[1] `"{n} filer`"`n"
        $result = Build-Edges $name
        Assert ($result.ExitCode -eq 0 -and (Get-Errors $result.Text) -eq '') "Edges/$name builds with the wrappers that the library's package has generated ($(Get-Errors $result.Text))"
        $output = @(dotnet (Join-Path $folder "bin/$Configuration/net10.0/$name.dll")) -join ''
        Assert ($LASTEXITCODE -eq 0 -and $output -eq "$translation|Hej Ann|$translation|3 filer|Fra biblioteket") "the generated wrappers of $name use its own catalog ($output)"
        $wrapperDll = Join-Path $folder "obj/$Configuration/net10.0/$name.dll"
        $written = (Get-Item $wrapperDll).LastWriteTimeUtc
        $result = Build-Edges $name
        Assert ($result.ExitCode -eq 0 -and (Get-Item $wrapperDll).LastWriteTimeUtc -eq $written) "an unchanged build of $name with generated wrappers does not compile again"
    }

    # The library's own wrapper, called for a text of the application, looks in the library's catalog: SGT0012, once and alone. Without a
    # wrapper of its own the application is told to generate one.
    $program = Join-Path $folder 'Program.cs'
    [IO.File]::WriteAllText($program, $use + $run + "Console.WriteLine(Wrappers.Strings.Tr(`"Open`"));`n", $utf8)
    $result = Build-Edges 'Stock' @('-p:TreatWarningsAsErrors=false')
    Assert ($result.ExitCode -eq 0 -and (Get-Errors $result.Text) -eq 'SGT0012' -and $result.Text -match "Program\.cs\(8,19\): warning SGT0012: 'Tr' is a method of 'Wrappers'.*call 'Texts\.Tr' of this project") "a call of the library's wrapper is reported ($(Get-Errors $result.Text))"
    $stockProject = Join-Path $folder 'Stock.csproj'
    $stockText = [IO.File]::ReadAllText($stockProject)
    [IO.File]::WriteAllText($stockProject, $stockText.Replace('</Project>', "  <ItemGroup>`n    <SundewGetTextAlias Remove=`"Tr;TrX`" />`n    <SundewGetTextAlias Include=`"Tr`" As=`"L`" />`n  </ItemGroup>`n</Project>"), $utf8)
    [IO.File]::WriteAllText($program, $use + "using static Wrappers.Strings;`nConsole.WriteLine(Tr(`"Open`"));`n", $utf8)
    $result = Build-Edges 'Stock' @('-p:TreatWarningsAsErrors=false')
    Assert ($result.ExitCode -eq 0 -and (Get-Errors $result.Text) -eq 'SGT0012' -and $result.Text.Contains('<SundewGetTextAlias Include="Tr" As="L" Generate="true" />')) "without a wrapper of its own, the project is told to generate one ($(Get-Errors $result.Text))"

    # An item that gives no method is reported by the build, not by the compiler in generated code.
    [IO.File]::WriteAllText($stockProject, $stockText.Replace('</Project>', "  <ItemGroup>`n    <SundewGetTextAlias Include=`"class#`" As=`"L`" Generate=`"true`" />`n    <SundewGetTextAlias Include=`"class`" As=`"L`" Generate=`"true`" />`n    <SundewGetTextAlias Include=`"L`" As=`"A;B`" Generate=`"yes`" />`n  </ItemGroup>`n</Project>"), $utf8)
    [IO.File]::WriteAllText($program, $use + $run, $utf8)
    $result = Build-Edges 'Stock' @('-p:TreatWarningsAsErrors=false')
    Assert ($result.ExitCode -eq 0 -and (Get-Errors $result.Text) -eq 'SGT1005' -and $result.Text.Contains("the alias 'class?' is not a method name") -and $result.Text.Contains("the alias 'class' is a keyword of C#") -and $result.Text.Contains("the alias 'L' has Generate 'yes'")) "an alias that cannot be generated is reported ($(Get-Errors $result.Text))"

    # 4f. The modes of the .po catalogs, in Debug and in Release: the default, a Directory.Build.props.user as the README shows it, and a
    # continuous integration build. No build is cleaned, so each switch also proves that nothing of the other mode stays behind.
    $appProject = Join-Path $work 'App/App.csproj'
    $userFile = Join-Path $work 'Directory.Build.props.user'
    $noGettext = '-p:GettextToolsDir=' + (Join-Path $e2e 'no-such-folder')
    function Build-Mode([string]$configuration, [string]$name, [string[]]$extra = @()) {
        $log = Join-Path $e2e "mode-$configuration-$name.log"
        Write-Host "---- build App in $configuration ($name)"
        dotnet build $appProject -c $configuration -nodeReuse:false --disable-build-servers @properties @extra "-flp:logfile=$log;verbosity=normal" | Out-Null
        return [pscustomobject]@{ ExitCode = $LASTEXITCODE; Text = (Get-Content $log -Raw -Encoding utf8) }
    }

    function Assert-Mode([string]$configuration, [string]$extension, [bool]$hasSources, [string]$message) {
        $output = Join-Path $work "App/bin/$configuration/net10.0"
        foreach ($name in 'App', 'Lib') {
            $expected = @("Sundew.GetText.Catalogs/Locales/da/$name.$extension") + $(if ($hasSources) { @('Sundew.GetText.CatalogSources') } else { @() })
            $actual = @(Get-Resources (Join-Path $output "$name.dll") | Where-Object { $_ -like 'Sundew.GetText.Catalog*' })
            Assert (($actual -join '|') -eq ($expected -join '|')) "$message ($name.dll: $($actual -join ', '))"
        }
    }

    foreach ($mode in 'Debug', 'Release') {
        $result = Build-Mode $mode 'default without gettext' @($noGettext, '-t:Rebuild')
        Assert ($result.ExitCode -ne 0 -and (Get-Errors $result.Text) -eq 'SGT2003') "a $mode build needs gettext by default ($(Get-Errors $result.Text))"
        $result = Build-Mode $mode 'default'
        Assert ($result.ExitCode -eq 0 -and (Get-Errors $result.Text) -eq '') "a $mode build succeeds by default ($(Get-Errors $result.Text))"
        Assert-Mode $mode 'mo' $false "a $mode build embeds the .mo by default"
    }

    # The user file is imported by Directory.Build.props, one folder above the projects.
    [IO.File]::WriteAllText($userFile, @'
<Project>
  <PropertyGroup>
    <SundewGetTextPoCatalogs Condition="'$(Configuration)' == 'Debug' OR '$(Configuration)' == ''">Embed</SundewGetTextPoCatalogs>
  </PropertyGroup>
</Project>
'@, $utf8)
    $result = Build-Mode 'Debug' 'user file, without gettext' @($noGettext)
    Assert ($result.ExitCode -eq 0 -and (Get-Errors $result.Text) -eq '' -and -not $result.Text.Contains('msgfmt -c')) "with the user file, a Debug build needs and runs no gettext ($(Get-Errors $result.Text))"
    Assert-Mode 'Debug' 'po' $true 'with the user file, a Debug build embeds the .po and where it lies'
    $sources = Get-ResourceText (Join-Path $work 'App/bin/Debug/net10.0/App.dll') 'Sundew.GetText.CatalogSources'
    Assert ($sources.Contains((Join-Path $work 'App\Locales\da\App.po') + '|Locales/da/App.po') -and $sources.Contains((Join-Path $work 'App\Locales') + '|Locales/')) "the paths are those of App.po and of the folder of App.pot ($($sources.Trim() -replace '\r?\n', ' ; '))"
    Invoke-Native 'run App with the .po files' {
        dotnet run --project $appProject -c Debug --no-build
    }

    $emptyConfiguration = @(dotnet msbuild $appProject -nologo -nodeReuse:false -getProperty:SundewGetTextPoCatalogs @properties) -join ''
    Assert ($emptyConfiguration -eq 'Embed') "the user file also applies when nothing sets Configuration ($emptyConfiguration)"
    $result = Build-Mode 'Release' 'user file'
    Assert ($result.ExitCode -eq 0 -and (Get-Errors $result.Text) -eq '') "with the user file, a Release build succeeds ($(Get-Errors $result.Text))"
    Assert-Mode 'Release' 'mo' $false 'with the user file, a Release build still embeds the .mo'
    $result = Build-Mode 'Debug' 'user file, ContinuousIntegrationBuild' @('-p:ContinuousIntegrationBuild=true')
    Assert ($result.ExitCode -eq 0 -and (Get-Errors $result.Text) -eq '') "with the user file, a continuous integration build succeeds ($(Get-Errors $result.Text))"
    Assert-Mode 'Debug' 'po' $false 'a continuous integration build never embeds where the .po lies'
    Remove-Item $userFile
    $result = Build-Mode 'Debug' 'user file deleted'
    Assert ($result.ExitCode -eq 0 -and (Get-Errors $result.Text) -eq '') "without the user file, the Debug build succeeds ($(Get-Errors $result.Text))"
    Assert-Mode 'Debug' 'mo' $false 'without the user file, a Debug build embeds the .mo again'
    Write-Host "Package test passed: Sundew.GetText $version ($Configuration)"
}
catch {
    Write-Host $_ -ForegroundColor Red
    $exitCode = 1
}
finally {
    $env:SundewGetTextPoCatalogs = $poCatalogsBefore

    # 6. Clean up: artifacts/e2e and what this run put in the Local-SPP feed, where other builds may publish meanwhile.
    if (-not $Keep -and (Test-Path $e2e)) {
        Remove-Item $e2e -Recurse -Force -ErrorAction Continue
        $artifacts = Split-Path -Parent $e2e
        if ((Test-Path $artifacts) -and -not (Get-ChildItem $artifacts -Force)) {
            Remove-Item $artifacts -Force
        }
    }

    foreach ($file in Get-SppFiles) {
        if ($sppBefore -notcontains $file -and (Split-Path -Leaf $file).Contains($version)) {
            Remove-Item $file -Force
            $folder = Split-Path -Parent $file
            if (-not (Get-ChildItem $folder -Force)) {
                Remove-Item $folder -Force
            }
        }
    }
}

exit $exitCode
