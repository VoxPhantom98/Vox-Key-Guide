param([string]$Database = 'D:\Tarkov server 5.0\SPT_Runtime\SPT_Data\database')
$ErrorActionPreference = 'Stop'
$items = Get-Content (Join-Path $Database 'templates\items.json') -Raw | ConvertFrom-Json -AsHashtable
$facts = Get-Content (Join-Path $PSScriptRoot 'tarkov101-keys-facts.json') -Raw | ConvertFrom-Json
$entries = [ordered]@{}
foreach ($key in ($facts.keys | Sort-Object id)) {
    if ($items.ContainsKey($key.id)) {
        $entries[$key.id] = [ordered]@{ maps = @($key.maps | Select-Object -Unique); location = $key.location }
    }
}
# Include unmapped local keys so the menu can explain missing coverage.
foreach ($id in ($items.Keys | Sort-Object)) {
    $item = $items[$id]
    if ($item._type -ne 'Item' -or $entries.Contains($id)) { continue }
    $parent = $item._parent
    $seen = @{}
    while ($parent -and $items.ContainsKey($parent) -and !$seen.ContainsKey($parent)) {
        $seen[$parent] = $true
        if ($parent -in @('5c99f98d86f7745c314214b3', '5c164d2286f774194c5e69fa')) {
            $entries[$id] = [ordered]@{ maps = @(); location = '' }
            break
        }
        $parent = $items[$parent]._parent
    }
}
$entries | ConvertTo-Json -Depth 6 | Set-Content (Join-Path $PSScriptRoot '..\data\key-locations.json') -Encoding utf8
Write-Output "Key entries: $($entries.Count); mapped locations: $(@($entries.Values | Where-Object { $_.maps.Count -gt 0 }).Count)"
