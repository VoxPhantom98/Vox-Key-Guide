param(
    [string]$Database = 'D:\Tarkov server 5.0\SPT_Runtime\SPT_Data\database'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$quests = Get-Content (Join-Path $Database 'templates\quests.json') -Raw | ConvertFrom-Json -AsHashtable
$items = Get-Content (Join-Path $Database 'templates\items.json') -Raw | ConvertFrom-Json -AsHashtable
$locale = Get-Content (Join-Path $Database 'locales\global\en.json') -Raw | ConvertFrom-Json -AsHashtable
$guideKeyIds = @{}
foreach ($key in (Get-Content (Join-Path $PSScriptRoot 'tarkov101-keys-facts.json') -Raw | ConvertFrom-Json -AsHashtable).keys) { $guideKeyIds[$key.id] = $true }
$source = @{}
foreach ($file in @('tasks-projection.json', 'tasks-pve-projection.json')) {
    $feed = Get-Content (Join-Path $PSScriptRoot $file) -Raw | ConvertFrom-Json -AsHashtable
    if ($feed.tasks.Count -lt 400) { throw "Incomplete source dataset: $file" }
    foreach ($task in $feed.tasks) {
        # Prefer PvE when a task is present in both feeds.
        $source[$task.id] = $task
    }
}
function Is-Key([string]$id) {
    if ($guideKeyIds.ContainsKey($id)) { return $true }
    $seen = @{}
    while ($items.ContainsKey($id) -and !$seen.ContainsKey($id)) {
        if ($id -eq '543be5e94bdc2df1348b4568') { return $true }
        $seen[$id] = $true
        $id = $items[$id]._parent
        if (!$id) { break }
    }
    return $false
}
$result = [ordered]@{}
$report = [System.Collections.Generic.List[object]]::new()
foreach ($id in ($quests.Keys | Sort-Object)) {
    $quest = $quests[$id]
    $name = $locale[$id + ' name']
    if (!$name -and $quest.localization.en) { $name = $quest.localization.en[$id + ' name'] }
    if (!$name) { $name = $id }
    $conditions = @($quest.conditions.AvailableForFinish)
    $conditionIds = @($conditions | ForEach-Object { $_.id })
    $known = $source.ContainsKey($id)
    $groups = [System.Collections.Generic.List[object]]::new()
    $seen = @{}
    $coverage = if ($known) { 'listed' } else { 'unavailable' }
    if ($known) {
        foreach ($objective in $source[$id].objectives) {
            if ($objective.id -notin $conditionIds) { $coverage = 'partial'; continue }
            foreach ($keyGroup in $objective.keys) {
                $keys = @($keyGroup | Sort-Object -Unique)
                foreach ($key in $keys) {
                    if (!(Is-Key $key)) { throw "Not a valid local key: $key in $id" }
                }
                $signature = ($keys -join ',')
                $optional = [bool]$objective.optional
                if ($seen.ContainsKey($signature)) {
                    # The same key may serve a required and an optional objective.
                    if (!$optional) { $seen[$signature].optional = $false }
                    continue
                }
                $group = @{ keys=$keys; optional=$optional; purpose='access'; note='' }
                $seen[$signature] = $group
                $groups.Add($group)
            }
        }
    }
    # 1.0 changed the lighter placement to golden_zibbo_303. The public feeds
    # still attach the old trailer-park cabin key to that objective ID.
    if ($id -eq '5979eee086f774311955e614' -and
        @($conditions | Where-Object { $_.zoneIds -contains 'golden_zibbo_303' }).Count -gt 0) {
        $groups.Clear()
        $groups.Add(@{ keys=@('593aa4be86f77457f56379f8'); optional=$false; purpose='access'; note='Dorm room 303.' })
    }
    foreach ($condition in $conditions) {
        if ($condition.conditionType -notin @('FindItem','HandoverItem','LeaveItemAtLocation')) { continue }
        $keys = @($condition.target | Where-Object { Is-Key $_ })
        if ($keys.Count -eq 0) { continue }
        $purpose = switch ($condition.conditionType) { 'HandoverItem' { 'handover' } 'LeaveItemAtLocation' { 'stash' } default { 'obtain' } }
        $signature = $purpose + ':' + ($keys -join ',')
        if ($seen.ContainsKey($signature)) { continue }
        $seen[$signature] = $true
        $groups.Add(@{ keys=$keys; optional=![string]::IsNullOrEmpty($condition.parentId); purpose=$purpose; count=[Math]::Max(1,[int]$condition.value); note='' })
        if (!$known) { $coverage = 'partial' }
    }
    $result[$id] = [ordered]@{
        name=$name
        coverage=$coverage
        source= if ($known) { 'tarkov.dev PvE/regular objectives + local SPT 5.0 item conditions; 2026-12-27' } else { 'Local SPT 5.0 item conditions only; access keys unverified' }
        groups=@($groups.ToArray())
    }
    $report.Add([pscustomobject]@{ QuestId=$id; Quest=$name; Coverage=$coverage; AccessKeyGroups=@($groups | Where-Object {$_.purpose -eq 'access'}).Count; QuestItemKeyGroups=@($groups | Where-Object {$_.purpose -ne 'access'}).Count })
}
& (Join-Path $PSScriptRoot 'Merge-QuestKeyGuides.ps1') -Result $result -Quests $quests -Items $items -Locale $locale -OutputDirectory (Join-Path $root 'data')
$report.Clear()
foreach ($id in $result.Keys) {
    $entry = $result[$id]
    $type = if ($quests[$id].isStoryQuest) { 'story/chapter' } elseif ($entry.name -match '^Halloween:') { 'event' } else { 'trader/other' }
    $report.Add([pscustomobject]@{QuestId=$id; Quest=$entry.name; Kind=$type; Coverage=$entry.coverage; AccessKeyGroups=@($entry.groups|Where-Object purpose -eq 'access').Count; QuestItemKeyGroups=@($entry.groups|Where-Object {$_.purpose -in @('obtain','handover','stash')}).Count; EntryOptions=@($entry.groups|Where-Object purpose -eq 'entry').Count})
}
function Sort-JsonProperties($value) {
    if ($value -is [System.Collections.IDictionary]) {
        $sorted = [ordered]@{}
        foreach ($key in ($value.get_Keys() | Sort-Object)) {
            $sorted[$key] = Sort-JsonProperties $value[$key]
        }
        return $sorted
    }
    if ($value -is [array]) {
        $sorted = @($value | ForEach-Object { Sort-JsonProperties $_ })
        return ,$sorted
    }
    return $value
}
Sort-JsonProperties $result | ConvertTo-Json -Depth 12 | Set-Content (Join-Path $root 'data\quest-keys.json') -Encoding utf8
$report | Export-Csv (Join-Path $root 'data\quest-coverage.csv') -Encoding utf8
$gaps = foreach ($row in $report) {
    if ($row.Coverage -notin @('partial','unavailable')) { continue }
    $quest = $quests[$row.QuestId]
    $objectives = foreach ($condition in $quest.conditions.AvailableForFinish) {
        $text = $quest.localization.en[$condition.id]
        if (!$text) { $text = $locale[$condition.id] }
        if ($text) { $text }
    }
    [pscustomobject]@{QuestId=$row.QuestId; Quest=$row.Quest; Kind=$row.Kind; Coverage=$row.Coverage; Objectives=($objectives -join ' | '); ConditionTypes=(@($quest.conditions.AvailableForFinish.conditionType | Sort-Object -Unique) -join ', ')}
}
$gaps | Export-Csv (Join-Path $root 'data\remaining-gaps.csv') -Encoding utf8
$report | Group-Object Coverage | Select-Object Name,Count | Format-Table
'TOTAL ' + $result.Count
'QUESTS WITH ACCESS KEYS ' + @($report | Where-Object AccessKeyGroups -gt 0).Count
'QUESTS WITH ITEM KEYS ' + @($report | Where-Object QuestItemKeyGroups -gt 0).Count
