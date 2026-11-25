# Create specs/NNN-<name>/ from the templates. Usage: scripts/new-feature.ps1 -Name short-name
param([Parameter(Mandatory = $true)][string]$Name)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$last = Get-ChildItem -Directory (Join-Path $root 'specs') | Where-Object { $_.Name -match '^\d{3}-' } |
    ForEach-Object { [int]$_.Name.Substring(0, 3) } | Sort-Object | Select-Object -Last 1
$next = '{0:D3}' -f ([int]$last + 1)
$dir = Join-Path $root "specs/$next-$Name"
New-Item -ItemType Directory -Force -Path (Join-Path $dir 'contracts'), (Join-Path $dir 'checklists') | Out-Null
$t = Join-Path $root '.specify/templates'
Copy-Item (Join-Path $t 'spec-template.md') (Join-Path $dir 'spec.md')
Copy-Item (Join-Path $t 'plan-template.md') (Join-Path $dir 'plan.md')
Copy-Item (Join-Path $t 'tasks-template.md') (Join-Path $dir 'tasks.md')
Copy-Item (Join-Path $t 'checklist-template.md') (Join-Path $dir 'checklists/requirements.md')
Get-ChildItem $dir -Filter *.md | ForEach-Object {
    (Get-Content $_.FullName -Raw).Replace('NNN-short-name', "$next-$Name").Replace('NNN', $next) | Set-Content $_.FullName -NoNewline
}
Write-Output $dir
