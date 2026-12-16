$combined = Get-Content "listitems.txt", "cookingdishes.txt" | Sort-Object { [regex]::Replace($_, '\d+', { $args[0].Value.PadLeft(20, '0') }) } -Unique

$combined | Set-Content "FetchItems.txt"
$combined | Set-Content "RewardItems.txt"
$combined | Set-Content "TradeItems.txt"

Write-Host "Saved $($combined.Count) items to FetchItems.txt and RewardItems.txt" -ForegroundColor Green