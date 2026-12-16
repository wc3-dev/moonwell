# Compares the public API of each package in a folder with the last release of the same package on nuget.org, with
# Microsoft.DotNet.ApiCompat.Tool (.config/dotnet-tools.json), and keeps the beta's promise (docs/contributing.md):
#   - only the third number went up (0.70.0 to 0.70.1): a removed or changed public member fails, named with its package;
#   - the second number or the first went up: nothing fails, the list of what was removed or changed is written, so the
#     notes of docs/breaking.md can be checked against it;
#   - a package with no release yet has nothing to compare with and passes.
# What the tool does not see (a changed default value, a changed constant or enum value) is in docs/contributing.md.
# Usage: pwsh .github/scripts/Check-PublicApi.ps1 -Feed feed [-Baseline 0.63.1]
param(
  [Parameter(Mandatory)] [string] $Feed,
  # Compare with this version instead of the last release (to try the check on two releases that exist).
  [string] $Baseline,
  # Lines of one package's list that are printed; the whole list is in api-changes.txt beside the feed.
  [int] $Show = 100
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$work = Join-Path ([IO.Path]::GetTempPath()) ('moonwell-api-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $work | Out-Null
$full = Join-Path (Split-Path (Resolve-Path $Feed)) 'api-changes.txt'
Set-Content $full ''
$failed = @()
$summary = @()

foreach ($nupkg in Get-ChildItem $Feed -Filter *.nupkg | Where-Object { $_.Name -notlike '*.symbols.nupkg' } | Sort-Object Name) {
  if ($nupkg.Name -notmatch '^(?<id>.+?)\.(?<version>\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?)\.nupkg$') { throw "Not a package name: $($nupkg.Name)" }
  $id = $Matches.id
  $version = [version]($Matches.version -replace '-.*$', '')

  if ($Baseline) { $old = $Baseline } else {
    try { $index = Invoke-RestMethod "https://api.nuget.org/v3-flatcontainer/$($id.ToLower())/index.json" }
    catch {
      if ($_.Exception.Response.StatusCode -eq 404) { Write-Host "$id $($version): new, nothing to compare with"; continue }
      throw
    }
    # The last release before this one: the highest version with no suffix that is lower than this package's.
    $old = $index.versions | Where-Object { $_ -notmatch '-' -and [version]$_ -lt $version } | Sort-Object { [version]$_ } | Select-Object -Last 1
    if (-not $old) { Write-Host "$id $($version): no earlier release, nothing to compare with"; continue }
  }

  $oldFile = Join-Path $work "$id.$old.nupkg"
  try { Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/$($id.ToLower())/$old/$($id.ToLower()).$old.nupkg" -OutFile $oldFile }
  catch {
    # Only with -Baseline: the package did not exist in that version yet, so it is new.
    if ($Baseline -and $_.Exception.Response.StatusCode -eq 404) { Write-Host "$id $($version): no release $old, nothing to compare with"; continue }
    throw
  }
  # A package with no library (the tool, the template) has no API for the tool to read: say so, and do not call it unchanged.
  $libraries = @($nupkg.FullName, $oldFile | ForEach-Object {
    $zip = [IO.Compression.ZipFile]::OpenRead($_)
    try { @($zip.Entries | Where-Object { $_.FullName -like 'lib/*.dll' }).Count } finally { $zip.Dispose() }
  })
  if ($libraries[0] -eq 0) { Write-Host "$id $($old) to $($version): no library in the package, nothing to compare"; Add-Content $full "== $id $old to $($version): no library"; continue }
  if ($libraries[1] -eq 0) { Write-Host "$id $($old) to $($version): no library in $old, nothing to compare"; Add-Content $full "== $id $old to $($version): no library in $old"; continue }
  $strict = ([version]$old).Major -eq $version.Major -and ([version]$old).Minor -eq $version.Minor

  $out = @(dotnet tool run apicompat -- package $nupkg.FullName --baseline-package $oldFile --enable-rule-cannot-change-parameter-name --enable-rule-attributes-must-match 2>&1 | ForEach-Object { "$_" })
  $code = $LASTEXITCODE
  $lines = @($out | Where-Object { $_ -match '^CP\d{4}:' })
  if ($code -ne 0 -and $lines.Count -eq 0) { throw "ApiCompat failed for $id ($old to $version):`n$($out -join "`n")" }

  $mode = if ($strict) { 'only fixes allowed' } else { 'list only' }
  Add-Content $full "== $id $old to $version ($mode): $($lines.Count)"
  Add-Content $full $lines
  if ($lines.Count -eq 0) { Write-Host "$id $old to $($version): nothing removed or changed"; continue }

  $counts = ($lines | ForEach-Object { $_.Substring(0, 6) } | Group-Object | Sort-Object Name | ForEach-Object { "$($_.Name) x$($_.Count)" }) -join ', '
  Write-Host "::group::$id $old to $($version): $($lines.Count) removed or changed ($counts), $mode"
  $lines | Select-Object -First $Show | ForEach-Object { Write-Host $_ }
  if ($lines.Count -gt $Show) { Write-Host "... and $($lines.Count - $Show) more, all of them in api-changes.txt" }
  Write-Host '::endgroup::'
  $summary += "- $id $old to ${version}: $($lines.Count) ($counts)"
  if ($strict) { $failed += "$id ($($lines.Count))" }
}

Remove-Item $work -Recurse -Force
if ($env:GITHUB_STEP_SUMMARY -and $summary) { Add-Content $env:GITHUB_STEP_SUMMARY ("### Public API removed or changed since the last release`n`n" + ($summary -join "`n")) }
if ($failed) {
  throw "A release that only fixes removed or changed public members of: $($failed -join ', '). The list is above; a change that breaks maps waits for the next minor version (docs/breaking.md)."
}
