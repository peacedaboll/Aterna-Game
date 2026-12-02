param([string[]]$Names=@())
$ErrorActionPreference = 'Stop'
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
Set-Location -LiteralPath $projectRoot
$reportDir = Join-Path $projectRoot 'docs/arama-repair-2026-11-25'
$cases = @(
    @{name='refinement'; request='Temp/refinement-check.request'; result='docs/exploration-refinement-2026-11-24/editor/results.txt'},
    @{name='rootways'; request='Temp/rootways-check.request'; result='docs/rootways-2026-11-22/results.txt'},
    @{name='route'; request='Temp/AramaRoute/check.request'; result='docs/gameplay-audit-2026-11-18/editor-route/results.txt'},
    @{name='inventory'; request='Temp/inventory-check.request'; result='docs/inventory-abilities-2026-11-23/editor/results.txt'},
    @{name='training'; request='Temp/training-course-check.request'; result='docs/training-courtyard-2026-11-23/editor/results.txt'},
    @{name='progression'; request='Temp/AramaProgress/check.request'; result='docs/art/arama-progression/editor/results.txt'},
    @{name='boss'; request='Temp/AramaJustice/check.request'; result='docs/boss-justice-2026-11-18/editor/results.txt'}
)
if($Names.Count -gt 0){$cases=@($cases | Where-Object {$_.name -in $Names})}
$summary = @()
if(Test-Path -LiteralPath (Join-Path $reportDir 'regressions.tsv')){$summary=@(Get-Content -LiteralPath (Join-Path $reportDir 'regressions.tsv') | Where-Object {($_.Split("`t")[0]) -notin $cases.name})}
foreach ($case in $cases) {
    New-Item -ItemType Directory -Path (Split-Path $case.request) -Force | Out-Null
    $start = Get-Date
    Set-Content -LiteralPath ($case.request + '.next') -Value 'run'
    Move-Item -LiteralPath ($case.request + '.next') -Destination $case.request -Force
    Write-Output "Running $($case.name)"
    $deadline = (Get-Date).AddMinutes(5)
    do {
        Start-Sleep -Milliseconds 1000
        $fresh = (Test-Path -LiteralPath $case.result) -and (Get-Item -LiteralPath $case.result).LastWriteTime -gt $start
        $stopped = (Get-Content -LiteralPath 'Temp/UIIntegration/play-state.txt' -ErrorAction SilentlyContinue) -eq 'EnteredEditMode'
        if ($fresh -and $stopped) { break }
    } while ((Get-Date) -lt $deadline)
    if (!$fresh -or !$stopped) { throw "Timed out waiting for $($case.name)" }
    $lines = Get-Content -LiteralPath $case.result
    $pass = @($lines | Where-Object { $_.StartsWith('PASS') }).Count
    $fail = @($lines | Where-Object { $_.StartsWith('FAIL') }).Count
    Copy-Item -LiteralPath $case.result -Destination (Join-Path $reportDir ($case.name + '-results.txt'))
    $summary += "$($case.name)`tPASS=$pass`tFAIL=$fail`t$((Get-Date).ToString('o'))"
    $summary | Set-Content -LiteralPath (Join-Path $reportDir 'regressions.tsv')
    Write-Output "$($case.name): PASS=$pass FAIL=$fail"
    if ($fail -gt 0) { throw "Regression failed: $($case.name). See copied results." }
}
