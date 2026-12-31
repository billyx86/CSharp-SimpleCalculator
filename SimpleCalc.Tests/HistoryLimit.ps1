# Run after dotnet build SimpleCalculator.sln.
$ErrorActionPreference = 'Stop'
$app = Join-Path $PSScriptRoot '../SimpleCalc/bin/Debug/net8.0/SimpleCalc.dll'
$notice = 'History size limited to 1000 results.'

# Keep results 2 through 1001. Printing a notice alone should not pass the test.
$session = foreach ($n in 1..1001) { "$n`n0`n+" }
$session += "0`n0`nhistory`n0`n0`nexit"
$output = $session | dotnet $app --history 1000000
if ($LASTEXITCODE -ne 0 -or $output[0] -ne $notice) { throw 'Missing limit notice' }
$start = [array]::IndexOf($output, 'Recent results (oldest first):') + 1
if ($start -eq 0 -or ($output[$start..($start + 999)] -join ',') -ne (2..1001 -join ',') -or
    $output[$start + 1000] -notlike 'Enter your first number:*') {
    throw 'Expected exactly the newest 1000 results'
}

$output = '1001' | dotnet $app --history=0
if ($LASTEXITCODE -ne 0 -or $output -notcontains $notice) { throw 'Retry bypassed the limit' }

$output = '' | dotnet $app --history=1000
if ($LASTEXITCODE -ne 0 -or $output -contains $notice) { throw 'Unexpected notice at the limit' }

$output = @() | dotnet $app --history 0
if ($LASTEXITCODE -ne 0 -or -not ($output -like '*default history size of 10.*')) { throw 'Invalid size with EOF should keep the default' }
