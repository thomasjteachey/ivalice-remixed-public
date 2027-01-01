# Testing the mod in the game

The code mod has a test mode. It watches each battle you play and writes a report page: which of ReMixed's mechanics
fired, any errors, what hasn't been seen yet and how to make it happen, plus a checklist of things only you can check
(menus, what's shown on screen).

None of the mod has been tried in the game yet, so the first battles are the real test.

## Turning it on

1. In Reloaded-II, select "Ivalice ReMixed", then **Configure Mod**.
2. Under **Testing**, set **Test mode**:
   - **Record**: you play as usual; the mod records what happens.
   - **RecordAndAutoBattle**: the same, and the AI plays your units too, so a battle plays itself. Untested so far:
     if your units still wait for orders, use Record.
   - **Off** (the default): nothing is recorded.
3. Start the game from Reloaded-II and play battles. On the Steam Deck, the **Reloaded-II - Ivalice ReMixed** entry
   opens these settings from Gaming Mode (STEAM_DECK.md); close it, then start the modded entry. Random battles on the world map are the quickest way in.

The test mode doesn't change the game's speed.

## Reading the results

After every battle (and when the game closes) the mod writes two files to its settings folder in Reloaded-II,
`Reloaded-II\User\Mods\fftivc.gameplay.ivaliceremixed\` (on the Deck, under
`~/Desktop/Reloaded-II - FINAL FANTASY TACTICS - The Ivalice Chronicles/`):

- **TestReport.html**: open it in a browser. From the top:
  - **Errors**: anything the mod logged as an error, by battle. This should stay empty.
  - **Mechanics seen**: each mechanic that fired, in how many battles, with example lines.
  - **Not seen yet**: the mechanics still to try, each with a way to make it happen.
  - **Battles**: one entry per battle, won or not, with what fired in it. "Outside battles" holds what happened in
    the menus (job changes, unlearning).
  - **Hand checks**: the Testing list from [GAMEPLAY_TODO.md](GAMEPLAY_TODO.md). Tick them as you go; the ticks are
    kept in that browser.
- **TestResults.json**: the same results as data.

A battle you lose, retry or quit is recorded as not reaching the battle end.

## Rerunning

Play another battle: its results are added to the report. To start over, close the game and delete
`TestResults.json`. The last 60 battles are kept.

If something looks wrong, the Reloaded-II log (its console, or `Reloaded-II\Logs\`) has a `trace` line for each
mechanic as it fires; the report's examples are taken from those lines.

## The offline check

Each build also runs the offline check (`python -I tools/build_mod.py`), which tests the code mod against your copy of
the exe without starting the game. The test mode has its own checks there, on a made-up battle.

## Test saves

`python -I tools/make_story_regression_saves.py enhanced.png out-dir` makes two one-slot saves for the Luso story
regressions. `before-gariland.png` loads at Mandalia at story progress 4; enter adjacent Gariland for Biggs and Wedge,
then verify it returns to Gariland without a Mandalia battle in the sky. `before-araguay.png` loads beside Araguay
Woods at story progress 0x10 with Luso already met; enter Araguay, then verify the battle and his scene leave story
progress at 0x11 with Araguay no longer mandatory. The source save is untouched; `--from-slot` chooses the party
copied into FILE01.

`python -I tools/check_story_regressions.py` checks the generated event bytecode without launching the game. It walks
all generated handoffs and simulates the exit-state writes for Araguay, Luso's thanks and Mandalia; the normal mod
build runs the same check and fails if those states regress.

`python -I tools/make_test_saves.py enhanced.png out.png` adds two slots to a copy of your manual save (the slots you
have stay as they are), made from FILE03 (`--from-slot` picks another):

- FILE04: Ramza with Secret Hunt, the first generic with Throw Item equipped, and a Chocobo (Boco) in the roster: for
  the dismissal poach and its message, the job change to Chemist taking off Throw Item, and riding.
- FILE05: the same with a Black Chocobo (Kuro) too.

The save's layout is in the tool's notes (50 slots of 0x9CE4 bytes after a 16-byte header with a CRC32; a slot's
roster at +0x518). On the Deck the saves are in `Documents/My Games/FINAL FANTASY TACTICS - Ivalice ReMixed/Steam/
<id>/enhanced.png` inside the game's Proton prefix; back it up before putting a test save there (2026-11-04: in
`~/Downloads/ivalice-remixed/save-backup-before-test-saves`). Close the game without saving first, or it writes its
own copy back.

## Driving the game from the PC (for the mod's own tests)

`tools/harness.py` runs the game on a hidden desktop of its own (muted, never on screen, no focus taken) and drives it
through the mod's pipe; the notes at the top of the tool list every command, and docs/analysis/story-flow-plan.md
("Testing without the Deck") says how it works. Always `stop` a started game when done.

The enforced order is:

1. Run the offline build and audits.
2. Use `checkpoint` for exact event phases and dialogue screenshots. Its default direct-phase mode does not play the
   battle; `--victory` is the targeted gate for a real victory-condition transition without taking turns.
3. Run `battle --integration` once, only after the targeted checkpoints pass.

`battle` refuses to run without `--integration`, so a screenshot or event bug cannot accidentally start another slow
end-to-end playthrough.

```bash
python -I tools/harness.py start --world
python -I tools/harness.py checkpoint 34D 7C 5 --messages 30 49
python -I tools/harness.py checkpoint 34D 7C --victory --advance-phase 2 4 --dismiss-end-phase 2 --messages 30 49 --after-event
python -I tools/harness.py battle 34D --integration --units 1
python -I tools/harness.py stop
```

Tavern Dispatch coverage uses a disposable startup location and one targeted command:

```powershell
python -I tools/harness.py start --world --location 2
python -I tools/harness.py dispatch all --file work/harness/shots/dispatch-all.png
```

`start --location N` patches all three serialized world-location fields and the checksum in the restored private
harness copy of the manual save, and disables that run's restored autosave so Continue uses it. The checked-in
baseline and the player's PC/Deck saves are untouched; the next `start` restores the baseline again. This provides a
generic, real startup teleport without mutating live world-map memory.

`dispatch` waits until the boot autopilot has stopped sending input, selects the party's current Eagrose node, enters
its Tavern once, and opens the native Dispatch view without traversing Rumors. `all` validates the five-row Dispatch
main menu; `propositions` validates its six kinds; `jobs`, `training` and `contests` open those leaf lists directly.
Row totals, kind totals and unique virtual keys must match before the one final screenshot is written. The player path
continues from a Proposition kind into the first story-eligible unfinished set. `--story 0..16` and `--month 1..12`
select the test state. The view closes
after capture so another category can run in the same game; `--leave-open` keeps it visible for manual inspection.
There are no intermediate screenshots.

Once a ReMixed battle has commenced, a later phase can be tested without waiting for its turn, HP, or story
condition. `event` queues the phase through the battle's real condition walker, waits for its first message, and takes
a screenshot while that box is open:

```powershell
python -I tools/harness.py event 34D 2
```

This only exists while the harness's private `autopilot.txt` marker is beside the DLL. It preserves the battle's
loaded map and units and uses the ordinary event loader, scenario text, sprites, and interpreter; it bypasses only the
condition that would have selected the phase. The screenshot is written under `work/harness/shots/` by default.

`checkpoint SCENARIO EVENT PHASE --messages ...` wraps that fast path: it opens the carrier and formation, advances
only its opening, queues the requested phase, confirms boxes at 0.25-second intervals, and pauses to capture each exact
runtime message number before pressing again (six seconds by default, so the target line finishes typing). It neither
defeats enemies nor traverses the closing/world-map chain.
For Mandalia's post-battle dialogue, `checkpoint 34D 7C 5 --messages 30 49` captures the first staged line and the old
black-background line in one targeted run.

When the bug is specifically in the real victory-to-closing handoff, omit `PHASE` and pass `--victory`:

```powershell
python -I tools/harness.py checkpoint 34D 7C --victory --advance-phase 2 4 --dismiss-end-phase 2 --messages 30 49 --after-event
```

That uses the same carrier/formation/opening setup, marks every enemy-team battle unit defeated through the harness's
ordinary `defeat` primitive, then waits for the battle condition walker to load runtime event 0x7C. Mandalia can run
intervening carrier phases 2 and 4 before recruitment: `--advance-phase 2 4` permits confirmation only while their
dialogue is active, and `--dismiss-end-phase 2` captures phase 2's result notice before permitting one confirmation
at its stable `END`. With `--prefix work/harness/final/mandalia`, the proof frame is written as
`work/harness/final/mandalia-result-phase-2.png`. No other battle input is sent. For a target that reuses the carrier's runtime event number,
`--condition-phase N` is required so a fresh reload of an unrelated phase cannot be mistaken for victory; use
`--runtime-event HEX` when the target differs from the source event argument. Once event 0x7C is running it captures
the requested messages normally. `--after-event` then confirms through that event
and writes `checkpoint-event-07C-after-event.png`, stopping on its completed `END`, its handoff to another event, or
the first world-map frame; it never presses a key on the world map. `--prefix PATH` also names this frame
`PATH-after-event.png`. Use `--enemies 3 4 ...` only when a scenario needs selected battle-unit indexes instead of all
enemy teams. `PHASE` and `--victory` are mutually exclusive, and `--enemies` is rejected outside victory mode.

For a quick spot check after a merge, `python tools/smoke.py` (no `-I`: its contact sheets need Pillow) runs five
of the riskiest areas in one game session, each from the test save's world map: a mission start to finish, the Lich's
battle and Ashley's scene, the dispatch tavern's report, 1-A's rescue with Hirame revived, and the Argath campaign's
start on to its 0x00A battle's formation. It writes one contact sheet per check and a log to work/harness/smoke/ and
stops the game; `--only` picks checks. About 50 minutes (2026-11-13), half of it the Argath check.

`battle --integration` plays one of ReMixed's scenarios through: starts it from the world map (as the world map starts its story
events), places units, commences, presses Enter through its opening, defeats its enemies, then presses Enter through
its closing and whatever follows until the world map runs again, printing each event and scenario change. 1F2 is a
mission (Desert Minefield); `--second 1` places a unit in its second group too. The remaster's formation refused to
start with a second group empty until 2026-11-19, when ReMixed's split-formation rule reached its own Start check
(`tests/quick/mission-second-empty.txt`: 1F2 begun with one unit, seen on the PC). A battle with six places (1-A's
4 + 2) brings "Commence battle?" up by itself as its last unit is placed; the formation step answers it then
(`tests/quick/river-camp-squads.txt`).

As the formation screen opens (45 to 78 s after the scenario's setup in the runs so far), Reveal Treasures logs that
L1 + R1 offer its price on a map with a rare item still hidden ("reveal treasures: map N, K panel(s) with their rare
item: L1 + R1 offers it for P gil of G"; from 2026-11-29 it no longer asks by itself). Held together on the screen's
tiles, L1 + R1 ask it in the box that takes the formation's F. The screen logs its first frame that takes input
("formation: screen open, N place(s) in G group(s)", from 2026-11-19); `battle` waits for that line (up to
`--formation-wait`, 90 s), then up to 3 s for Reveal Treasures' line, and leaves the offer alone; `--reveal yes` holds
Q + E together (the autopilot's `keys Q E` step, the keys of L1 and R1), pays and waits for its arrows, and `--reveal decline` asks and says No (Down, then F).
A map shown for free gets a few seconds for its arrows; a map
with nothing left hidden says nothing (before the screen's own line, the whole 90 s went by there). A mission's win goes on to the Treasure Wheel (event 872). Its lines go on without a
press, so Enter opens the chest in front and reads its prize, and then changes nothing. Once two presses in a row leave
ReMixed's code at the same instruction (`state`'s "event at"), `advance` presses Right to turn the ring to the next
chest, and Enter opens that one. When its tries are spent, the Wheel ends and the world map runs again. B (Select)
would cash in the rest instead (its menu, then "Collect N Gil?", each with No first), and Right does no harm if it
comes before the Wheel waits.

Seen on the PC (2026-11-12): `battle 1F2 --integration --units 1 --second 1` ran to `done:` on the world map with no hand presses.
Reveal Treasures was answered before any placement, the battle commenced at the first try, and the Wheel waited at the
same instruction after each chest (0x1982, its one-frame wait). Two turns opened its three chests, and the world map ran
166 s into the closing. Down came 2 s after the question and was lost, so the F paid. The harness now waits 5 s
before answering, as the declines by hand did. A second run the same day declined (Down 6 s after the question) and
went through to the world map again. Its Wheel also held one instruction through its opening (0x11E0) for two
presses, so one Right came before the Wheel waited; it did no harm (three chests opened, as in the first run).

Its steps also run alone: `formation` (`--reveal` too), `advance --until opening|world|"event N"` (it never presses
Enter on the world map, where Enter searches for enemies), `defeat` (the enemy team on the field, or the unit numbers
given: HP 0, Dead, and no Reraise, since a battle's own events run after the turn and a unit with Reraise was up
again by then; a reinforcement still off the field is left for its event to bring in),
`wait PATTERN` (a log line from now on). For looking around: `send units`, `send state`, `roster` (the remaster's roster records), `slots` (the
battle units' roster slots, flags and battle ids), `shot`, `log`, and `crashes`, which reads the game's crashes from Windows' Application log and names each address's function (the
mod's own crash.txt misses a crash that .NET reports first). To find what writes a place in memory, `send watch ADDR
[LEN]` sets a hardware write watch on it (up to four at once; `send watch ADDR LEN rw` catches reads too, to find what
reads a field), `send watch` lists the writes caught (the instruction
after each, with the exe addresses on its stack, for `tools/exe.py func`), and `send watch off` ends them.

The world map reads its buttons from the pad's own words, which Steam Input fills only from a controller, so a key
sent to the hidden window never reaches them. `send worldpad BITS [FRAMES]` holds buttons there for a few frames
instead (Start is 0x08000800). A mission's posting no longer needs it: in a tavern's Missions, Enter on a posting
asks "Accept this mission?", Enter again (Yes) accepts it (the log says so; `tests/quick/tavern-missions.txt`), and
Escape out of the tavern and the town starts its battle. `setvar 0x6E 24` first lists the postings up to Lost
Heirloom.

### Quick checks while developing

Use the incremental paths instead of rebuilding everything after every edit:

```powershell
# C# only: incremental compile, the full offline code check, and DLL install. The game must be stopped.
python -I tools/build_mod.py --code-only --install

# Generated tables/events only: reuse the last compiled DLLs and avoid the C# build/check.
python -I tools/build_mod.py --data-only --install

# Start one hidden game and run a named, machine-checked case. It stays running unless --stop is added.
python -I tools/quick_test.py --start tests/quick/lorne-scene.txt
```

After a data-only build, restart directly into the next case. The boot autopilot confirms every second and stops as
soon as world-map frames run, instead of spending roughly a minute on four-second fixed waits:

```powershell
python -I tools/quick_test.py --restart tests/quick/araguay-entry.txt
```

`--keep-saves` starts from the saves as the last run left them instead of the start set, so a save a case made loads with Continue; its boot presses Enter only until a save is in (the autopilot's `until-loaded`) and waits only for that, as such a save can load somewhere other than the world map. Within a case, `restart keep-saves` does the same, so a case can make a save and load it in one run (`tests/quick/chapter-1-save.txt`).

`--location N` starts the save at world location N instead of its own (a case that needs a tavern uses 2, Eagrose:
`python -I tools/quick_test.py --restart --location 2 --stop tests/quick/dispatch-button.txt`, about 45 seconds).
`--new-game-plus` makes the restored save a New Game+ (the GameFlowManager's byte in each slot, +0x94A3, and its summary's, +0x11E), as a New Game+ begun from a cleared save is: no ending to play first (`python -I tools/quick_test.py --restart --location 2 --new-game-plus --stop tests/quick/new-game-plus-unlocks.txt`).

**Stopping the game.** `harness.py stop`, `quick_test --stop` and `--restart`, `smoke.py` and `headless_pc.py` share one
stop (`headless_pc.end_game`). It ends any harness run still going (a quick_test, harness, smoke or headless_pc python
other than the one stopping and the ones that started it), then Reloaded-II, then every FFT_enhanced.exe. It waits until
each one has exited, because a killed game takes a moment to go and the next start would otherwise find it still
running. It lists the processes itself instead of starting tasklist or taskkill. Then it checks that no FFT_enhanced.exe
is left. If one is, `harness.py stop` exits 1 with `NOT stopped: FFT_enhanced.exe (PID n) still running`, and
`quick_test --stop` prints `FAIL stop: ...` and exits 1. A script that runs cases for the game lock writes FREE only after
a stop exits 0. It checks each command's exit code: 3221225794 (0xC0000142, a DLL that failed to load) means that python
never started, so the step never ran. Retry it once after a few seconds, and never take it as a stop that worked.

**On a second PC** (a laptop with the game, reached by ssh): `tools/laptop.py run` takes quick_test's arguments, syncs
this checkout's tools, cases, start saves and built mods there, checks the install against mod/, runs the cases on that
PC's own desktop session, stops the game by PID and brings the shots and logs back to work/laptop/:

```powershell
python -I tools/laptop.py run --as SESSION --restart --location 24 tests/quick/laptop-smoke.txt
python -I tools/laptop.py status
```

It keeps that PC's game lock (TAKING and FREE lines for SESSION) and refuses while another session holds it. Its
`[laptop]` settings (ssh host, its folder, its lock file) go in local.toml; `laptop.py setup` copies Reloaded-II, the
.NET runtime it needs and the configs over once.

Dispatch's reports don't wait out the days: `send dispatch home` brings every group out home at once, as a won battle
does, and Recall Units lists them "Report Ready". ReMixed's rules are checked in two rounds from one start
(`--restart --location 2`, about seven minutes): `dispatch-rules-tavern.txt`, `dispatch-courses-send.txt` and
`dispatch-courses-report.txt` (four Special Training courses and their changes to the roster), then
`dispatch-paid-send.txt` and `dispatch-paid-report.txt` (a Job, a Proposition and a Contest: gil, JP and EXP 99).
`dispatch-report-lines.txt` (after the tavern case, about three minutes) checks ReMixed's lines for a contest's
placing and a failed Proposition: `send dispatch roll 99` fixes the next Proposition's success roll, and pokes of
the roster's job-level nibbles (+0x74) give a contest's score.
`show roster` and `expect roster` read a record's level, Brave, Faith, gender, secondary skillset, raw HP and its
current job's JP too.
`dispatch-level-up.txt` and `dispatch-master-finds.txt` (each after the tavern case, about two minutes) check the
mission level line once a set is finished, the days by the Exploration level, one contest a sign, and a find already
found (every artefact and wonder flagged) shown and counted by the remaster's ranks no more. The missions' states are
the errand count downs' nibbles (`send poke +0x11A7140`, mission m at nibble m - 1, low first), not event variables.

**A map's look** (its water, lighting, textures): don't play a story scene to reach it. `python -I tools/harness.py
maps N` lists the scenarios fought on map N from the exe (no game needed; Siedge Weald, map 74: 0x1E, 0x1F, 0x20). The
one after a story battle's first starts at its formation: `send scenario 1F`, Enter past the Formation banner, and the
map is up in about 10 seconds (its battle may load the wrong event after Commence, so it's for looking, not for the
battle). The formation helper (`harness.formation`, quick_test's `formation`) now waits for the mod's log of
"Commence battle?" after each Space and tries again at once when the screen didn't take it, instead of 40 s per lost
try. If a test would still take minutes, make it fast first (a shortcut in the harness or a case's setup), then run it.

Each case prints one `PASS` or `FAIL` line per expectation and a final elapsed time. Case files use one small command
per line: `scenario`, `setvar`, `addvar`, `send`, `advance`, `formation`, `defeat`, `key`, `shot`, `poke unit`, `ride`,
`wait unit|entry|log|world|seconds`, `expect unit|entry|roster|var|peek|log-count` and `show slots|roster|units|sprites`
(`addvar 0x32 5` steps a mission in rounds on to a later round's entry, whose entries are consecutive;
`expect log-count "condition set 4 fires" 1 2` wants that many mod-log lines so far, a set fired once and not at
every check: `tests/quick/brave-story-zalbag-rounds.txt`; a battle unit's `x` and `y`, its tile, match too)
(`defeat job=0x29` downs the units that match instead of the enemies, and `defeat but-one` leaves the nearest enemy at
1 HP, so that a real hit ends the battle; `expect peek +0x2FCF86C 29 00 00 00` wants
those bytes at an address in the game's image, and `expect peek [[+0x3CC96B8]+0x24280]+0x24 02 00 00 00` at one behind
pointers, as `send peek` takes it (the redrawn map's first animation running: `tests/quick/eagrose-gate-arrival.txt`);
`orphan sprite job=0x29` takes a unit's sprite away from it, so no
sprite answers for the unit, as once its body has gone to a crystal: `tests/quick/riovanes-gate-end-real-crystal.txt`). `show`
prints the battle units' roster slots and battle ids (or the roster, their jobs, or the unit sprites' 15 sheet slots
and 16 sprite objects) into the case's output, as evidence; `send` prints what the game answers (`send state`, `send
peek +0x3C7C950 4`, `send watch`; `send ability 0x10D` gives an ability's action record as the battle reads it, its
14 bytes in the PS1's order). A case on the
formation screen waits for its own line first (`wait log "formation: screen open"`), as quick_test's `formation`
gives Reveal Treasures only a second.
A battle unit also matches on its live fields (turn, moved, acted, ability, charge, statuses, hp, right_hand, and
player and present, 1 or 0), so `wait unit player=1 present=1 turn=1` waits for a party unit's turn, and `poke unit
player=1 present=1 offset=0x13 hex=08` sets a field on each (`or=` ORs bits in, `and=` keeps only the given bits): a quick way to give units a skillset,
a learned ability or a weapon for a test, in any battle. The PC's settings have the test mode's RecordAndAutoBattle, where the AI plays the party; `send testmode
record` keeps the party the player's for the rest of the run (before the battle), for a case that drives the battle
menus, and `send testmode auto` hands it back. `send option NAME VALUE` (for example `send option FastForward Hold`)
puts one of the mod's settings in effect for the run without touching Config.json; a save's own
options come back at its next check, so it's for the settings the mod keeps for every save.

`send act SKILLSET ABILITY TARGET` makes a party unit use an ability without driving the menus: `send act 08 195
foe` is Two Shots (skillset 0x08, ability 0x195) at the nearest foe's panel (TARGET is also `ally`, the nearest other living unit of its own team, `self`, the acting unit's
panel, a battle unit's index, `id=0xNN` (the panel of the unit with that battle id, wherever it stands when the act is
taken: `tests/quick/be-a-beta-drazureal-target.txt`), or `X,Y[,LEVEL]`; an item's ability names its item too, so `send act 06 170 self` is a
Potion on the unit itself, and a Draw Out names its katana (ability − 0x26: `send act 13 04F self` is Murasame, katana 0x29; the unit needs it learned and the party a katana, `tests/quick/katana-break-dark-knight.txt`); a fifth word queues it that many times, for a turn's two actions; a last word `moved`
marks the unit as having moved just before that act's confirm, so its mark ends the turn there and then, as after a
move). Acts are queued (`send act clear`
drops them; `send act menu` logs the menu's state and its action record, as the menus filled it) and taken as a party unit's command menu is about to open, at its turn's start or again after an action
that leaves the turn going; a turn already at its first command menu gets an F on Move, and the move selection takes
it (the menu's own frame presses it half a second after it sees the menu up with acts waiting, whether the acts
came before or after the menu: a first turn sometimes reaches its menu with no frame on the way, which left
acts queued before the battle waiting for good, one run of two-shots.txt in three until 2026-11-25;
`tests/quick/two-shots-late.txt` queues them at the open menu on purpose). Then the battle
menu's action record is filled and the menu put in its confirm state, so the game's own confirm does the rest (the
action marked, queued, the turn going on or ending). The log says `harness: unit N used ...` with the unit's action
and charge after each, which a case waits for. Only a fast way into a battle is needed around it: a
random battle, `--location 24` (Mandalia Plains) and `key RETURN` on the world map, about two minutes to its
formation. `send randombattle MAP ENTRY` before that Enter fights the random battle on another battleground's map
with one of its battle entries (the setup's var 0x33 and var 0x32, which the world map's encounter sets): Mount
Bervenia's, which the chapter 1 saves can't roll, is `randombattle 75 0x25` (`tests/quick/bervenia-random-battle.txt`).
`send aiuse 195` does the same for units the AI plays: each one that has that ability (hex) learned and in a skillset uses
nothing else until `send aiuse off`. The game lists what a unit's AI can use when the unit is set up, not each turn, so after
`poke unit` gives one an ability mid-battle, `send call +0x3167E4 INDEX` makes its list again (`tests/quick/two-shots-auto-battle.txt`).
tests/quick/two-shots.txt is the whole pattern: a random battle, a unit given Two Shots by `poke unit`,
two `act`s, and the mod's lines for both shots. tests/quick/performance-through-item.txt gives a unit Don't Move
(`poke unit`), so each act ends its turn without the menus: a song, then a Potion on its next turn.
Each `wait log` consumes a matching line logged during the current case, so earlier runs in the same game cannot pass it.
`wait log PATTERN press=RETURN every=1` confirms through a scene until the line comes; with `film=NAME` (and
`film_every=S`, 1 s by default) it also saves a frame every so often while it waits (`NAME-NNNN.png`, tenths of a
second into the wait), so the last one is the scene just before the line came: the way to frame a moment "before"
whose distance from the last line isn't known (a press timed by hand closed the line early at ×5 and only finished
its typing at the scene's own speed; `tests/quick/eagrose-hall-doors.txt` and the other map-movement cases).
`key K [times=N] [wait=S]`
posts a key to the game's own window; before each key in a menu, `wait world depth=D state=S` waits for that menu
(the world map is depth 1, state 0; Esc opens Units at depth 2, state 1), so a key never lands on the wrong screen.
`wait var N VALUE [timeout=S]` waits for an event variable's value, with no keys sent: `wait var 0x27 1` for a
hand-off to scenario 1 taken, however long the event's closing fade runs (`tests/quick/depths-new-game-plus.txt`;
a fixed `wait seconds` there came 5 s short).
`shot NAME` saves `work/harness/quick/CASE/NAME.png` at that step, for checking by eye, and every case also leaves
`pass.png` (or `fail.png`) there as it ends; a boot that never reaches the world map is a failed case too, with
its `fail.png` showing where it stands. Frames are evidence only: no step reads them or chooses a key by them. Put a
`shot` where the thing checked is on screen, for example after the line the tested character speaks (`wait log
"message (8|20) shown" press=RETURN`; the numbers are ReMixed's message ids, the second set for its other translation).
The remaster's own scenes log no lines to wait on, so `advance world every=1.5 shots=1` frames one before each press
instead (`advance-NNNN.png` in the case's folder, tenths of a second in): `tests/quick/lionel-in-sight.txt` starts the
remaster's chapter 2 scene of Agrias and Ovelia with Lionel in sight (scenario 0x95) and frames it to the world map.
The lines the mod adds to one of the remaster's own scenes are the exception: each logs "tall menus: added line N
shown" as its box opens (ids from 0x4FF00), so a case can wait for ReMixed's question in the remaster's opening of the
duel with Wiegraf and answer it with a key (`tests/quick/wiegraf-duel-refused.txt`, Enter on the first answer;
`wiegraf-duel-accepted.txt`, Down first). Those two start the battle directly (`scenario 0x11D event=0x11D`, with
`setvar 0x27 0x11D` as its opening plays, as `final-battle-altima.txt` does).
Set state rather than play to it: `send poke` writes a roster record as a scene would leave it
(`tests/quick/party-looks.txt`, 17.5 s), `scenario N noted` starts a scene-first battle at its battle
(`araguay-battle.txt`), `defeat` downs the enemies, `expect roster name_id=N` checks a recruit joined. A recruit's
join screen logs "to the join screen" as it opens and "join screen: battle id ..." as Accept writes each unit, so a
case can `shot` the screen between them and the scene after it (`araguay-boco-join-screen.txt`,
`araguay-thanks-join-screen.txt`, `mandalia-luso-join-screen.txt`, and `mandalia-luso-declined.txt`, which turns him
down; each needs `--restart`, a save without the recruit). `expect roster ... count=0` checks a declined recruit is
absent.
A case's waits (`wait log`, `wait unit`, `wait entry`, `wait event`, `advance`) run at the game's ×5 fast-forward
wherever the game allows it (events, town scenes and battles), and everything else (`shot`, `film`, `key`, `wait
seconds`, `formation`) at its own speed, so a shot taken N seconds after a line is still N seconds of the game's own
time. A wait with `film=` keeps the game's speed. A case that sets the speed itself, with `send speed 5` (`3` ×3) and
`send speed off` (`Patches/FastForwardToggle.cs`, `Forced`), or says `fast-forward off` (one that times the game) is left
as it is; `quick_test --no-fast-forward` runs every case at the game's speed.
A wait fails as soon as the game has stalled: no new log line, the same `state` (the frame counters aside) and a still
screen for 45 s (`stall=S` on the wait, `--stall S` for the run, 0 never), instead of running out its timeout. The screen
is a 32×18 grid of brightness grabbed every 5 s; idle sprites, water and a bobbing cursor stay under the change that
counts (24 of 255 in a cell), while a camera, a box, text or a fade go over it. On the idle world map the screen doesn't
count. The failure says what it saw (`stalled: nothing changed for 45 s (..., a black screen): <state>`). Batch B
(2026-11-29) spent 22 of its 46 minutes running out waits that could no longer match, 15 of them in three 300 s waits on
the black screen of a stuck event. A case also has a hard limit of 300 s from its first line (`--case-limit S`, 0 none): past it the case fails wherever it is, even mid-wait (`harness.case_deadline`, checked by every send, nap and log read). No check should need more than 5 minutes; one that would needs a shortcut (a direct start, a fixture, `send stage`/`poke`) first (2026-12-09: a Dorter replay that played its story battle ran for an hour). A battle that goes on without what the case waits for (its enemies gone, the AI
playing on) keeps the screen moving, so its wait still runs to its timeout.
With `--restart-each`, each case's line says how long the restart and the case took (`CASE PASS name (restart 25 s,
case 80 s)`), and the last line the whole run's minutes and how many of them went to restarts.
Integer values are decimal or `0x`-prefixed. `entries` exposes each raw 40-byte battle-data record,
including its unit-selection `flags`; `units` exposes the live job, graphic, palette and battle id (and
`sprite_palette`, the palette its sprite is drawn in, and `palette_byte`, the unit's +4 it comes from; -1 with no
sprite: `palette` is +0x190, which stays 0 for a generic), and `unit` and
`roster` records also have `unlocked` (the unlocked jobs, 0x800000 the Squire) and, for the Archer, Bard and Dancer,
`archer_learned` (3 bytes, the first ability 0x800000), `archer_jp` and `archer_total` (and `bard_`, `dancer_`, and
`base_`, job index 0: the Squire's for a generic unit, a special character's own job's otherwise, as Zalbag's Blade
of Ruin in `tests/quick/zalbag-eagrose-ai.txt`), and
`knight_level`, `black_mage_level`, `bard_level`, `dancer_level` and `dark_knight_level`; `roster` records also have
`errand` (+0x11E, which the remaster shows as an errand when it isn't 0). `count=N` on an `expect` wants N records so
(`count=0`: none). An event's opening block can be checked at once, without playing its scene
(`tests/quick/performer-join.txt`; `river-camp-leave.txt` and `remixed-job-levels.txt` likewise). A Dark Knight's own job menu (opened directly, by Next Unit, and from another unit's second page): `tests/quick/dark-knight-focus.txt`. The job menu's second page and roster Dark Knights in the party menus: `tests/quick/dark-knight-page.txt` (the roster record's job, +2, poked to 0xA0; a job's level follows its JP, so poking the level nibbles at +0x74 doesn't open a job). ReMixed's skillsets on unit cards (each needs an icon, or the
card leaves its row blank): `tests/quick/skillset-icons-card.txt` (the roster record's secondary, +7, poked; offline,
`python -I tools/test_name_tables.py`). A guest the story would have saved by then is
made with `copy roster 0 50 sprites=0x29 job=0x29 name_id=25` (slot 50, the first guest slot: the guest Rafa), so the
remaster's scenes that load her from the formation or name her by sprite set run from the test save
(`tests/quick/rafa-frog-scene.txt`, `riovanes-gate-end.txt`). Screenshots are
still for a final visual review, not a prerequisite for these checks.

A battle's in-battle scene is reached without playing to its condition: `send event SCENARIO PHASE` runs that phase of
its event through the battle walker (`tests/quick/river-camp-lines.txt`, after `river-camp-start.txt`). The hidden
game types a box's text slowly: a press while it types shows the rest, so wait about 10 s after `message N shown`
before the press that closes it, and a press on an answer list answers it (`tests/quick/bryn-answers.txt`, Agrias's
answers to Bryn). The formation helper places the unit the list's cursor starts on each time (`units=2` places the
first unit twice), so a case that needs a character placed pokes it into roster slot 0 first. Two of 1-A's battles
started on their own from the world map (0x0FB's copy 0x34B, the thief battle 0x195 noted) took no placement in the
harness (2026-11-18); the river camp's (0x1FE noted) did. A unit's riding link is its +0x1B4 (a rider `0x80 | its
mount's index`, a mount `0x40 | its rider's`): `python -I tools/harness.py send peek ADDRESS 1` on the unit's record
(`send units` gives the base, 0x200 a unit). A case's `ride foe` sets those links up in any battle: the placed party
unit rides the first enemy, whose primary skillset becomes the Chocobo's (`skillset=` another), so `send act B0 10D
self` is the rider's Choco Cure (`tests/quick/riding-charge.txt`); `ride` alone takes a second party unit as the mount,
which the formation helper can't place yet.

A battle continued from its mid-battle save takes two cases: one saves (`--restart --stop`; the game autosaves at the
party's next turn), then `python -I tools/harness.py start --keep-saves` leaves that autosave for Continue and the
second case presses Enter from the title into it (`tests/quick/dorter-resume-save.txt`, `dorter-resume-load.txt`: about
five minutes for both). Give the loaded battle some 12 s before its first key.

A player's own saves (a tester's `enhanced.png`, `autoenhanced.png` and `system.png` in a folder) start a run with
`--saves FOLDER` (quick_test.py, `harness.py start`, and laptop.py, which copies the folder to the laptop): the game's
save folder gets those files, the start saves are left alone, and the boot presses Enter only until a save is in, so
Continue loads the newest, a mid-battle autosave included. Keep a tester's files out of the repository (the
scratchpad, or work/). `tests/quick/be-a-beta-resume.txt` is the pattern. The harness also watches the battle's 2D draw
list each frame (`DrawListProbe.cs`): a list that loops or runs past 20,000 nodes logs "draw list probe: the list
..." with its nodes and the battle effects, the sign of a crash at exe+0x257F8B (a quad written to a null).

A save as an older build left it: `send battlemark off` keeps no mark of a ReMixed battle (var 0x4E) for the rest of
the run, as before 0.9.34, so the autosave a case makes then is one a tester may still have. `dorter-old-save.txt`
makes one in 1-A's last battle with a Nemesis stored (the Nemesis's return leaves var 0x27 = 0x1B5, whose own
conditions are empty) and `dorter-old-save-load.txt` continues it on the build under test, which has to find the
battle again by its map, entry and units. The same case shows the two things a real party needs in that battle:
Agrias in the roster (`copy roster 0 3 sprites=0x1E job=0x1E name_id=0x1E right_hand=0x13`: the copy takes a sword,
since the formation stops on a warning box for a Holy Knight whose weapon can't use Holy Sword, and the helper's keys
are lost in it), and `formation units=1 second=1` for its two groups (1 + 3 places). `wait unit battle_id=0x98
gone=1` waits for a fallen unit's body to turn to a crystal or a treasure chest.

What a player can do in a battle besides fight, each worth a run when a battle's start or end changes: the System
Menu (Tab) has Retry (Enter on it asks "Change Formation and Retry" or "Retry from Start of Battle"; the second
reloads a snapshot of the battle's first turn, which the mod sees as a battle continued from a save), Load and Return
to World Map; a wiped-out party gets the remaster's own Game Over screen with the same choices. A battle played
after its scene takes both retries from the battle's run, with its formation (`tests/quick/menu-battle-retry.txt`,
1-A's desert battle: `scenario 0x2ED noted`, then both retries). And the world map
starts a location's story event again by itself a few seconds after an event leaves the party standing there with the
event's conditions still true (1-A's last battle failed at Dorter: its scene plays again, no walking needed). The
world map only does that for the place the party stands on and the story state it has: `--location 9` and `setvar`
of the story progress (0x6E), the side chapter's flag (0x2EC) and whatever else the start checks
(`REMIXED_WORLD_STARTS` in tools/build_mod.py) set a test save up for it. A `scenario` request sent while the party
stands on a battleground can come up as "Enemy encountered!" instead (seen at Mandalia after a battle): start from a
town.

The world map's roads, objective line and markers come from the remaster's own count of the story, the stage
(`Patches/WorldRoads.cs`): `send stage` prints the main story's (the test save's is 160, "Head to Dorter"), `send stage
0 440` sets it (440 is where chapter 1 ends; the second word is the quest, 0 the main story). The open map only reads
the stage as it starts (after a scene or battle, not after a menu), so a case that sets one either plays a scene
next or tells the map screen itself: `send poke [[[[+0x3CD9DA8]+0x10]+0xA0]+0x40]+0xCEC 64 00 00 00 5A 00 00 00` writes
stage 440's two keys (100, 90) where the map keeps them. `peek` and `poke` take such chains: `[X]` is the pointer kept
at X, and a `+N` after the bracket adds to it. The world map's own steps (a road or place a story shows: 1-A's, by
flags and var 0x6E) run when the map comes back from the main menu (`key ESCAPE` twice), not while it idles; its
story events start only as the map starts or the party arrives, so a case starts the scene itself (`scenario`).
Another mod's row in the world map's table is made in memory with `send worldrow PLACE ENTRY STEP VALUES` (the row's
Unknown8 values), and `send worldstarts off` lets such a row start one of ReMixed's scenarios, as before
`Patches/WorldStarts.cs`. `send poke +0x783204 05 00 00 00` sends the party to a place (here 5, Zeltennia) as picking
it on the map does, on the map's own next idle frame; don't `call` the function that sets out (0x247E8C), which opens
the refusal's box on the harness's thread and crashes the game:
`tests/quick/another-mods-start.txt` (`--location 40`) is the pattern.
`send roads off` leaves the roads and markers as the remaster has them even in a story of ReMixed's own, to show what
the patch puts right; `roads on` ends that. ReMixed's own quests get a green pin where they can start (`Patches/QuestMarkers.cs`): `send markers off`
and `on` switch that (seen as the map sets its places up again, from its menu), `send markers` lists the places painted
and their nodes' colours, and `send markers target root|node|all` or `markers colour RRGGBBAA` repaint them another way;
`tests/quick/quest-markers.txt` (`--location 24`) is the pattern. `tests/quick/side-chapter-roads.txt` (`--location 27`, 2.5 minutes) is
the pattern, and plays 1-A's dream on the way. The test save shows a tip ("Strengthening Units") the first time the
map comes back at such a stage; Enter closes it, and the presses of a `wait log ... press=RETURN` do.

To check the Dispatch navigation soft lock, start the disposable Eagrose fixture and run the full catalog check:

```powershell
python -I tools/harness.py start --world --location 2
python -I tools/harness.py dispatch all --cycles 10 --settle 0 --timeout 5
python -I tools/harness.py stop
```

Each cycle uses Confirm from the main page through Propositions to Salvaging, then Back twice. The check waits for the
native list and input to be ready at each step. It takes one screenshot after the last cycle and checks that Back closes
the overlay.

The generated scenario tables cannot be replaced safely inside a running game, and code changes cannot replace .NET
or installed hooks in process, so both use the fast clean restart rather than a fragile hot reload.

### The bug report

A tester's report in one file (2026-12-24): Settings, the ReMixed tab, the Bug Report group, and its row stepped right
("Step to save one" becomes "Saved"; "Couldn't be saved" if no folder takes it). It writes
`IvaliceReMixed-report-<date>-<time>.zip` on the desktop (under Wine the Deck's own desktop, `Z:\home\...\Desktop`,
not the prefix's; with neither, the mod's folder in Reloaded-II's `User/Mods`): `report.txt` (the mods loaded and their
versions, the exe, the options in play and the mod's settings, the harness's `state` line), `log-this-session.txt`
(every mod's log lines since the DLL started), `reloaded-logs/` (Reloaded-II's last three log files: after a crash the
report is made in the next session, so the run before is in it), `crash.txt` if there is one, `saves/` and `settings/`
(the mod's Config.json and the files it keeps beside it). Text files have the Windows user's name and the Steam id
taken out of their paths. Ask a tester for this file first; it's `BugReport.cs`, and its row is one of OptionsPage's
"action" rows.

`tests/quick/bug-report.txt` covers it in about 45 seconds (seen on the laptop, 2026-12-24: the file, the row's three
texts, the cursor staying on the row). The harness's `report` makes one as the row does and lists what the zip holds
(an error if a part is missing), `report discard` lists the last one and deletes it, and `report fail` makes the next
one fail. Not seen on the Deck: where the file lands under Proton is written from how Wine maps the Deck's folders,
not from a run there.

## The PS1's ReMixed on the Deck and the PC

To see what ReMixed itself does, `tools/deck/psx/` runs the PS1's ReMixed v1.2.64.23 headless on the Deck (nothing on
its screen; a fraction of one CPU core): a small libretro frontend driving RetroArch's SwanStation core (the
Flatpak's), the US BIOS from ~/Emulation/bios, and the build's patched disc (`tools/remixed.py prepare`), copied to
~/Emulation/roms/psx as "Final Fantasy Tactics ReMixed v1.2.64.23" (playable in DuckStation or RetroArch too). Setup,
once:

```bash
ssh deck 'mkdir -p ~/psxrun/system && ln -sf ~/Emulation/bios/SCPH-5501.BIN ~/psxrun/system/scph5501.bin'
scp tools/deck/psx/psxrun.py tools/deck/psx/psxcommon.py tools/deck/psx/step.py deck:psxrun/
```

Then each step loads a save state (or boots with `-`), runs its commands and saves: `step.py`'s notes list them
(frames, buttons, films of shots, RAM, `defeat` for a battle's enemies, the world map's window callbacks counted).

```bash
ssh deck 'cd ~/psxrun && python3 -I step.py - "film boot 2400 600; save title"'
ssh deck 'cd ~/psxrun && python3 -I step.py title "tap UP 10; tap CIRCLE 10; film new 3000 150"'
scp 'deck:psxrun/shots/*.png' work/psx/ && python tools/deck/psx/sheet.py work/psx/sheet.png 5 1 work/psx/new-*.png
```

The way in, as found (2026-11-06): the title's cursor starts on Continue (Up once for New Game); Start held skips
ReMixed's scenes but pauses the opening movie, which has to play out (about 9,000 frames); the name screen needs the
cursor walked to END (Up, then Right five times); a battle starts with ReMixed's Preparation Menu (Start Battle, then
Down to Yes); a formation ends with Start; `defeat` then Circle ends a battle. Saved states of that run are in
~/psxrun/states: `wm` is the world map just after the second battle.

### On the PC

The same tools run on the PC (2026-11-11) with Steam's RetroArch SwanStation core
(`swanstation_libretro.dll`, from buildbot.libretro.com's Windows nightlies, in its `cores` folder) and a run folder
`work/psx/run` with the Deck's: `system/` (the BIOS as scph5501.bin and the core's memory card), `states/`, and
`shots/`. A save state names its disc and the core takes it back only for a disc of that file name, so
`psxcommon.py` gives the build's disc (`work/disc/remixed`) a .cue under the Deck's name; the Deck's states and card
load as they are. Run it from the repo, a step at a time:

```bash
python -I tools/deck/psx/step.py gb-2400 "run 10; tap DOWN 20; tap DOWN 20; tap CIRCLE 4; film rt 600 40"
```

Circle confirms and Cross cancels, as in the US PS1 release: Cross on the Preparation Menu closes it into View Map.
States from the PC's run: `rt-question` (Reveal Treasures' price asked), `eo-menu` (ReMixed's Extra Options list,
its own screen: a blue-green backdrop and one menu box) and `eo-levels` (its first group).

Any of ReMixed's scenarios can be reached from `wm` (Gariland, chapter 1): on the world map hold Up, then Left, 10
frames each (the cursor on Mandalia Plains), press Circle, and in the next frames, as soon as the location's script sets
var 0x27 (0x800577B8, to 5), write the scenario wanted there instead; ReMixed then loads that one, with its formation
and Preparation Menu (Start Battle, then Down to Yes). `step.py`'s `scenario HEX` does all of that (the buttons need a
pause between them, and var 0x27 is already 5 as Circle is let go): `python -I tools/deck/psx/step.py wm "scenario 6E;
film eagate 3000 60 - CIRCLE 90"` is ReMixed's arrival at Eagrose Castle, its gate rising about 2,460 frames in, in a
few seconds of the PC's time. A Brave Story round won't load that way (each goes on from
the last; a lone round hands on to 0xC2), so its rounds were played from the first (0xB8), with the player's units
handed to the AI (unit +5 & ~0x08) and the enemies defeated: states `mbr-b9` to `mbr-c1` are each round as it loads
(2026-11-12; the hydra in `mbr-bb`, the grey dragon in `mbr-bf`). `step.py`'s `units` lists the battle units (job, +5,
HP, skillsets, the base job's learned abilities at +0x99, the action being charged: skillset +0x16F and ability +0x170,
its charge +0x15D), `aiparty` hands the player's units to the AI (+5 & ~0x08; a battle's setup puts it back, so give it
once the battle runs), and `watch FRAMES [EVERY]` logs each unit's change of action with its HP and shoots a frame for
each (Zalbag's Ruins at Eagrose, 2026-12-03).

## Reading the remaster's code

`tools/exe.py` reads FFT_enhanced.exe and the Ghidra decompile (work/ghidra/decompiled) by RVA:

```bash
python -I tools/exe.py func 0x284E4A        # the decompiled function holding an address
python -I tools/exe.py callers 0x284A08     # who calls it
python -I tools/exe.py refs 0xD493CC        # who uses a global
python -I tools/exe.py dis 0x247E10 0x80    # disassembly (capstone, from the user's site-packages)
python -I tools/exe.py read q 0x681400 0x3E # a pointer table, as RVAs and function names
python -I tools/exe.py find "40 53 48 83 EC 20 48 63 D9 E8 ?? ?? ?? ??"   # where a pattern is
```
# Event staging audit

After building the enhanced mod, audit its event scripts for malformed AddUnit groups and path-local actor staging
mistakes (for example, animating an actor after the definite logical `RemoveUnit`):

```powershell
python -I tools/audit_event_staging.py
python -I tools/audit_event_staging.py --strict   # warnings fail too
python -I tools/test_event_staging.py
```

The audit forgets actor state at branches, labels, subroutine boundaries, and phase markers. This intentionally avoids
claiming that mutually exclusive paths are one sequence; warnings are review leads unless `--strict` is requested.
`Erase` and `TeleportOut` only hide a drawable, so the audit permits off-screen warp, movement, animation, and waits
before a later reveal. `BlueRemoveUnit` is team-conditional and likewise cannot prove that its selector was removed.

The Treasure Wheel's prizes, without the game: `tools/treasure_wheel.py` runs ReMixed's Wheel script (from its disc)
and the built one side by side, with the same rolls, for every mission posted at a story stage, and fails if any
Wheel gives other prizes. It lists what a kind's best chests give at each stage:

```powershell
python -I tools/treasure_wheel.py                            # the armor, 1,000 Wheels a mission at four stages
python -I tools/treasure_wheel.py --kind weapon --runs 200 --progress 53
```

## Private developer menu

Build the code mod explicitly with `-p:EnableDeveloperMenu=true`, then create an empty file named `DEV-MENU` beside
`IvaliceRemixed.dll` in the installed mod. Reloaded-II's **Configure Mod** window then has a second page, clearly named
`DEV ONLY — one-shot test actions`, for story progress, one event variable/flag, world-map location, and scenario launch.
The selected actions wait until a save reaches a usable world-map frame, apply on the game thread, and reset
`Developer.json` immediately so a restart cannot repeat them by surprise.

Ordinary Debug builds and Release builds compile the developer surface out. The build/package scripts neither enable the
MSBuild property nor create the marker, so public packages cannot expose it. These are live-memory test controls, not a
replacement for a complete game save editor.

