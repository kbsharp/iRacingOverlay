#Requires -Version 5.1
<#
.SYNOPSIS
    Replays a captured race (recorded with --record) through the real Core
    calculators and writes a per-frame CSV plus a log of the moments worth looking
    at. Use it to reproduce and inspect a calculation that misbehaves in a live
    race, instead of reasoning about it.

.EXAMPLE
    .\scripts\analyze-recording.ps1 path\to\race.jsonl
    .\scripts\analyze-recording.ps1 race.jsonl -Out report.csv

.NOTES
    Recordings are written to a recordings\ folder beside the settings file:
      installed build -> %LocalAppData%\IRacingOverlay\recordings\
      source/demo     -> %LocalAppData%\IRacingOverlay.Dev\recordings\
    Capture one by launching with --record (e.g. .\scripts\run-demo.ps1 then add
    --record, or the installed app from a shortcut with --record appended).

    tools/ReplayAnalyzer is deliberately NOT in IRacingOverlay.sln, so the
    solution build and CI don't carry it. This script builds it on demand.
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    # The .jsonl recording to analyze.
    [Parameter(Position = 0, Mandatory = $true)]
    [string] $Recording,

    # Where to write the per-frame CSV. Defaults to the recording's name with a
    # .csv extension, beside it.
    [string] $Out
)

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\_common.ps1"

Initialize-Dotnet

$toolArgs = @($Recording)
if ($Out) {
    $toolArgs += @('--out', $Out)
}

Invoke-Dotnet 'run' '--project' 'tools/ReplayAnalyzer' '--verbosity' 'quiet' '--' @toolArgs
