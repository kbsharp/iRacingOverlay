#Requires -Version 5.1
<#
.SYNOPSIS
    Soaks SimulatedTelemetrySource's timer and locking from several threads at
    once, checking every snapshot it delivers. Use it before trusting a change to
    the parts of that file which can't be lifted into Core.

.EXAMPLE
    .\scripts\soak-demo.ps1
    .\scripts\soak-demo.ps1 -Seconds 30
    .\scripts\soak-demo.ps1 -Seconds 20 -Seed 99

.NOTES
    The grid layout itself lives in Core.Demo (DemoFieldPlanner,
    DemoFieldBuilder) and is covered by the unit tests - run .\scripts\test.ps1
    for that. This covers the remainder: the Timer callback, the _gate/_tickGate
    locking and the event plumbing.

    tools/DemoSoak is deliberately NOT in IRacingOverlay.sln, so the solution
    build and CI don't carry it. This script builds it on demand.

    Throws on a failing soak, so it stops a script rather than scrolling past.
#>
[CmdletBinding()]
param(
    # How long to hammer it. A few seconds already covers every field size and
    # race type; go longer when chasing something intermittent.
    [double] $Seconds = 6,

    # Fixed by default so a failure is reproducible. Vary it to widen the search.
    [int] $Seed = 1234
)

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\_common.ps1"

Initialize-Dotnet

Invoke-Dotnet 'run' '--project' 'tools/DemoSoak' '--verbosity' 'quiet' '--' `
    '--seconds' $Seconds '--seed' $Seed
