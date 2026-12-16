$logPath = "SCUM.log"
$outputPath = "listitems.txt"
$excludePath = "excludeitems.txt"

$items = @()
$inList = $false

# Load exclusion list: one item per line, blank lines and lines starting with # are ignored
$excludeItems = @()
if (Test-Path $excludePath) {
    $excludeItems = @(Get-Content $excludePath |
        ForEach-Object { $_.Trim() } |
        Where-Object { $_ -and -not $_.StartsWith('#') })
}

Get-Content $logPath | ForEach-Object {
    if ($_ -match "START OF 'Item' LIST") {
        $inList = $true
        return
    }
    if ($_ -match "END OF 'Item' LIST") {
        $inList = $false
        return
    }

    if ($inList) {
        # Match: Sender player state null for message <Item>!
        if ($_ -match "Sender player state null for message (.+)!") {
            $items += $matches[1]
        }
        # Match: LogSCUM:     <Item>
        elseif ($_ -match "LogSCUM:\s+(.+)") {
            $items += $matches[1].Trim()
        }
    }
}

$filteredItems = $items
if ($excludeItems.Count -gt 0) {
    $excluded = @($items | Where-Object { $_ -in $excludeItems })
    $filteredItems = $items | Where-Object { $_ -notin $excludeItems }
    if ($excluded.Count -gt 0) {
        Write-Host "Excluded $($excluded.Count) item(s): $($excluded -join ', ')" -ForegroundColor Yellow
    }
}

$cleanItems = $filteredItems | Sort-Object { [regex]::Replace($_, '\d+', { $args[0].Value.PadLeft(20, '0') }) } -Unique

if ($outputPath) {
    $cleanItems | Set-Content $outputPath -Encoding UTF8
    Write-Host "`nSaved to: $outputPath" -ForegroundColor Green
}

$combined = Get-Content "listitems.txt", "cookingdishes.txt" | Sort-Object { [regex]::Replace($_, '\d+', { $args[0].Value.PadLeft(20, '0') }) } -Unique

$combined | Set-Content "FetchItems.txt"
$combined | Set-Content "RewardItems.txt"
$combined | Set-Content "TradeItems.txt"

Write-Host "Saved $($combined.Count) items to FetchItems.txt and RewardItems.txt" -ForegroundColor Green