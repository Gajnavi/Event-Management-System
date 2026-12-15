param([string]$Phases = "ABCDEF")
# EMS v0.4 preliminary integration tests.
# Builds the solution with MSBuild, then compiles TestHarness.cs together with the
# project's DataStructures, Models, Database and Repositories source files into a
# separate test executable (not part of the production project) and runs it.
# All database writes run inside a TransactionScope that is never completed,
# so they are rolled back. Phases: A Client, B Vendor, C Staff, D Event,
# E EventVendor, F combined + Venue regression.

$repo = (Resolve-Path (Join-Path $PSScriptRoot "..\..\..")).Path
$proj = Join-Path $repo "Event Management System"
$out  = Join-Path $PSScriptRoot "bin"

# Locate Visual Studio with vswhere
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$vs = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -property installationPath
$msb = Join-Path $vs "MSBuild\Current\Bin\MSBuild.exe"
$csc = Join-Path $vs "MSBuild\Current\Bin\Roslyn\csc.exe"

& $msb (Join-Path $repo "Event Management System.slnx") /t:Build /p:Configuration=Debug /nologo /v:minimal /clp:Summary
if ($LASTEXITCODE -ne 0) { "PROJECT BUILD FAILED"; exit 1 }

New-Item -ItemType Directory -Force $out | Out-Null
$src = Get-ChildItem (Join-Path $proj "DataStructures"), (Join-Path $proj "Models"),
    (Join-Path $proj "Database"), (Join-Path $proj "Repositories") -Filter *.cs | ForEach-Object { $_.FullName }
$src += (Join-Path $PSScriptRoot "TestHarness.cs")

& $csc /nologo /target:exe /langversion:7.3 /out:"$out\EmsV04Tests.exe" `
    /r:System.dll /r:System.Data.dll /r:System.Configuration.dll /r:System.Transactions.dll $src
if ($LASTEXITCODE -ne 0) { "HARNESS COMPILE FAILED"; exit 1 }

& "$out\EmsV04Tests.exe" $Phases (Join-Path $proj "App.config")

# Pass the harness result on to the caller: 0 = all tests passed, 1 = a test failed
exit $LASTEXITCODE
