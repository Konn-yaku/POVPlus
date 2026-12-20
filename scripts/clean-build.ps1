#Requires -Version 5.1
<#
.SYNOPSIS
    Removes local build intermediates for POV+ Enhanced.

.DESCRIPTION
    Deletes the dotnet bin/obj directories for src and tests, plus Python's
    scripts/__pycache__. It does not touch source files, the distributed
    artifacts directory, the root release archives, or Git metadata.

    Use -WhatIf to preview the deletions or -Confirm:$false to skip confirmation.

.EXAMPLE
    .\scripts\clean-build.ps1 -WhatIf

.EXAMPLE
    .\scripts\clean-build.ps1
#>
[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = [System.IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot))
$separator = [System.IO.Path]::DirectorySeparatorChar
$repoPrefix = $repoRoot.TrimEnd($separator) + $separator
$relativeTargets = @(
    'src\bin'
    'src\obj'
    'tests\bin'
    'tests\obj'
    'scripts\__pycache__'
)

foreach ($relative in $relativeTargets) {
    $target = [System.IO.Path]::GetFullPath((Join-Path $repoRoot $relative))
    if (-not $target.StartsWith($repoPrefix, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to clean outside repository: $target"
    }
    if (-not (Test-Path -LiteralPath $target)) {
        Write-Verbose "Not present: $relative"
        continue
    }
    if (-not (Test-Path -LiteralPath $target -PathType Container)) {
        throw "Expected a build directory: $target"
    }
    $item = Get-Item -LiteralPath $target -Force
    if (($item.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
        throw "Refusing to follow a reparse point: $target"
    }
    if ($PSCmdlet.ShouldProcess($target, 'Delete intermediate build output')) {
        Remove-Item -LiteralPath $target -Recurse -Force -ErrorAction Stop
        Write-Host "Removed: $relative"
    }
}
