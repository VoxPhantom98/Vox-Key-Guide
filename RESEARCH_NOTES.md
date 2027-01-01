# Vox Key Guide 0.3.0 - research and coverage

Reviewed December 27, 2026 against the locally installed SPT 5.0 database.

## Work completed

- Read all 28 pages of Tarkov101's 659-entry quest index.
- Extracted factual identifiers and quest associations for its 259 listed key/access items.
- Cross-checked all 100 quest-linked key entries, 98 linked/additional trader quest guides,
  and all ten story chapter pages. No quest/key association was silently left unmatched.
- Added map/building notes, chapter route references, alternative access cards, and
  distinctions between entering a map, unlocking a room, finding a key, handing it over,
  stashing it, and using an event extraction item.
- Checked missing named quest cases against additional quest/event guides.

This is a reconciliation of available evidence, not gameplay verification of every door.
Some source material is stale or incomplete. The source snapshots contain key/item names,
identifiers, short objective references, and associations, not copied walkthrough prose or images.

## Important corrections

- Golden Swag: the local plant zone is golden_zibbo_303. Old trailer-park requirements
  are removed after every source merge, including keys reintroduced by old quest pages.
- Supervisor: current local objectives stash three cash-register keys. Old hand-in
  descriptions do not override those local objectives.
- Collector: the Missam forklift key is a required hand-in even though its item category
  is not the ordinary Key category. Recognition now also uses the reviewed item registry.
- Ice Cream Cones: the ZB-014 magazine route is optional. The local optional key item
  objective remains separate from the door-access note.
- The Ticket: the ending-route RFID cards are alternatives, not three simultaneous
  requirements. Chapter summaries list stage/route possibilities rather than one loadout.
- Hidden Route: locating the Factory transit and taking it are different actions.
  Its Labs card note is optional for using the transit, not mandatory for locating it.
- The Other Side: marked-room choices are grouped as alternatives per map.
- Infected Lab: car keys and the collector map are alternative extraction items,
  separate from ordinary door keys.

## Coverage status

| Status | Records | Meaning |
| --- | ---: | --- |
| listed | 495 | Matched public objective/key data, with SPT-specific corrections |
| guide-listed | 46 | Additional guide evidence was reviewed |
| local-nonaccess | 179 | Local objectives prescribe no key item or named access area |
| partial | 19 | Some requirements are known; additional access remains unverified |
| unavailable | 127 | Insufficient evidence; no claim that keys are unnecessary |

There are 866 records total. 82 quests/stages list access keys; 35 list find/hand-over/stash
key requirements. These groups overlap. The totals include chapter/subtask records.

The remaining 146 incomplete records are not 146 independent playable trader quests.
Many have empty localized names and represent internal story/progression steps. Inspect
source/data/remaining-gaps.csv for their actual objective text and condition types.
The in-game chapter summary provides the broader known chapter keys while these internal
records remain incomplete. No missing record is automatically marked key-free.

## Sources and attribution

- https://tarkov101.com/keys and the quest/chapter URLs recorded in the factual snapshots.
- https://json.tarkov.dev/regular/tasks and https://json.tarkov.dev/pve/tasks.
- https://tarkov.help/en/quest/fog-of-war
- https://tarkov.help/en/quest/preliminary-survey
- https://wikiwiki.jp/eft/Mechanic/Doxed
- https://wikiwiki.jp/eft/Prapor/Number%20Temporarily%20Unavailable
- https://wikiwiki.jp/eft/Mechanic/Last%20spurt%20-%20Pioneer
- https://tarkovforge.com/task-guide/all-inclusive-support
- https://tarkovforge.com/task-guide/friend-from-norvinsk-part-5
- https://consolepcgaming.com/escape-from-tarkov-hidden-route-quest-guide/
- https://tarkov.aquapado.com/guide/en/event/
- Local SPT 5.0 quests.json, items.json, English localization, and mainQuests.json.

Item/quest names and IDs belong to Escape from Tarkov / Battlestate Games. Community
references are credited above. Vox Key Guide is independent and is not endorsed by these sites.

## Validation and limits

The 0.4.0 key context menu uses map/location facts from tools/tarkov101-keys-facts.json (https://tarkov101.com/keys).
Build-KeyLocations.ps1 filters these against the local item database and adds unmapped local keys as empty records.
The resulting 269 records contain 255 nonempty map entries. They are reference facts, not live door discovery.
Related quests are looked up in quest-keys.json, preserving that database's coverage limits.
The user tested the 0.4.0 popup and liked the 0.4.1 inline layout. Version 0.4.3 restores the popup by default, changes its controls to a single Close button, and offers the inline layout through an F12 setting. The user confirmed the revised controls and both display modes work in-game on SPT 5.0.1.

The mod builds against the available SPT 5.0 IL2CPP references. Regression checks validate
all bundled quest IDs and referenced item IDs/localized names, plus the specific corrections
above. Database generation is reproducible from the included projections and local SPT data.

The new story-panel patch and physical routes have not been tested in a running raid for
this version. Source agreement and valid IDs do not substitute for that test. The guide
does not currently remove keys as objectives are completed or detect which ending route
the player has chosen; chapter entries are explicitly labeled accordingly.
