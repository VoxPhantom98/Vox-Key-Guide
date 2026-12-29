param($Result, $Quests, $Items, $Locale, [string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
$facts = Get-Content (Join-Path $PSScriptRoot 'tarkov101-keys-facts.json') -Raw | ConvertFrom-Json -AsHashtable
$reviews = Get-Content (Join-Path $PSScriptRoot 'tarkov101-guide-facts.json') -Raw | ConvertFrom-Json -AsHashtable
$audit = [System.Collections.Generic.List[object]]::new()
function Normalize-Quest([string]$name) {
    $name = $name -replace '[\(\[]\s*(USEC|BEAR|Pv[EP] Zone)\s*[\)\]]', '' -replace '\s*-\s*(USEC|BEAR|Pv[EP] Zone)$', ''
    return ($name.ToLowerInvariant() -replace '[^a-z0-9]', '')
}
function Add-GuideGroup($entry, [string]$key, [string]$requirement, [string]$purpose, [string]$note) {
    $existing = @($entry.groups | Where-Object { $_.keys -contains $key -and $_.purpose -eq $purpose })
    if ($existing.Count) {
        if (!$existing[0].note -and $note) { $existing[0].note = $note }
        return 'already mapped'
    }
    $entry.groups = @($entry.groups) + @(@{keys=@($key); optional=($requirement -eq 'optional'); purpose=$purpose; requirement=$requirement; note=$note})
    return 'added'
}
$questIndex = @{}
foreach ($id in $Result.Keys) {
    $normal = Normalize-Quest $Result[$id].name
    if (!$questIndex.ContainsKey($normal)) { $questIndex[$normal] = @() }
    $questIndex[$normal] += $id
}
foreach ($key in $facts.keys) {
    if (!$Items.ContainsKey($key.id)) { throw "Unknown key from guide: $($key.id)" }
    foreach ($relation in $key.quests) {
        $matches = @($questIndex[(Normalize-Quest $relation.name)] | Where-Object { $_ })
        if (!$matches.Count) {
            $audit.Add([pscustomobject]@{Quest=$relation.name; QuestId=''; Key=$key.name; KeyId=$key.id; Action='unmatched quest'; Evidence=$relation.url})
            continue
        }
        foreach ($id in $matches) {
            $entry = $Result[$id]
            $isChapter = [bool]$Quests[$id].isStoryQuest -and $relation.url.EndsWith('/story-chapters')
            $review = @($reviews.guides | Where-Object { $_.url -eq $relation.url }) | Select-Object -First 1
            $declared = $review -and @($review.declared | Where-Object { (Normalize-Quest $_.name) -eq (Normalize-Quest $key.name) }).Count -gt 0
            $isHandIn = $relation.qualifier -match 'hand in'
            $purpose = if ($isHandIn) { 'handover' } else { 'access' }
            $requirement = if ($isChapter) { 'route' } elseif ($declared) { 'required' } else { 'reference' }
            $note = (@($key.maps) -join ' / ')
            if ($key.location) { $note += ': ' + $key.location }
            if ($isChapter) { $note += '. Depends on chapter stage/route.' }
            # This old cabin-key link contradicts the actual SPT 1.0 plant zone.
            if ($id -eq '5979eee086f774311955e614' -and $key.id -eq '5913611c86f77479e0084092' -and
                @($Quests[$id].conditions.AvailableForFinish | Where-Object { $_.zoneIds -contains 'golden_zibbo_303' }).Count) {
                $action = 'excluded: old lighter placement'
            }
            elseif ($isHandIn -and @($entry.groups | Where-Object { $_.keys -contains $key.id -and $_.purpose -eq 'stash' }).Count) {
                $action = 'local stash condition replaces old hand-in guide'
            }
            elseif ($isHandIn -and !@($entry.groups | Where-Object { $_.keys -contains $key.id -and $_.purpose -eq 'handover' }).Count) {
                $action = 'excluded: no matching local hand-over condition'
            }
            else {
                if ($relation.name -eq 'Ice Cream Cones') {
                    $requirement = 'optional'; $note = 'Woods: ZB-014 bunker. Optional magazine route; magazines can be found elsewhere.'
                }
                $action = Add-GuideGroup $entry $key.id $requirement $purpose $note
                if ($action -eq 'added' -and $entry.coverage -eq 'unavailable') { $entry.coverage = 'guide-listed' }
                if ($entry.source -notmatch 'Tarkov101') { $entry.source += '; Tarkov101 key index and linked quest guides, 2026-12-27' }
            }
            $audit.Add([pscustomobject]@{Quest=$entry.name; QuestId=$id; Key=$key.name; KeyId=$key.id; Action=$action; Evidence=$relation.url})
        }
    }
}

# Narrow local analysis: generic kills, dialogue/standing/hideout checks, and
# ordinary item collections without a named world zone do not prescribe a door.
# Quest-item searches, physical visits, planting, and unknown types stay unknown.
for ($pass=0; $pass -lt 8; $pass++) {
    foreach ($id in $Result.Keys) {
        $entry = $Result[$id]
        if ($entry.coverage -ne 'unavailable' -or $entry.groups.Count) { continue }
        $conditions = @($Quests[$id].conditions.AvailableForFinish)
        if (!$conditions.Count) { continue }
        $safe = $true
        foreach ($condition in $conditions) {
            switch ($condition.conditionType) {
                { $_ -in @('GlobalVariableValue','TraderStanding','TraderLoyalty','Skill','HideoutArea','WeaponAssembly','HandoverItem') } { }
                'FindItem' {
                    foreach ($target in $condition.target) {
                        if (!$Items.ContainsKey($target) -or $Items[$target]._props.QuestItem) { $safe=$false }
                    }
                }
                'CounterCreator' {
                    foreach ($sub in $condition.counter.conditions) {
                        if ($sub.conditionType -notin @('Location','Kills','ExitStatus')) { $safe=$false }
                    }
                }
                'Quest' {
                    foreach ($target in @($condition.target)) {
                        if (!$Result.Contains($target) -or $Result[$target].coverage -ne 'local-nonaccess') { $safe=$false }
                    }
                }
                default { $safe=$false }
            }
        }
        if ($safe) {
            $entry.coverage='local-nonaccess'
            $entry.source += '; local objectives checked: no named access area or key item'
        }
    }
}

# Quest pages sometimes list keys absent from the key index itself.
foreach ($guide in $reviews.guides) {
    $matches = @($questIndex[(Normalize-Quest $guide.title)] | Where-Object { $_ })
    foreach ($id in $matches) {
        $entry = $Result[$id]
        foreach ($declared in $guide.declared) {
            $key = @($facts.keys | Where-Object { (Normalize-Quest $_.name) -eq (Normalize-Quest $declared.name) }) | Select-Object -First 1
            if (!$key) { throw "Unresolved declared key: $($declared.name)" }
            $action = Add-GuideGroup $entry $key.id 'required' 'access' ((@($key.maps) -join ' / ') + ': ' + $key.location)
            $audit.Add([pscustomobject]@{Quest=$entry.name; QuestId=$id; Key=$key.name; KeyId=$key.id; Action=$action; Evidence=$guide.url})
        }
        foreach ($keyId in $guide.mentionedKeyIds) {
            if (@($entry.groups | Where-Object { $_.keys -contains $keyId }).Count) { continue }
            $key = @($facts.keys | Where-Object id -eq $keyId) | Select-Object -First 1
            $action = Add-GuideGroup $entry $keyId 'reference' 'access' ((@($key.maps) -join ' / ') + ': ' + $key.location)
            $audit.Add([pscustomobject]@{Quest=$entry.name; QuestId=$id; Key=$key.name; KeyId=$key.id; Action=$action; Evidence=$guide.url})
        }
        if ($entry.coverage -eq 'unavailable' -or ($entry.coverage -eq 'partial' -and $entry.source.StartsWith('Local SPT'))) { $entry.coverage = 'guide-listed' }
        if ($entry.source -notmatch 'Tarkov101') { $entry.source += '; Tarkov101 quest guide reviewed, 2026-12-27' }
    }
}

# Story chapters use their own panel. Include key facts explicitly listed in the
# chapter steps as route-dependent; a whole chapter is not one mandatory loadout.
foreach ($chapter in $reviews.chapters) {
    $matches = @($questIndex[(Normalize-Quest $chapter.name)] | Where-Object { $_ })
    foreach ($id in $matches) {
        foreach ($step in $chapter.steps) {
            foreach ($name in $step.items) {
                $key = @($facts.keys | Where-Object { (Normalize-Quest $_.name) -eq (Normalize-Quest $name) }) | Select-Object -First 1
                if (!$key) { throw "Unresolved chapter key: $name" }
                $action = Add-GuideGroup $Result[$id] $key.id 'route' 'access' 'Chapter route: Terminal access or evacuation; obtain and use at the relevant stage.'
                $audit.Add([pscustomobject]@{Quest=$chapter.name; QuestId=$id; Key=$name; KeyId=$key.id; Action=$action; Evidence=$chapter.url})
            }
        }
        if ($Result[$id].coverage -eq 'unavailable') { $Result[$id].coverage = 'guide-listed' }
        if ($Result[$id].source -notmatch 'Tarkov101') { $Result[$id].source += '; Tarkov101 chapter guide, 2026-12-27' }
    }
}

# A local objective with a named locked room supplies stronger evidence than a
# chapter-wide index. These reviewed rules are intentionally narrow.
$rules = Get-Content (Join-Path $PSScriptRoot 'reviewed-key-overrides.json') -Raw | ConvertFrom-Json -AsHashtable
foreach ($rule in $rules) {
    foreach ($id in $rule.quests) {
        if (!$Result.Contains($id)) { throw "Override quest is missing: $id" }
        $entry = $Result[$id]
        if ($rule.replaceAccess) { $entry.groups = @($entry.groups | Where-Object { $_.purpose -ne 'access' }) }
        if ($rule.removeKeys) { $entry.groups = @($entry.groups | Where-Object { !@($_.keys | Where-Object { $_ -in $rule.removeKeys }).Count }) }
        foreach ($group in $rule.groups) {
            foreach ($key in $group.keys) { if (!$Items.ContainsKey($key)) { throw "Override key is missing: $key" } }
            $entry = $Result[$id]
            $same = @($entry.groups | Where-Object { (@($_.keys | Sort-Object) -join ',') -eq (@($group.keys | Sort-Object) -join ',') -and $_.purpose -eq $group.purpose })
            if ($same.Count) {
                $same[0].optional = $group.optional
                $same[0].requirement = $group.requirement
                $same[0].note = $group.note
            } else { $entry.groups = @($entry.groups) + @($group) }
        }
        if ($Result[$id].coverage -eq 'unavailable') { $Result[$id].coverage = 'guide-listed' }
        $Result[$id].source += '; reviewed local objective/guide override'
        if ($rule.source) { $Result[$id].source += ': ' + $rule.source }
    }
}

# A Labs card is one direct-entry option, not a door key and not mandatory
# when a permitted transit or other entry method is used.
$labsCard = @($facts.keys | Where-Object name -eq 'TerraGroup Labs access keycard') | Select-Object -First 1
foreach ($id in $Result.Keys) {
    $quest = $Quests[$id]
    $serialized = $quest.conditions.AvailableForFinish | ConvertTo-Json -Depth 30 -Compress
    if ($quest.location -in @('laboratory','5b0fc42d86f7744a585f9105') -or $serialized -match '"laboratory"') {
        $null = Add-GuideGroup $Result[$id] $labsCard.id 'entry' 'entry' 'The Lab entry card. Check your selected entry method; this is not a room key.'
    }
}
# These additional guides were opened separately because they are missing from
# Tarkov101's current index. Absence of a listed door key is not a global proof.
foreach ($id in $Result.Keys) {
    $entry = $Result[$id]
    $sourceUrl = switch ($entry.name) {
        'Fog of War' { 'https://tarkov.help/en/quest/fog-of-war' }
        'Preliminary Survey' { 'https://tarkov.help/en/quest/preliminary-survey' }
        'Doxed' { 'https://wikiwiki.jp/eft/Mechanic/Doxed' }
        'Number Temporarily Unavailable' { 'https://wikiwiki.jp/eft/Prapor/Number%20Temporarily%20Unavailable' }
        'All-Inclusive Support' { 'https://tarkovforge.com/task-guide/all-inclusive-support' }
        'Hidden Route' { 'https://consolepcgaming.com/escape-from-tarkov-hidden-route-quest-guide/' }
        'Friend from Norvinsk - Part 5' { 'https://tarkovforge.com/task-guide/friend-from-norvinsk-part-5' }
        'Last Spurt - Pioneer' { 'https://wikiwiki.jp/eft/Mechanic/Last%20spurt%20-%20Pioneer' }
        default { if ($entry.name -like 'Halloween:*') { 'https://tarkov.aquapado.com/guide/en/event/' } }
    }
    if ($sourceUrl) {
        if ($entry.coverage -eq 'unavailable') { $entry.coverage = 'guide-listed' }
        $entry.source += '; additional guide reviewed: ' + $sourceUrl
    }
}
$audit | Export-Csv (Join-Path $OutputDirectory 'guide-import-audit.csv') -Encoding utf8
$unmatched = @($audit | Where-Object Action -eq 'unmatched quest')
if ($unmatched.Count) { Write-Warning "$($unmatched.Count) quest/key links could not be matched; inspect guide-import-audit.csv" }
'GUIDE LINKS ADDED ' + @($audit | Where-Object Action -eq 'added').Count
