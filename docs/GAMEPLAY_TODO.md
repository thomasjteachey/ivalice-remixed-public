# Gameplay to-do

What's left of ReMixed's gameplay to port to the enhanced build. Each item says what changes in the game, how big it
is, and what it waits on. The technical details (what ReMixed's code does, where the remaster's code is) are in
[MECHANICS.md](MECHANICS.md) and [REMASTER.md](REMASTER.md); data held back is in
[the build report](generated/mod-build.md).

**Progress: 90% of gameplay** (111 done, 17 open: 13 small, 4 medium, 0 large). Worked out from this list by
`python -I tools/todo_progress.py`, open items weighted by size (small 1, medium 3, large 15) and done ones at 2 each,
and updated with every change to the list. Everything outside the story and display ports is ported or settled
(the formulas ReMixed rewrote in place were the last, 2026-11-12; ReMixed's own battles writing their units back,
found and built 2026-11-13); the game is being played on the Deck now, with the test mode on.
**The whole port: 80% done**, counted by
`python -I tools/port_progress.py` ([PORT_PROGRESS.md](PORT_PROGRESS.md): the parts, their shares and the history).
Done: the gameplay; random battles' event running ReMixed's own code; ReMixed's unit
builds in 122 story entries; the Dark Knight's page and its hint. Off the list by choice: ReMixed's re-staged
scenes and its text (the remaster's scenes, dialogue and voice acting stay). Left: ReMixed's battles that only its
own events reach (its side stories and missions, with its unit presets and AI flags: planned in
docs/analysis/story-flow-plan.md), its Depths of Murond post-game hub, and the display and art items (dismissal
message, zodiac markers, target cycling and the status tier label).

**Sizes:** *small* is a hook or two, *medium* a few hooks or a table, *large* means code nobody has mapped yet, or
menus. What's been seen working in the game is noted on its line; the rest is in Testing.

## Story port progress

ReMixed's own story content, which the remaster doesn't have (plan: docs/analysis/story-flow-plan.md). Counted in
events: built means the mod ships it; working means seen running in the game. Each event is listed in
[PORT_PROGRESS.md](PORT_PROGRESS.md), where `tools/port_progress.py` counts them.

**80 of ReMixed's own events to bring over: 80 built, 43 seen working; 21 in-between scenes to read: 21 read.**

The events, by group:

- **Missions** (31 events, all built; once called location battles): ReMixed's Rendezvous battles, posted under the
  Missions button in every tavern as its story unlocks each (since 2026-11-18; they were among the Rumors as "Mission:
  Lost Heirloom" and so on before), with ReMixed's text. The confirm
  button on a posting asks whether to accept it (Start, as in ReMixed, until 2026-11-19), and the battle begins as you
  leave town. Nobody is lost for good in one (a fallen unit stays
  down for that battle only) and Math Skill can't be brought in, as in ReMixed. Two are fought in rounds: The Shrine
  Knights in four, Brave Story in ten, each round on from the last. Seen on the PC (2026-11-07): Lost Heirloom from
  its posting in Gariland's tavern through its battle and back to the world map, The Shrine Knights' four rounds,
  Of Vagrants and An Ill Wind, posted late in chapter 4, and Be A Beta; before that the dancers' fete (on the PC and
  the Deck) and the bombs battle with Govis. The others: their scenes, lines (81 in all, 22 new speakers), units and
  maps. Mirror Match, the last built (2026-11-12, below), is posted late in chapter 4 too; not seen in the game yet.
- **Other characters' scenes and battles** (14 events, 3 built): the first side event, a Lich at location 28 (story
  progress 0x25), and Ashley's scene after it, seen on the PC from its scene through its battle and Ashley's scene
  back to the world map (the Lich and his Dark Crusaders, Ashley as the "Strange Man"). The Lich draws with ReMixed's
  own sprite and Ashley with hers (both seen on the PC, 2026-11-12). Ashley joins the party at her scene's end under
  her own name, as in ReMixed (seen on the PC, 2026-11-13; she didn't join before). Biggs and Wedge's scene at Gariland
  (0x0A4, the mod's 0x2FF), whose units ReMixed's
  0xE0 makes, seen on the PC: walking into Gariland at story progress 4 plays it once (ReMixed's start waits on its
  flag 0x97, which its version of the scene before sets with the progress and the remaster's doesn't; the mod's
  waits on flag 0x92, which the scene sets). The Nemesis's return (0x11D, the mod's 437; 2026-11-12): as one of
  ReMixed's own battles begins with a Nemesis due, the enemy with its name meets Ramza and grows stronger; not seen in
  the game yet, and its PA, MA and Speed gains and its weapon's skillset wait on the event upgrade. Gafgarion's 0x10B
  is an empty event nothing starts, and Ovelia's 0x11A is side chapter 1-A's end (below). Beowulf's quest (2026-11-12, your call: ReMixed's story where it differs):
  the dragon hunters in its first colliery battle (0x091, in the remaster's first colliery battle's place) and its
  Bremondt arc after Reis is restored (0x09C-0x09E, then 0x0A0); the remaster's other quest scenes and their voices
  stay. Not seen in the game yet. Luso (2026-11-12): met at Mandalia Plains in chapter 1, after Biggs and Wedge's
  scene, in a scene and a battle where he fights alongside the party against a big chocobo, then offered a place in
  it; his thanks at Araguay Woods in chapter 2 follow from it. The remaster has no Luso, so he's ReMixed's own
  (your call): his name, and ReMixed's sprite of him. Not seen in the game yet.
- **Zalbag and Algus** (9 events): mostly a secret campaign. ReMixed's opening (0x001) checks Ramza's name and,
  for "Algus" or "Argath", hands on to 0x0FD (on its TUNNEL map) instead of the story: a short campaign played as
  Algus on the Hokuten side (0x0FD, 0x0FE, then 0x0FF at location 15 through 0x103, battles but for the last), which
  ends by handing on to ReMixed's 0x07B, its version of the final battle (Alma against Ajora's resurrection). 0x104
  (location 15, opened by Hirame's rescue in 1-A) leads through 0x11B to 0x103 and the same final battle: shipped
  2026-11-12 as a branch of the normal game (your call: ReMixed's way), open from chapter 3 when Hirame was saved,
  once (until 2026-11-13 it opened when she was lost; ReMixed's own start for it never holds, so ReMixed never plays
  it); not seen in the game yet. 0x06E (Eagrose at progress 0x33) plays in place of the
  remaster's own scenes there, with its battle (2026-11-12, your call: ReMixed's storyline, where Zalbag lives if he has
  Shell, Reflect or Innocent as Dycedarg falls; not seen in the game yet). Six make units with "create a unit" (ported). Being ported (2026-11-06, the
  "Algus campaign": its 24 events with ReMixed's own chapter 1 for it). The remaster won't rename Ramza, so a
  setting starts it ("Argath campaign", Configure Mod → Story, off by default; seen on the PC). Seen on the PC, the
  remaster's opening goes on to 0x0FD on TUNNEL (on map 98), whose ambush battle goes on to its second half when
  Algus falls (the Hokuten arrive, Algus takes roster slot 0, Ramza moves to slot 10 under his own name), then 0x006's
  battle as Algus. After that battle the chain went wrong (into the remaster's own scenes 7 and 8), through three
  things found 2026-11-06: ReMixed's event 8 is both Dycedarg's scene and its after-battle event (shipping the scene
  had made every ReMixed battle's end run it), its after-battle mode (var 0x3A) wasn't cleared, and the script
  version flag 0xB2 (0x008 picks its next scene by it). All three fixed: seen on the PC, 0x006's battle now hands on
  to 0x007 (Argath's introduction), which plays whole and returns to the world map with progress 3. 0x008
  (Dycedarg's scene at Eagrose) ran as a bare battle (its preset left unrenumbered by the first fix), fixed: its scene
  plays and hands on to 0x105 (Argath's story on the bridge), which returns to the world map with progress 4, and
  0x00A's battle (formation, opening, battle, closing) returns to it with progress 5. Those tests started each
  scenario from the world map of an ordinary save; 0x00B's formation wouldn't commence there because the battles
  before it had marked Ramza away (as the campaign does: Algus leads, and Ramza waits in the roster).
  Ported to its end (2026-11-12), walked step by step by the build without the game: four things that would have
  stopped it, found and fixed. The world map had no road on from Mandalia, where the campaign puts the party, so
  Eagrose was out of reach after Argath's introduction; now the roads and places ReMixed shows there (on to Eagrose,
  then back to Gariland) are shown too, and the remaster's own take it on from there. The last battle at Fort Zeakden
  had no conditions at all, so it could never end: it has its own now (victory goes on, Algus falling asks whether to
  give up). The scene after it never reached the final battle (it went to a prompt of the remaster's), and ReMixed's
  ending went on to one of the remaster's chapter-2 scenes; now the final battle follows, and after the ending you're
  back on the world map, as ReMixed's post-game rooms end. The build checks all 24 steps now (every hand-off, the 11
  battles' conditions, the 8 world-map starts each reachable by the roads shown by then, the way out to the end of
  chapter 1): 0 wrong. Played in the game as far as 0x00A's battle; the rest is not seen in the game yet (Next up).
- **The side chapter "1-A"** (25 events, 0x0EC–0x0FB and 0x111–0x119: Agrias's story, offered at the end of chapter
  1; all built 2026-11-06). Seen working on the PC: its start (0x0EC: Agrias and Orlandu's scene in the remaster's
  speech boxes with ReMixed's lines, then the world map with the chapter's count at 0, its mark set and Ramza set
  aside in the roster, as ReMixed does), 0x0ED, and its first two battles (0x0EE, Agrias's camp by the river: from
  the world map through the formation, its opening, the fight against two enemy teams and its closing back to the
  world map; then 0x0EF). Its Agrias is the remaster's Agrias (ReMixed made her from Mustadio's sprite and job slot,
  0x22; she's a Holy Knight from the start, as ReMixed's young knight job isn't there), and Mustadio keeps the
  remaster's job (fixed 2026-11-06). Its recruits join once each (fixed 2026-11-06, seen on the PC): Agrias and three
  Lionsguard knights when the chapter starts, Bryn and Lorne in its second scene when Agrias offers them help. Its
  older-build roster repair now runs after a save reaches the world map, rather than only while the title-screen
  roster is resident: Lorne's PS1 Bard job is converted before the party menu opens, the three Lionsguard errand bits
  are cleared, and an old Agrias record is moved off Ashley's slot. That covers the three locked knights and Guest
  Agrias appearing as Ashley on a loaded 0.9.7 save; it's self-tested offline, not yet seen on a loaded save.
  battles went through ReMixed's own "Preparation Menu", which the remaster's formation screen replaces
  (each battle's formations go in its record). Its 16 world-map starts are in, each waiting for the chapter to be
  running, and the remaster's 13 chapter-1 starts wait while it runs (1-A counts its story on the main story's
  progress from 0). The end of chapter 1 offers it in the game, as ReMixed does (below); declining it goes on to the
  remaster's chapter 2, and finishing it (since 2026-11-12, ReMixed's way) back to the world map, the way open to
  Orbonne, where its end plays (0x0FC: Agrias's knights come to guard Ovelia; 0x11A: Whitney, an Ordallian sleeper
  agent, turns on Ovelia and Delita takes her), the roster given back, then chapter 2. Its world-map steps are in
  since then too (the routes and places it shows on its way; 0x0EC hides chapter 1's), so it can be walked. Its scenes on maps no vanilla scenario uses (97, 99, 101) and its VOLCANO
  battle draw now (the art items). Played in order on the PC (2026-11-06), scenes only after the first battle (a
  battle costs about six minutes, so the rest wait for a quicker way to test them): 0x0F0's rescue question answered
  "no", which skips its battle as ReMixed allows (story progress 5), 0x0F2 on to 0x0F3 (progress 7), and 0x0F9
  (Gareth's ghost, progress 0xC), which stood still until the build learned ReMixed's text code (below); 0x0F7's
  battle loads on ReMixed's map 75 (its formation and opening seen). 2026-11-07: 0x0F4 (the cursed armory) played
  from its scene through its question to its battle, which now has a scenario of its own on the armory's map (it and
  0x0FB's battle fight on another map than their scene; analysis/story-flow-plan.md), with its lines in step (ReMixed's
  script had run two together there and in four other events, which shifted every later line by one). 0x0F5's battle
  ended back on the world map without its post-battle scene or the story progress it sets (ReMixed returns to it
  through its after-battle event), so 0x0F5 would have started again; the same for 0x0F0's rescue and 1-A's ending.
  Fixed, and played on the PC the same day from 0x0F5 to the end: 0x0F5's battle into its post-battle scene
  (story progress 9), 0x0F6's choice on into 0x116's battle (its opening seen), 0x0F7's battle on into 0x0F8's and
  their closing scenes (0x117, then 0x0F7; progress 0xB), 0x0F9 (0xC), 0x0FA's battle and 0x118's scene (0xD), and
  0x0FB's scene, question and battle on map 32, 0x119's victory and post-battle scenes, on to the remaster's
  chapter 2 (var 0x6E 0xF, var 0x6F 5). Two fixes on the way (analysis/story-flow-plan.md): a post-battle scene
  that ran its battle's own event again showed the speakers' portraits without their lines, so those runs are
  events of their own now (0x115, 0x112, 0x114, 0x119); and the boxes of events that put the PSP script first
  (0x0F9, 0x0FB, 0x119) and of 0x115 had been fitted to the other script's lines.

What the events need:

- [x] What ReMixed's "location battles" are, found on the PS1's ReMixed run on the Deck (2026-11-06): its
  **missions**, a list of 24 (Chocobo Defense, Chicken Race, Teioh, Lost Heirloom, The Ball, Desert Minefield,
  ... Mirror Match, Be A Beta, Izlude's Last Stand, plus Extra Options and Credits), each unlocked at a point of
  its story and taken on from its text with Start, not offered at world-map locations. Just after the second
  battle none is unlocked: Start at Gariland opens the world map's menu (screenshots of the run). The mod started
  mission i on Start at location i, which gave Lost Heirloom's time mages and thieves at Gariland that early; Start
  no longer starts one in play (the test mode's Start still starts The Ball). The list and what unlocks each:
  docs/analysis/story-flow-plan.md, "ReMixed's missions".
- [x] **ReMixed's missions through a menu** (2026-11-07): ReMixed lists them under Bonus Content in its Brave Story
  menu, which the remaster doesn't have, so they're posted among the tavern Rumors instead, each as ReMixed's story
  unlocks it (Chocobo Defense after Biggs and Wedge in chapter 1, Chicken Race and Treasure Hunt at chapter 2's
  start, Lost Heirloom after the Goug scene, The Ball at chapter 3's start, and so on). Start on a posting accepts
  the mission, as Start on its text does in ReMixed, and the battle begins once you leave town (started inside the
  tavern, the tavern's screens stayed over the battle). Biggs and Wedge's bartender now points at the taverns.
  Rendezvous rules as in ReMixed: no one is lost for good, and Math Skill is removed for the battle. Seen on the PC
  with Lost Heirloom.
- [x] The phases of ReMixed's battle events: its location battles' scenes during and after the battle (the bombs
  waking up, Govis's thanks). The phase is passed in as ReMixed's conditions did, and the bombs battle's closing
  scene runs (seen on the PC).
- [x] The way back to the world map after a location battle. The mod now starts these battles the way the world
  map starts its own story events (it used the replay screen's start before, which sent the battle to a preparation
  screen at its end), and the closing goes back to the world map. Seen on the PC: the bombs battle from the world map
  through Govis's thanks and back; the Lich battle on into Ashley's scene and back.
- [x] Ramza's roster record wiped after Ashley's scene (fixed). The scene lists Ashley as "taken from the roster";
  she isn't in it, so the remaster left an empty unit pointing at roster slot 0 and wrote it over Ramza at the scene's
  end (then crashed on the blank record's missing name). The mod no longer writes an empty unit back into the roster,
  and gives a unit with no name a stand-in name rather than crash. Seen on the PC: Ramza intact after the scene.
- [x] How ReMixed starts its side stories, read: each starts at a world-map location once the story has reached a
  point and some flags are set (24 such starts found), and the remaster keeps the same kind of conditions in a table
  the mod can add rows to.
- [x] The 21 in-between scenes, read: 15 keep the remaster's scene (ReMixed reworded them or added a line or
  two), 2 are systems left to the remaster (the Deep Dungeon's exits, the tavern errands' menus), and 2 carry new
  content that joins ReMixed's own: Beowulf and Reis ambushed by Aliste, and the side chapter 1-A.
- [x] ReMixed's menus in its events: its 32 questions with answers to pick (all in side chapter 1-A: its offer at
  the end of chapter 1, Agrias's answers in its scenes, a three-answer question in its first battle) are the
  remaster's own menus, with the pointing-hand cursor, and the answer takes ReMixed's branch. Seen on the PC
  (2026-11-06): Agrias's first question in 0x0ED (the second answer, then its branch of the scene), and the offer
  at the end of chapter 1 both ways: "Continue to Chapter Two" goes on to the remaster's chapter 2, "Play Chapter 1-A"
  into Agrias's story. The offer shows a little differently from ReMixed: its two boxes were placed on the screen with
  no character, which the remaster doesn't draw, so it now comes over the chapter's opening scene, its explanation
  first as a narration, then the answers in a box at Orlandu. The same fix of the text put the Lich's lines back with
  their speakers (they had shifted by one).
- [x] ReMixed's text code that sets an event variable as a line reaches it (F5 66 F6 a F5 b F6 v: variable 10a + b
  becomes v), which four shipped events wait for with vanilla's 0x7E to time a gesture to the words (0x0F4, 0x0F9,
  0x118, and 0x119, the end of 1-A on to chapter 2). The remaster's text has nothing like it, so 0x0F9 stood still on
  the PC with its codes showing as "241". The build drops the codes from the lines and makes those waits set the
  variable (2026-11-06): 0x0F9 seen going through, Gareth beckoning as his line opens.
- [x] What follows a mission in ReMixed: the Treasure Wheel, a spin for a prize after each win (twelve chests in a
  circle, ten loot sets, gil or JP for what's left). A won mission hands on to it, and it goes back to the world map
  once its tries are spent or cashed in (2026-11-12). Seen on the PC: Lost Heirloom won, then the Wheel, its ring
  turned, chests opened to their prizes and the rest cashed in for gil, then the world map, with the keyboard and the
  pad, its lines in the remaster's speech boxes, centred, where ReMixed has plain lines at the top and bottom of the
  screen. Since then the boxes are fitted to their text (no room for a portrait, as wide and as high as their lines):
  seen on the PC in the regression pass (2026-11-12), with the chests in their colours and a prize and the cash-in.
- [x] The Treasure Wheel answers at once, as on the PS1: its top line ("N left. / Start: Cash In") and its bottom
  line (the chest in front's kind) are ReMixed's frameless lines, which the event goes on past without a press; in
  the port's speech boxes each waited for one, so the ring answered only after two presses (the regression pass,
  2026-11-12). Their boxes now go on as if pressed and stay up. Seen on the PC the same day: both lines up as the
  Wheel opens, Right and Left turning the ring, one F opening the chest in front to its prize, the prize named along
  the bottom once read, the cash-in, the world map.
- [x] The Treasure Wheel's cash-in off Start (2026-11-29): Start is the remaster's Pause and skips scenes on the Deck.
  The 2026-11-15 change meant to put it on Triangle never reached the game (its patch spanned two instructions, and
  the top line's new wording missed the line the game shows), and Triangle couldn't have taken it: it's the Wheel's
  gold-chest upgrade. It's on Select now (B on the keyboard, the pad's Select), and the top line reads "<Select's
  icon> Cash In"; the build stops if the Wheel's code isn't patched. *medium*
- [x] The Treasure Wheel's label for the chest in front (2026-11-28): the line along the bottom that names its kind
  ("Weapon", "Rare Armor", ...) and, once opened, its prize, had gone since 2026-11-15, when the build took its two
  lines out as an empty line. They're back. Seen on the PC beside ReMixed on the PS1 (`tests/quick/treasure-wheel-label.txt`,
  the Wheel started straight from the world map): "Weapon" under the chest in front as the ring turns, then the
  prize's name once it's opened, as on the PS1.
- [ ] The Treasure Wheel's top line ("N left. / Start: Cash In") goes while the label along the bottom is up (seen on
  the PC, 2026-11-28); on the PS1 both stay up together. The event doesn't close it there: the port's box for it, which
  goes on as if pressed (`Patches/TallMenus.cs`), closes once the bottom box opens. It comes back with the next "N
  left." after a prize. *small*
- [x] Teioh's death "played twice" (a tester, 2026-11-28): the Teioh falls as a feather, gets up to its knees, says
  "Wark!" and falls into a feather again. That's ReMixed's own scene, not a bug: when the Teioh's HP reaches 0 its
  mission's battle event kneels it, gives its last "Wark!", lays it down again and wins the battle. ReMixed on the PS1
  does the same. The Teioh is meant to be an ordinary-sized Black Chocobo leading a flock of chocobos, and the port's
  battle data is ReMixed's unchanged (no enlarging). Seen in the hidden PC game (2026-11-28,
  `tests/quick/teioh-falls.txt`): the Teioh the same size as the flock's chocobos, and once downed (2026-11-29) it
  kneels and its "Wark!" comes up, then the battle is won and goes on to the Treasure Wheel, as on the PS1. The
  victory banner covers the fall itself within 3 s, which the tester saw. *small*
- [x] New Game+ opens every Rendezvous mission and the Treasure Wheel's late-game features from the start (a tester's
  idea, 2026-11-29), as ReMixed's New Game+ keeps them: in a New Game+ the mod sets ReMixed's mark of a finished game
  (flag 0x1BB, which its Depths of Murond set too), and the missions and the Wheel read it. A normal game is unchanged.
  Seen on the PC beside ReMixed on the PS1 (`tests/quick/new-game-plus-unlocks.txt` and `new-game-plus-normal.txt`,
  on the harness's early chapter 1 save): in a New Game+ the Wheel opens with its box of features ("Postgame Feature:
  Cash in for JP! Chapter 4 Feature: ... Gold Chest"), a gold chest on its ring and "For JP" under its cash-in, and
  the tavern's Missions lists every mission; in a normal game none of that, as on the PS1. *medium*
- [x] The Treasure Wheel's gold-chest upgrade ("Press △ to pay gil", from chapter 4 and in a New Game+) works from the
  keyboard on M, and its prompt shows M there (it drew a blank and no key took it; a tester on 0.9.116). Triangle is
  the remaster's "menu" action, which its key settings gave no keyboard key; the mod gives it M. Triangle on a pad is
  as before (`tests/quick/treasure-wheel-gold-chest-key.txt`, seen on the laptop 2026-12-18). *small*
- [x] The Treasure Wheel's rare armor is all Genji gear (a tester, about 20 missions from chapter 4 on, 2026-12-03):
  that's ReMixed's own loot table, and the port's Wheel gives what ReMixed's does. From chapter 4 the Wheel's best
  chests (rare and gold ones, and now and then an ordinary one) give from its top stage, whose armor is the Genji
  Shield, Helmet and Armor and nothing else (its accessory, the Genji Gauntlet). Other rare armor comes only from
  The Shrine Knights (Cachusha, Barette and Secret Clothes too), All-Star Melee (only those three) and the missions
  posted late in chapter 4 (The Guarded Temple, Nightmares, Brave Story, An Ill Wind, Mirror Match: Kaiser Plate,
  Venetian Shield, Escutcheon II, Grand Helmet, Ribbon, Maximillian, Rubber Costume, Robe of Lords). Checked
  without the game (`tools/treasure_wheel.py`): the port runs ReMixed's own Wheel script, and both scripts, given
  the same rolls, gave the same prizes chest by chest in 1,000 Wheels a mission at chapters 2, 3, 4 and late 4.
  Up to Mullonde 89% of the best armor was Genji's in both (the rest from The Shrine Knights), and about 6 Wheels in
  100 give any, so 20 missions give one or two pieces; once every mission is posted, 44%. *small*
- [x] The rounds of the missions fought in rounds (2026-11-07): each round's battle conditions start the next
  round's event, which the mod didn't have, so The Shrine Knights and Brave Story stopped after their first round.
  Seen on the PC: The Shrine Knights' four rounds, the scene between the first two, and back to the world map.
- [x] The Shrine Knights, a tester's three reports (2026-11-28). Seen in the hidden PC game the same day: Isilud's
  opening with his own face, name and line; the battle's objective set to "Defeat all enemies!" over a "Protect
  Cloud!" left behind; the first round ending with a Squire petrified, on to Wiegraf's line under his own name. Seen on
  the laptop (2026-11-29) with the reload fix below: round 2 on the field after a petrified first round, and the four
  rounds handing on to the Treasure Wheel; then a random battle at Mandalia setting its objective, "Defeat all
  enemies!", over a "Protect Cloud!" left behind (it needed its own fix, below).
  - Isilud's opening line came out as Wiegraf's line for the round's end, under Wiegraf's name beside Isilud's face.
    That's ReMixed's own slip, the same on the PS1: its opening picks the wrong line. The opening now shows Isilud's
    line and Wiegraf's comes at the round's end. A build check now looks at every ReMixed event for a named line shown
    by two different characters. This was the only one (Chocobo Defense's two chocobos and Of Vagrants' Robo-Cats share
    their lines, as they should). `tests/quick/shrine-knights-isilud-opening.txt`
  - The pause menu's objective read "Protect Cloud!". The remaster sets a battle's objective only when its opening
    shows the battle's conditions, and it never resets it. Most of ReMixed's battles don't show them (its missions'
    first rounds, its side stories, its random battles), so each kept the last story battle's objective. Every
    ReMixed battle now sets its own as it starts: the one its opening shows if it has one; "Defeat all enemies!" where
    one of its endings waits for the enemies to be down (the Shrine Knights, most missions, random battles); otherwise a
    blank line rather than a wrong one (Teioh, Nightmares and Be A Beta, which end on particular units, and scenes;
    those battles name their own wins since 2026-12-03, below).
    Random battles have no scenario setup of ReMixed's to set it in, so theirs goes in as their setup event loads.
    `tests/quick/shrine-knights-objective.txt`, `tests/quick/random-battle-objective.txt`
  - The second round never came. As a round ends, its event reloads the battle for the next round, and since
    2026-11-22 the mod took that reload for a battle resumed from a save and put the first round's conditions back,
    so nothing ever started round 2 (seen on the laptop, 2026-11-29: Ramza alone on the field as a Guest). The mod now
    tells an event's reload apart and keeps the conditions the event loaded. The same reload ends the Shrine Knights'
    second and third rounds, and two of the Argath campaign's battles and one side story use it too. Found on the way:
    the round only ends once no enemy is left, and the mod counted only fallen, crystallized or treasure-chest
    enemies, where ReMixed also counts petrified, vampire (Blood Suck) and invited ones, so one of those would also
    have kept a round going. That test now uses the game's own list, for every ReMixed battle that ends with its
    enemies down. `tests/quick/shrine-knights-petrified-round.txt` *small*
- [x] Brave Story's first round didn't end once its enemies were down (seen on the PC, 2026-11-07 and 2026-11-12;
  after the enemies fell it eventually crashed on a target with no sprite). Fixed 2026-11-15: ReMixed's type-0x16
  condition now checks all 21 battle slots itself and succeeds only when no live enemy remains, including the event-
  made Death Knights and monsters the remaster's checker missed. The same condition ends every later round; their
  scenario records and presets form the ten-round chain, so their openings arrive from the preceding round rather
  than when a later round is started alone. Self-tested offline; the complete chain still needs an in-game pass.
- [x] Be A Beta, the mission with ReMixed's beta testers (2026-11-07): posted with Chocobo Defense, after Biggs and
  Wedge in chapter 1. Its testers have their names (ArmoredKori, NinjaWeazel, Caazan, Akashachi, OronJoker and the
  rest), which its event writes as the battle starts; when ArmoredKori falls, Banana Phone takes his place, then
  the chocobos one after another. Seen on the PC: the names, the swap, and the battle to its end. Caazan is built
  from NinjaWeazel as in ReMixed, but without NinjaWeazel's learned abilities, which the remaster keeps otherwise.
  Izlude's Last Stand, listed in ReMixed, is empty there, so there's nothing to port.
- [x] Mirror Match, Gogo copying your party (2026-11-12): posted late in chapter 4 with An Ill Wind and Of Vagrants.
  Famed Mimic Gogo's five Mimes stand where your units will be mirrored, copies of your party take their places
  (each one's job, equipment, abilities, stats and name), and every win makes the next copies stronger; the victory
  goes on to the Treasure Wheel. Its event copies the units by the PS1's layout, so the code mod copies them in the
  remaster's (self-tested), and what it read of "the party's copy" was the PS1's snapshot of their statuses, which
  the remaster's units hold as they are. Gogo is a Mime in ReMixed too (its Mime sprite is vanilla's), so the
  remaster's Mime is his look. Not seen in the game yet.
- [x] The missions ReMixed unlocks after its final battle (2026-11-07): the remaster's story never runs that battle,
  so they're posted late in chapter 4 instead, as asked: from the party's last stretch on the world map, after
  Mullonde's battles (where All-Star Melee is posted too). Posted there so far: Of Vagrants and An Ill Wind, both
  played to their end on the PC (Of Vagrants from its posting; An Ill Wind's units draw as broken stand-ins, the art
  port). Start on the last posting of the scrolled list took that one.
- [x] Nightmares' demons stayed in their death frame and the battle never went on (a tester): the remaster's
  condition checker has no case for vanilla's variable comparisons (types 2 and 3), which each demon's fall needs. The
  mod checks them itself (2026-12-04); all five falls and the victory seen on the laptop.
- [ ] The Guarded Temple and Nightmares, before they're posted late in chapter 4: their battles end through scripted
  conditions on particular units and a turn counter (Nightmares' demons fall in order), which the test's defeat-
  everyone shortcut can't meet, so they need playing through for real. The Guarded Temple ended three ways in three
  tries (once on an empty speech bubble from an Automaton). Brave Story's plain-victory condition is fixed above,
  and its first three rounds hand on in the game (below); its later rounds still need the same pass. *medium*
- [x] A ReMixed battle's scripted failure (2026-11-07): ReMixed sends it to its own game-over menu (Retry Battle,
  Return to Title Screen, Return to World Map), which the mod doesn't have, so the battle went on with its enemies
  down and its closing ran again and again (seen on the PC with The Guarded Temple). It went back to the world
  map, ReMixed's third choice, until 2026-12-04; a tester's Guarded Temple loss then went straight there with no way
  to retry, and the user chose a Retry: it now opens the remaster's own Game Over screen ("Retry this battle?", Load,
  Return to Title Screen), as a wiped-out party's does (`GAME_OVER_WORD`; `tests/quick/scripted-loss-game-over.txt`).
  In Chocobo Defense, Treasure Hunt, Desert Minefield, The Guarded Temple, the Algus campaign's first battle and side
  chapter 1-A's last.
- [x] Balthier's remaining side-event start: his 0x098 battle is shipped at Dorter with ReMixed's proven world-map
  conditions (flag 0xB7 set, 0xB8 clear), but nothing in ReMixed's events sets 0xB7 (a player on 0.9.45, 2026-11-28:
  "i never got a rumor to start the Balthier recruitment scenario"). Found 2026-11-28: ReMixed's tavern rumors set
  it, as War of the Lions' two do. A rumor's text can carry F5 66 F6 a F5 b F6 v (variable 10a + b = v, set as it's
  shown; vanilla's Haunted Mine opens Beowulf's quest the same way), and the bar lists rumor r on flag 0x2D1 + r.
  Chapter 4's grass-whistle scene (0x056, story 0x2B) sets 0x2E7, listing rumor 0x16 (thefts from the Church), whose
  text sets 0x2E8, listing 0x17 (Bervenia's gift to Dorter), whose text sets 0xB7. And the battle's end hands on to
  0x099 (Balthier's talk and join screen, flag 0xB8), which the port didn't ship, so he couldn't have joined either.
  Built (`tools/build_mod.py` BALTHIER_RUMORS): the two rumors as the mod's rows 43 and 44 (the remaster's rows 22 and
  23 are its own), listed from story 0x2C until 0xB8, the second on 0x2E8; the code mod sets each one's variables as
  its text comes up under the list's cursor (`RemixedScenarios.RumorRead`); 0x099 as the remaster's 439, without its
  clear of 0x2E7 (the remaster's "At Battle's End" rumor's flag) and two flags nothing reads. Seen in the hidden PC
  game (2026-11-28; `tests/quick/balthier-rumors.txt`, `balthier-joins.txt`): at story 0x2C the Rumors list has the
  thefts, whose text set 0x2E8, then on reopening Bervenia's gift, whose text set 0xB7; the battle won, 0x099's talk,
  his join screen and him in the roster, 0xB8 set. His card first said "Rapha": his name id 0x19 is the remaster's
  Rafa's (and RosterGuard would have kept him out with Rafa in the party), so he has a CharaName row of his own now
  (0x44, BALTHIER_NAME), seen on his join screen. Released in 0.9.46. *small*
- [x] Ramza's lines in Balthier's box (a tester on 0.9.46: "Mismatched dialogue, there are a few lines off"). In
  Balthier's talk (0x099) ReMixed's code keeps both speakers' boxes open and swaps their text, and three of Ramza's
  lines ("Beauty? Trust me...", "No, it's just...", "And YOU say you're a sky pirate...") went into Balthier's box: on
  the remaster they showed beside his portrait under Ramza's name. They go to Ramza's box now (`tools/build_mod.py`
  EVENT_CODE_PATCHES), and a build check (ramza_box_slips) stops on a line of Ramza's in another named speaker's box
  or the reverse; across every shipped event only these three were. Seen on the laptop (2026-11-29,
  `tests/quick/balthier-joins.txt`): each of the three in Ramza's box with his portrait. *small*
- [x] Balthier's battle in a game that played side chapter 1-A (found 2026-11-28, wiring the Hokuten deserters): the
  port's start at Dorter also wanted "1-A not running" (flag 0x2EC clear), which ReMixed's doesn't, and nothing
  clears 0x2EC once 1-A is taken, so with 1-A played his battle never started, rumors read or not. Built: the check is
  gone from his start (and from the deserters'; the chapter-1 starts keep it). To see in the hidden PC game
  (`tests/quick/balthier-after-1a.txt`: 0x2EC and 0xB7 set at Dorter, a scene played there, then the world map starts
  his battle by itself). Seen on the laptop (2026-11-29): with 0x2EC set, the world map started his battle at
  Dorter after a scene there. *small*
- [x] ReMixed's tavern rumors in ReMixed's towns, under its titles (a player on Nexus, 2026-12-04: "trouble
  triggering the rumor to get Balthier"). The mod listed all seven of ReMixed's rumors in every town, under titles of
  its own, so Balthier's second rumor only came up on opening the same bar's list again, with nothing pointing to
  Dorter. In ReMixed (seen in its bar on the PS1) "Rash of Thefts" is posted at Lesalia, Gariland and Gollund and "A
  Call for Guards" at Dorter only, his battle's town; the others have towns of their own too. Built: each rumor is
  listed only where ReMixed lists it, as "Rash of Thefts", "A Call for Guards", "Think Again, Northern Sky", "Lionel's
  New Liege Lord", "Con Man's Bridge", "The Lionsguard" and "Dangerous Criminals". Seen in the hidden PC game
  (2026-12-04), each bar beside ReMixed's on the PS1 with the same rumors posted: Gariland lists Rash of Thefts and,
  once it's read, still no call for guards (`tests/quick/balthier-rumors.txt`); Dorter lists A Call for Guards, whose
  text sets his battle's flag, and Lionel's New Liege Lord (`balthier-call.txt`); Eagrose lists Dangerous Criminals
  and Think Again, Northern Sky (`remixed-rumors.txt`). One difference left: ReMixed lists those last two the other
  way round, as the remaster orders the list by row and the mod keeps the rows earlier builds gave them. *small*
- [ ] The world map in chapters 2-4 of a game that played side chapter 1-A (found 2026-11-28, with Balthier's battle
  above): 1-A's mark stays set for good once it's taken, as in ReMixed, and the mod read it alone as "1-A is running".
  So after 1-A every world map said "Continue Chapter 1-A.", greyed no road, had no objective marker and kept its
  objective from following the story (Eagrose's chapter-4 fix among them), and Luso never came to Mandalia at chapter
  2's start. Built: 1-A counts as running only up to its last step, Orbonne, and the mark stays (the Lionsguard's
  rumor keeps it); Luso has a start for chapter 2's opening of his own; a build check stops any start that wants the
  mark clear later than 1-A could run. Existing saves need nothing. Self-tested offline; to see in the hidden PC game
  (`tests/quick/world-map-after-1a.txt`: chapter 4 with the mark set, the remaster's objective line and its stage
  brought up, then 1-A's line back at Orbonne's step). *small*
- [x] ReMixed's other tavern rumors, the way it posts and uses them (the user, 2026-11-28: "you need to fix all
  instances of these bugs"). ReMixed adds rumors 0x16-0x1C, each listed on flag 0x2D1 + r and some setting variables
  by their text; the port had only Fort Zeakden's, without its variable, and none of the others. Built
  (`tools/build_mod.py` REMIXED_RUMORS, one table for all of them; rows 42-47): the squatters at Fort Zeakden now set
  0xAE as read, and the chapter-3 branch starts on ReMixed's rule, 0xAE and 0x2ED both set (Hirame saved and the rumor
  read; the port had taken 0xAE for "Hirame lost" and opened the branch without the rumor, which went once read);
  Lionel's new liege (0x19, chapter 4 until Beowulf's Bremondt arc ends), the Greene family's bridge (0x1A, from 1-A's
  0x0F5/0x115) and the Lionsguard (0x1B, from 1-A's start) posted as ReMixed does. Left out: 0x19's variable (0xB2,
  the script setting the port fixes). Rumor 0x18 (Hokuten deserters, row 48) came with ReMixed's 0x09B and 0x110 (the
  item below). Self-tested offline (the rows' conditions, a clear flag of 0 naming none, the squatters'
  0xAE); location 15's start row checked in the built table. Seen on the test laptop (2026-11-28, batch A,
  `tests/quick/remixed-rumors.txt`): all six listed after the game's own with ReMixed's texts, and the squatters' text
  set 0xAE. *small*
- [ ] ReMixed's own events no list had (found 2026-11-28, after the rumors: every line of ReMixed's events matched
  against vanilla's script and the remaster's text; the 2026-11-05 split, by shared words, hadn't counted them among its own).
  Six are its own, now in [PORT_PROGRESS.md](PORT_PROGRESS.md): the Hokuten deserters, built (`tools/build_mod.py`
  HOKUTEN_DESERTERS: Agrias meets Ovelia again at Zeltennia once Mullonde is on the map, 0x09B, which posts their
  rumor; its text opens their battle at the Brigands' Den, 0x0A1, whose conditions run 0x110; ReMixed's world starts,
  rumor 48 listed from story 0x34 until 0x110), self-tested offline. Seen on the laptop (2026-11-29,
  `tests/quick/hokuten-deserters.txt`): 0x09B played at the Brigands' Den, then the world map started 0x0A1 there by
  itself as Enter was pressed on the party's place, the battle won with 0x110's lines, 0xB5 set and the rumor taken
  down. The world map runs a place's starts only on Enter on the party's own, shown place (0x340CD0), which a probe
  of its own check showed (`tests/quick/world-start-probe.txt`: the conditions true at 17 and Eagrose); the cases had
  pressed Enter elsewhere, with the Brigands' Den hidden in the chapter-1 test save. The rumor's case
  (`hokuten-ovelia-rumor.txt`) is still to pass. No scenario number was left below 0x377 for the
  next two, so 1-A's four post-battle copies went back into their events (the item after this one) and they took
  two of the freed numbers (OWN_EVENTS_ON_FOLDED_NUMBERS; a third, 0x353, went to 0x09B, whose first number, the
  remaster's 440, the Depths of Murond's way in keeps for its Regular Ending), built, self-tested offline, to see in the hidden PC game:
  Cletienne at Dorter (0x09A as 0x34C, a battle at story 0x33 with Meliadoul in the party;
  `tests/quick/cletienne-dorter.txt`) and Agrias's birthday (0x09F as 0x352, in any town on month 6, day 22, with
  Mustadio, Lavian and Alicia; ReMixed checks 20,675 gil, 50,000 byte-swapped, and takes 50,000: the port checks
  50,000; its Tynar Rouge goes into the PS1's inventory, 0x800596E0 + 0xEE, which the code mod now maps onto the
  remaster's, `RemixedEvents.Ps1Inventory`; `tests/quick/agrias-birthday.txt`). Seen on the laptop (2026-11-29):
  both start by themselves from the world map, and both close the game. Cletienne's battle as its opening puts a ghost
  of Ramza on the field (AddGhostUnit, a sprite with no battle unit), which the remaster's battle sprite update reads
  a unit from (exe+0x268068, with a real Meliadoul in the party too); the birthday as its scene loads, with no crash
  line (its event graphic 0x7A, which no slot was given, is the likely cause: the item on 0x7A below). Until each is
  fixed their starts are held out of the world map (`tools/build_mod.py` HELD_WORLD_STARTS; WITH_HELD_STARTS builds
  them in for their cases), so no game reaches them. Not built yet: Algus raised at
  Limberry (0x069, a battle on map 120 that ReMixed's Elmdore battle hands on to before the undercroft), which needs
  the remaster's Limberry chain to hand on to it and map 120's look (0x354 can take it). The rest the scan
  found is the retelling (0x0A5-0x0A7, 0x108-0x10D), left out by choice. *medium*
- [ ] 1-A's post-battle scenes, their events run again (2026-11-28, the user: "Yes, fold and re-check 1-A"): four of
  1-A's battles return to their own in-battle event after the victory (0x112 after the rescue, 0x114 at Grogh Heights,
  0x115 after 0x0F5's battle, 0x119 after the last), and since 2026-11-07 the port had run each one's post-battle part
  as a copy under a number of its own (0x352, 0x353, 0x34C, 0x354), because the same event run again showed its boxes
  without their lines. The code mod's ReloadOnRerun (2026-11-13) loads such a run afresh, so the copies are folded
  back, as ReMixed has them, and their numbers went to ReMixed's events that had none. 0x0F7's copy (453) stays.
  Seen on the laptop (2026-11-29, batch A's re-run): 0x115's and 0x119's post-battle scenes as their
  events run again, their lines shown, on to the world map. Not yet: 0x112's (the rescue's case never reached a turn;
  re-run 2026-11-29 in Record mode: at Ramza's first turn no unit had Hirame's battle id 0x59 to revive) and 0x114's
  (2026-11-29, with Grogh Heights' chocobos downed too: the victory went straight back to the world map, no scene). Their "seen working" in PORT_PROGRESS.md is cleared until each is seen again in the hidden PC game: the scene after
  each victory with its lines, on to where it went before (`tests/quick/onea-postbattle-0f1-grogh.txt`,
  `onea-postbattle-0f5.txt`, `onea-postbattle-0fb-last.txt`; the rescue's with Hirame revived: `python tools/smoke.py
  --only rescue`). *small*
- [x] Alma never offered after beating the game (a player on Discord, 2026-11-28: "After beating the game, I didn't
  get the option to recruit Alma"). In ReMixed she joins in the final battle (its 0x07B): she fights on your side as
  its Alma who can join (the Cleric, sprite set 0x30), and when your roster has no Alma the event tells her to join
  and gives her its learned abilities and JP, so the battle's closing shows her join screen; its ending (0x07C) then
  goes on to the Depths of Murond, whose Continue+ takes the party back to the world map. The port plays the
  remaster's final battle and ending in their place (their voices), which had the remaster's guest Alma and ended
  with no hand-off, so neither the join nor the Depths came after the main story (only the Argath campaign and the
  chapter-3 branch reached the Depths). Fixed: the remaster's final battle (entry 0x1B9) takes ReMixed's Alma, starting
  Critical as there, made from her data (the remaster leaves out a unit taken from the roster when the roster hasn't
  her, where the PS1 makes it from the data: `tools/build_mod.py` REMIXED_UNITS_IN_REMASTER_BATTLES); the code mod does
  0x07B's part as the battle's events load, on her record while she's still off the field (`Patches/FinalBattleAlma.cs`,
  checked offline). The ending's way on to the Depths is the Depths of Murond session's. Seen on the laptop
  (2026-11-28, `tests/quick/final-battle-alma-joins.txt`): the opening marks her to join (flags 0x50), and she's on
  the field as the Cleric with the mark kept. Her join screen at the battle's end isn't seen yet: the harness can't
  bring on Ultima's second form. *medium*
- [x] ReMixed's "create a unit" instruction (0xE0), which 9 of its own events use to make their units (Biggs and
  Wedge, Zalbag and Algus's, 0x11B), and its random battles' setup on four maps: ReMixed's record building ported
  as it stands (from the parameters, a roster slot or another unit), the unit made by the remaster's own three
  calls, as its battle setup makes each unit (`Patches/CreateUnit.cs`, self-tested). Seen on the PC (2026-11-06):
  Biggs and Wedge's scene at Gariland (0x0A4), its six units made and shown, named, with their lines, to its end.
  Its 0.9.2 Nexus regression is fixed (2026-11-16): the imported carrier's unique unsupported map-state `0xF0`
  produced the blue/black sky instead of map 96, and returning with Mandalia still in location var `0x31` chained
  the just-unlocked Luso scene. It now uses state 0 and commits Gariland (6) before the world-map hand-off; generated
  checks audit every imported map-state and the exact safe exit sequence.
  Not made: a record that loads a formation (flag 0x10), which the remaster's unit making skips; the random battles'
  setup asks for one on maps 0x0A, 0x0B, 0x0D and 0x10, which nothing made before either. *large*
- [x] ReMixed's instructions 0x2F (Luso's events) and 0xE8 (Balthier's), 2026-11-12: 0x2F loops a unit's gesture in a
  scene while a variable is set (Luso's goblins dancing, and four other events), 0xE8 and 0xE9 read and write a map
  tile's byte (Balthier's scene at Dorter reads one). Ported and self-tested offline; to see in the game once those
  events ship.
- [x] ReMixed's own battle conditions (2026-11-12): its events wait on conditions the remaster doesn't have (a unit's
  status, a team reaching a tile, a unit's turns taken), so 1-A's rescue never noticed Hirame revived or lost,
  Treasure Hunt's goal tile didn't end it, and the VOLCANO battle's lines on its units' turns never came. They work
  now. Seen on the PC: Hirame revived runs her scene, the rescue ends on the branch where she lives, and Treasure
  Hunt ends when a unit reaches its chest.
- [x] 1-A's rescue went the way where Hirame is lost when she was revived (seen on the PC four times, 2026-11-12
  evening: "Nay...", Hirame turning to crystal, "Curse it! We... we were too late...", then an empty speech box again
  and again). Found 2026-11-13: ReMixed's battles run one event for all their in-battle scenes, each picked by the
  number of the condition set that runs it, and the Nemesis's return (added that afternoon) had put its set second in
  the conditions of 1-A's battles and Luso's at Mandalia, so every later set ran the scene after its own: Hirame
  revived ran the victory's (where she's lost), and the victory's scene ran again and again. Its set is the last one
  now, still checked first after the opening. Seen on the PC (2026-11-13), beside the PS1: revived, her "U-ugh...
  What... what has transpired?" and Agrias's three lines on the battle map, then after the birds all 17 lines of the
  scene where she lives ("'Tis a blessing you live..." to "Very well. If your mind is resolved."), then the world
  map. Agrias's five in-battle boxes now explicitly select her ReMixed event portrait, since her unit is off the
  field (built and checked in the generated events 2026-11-24; the revival branch still needs a visual PC capture).
  A line with no speaker's name still shows an empty name tab over its box, where the PS1 shows none.
- [x] ReMixed's lines inside a battle came up as empty speech boxes (seen on the PC, 2026-11-12, evening: Algus's
  "Reinforcements? Thank God!" in the Argath campaign's second battle, a face and no text; the scene after 1-A's
  rescue over and over; Luso's lines after his battle at Mandalia). Found 2026-11-13: the remaster lets go of a
  scene's text when it ends but keeps it marked as loaded, so the same scene run again had no text, and ReMixed's
  battles run the same scene again for each of their moments. A scene run again is loaded afresh now. Seen on the PC
  in 1-A's rescue (2026-11-13: its battle's run and its victory's run load afresh, and every line after shows its
  text); Algus's and Luso's lines not seen yet (Testing).
- [x] Luso's post-battle return flag stayed set after his Mandalia and Araguay Woods scenes (reported 2026-11-15):
  its clear was generated after the world-map hand-off, so the early encounter repeated before Siedge Weald and
  Araguay remained a story mission after Boko joined. The clear now runs before the hand-off. Built and checked
  offline; not seen in the game yet. *small*
- [x] Araguay Woods' Agrias and Gaffgarion became generic actors with the same wrong portrait (seen on the Deck,
  2026-11-15): the regression save rewound the story without restoring their chapter-two guest-roster records, while
  ReMixed's 0x01D entry asks the remaster to load both from guest slots 50-53. At story progress 0x10 only, either
  missing guest is now made from its complete entry data; a normal chapter-two save still loads and preserves its
  roster copy. The two-missing and one-missing paths are self-tested offline. *small*
- [x] Araguay Woods could immediately lose and return to the world map when Boko was absent (reported 2026-11-17).
  Its roster-backed victory-condition actor kept battle id 0x80 even when no unit had been made, and the stock HP
  comparison treated that empty record as a dead actor. ReMixed's named-actor condition now reports a missing actor
  as absent instead of delegating the zeroed record to the stock comparison. Covered by the offline condition
  regression; the natural chapter-two route has not yet been played end to end. This is a different case from the
  reported early victory (Open, below), whose line comes from the victory's block, not from those HP checks. *small*
- [x] The chapter-3 branch (0x104 at location 15, where Hirame meets Agrias again) opened the wrong way round: when
  Hirame was lost in 1-A's rescue, not when she was saved (so in release 0.9.0). Read 2026-11-13: ReMixed's own
  start for it wants both its "Hirame lost" flag and its branch flag, and it sets the branch flag (in chapter 3) only
  while Hirame isn't lost, so ReMixed itself never plays the branch; its scenes are for Hirame saved ("Thanks for
  saving me yet again"). Now reviving her in the rescue opens it, and it starts at location 15 from chapter 3 if she
  wasn't lost, once. Declining the rescue or skipping 1-A leaves it shut, and so does 1-A played on an earlier
  build. Checked offline; not seen in the game yet. *small*
- [x] The chapter-3 branch had no tavern lead: ReMixed's rumor about dangerous squatters at Fort Zeakden was not
  shipped. Its original rumor is now in the remaster's Rumors while the branch is open (chapter 3 on, Hirame saved,
  before the branch is taken), distinct from the "An Ill Wind" mission posting. Checked offline; not seen in the game
  yet. *small*
- [ ] Black figures stand around the Argath campaign's start in the tunnel, in its scene and its battle (seen on the
  PC, 2026-11-12), where ReMixed on the PS1 shows none (and its wagon, which the port leaves out). *small*
- [x] The Argath campaign's battles won't commence without Ramza (seen on the PC, 2026-11-12, late, at 0x00A's
  formation screen, in a run from a new game): the campaign keeps Ramza out, as ReMixed does, with Algus leading and
  two knights placed, and the remaster answers Commence with "Ramza is required but has not been placed." The earlier
  test of the same battle commenced because it started from an ordinary save with Ramza placed. Every later battle
  of the campaign waits on this. Tried offline (2026-11-12, late; not seen in the game yet): side chapter 1-A also
  keeps Ramza out of its battles and they commence; it sets him aside with another mark than the campaign's (bit 0x08,
  where the campaign's battles write 3), so the campaign's battles now write both. Where the remaster's rule is hasn't
  been found. If the formation still asks for Ramza, the next thing to look at is his roster slot (1-A's Ramza is in
  slot 19, the campaign's in slot 10). Seen on the PC with that change (2026-11-13, the spot check, the campaign
  started from the test save): Ramza's mark 0x0B, Algus's 0x10; with three places filled Commence still answers
  "Ramza is required but has not been placed.", and with the fourth filled it asks "Commence battle?" (the battle
  itself not seen). Tried again three times the same day with Ramza's mark 3: the question that comes up as the
  last place fills couldn't be answered (Enter, then F, then F 8 s after it opened), and Commence asked for with every
  place filled answers "Ramza is required but has not been placed." too. So filling every place doesn't get round
  it: the remaster won't begin the campaign's battles without Ramza. Left: its rule itself (in its own formation
  screen, not yet found), and how 1-A's battles, which keep him out too, pass it. Found offline (2026-11-13; built,
  not seen in the game yet): the unit the remaster wants placed is the one in roster slot 0 (it calls it Ramza;
  1-A's Agrias is there, listed, and its battles commence), and the campaign's Algus there was never listed. ReMixed's
  own start (0x0FD) writes 0x10 into his roster mark as it swaps him in, a bit that isn't "away" in ReMixed (only the
  mark's low four bits are), but the remaster leaves out of its list any unit whose mark is set at all; 0x0FE does the
  same to Zalbag (0xE0). Nothing in the campaign reads those bits back, so the port now leaves them out: Algus and
  Zalbag can be placed, and Ramza and Delita stay kept out as before. Seen on the PC (2026-11-13, the spot check, the
  campaign started afresh from the test save): Algus's mark 0, Algus listed and placed at 0x00A's formation, and
  Commence (Space, then Yes) begins the battle. *medium*
- [x] Side chapter 1-A's battles after their scenes (2026-11-12): ReMixed plays a battle's scene first (its question
  to fight, if any), then the formation, then the battle, set up afresh; the port had the formation first and the
  scene inside the battle, which left the scene's actors on the field (Agrias's double fought the rescue as a guest).
  Now the scene runs first and the battle is set up after it, as on the PS1, in eight of 1-A's battles. Seen on the
  PC with 0x0F0's rescue and 0x0F1's battle, start to finish (no more black scenes inside the battle, no crash on its
  first turn). A scene answered "no" and started again plays again rather than going straight to the battle. Its
  Agrias is the remaster's, under another number: the conditions on her are built to find her again (her turn in
  0x0F1 not seen yet; under Next up). ReMixed's second formation group (Bryn and Lorne's) is on since 2026-11-19
  (Open: "Only four places in 1-A's battles").

## Next up

In the order I'd take them:

1. **The side chapter "1-A" in the game** (27 events built, 23 seen working): walked from its start on the world map
   (its steps shown as it goes, built 2026-11-12, not seen) to its end at Orbonne (0x0FC, 0x11A, then chapter 2 with
   the roster given back; not seen); inside battles not
   yet played through, now with the scene first and the battle after it: Agrias's lines on her turn in 0x0F1's
   battle (0x114: not seen, as the test mode's AI played her turn; by hand), 0x116's battle after 0x0F6, 0x0FA's
   battle in the new order, and the second formation group (Bryn and Lorne's), which won't commence yet. Seen again
   in the new order in the regression pass (2026-11-12): 0x0EE, 0x0EF, 0x0F5 and 0x0F7 on into 0x0F8, each scene,
   battle, closing and the world map (their fights ended at once there; 0x0F8's lines on turns taken came up).
2. **The Argath campaign in the game** (24 events, 6 seen working, 18 left): ported to its end and walked step by
   step by the build without the game (2026-11-12, 0 wrong). Played on the PC from its start through 0x00A's battle
   (2026-11-06), each scenario started by hand. Left to see, in one run from a new game with the setting on: the
   roads on the world map from Mandalia on (built 2026-11-12), the rest of its chapter 1 (0x00B to 0x013, four
   battles: three with the scene first, one with two groups), the Hokuten's side (0x106, 0x0FE, then three battles at
   location 15 with two groups each, six units deployed), the last battle at Fort Zeakden both ways (won: the final
   battle; Algus falls and gives up: the remaster's end of chapter 1 with the roster given back), the final battle and
   the ending, back on the world map. Tried from a new game twice (2026-11-12, evening): with the crash fixed it plays
   on through 0x006's battle and Dycedarg's scenes at Eagrose, then stopped at 0x00A's formation screen, where the
   remaster won't begin it without Ramza, even with every place filled (2026-11-13; Story port progress). Fixed
   the same day (Algus in roster slot 0 was never listed, so the slot the remaster wants placed couldn't be), and seen
   on the PC: with Algus placed that battle begins. Next, the rest of the campaign from there.
3. **Battles with the test mode on** (see Testing and [TESTING.md](TESTING.md)), then **the display, text and art
   port** (below).
4. **Dispatch Missions on the Deck** (native-UI redesign asked 2026-11-17; plan/history in
   [analysis/dispatch-missions-plan.md](analysis/dispatch-missions-plan.md)). Since 2026-11-18 it replaces the
   Tavern's Errands, as ReMixed's replaces vanilla's errands: the Tavern menu is Rumors and Dispatch Missions, the
   button locked ("???") until ReMixed posts Dispatch Missions, and the remaster's 96 errands can't be started. Its
   PSX menu flow uses the remaster's own list, roster picker, timers, cancellation and reports: main menu, six
   Proposition kinds, the current unfinished set, Jobs, Special Training, Contests and Recall; its category pages
   have no Days or Finder's Fee columns. Seen in the hidden PC game (`tests/quick/dispatch-button.txt`): the button,
   the category pages, an empty mission page, a group sent with the confirm button alone and recalled (2026-11-19)
   and the locked button. Left to verify: three daily steps, reporting and returning to the Tavern, and ReMixed's
   rules ported on 2026-11-20 left to see: a treasure or wonder, the item set, Eureka's Treasure Wheel, and a group
   with no human refused (each course, a Job, Propositions won and failed and Contests at first, third and no place
   were seen reported, with ReMixed's report lines, 2026-11-20).

## Open

Everything else ReMixed's gameplay changes is ported or settled (Done), or waits for the display, text and art port
or the story port (below). The formulas ReMixed rewrote in place were ported on 2026-11-12 (Done; to see in a
battle, Testing).

- [x] An Archer's Two Shots fired only once (a player on Nexus, 2026-12-31, with a crossbow, every time). Two causes that
  fit; the player hasn't said which. The ability is used twice in a turn, and nothing said so: its help reads "one of two
  attacks", and the game's own tip, shown right after the first shot, warns that another ability cancels it. The help now
  ends "Use it twice in the same turn to fire both shots." And an Archer on Auto-battle didn't fire both for certain:
  after the first shot the turn stayed open and the AI chose again from everything it has. It now fires both with the one
  action, as in ReMixed. Seen on the laptop (2027-01-01) with a Bow Gun: both shots chosen through the menus
  (`tests/quick/two-shots-menus.txt`), and both from Auto-battle (`two-shots-auto-battle.txt`, the AI left with Two
  Shots alone; left to itself it preferred Attack). A Calculator on Auto-battle now casts its spells twice the same way,
  checked offline only, not seen in a battle. The tip still shows once a save. Out in 0.9.127; waits on the player to say
  which of the two it was. *small*
- [x] The game closed as a battle opened with no scene and no formation (a player on Nexus, 2026-12-24, each time they
  went into Finnath Creek). The battle began with its scene skipped, its formation screen never shown and nobody taking
  turns, and the game can't draw a turn order with no one in it. This can happen to the battles that play a scene first
  and then ask for the party. Now such a battle plays its scene and goes on to its formation, and an empty turn order is
  left undrawn. The same state set by hand gave the player's log line for line and the same crash on 0.9.122. Seen on the
  PC (2026-12-25, `tests/quick/menu-battle-unready.txt`; both kinds of Retry still work, `menu-battle-retry.txt`). *small*
- [x] How that player got there (their bug report, 2026-12-26). Another mod they run, Domador de Feras 1.0.2, adds a
  battle of its own at Finnath Creek, on three scenario numbers this mod gave the side chapter. With both loaded its
  battle waited at Finnath Creek once theirs was won, and that did two things: the world map refused the road on to
  Zeltennia ("You cannot travel to the selected location at this time"), and going back in ran the side chapter's
  Yuguewood battle with no one in it. Their save itself is sound (Finnath Creek won, Zeltennia next). Now a place starts
  one of ReMixed's scenarios only where ReMixed has it start, so another mod's battle on the same number is left out,
  nothing waits there and the road is open. The log names the place and the number. Seen on the laptop (2026-12-26) with
  that mod's rows made in memory, on the test save (`tests/quick/another-mods-start.txt`) and on the player's own:
  without the change the map's refusal and the empty battle, with it Zeltennia's scene. The mod itself wasn't at hand.
  *small*
- [ ] The side chapter with Domador de Feras loaded after this mod: it writes over the chapter's first battle at Finnath
  Creek and three of its scenes (744 to 746), so the chapter can't be played with it. The mod's page should say so. Moving
  the three to other numbers would need free ones, and saves made in the chapter carried over. *small*
- [ ] Stuck on "The Enemy Is Vanquished" at the end of "the side quest with Agrias companion" (the same player,
  2026-12-27, each time they try). Likely cause found and fixed in 0.9.126; waits on the player to say it's gone. Side chapter 1-A's
  last battle, won by a dance: the turns went on after the win, so the dance went off twice more with nobody left to hit,
  the closing came 23 seconds late, and "The ability had no effect!" hung behind the results. That is what froze Shades
  of the Past at the same screen, and its fix (0.9.98) was for that battle alone. Now, in every ReMixed battle, the party's
  songs and dances end with the last enemy, and the battle runs on under its results, so the title can't stand for good.
  The freeze itself never came up in our runs: a killing blow, a dance, pausing in the closing talk and on the title, and
  spoils past 99 of an item each went on to the next scene. If they're still stuck: which battle it was, and a new Bug
  Report. *small*
- [x] The game crashed each time the main menu opened, from chapter 4's start (a player on Nexus, 2026-12-22, on
  0.9.118). The save's list of the party's items had lost the mark that ends it, so the game, filling it as the menu
  opens, ran on past it and wrote over what the menu draws with. Loaded with Continue it crashes; loaded from the load
  screen it may not. The mod now checks the lists first and has the game make a damaged one again from the items the
  party owns (its order is lost, no item is). The check on the exe gives the player's crash value to the digit without
  the fix. Seen on the laptop (2026-12-24, `tests/quick/item-list-repair.txt`): the menu opens on such a list. What
  damaged the player's list isn't known, and their save hasn't been tried. *small*
- [x] No Lamias at END in the Deep Dungeon once Elidibus is beaten (a player on Nexus, 2026-12-20, hunting one). ReMixed
  adds four to the last of END's four random battles, and the port left that battle as it was because its units
  differed. It has them now; it's the only random battle ReMixed adds units to. They're rare: each shares its tile with
  two mages and a Tiamat that come first, so it's there one time in eight, and about four in ten of those battles have
  one. Seen on the laptop (2026-12-24, `tests/quick/end-lamia-encounter.txt`, the battle and those rolls forced): four
  Lamias on the field, and one's turn. Not tested: inviting one. *small*
- [x] The boss of END, the Deep Dungeon's last floor, was a Lamia (a player on Nexus, 2026-12-26, there to learn
  Zodiark). ReMixed gave Elidibus's old job to its Lamia and made him a job and a sprite of his own, and the port still
  had him on the old one: a Lamia at level 75 with neither Zodiark nor a boss's immunities, so nobody could learn it
  there. The battle has ReMixed's units now: its Zodiark, three Lamias and three Apandas. His scene draws him, not a
  Lamia, as he changes. The build now stops if any other battle has a unit on a job ReMixed made someone else's; none
  does. Seen on the laptop (2026-12-26, `tests/quick/end-elidibus-zodiark.txt`), beside ReMixed on the PS1: Elidibus
  changing into the hydra, "Zodiark, Master of Rule" on his card, the Lamias and Apandas, his summon, and "Acquire
  Zodiark?" for a unit with Summon Magic as its secondary, which has it after Yes (the test picked his action and
  lowered his magic, as the test save's party is level 8). The scene keeps the remaster's voiced lines, so its goal
  still says "Defeat Serpentarius!" where ReMixed's says Zodiark. Not tested: winning the battle. *small*
- [x] The Depths of Murond's Save went to a black screen for good (a tester, 2026-12-04). ReMixed leaves the Depths for
  the PS1 world map's save screen, which the remaster doesn't have. The mod now opens the remaster's save screen
  there, as before 1-A's offer, and the Depths' menu comes back after it. Seen on the laptop (2026-12-09,
  `tests/quick/depths-save.txt`): Save, the save screen, Back, the Depths' menu again. *small*
- [x] The Guarded Temple's Automatons spoke in empty bubbles (a tester on 0.9.93). Each of their lines was given its
  number from a variable that held something else, so every box asked for a line that doesn't exist. Each line now
  shows the one ReMixed's event names ("INTRUSION DETECTED!", the countdown, the damage reports); no other event
  has the same slip. Seen on the laptop (2026-12-09, `tests/quick/guarded-temple-lines.txt`). *small*
- [x] Mount Bervenia's random battles drew the map black, only the deployment squares on it (a tester, 2026-12-04).
  A random battle lights a battleground for its weather and time, and the port's own look of ReMixed's reshaped
  Mount Bervenia had no lights for that, only the story battle's. It now has the six random-battle lights, tinted as
  the remaster's own Mount Bervenia is. No other random-battle map has a look of the port's. A test can now start a
  random battle on any battleground's map (`send randombattle`). Seen on the laptop (2026-12-10,
  `tests/quick/bervenia-random-battle.txt`, 2.5 minutes). *small*
- [x] The Guarded Temple's Automaton bubbles had no speaker's name, where ReMixed names them (a tester on 0.9.93).
  ReMixed fills the name in as the line shows, from a value its event sets just before: "Protoworker" in its PSX
  script (the name in the tester's paste), "Protoconstruct" in its PSP script, which the port shows everywhere else
  too (as the remaster's "Construct 8"), so the bubbles say "Protoconstruct"; your call if it should be the PSX
  name. The build now works that value out and names the line, all 12 of the Automatons' lines. Seen on the laptop
  (2026-12-10, `tests/quick/guarded-temple-lines.txt`). *small*
- [x] Lines whose speaker is a party member the scene picks as it runs had no speaker's name: Lionel's gate ("The
  gate's wide open..." / "Nor have I."), the scene after Bremondt's castle (Reis's "What of Aliste and Bremondt?" and
  four more), and Dangerous Criminals (Hirame's "Damn the luck!", Wright's "So much for slipping past unnoticed...",
  the battle's "Those who gave chase...", the party's answers at the doors): 16 lines in 4 events. ReMixed fills
  these names in as the line shows, as it does the Nemesis's, and the mod now does the same for them. Seen on the
  laptop (2026-12-10, `tests/quick/slot-speakers-gate.txt`, `slot-speakers-bremondt.txt`,
  `slot-speakers-criminals.txt`): Ramza and Beowulf at the gate, Reis, Hirame, Wright, and Ramza at the third door.
  *small*
- [ ] Open from the tester's doc (2026-12-09), each tried on the laptop without an answer yet:
  - Wiegraf and Meliadoul stay drawn in a pose through their Teleport 2. Ramza drawn as Wiegraf crashes a random
    battle's load (`tests/quick/teleport-look.txt`), so it needs a story battle with him.
- [x] 1-A's last scene at Dorter, after the slums battle (a tester): Agrias was a black shape in pieces as she spoke
  of the guards, and Zalbag's chocobo went on walking in place to the scene's end. She's drawn in colour now, as in
  ReMixed (what broke her: the item below). A ridden chocobo's walk left it walking in place where ReMixed
  stands it still; it stands now, here and in three other scenes with riders (the river camp, the scene before this
  battle, ReMixed's ending). The scene now starts directly in its battle, without playing it
  (`tests/quick/onea-last-scene-direct.txt`, about 3 minutes), seen on the laptop beside ReMixed on the PS1
  (2026-12-10). Not seen yet: the other three scenes. *small*
- [x] Agrias's black pose at Dorter: what really broke it. A scene reads a pose's picture and shows it to the screen
  in two steps, and Agrias's scene leaves a dozen lines between them. Meanwhile Agrias's own battle sprite borrows the
  free place for the rest of its sprite sheet, as the game does for some of a unit's moves, and on giving it back the
  remaster left the place naming her sprite's picture instead of the pose's. The PS1 puts the pose's pixels there at
  the second step, so it's fine there; the remaster's new art was drawn from her sprite's picture instead, a black
  shape in pieces. The mod now names the pose's picture again at the second step, in every scene, the remaster's own
  too, so Agrias's scene keeps her pose where ReMixed has it. Of the other 13 scenes that worried us, none leaves more
  than a few instructions between the two steps (Agrias's: 153, with 27 moves), so none could break so, and the fix
  covers them anyway. Seen on the laptop beside ReMixed on the PS1 (2026-12-10, `tests/quick/evtchr-lend-0x119.txt`:
  the same black shape before, her pose in colour after). *small*
- [x] Brave Story froze in its seventh round once the enemy's Zalbag fell (a tester, 2026-12-04: he turned to a
  crystal "instead of the next enemy", then no turn list, as if a scene ran). The crystal is ReMixed's: that round
  brings the next enemy in where Elmdor, Celia and Lede fall, but Zalbag's fall plays a short scene that turns his
  body to a crystal, on the PS1 as in the port. The freeze was the port's: since 0.9.37 a body gone to a crystal or a
  treasure chest still counted as a fallen unit in ReMixed's battles, so the round's "Zalbag has fallen" condition
  held again at every check and the scene played over and over, the battle never going on. ReMixed's own check stops
  counting a body once it's gone (on the PS1 the scene ran once in four minutes of turns), and the port's does now,
  but in a battle continued from a save of 0.9.33 or earlier, the case that rule was made for. That covers every
  battle of ReMixed's whose events watch a unit that becomes a crystal or a chest. Seen on the laptop
  (`tests/quick/brave-story-zalbag-rounds.txt`, the player's own Zalbag in the party): the scene once, then Elmdor's
  turn; before the fix it came three times in 30 seconds.
- [x] The player's own Zalbag stood among Brave Story's enemies after a round handed on (the same tester): ReMixed's
  own slip, kept. Its rounds keep the party's places between them, and its scenes from the third round on reuse one of
  those places for their messages, so the second unit placed in the formation comes back on the far edge among the
  enemies, on the PS1 too (in its third and seventh rounds). It's whoever was placed second, not Zalbag as such; the
  same case checks the port puts that unit where the PS1 does.
- [x] Fallen party members can't be revived between Brave Story's rounds and show "lvl ??" and "???" HP (the same
  tester, earlier): ReMixed's rule for its missions. A party member whose death counter runs out in one stays down
  for the rest of the mission and is back after it. The port draws such a unit's stats as "???", where the PS1 leaves
  it out of the battle's lists (not compared by sight).
- [ ] Zalbag in the party with no monster before him in the roster crashed a battle's setup on the laptop (Brave
  Story, 2026-12-04). The party was the test's own copies of Ramza remade as Zalbag and generics, not a recruited
  Zalbag, so whether a real game can meet it isn't known yet. *small*
- [x] Zalbag's AI never used Blade of Ruin (a tester, 2026-12-03, across a full playthrough, asking whether its
  abilities are marked for the AI's use). They are, as in ReMixed, and the port plays them as ReMixed does. In every
  battle he fights in, he learns them at random as the battle sets him up: his JP comes from his Squire level, and each
  Ruin in turn is learned if a roll passes its learn chance and his JP still covers its price. ReMixed's prices and
  chances (Magic Ruin 350 JP and always, Power Ruin 200 and four in five, Mind Ruin 300 and three in five, Speed Ruin
  500 and three in ten) are more than his 200 to 299 JP pays for at Eagrose, so there he has Power Ruin four times in
  five and never another, on the PS1 as in the port (a quick case checks it). Taught all four, he still took his sword
  every turn, in the port and in ReMixed on the PS1 alike, and an AI party of Arc Knights taught them never picked one
  either: ReMixed's AI leaves Blade of Ruin alone. The check found a real slip of the same kind: ReMixed's abilities in
  slots the original game left empty (its new weapon skills, the Dark Knight's two extra skills, Vile Scar, Sanctus
  Flare and a few more) took the remaster's leftover AI hints there, so the AI was told two damaging skills only hit
  allies and five weapon skills swing an unequipped weapon. They now take ReMixed's hints whole, and the build checks
  every ability ReMixed defines against ReMixed's own hints.
  The tester then meant the same skillset under ReMixed's name, Heroic Sword (its Tantra, Alter Power, Alter Mind and
  Alter Speed), once Zalbag has joined and the AI plays him. Checked again (2026-12-03): every field of the four
  (hints, reach, area, who they hit, price) is ReMixed's, and after 104ca4e every ability ReMixed defines has
  ReMixed's AI hints in the port, apart from Barrage, which the port doesn't hand out (the remaster's Chant holds its
  slot). He joins with what he had at Eagrose, so usually Alter Power alone, and buys the rest with JP. Why the AI
  never picks them, in ReMixed as in the port: ReMixed marks all four as aimed at both allies and enemies, which no
  ability of the original game is, and the game's AI, which judges each unit in the area one side at a time, then
  counts every unit there as one it shouldn't hit (allies by the enemies' rule, enemies by the allies'). Tantra it
  takes for an attack, though it heals whoever it hits. With the allies' mark taken off on the PS1, Zalbag cast
  Alter Power; with ReMixed's data he never did. Nothing to port: it is ReMixed's own data, a note for its author.

- [x] Enemies who join a battle after it starts stayed far above the party (a tester, 2026-12-02, with a level-99
  unit left in the roster, the party at 74 and under and "Fixed or minimum levels" on "up to party level": the final
  battle's four Ultima Demons at 87-97, and "really hope Ultima doesn't have a 99 under that ??"). A battle builds
  every enemy in its data when it is set up, from the roster's best level, then keeps some off the field for an event
  to bring on: reinforcements, a summoned unit, a boss's next form. The step that brings enemies down to the deployed
  units' level, at the battle's first countdown, took only the enemies on the field, so one brought on later kept the
  roster's level. Now it takes the waiting ones too, as ReMixed's own re-run of the setup does. So does the list kept
  for a retry through the formation, which is now used only when most of the last battle's enemies are still in
  place, so another battle can't take a chance look-alike. It covers every battle: 172 enemies in 51 battles' data
  start off the field, 66 of them scaling with no setting needed. Self-tested offline, and seen on the laptop
  (2026-12-02, `tests/quick/final-battle-summoned-levels.txt`) with a level-99 unit left in the roster and the
  deployed units at 8 and 7: every enemy was built at 87-99; Ultima's first form and her demons, which the opening
  brings on before the first countdown, came down as they did before (7-8); her second form, which comes on in the
  middle of the battle, stayed at 94 before and is 8 now. The Lich's retries still come back at the party's level
  (`lich-dark-crusader-roster99.txt`, the same run). The tester's demons at 87-97 are not this: on a first try they
  come down. They are what the retry bug below left (fixed in 0.9.74: a "Change Formation and Retry" before it could
  leave every enemy at the roster's level). To ask him: which build, and whether he had retried the battle. *small*
- [x] Enemies came back far above the party after a retry (a tester, 2026-12-02, chapter 4 New Game+ with the party
  reset to low levels and "Fixed or minimum levels" on "up to party level": the Lich's Dark Crusaders started at the
  party's level, but after each wipe they were level 95+). Enemies are first built from the whole roster's best level
  and brought down to the deployed units' at the battle's first countdown. "Change Formation and Retry" (from the
  System Menu or the Game Over screen) brings the battle back as it was first built, and when it came after a "Retry
  from Start of Battle" the mod had lost track of which enemies to bring down, so they stayed at the roster's level.
  Now it remembers them. Self-tested offline, and seen on the PC (2026-12-02) with a level-99 unit left in the roster
  and two units of level 8 and 7 deployed: before, the enemies were 92–99 at the party's first turn; now 7–8 after
  Retry from Start and after two formation retries in a row (`tests/quick/lich-dark-crusader-roster99.txt`). A
  Dark Crusader's own revival keeps its level (seen the same day). *small*
- [x] Agrias stuck as a guest for good after side chapter 1-A, and the levelled one gone (a player, 2026-11-29: "at
  Lionel, instead of losing guest Agrias, I lost unit Agrias. And now after running the mission where you unlock her,
  she is now stuck as a guest character"). A save from before 0.9.44 had two Agrias in chapter 2 (the item on the
  doubled three, below). Lionel's scene sends the guest away by her look, and the remaster takes the first unit
  with that look from the top of the roster. In the remaster only the guest has it, but the port gave the guest the
  party Agrias's look (ReMixed's Ashley has the guest's), so Lionel took the levelled party Agrias and left the
  guest. Agrias's rejoin at Bariaus Valley is refused while anyone in the roster has her look, so the guest was never
  replaced. Riovanes Castle Gate sends Rafa away the same way. Now both scenes send away a guest only, never a party
  member, and nobody when there's no guest. That also keeps a New Game+ party's own Agrias and Rafa, who keep the
  guests out of their joins and were lost there. A save past either point with the guest still there is put right
  as it loads: she joins the party, with her levels and gear, as her rejoin would have had her, or goes if the
  party has her already. The Agrias Lionel took can't be brought back (her gear went to the inventory then).
  Self-tested offline (the dismissal's search and the save repair), and seen in the game (the laptop, 2026-11-29):
  a stuck guest Agrias at level 12 joined the party as Agrias on loading (`tests/quick/guest-agrias-left-past-lionel.txt`);
  Lionel's scene with two Agrias sent the guest away and kept the level-20 party one
  (`tests/quick/lionel-dismisses-the-guest.txt`), and with only a party Agrias sent nobody away
  (`tests/quick/lionel-keeps-a-party-agrias.txt`). Riovanes's Rafa goes the same way, not run in the game. *small*
- [ ] Agrias came back at level 12 at Bariaus Valley instead of as the level-18 Agrias of the player's side chapter
  1-A (a player, 2026-11-30: "I still got a level 12 Agrias when I re-recruited her"). ReMixed never sends her away:
  its Bariaus Valley takes its guest Agrias from the roster, so 1-A's Agrias (or, without 1-A, the guest who fought
  through chapter 2) joins for good with her levels, abilities and gear. The port runs the remaster's scenes, which
  send the guest away at Lionel and make a new Agrias at Bariaus Valley, always at level 12. Mustadio went the same
  way: sent away at Goug and made again at level 12, where ReMixed keeps him too. Now Lionel and Goug send nobody
  away; Agrias stays a guest until Bariaus Valley (in the Units list as a guest meanwhile, as in ReMixed, after the
  remaster's "Guest Departure" card at Lionel), and Bariaus Valley's battle and Goug's take the guest herself. A New
  Game+ party's own Agrias and Mustadio are left as they were. A save already past Lionel (or Goug) with this build
  can't have her back: the old build sent her away there, so she comes back at level 12 as before. Riovanes Castle
  Gate's Rafa still goes the remaster's way (her rejoin is made from data at the party's level); keeping her is its
  own item, as her scene shows the battle-end screens first. Self-tested offline. Seen on the laptop (2026-11-30):
  Bariaus Valley's battle with a level-18 guest Agrias had her on the field at Lv 18, none at 12
  (`tests/quick/bariaus-valley-agrias-returns.txt`), and Goug's battle took the guest Mustadio onto his party sprite
  set, a guest still (`tests/quick/goug-mustadio-returns.txt`, passes). Still to see: her join at Bariaus Valley's end.
  The battle started on its own didn't end once its enemies were down, so the case never reached it; it's the
  remaster's own join from a guest slot, as Beowulf's at Gollund. *small*
- [x] Boxes in Beowulf and Reis's camp by Lionel ran into the window's top edge, four rows high (a tester,
  2026-11-28). The port's doing: ReMixed on the PS1 shows a list of answers with a sentence before it in two boxes,
  the sentence and then the answers (Beowulf's "Time certainly flies, doesn't it?" and his three answers), but the
  port put both in one box, and the speech window grew to four rows above the cliff where the two stand. Now a spoken
  list of answers whose sentence and answers come to more than three rows shows the sentence first, in the same
  box, then the answers alone, as on the PS1. Three such lists in all ReMixed's events: Beowulf's at Lionel and
  Agrias's two at 1-A's river camp (six and seven rows). Seen in the game (the laptop, 2026-11-28,
  `tests/quick/beowulf-camp-boxes.txt`): his sentence in its box, then the three answers in a box of three rows,
  side by side with the PS1's in work/laptop/compare. *small*
- [x] After the third answer at Beowulf and Reis's camp by Lionel (Ramza is taken) the battle at Lionel's gate
  couldn't start, and Reis seemed to be missing (a tester on 0.9.54, 2026-11-29). On the PS1 the gate's formation
  opens with Beowulf and Reis already placed and Ramza shown as missing, and the battle starts. The port's
  formation still asked for Ramza though he was away: it put another unit in his place by itself (Reis, so she
  wasn't in the list) and refused to start until Ramza was placed, which he can't be. Now no battle's formation
  asks for the party leader while he's away or his place is empty, wherever that happens (here, at Bremondt's
  castle after it, and any battle fought in between). Since then the formation also places Beowulf and Reis by itself
  and keeps them, as ReMixed's does (the preset groups, below). Seen on the
  laptop (`tests/quick/beowulf-camp-answer-3.txt`): the formation with Ramza away, Beowulf and Reis placed, the
  gate's scene and the battle's first turn. *small*
- [x] ReMixed's formations place a battle's story characters by themselves and won't let them be taken off
  (dashboard bugs 62 and 63a: Beowulf left out at Lionel's gate after the camp's answer 1, "force him as a guest").
  ReMixed's formations name a group of up to five characters, and while the battle asks for its leader the screen
  opens with the group's characters on hand already placed, and won't take them off ("Justin is required for this
  battle.") or start without them. Seven groups: Ramza, Beowulf and Reis at Lionel's gate and Bremondt's castle,
  and in side chapter 1-A Agrias, Bryn and Lorne, Elias and Valmafra, and two more. Now the port's formation does the
  same for every battle whose formation names a group, each group's characters in its own squad's places; a
  character taken on an errand isn't asked for (answer 1: Ramza and Beowulf placed, answer 3: Beowulf and Reis).
  Taking one off says "This unit is required for this battle." (Ramza's own message reworded for any unit). Reis was
  also missing from every unit list after the camp (the tester's "Reis is missing"): ReMixed's camp sets a flag the
  remaster reads as "hide Reis"; the PS1 doesn't hide her, and now neither does the port. The list's lock mark still
  shows on Ramza only. *medium*
- [ ] Bremondt's Dark Dragon drew as slices of Bremondt's own sprite at his castle, his human face on its card (a
  tester, bug 63 b, 2026-11-29: the change, the dragon on the field, and its fall on the stairs). Not seen on 0.9.55:
  on the laptop (`tests/quick/bremondt-dark-dragon.txt`, the tester's way after answer 1) he changes into ReMixed's
  grey dragon, whole, at x5 and at the game's own speed, which takes its turn (moves, Ice Breath, the dragon's face on
  its card) and falls whole, as on the PS1 (the castle's warm light tints it pink where the PS1's is grey). Which
  build the tester saw it on, and what else was different, is still to find out. *small*
- [x] In the scene after Bremondt's castle Reis vanished for a moment, only her shadow left (the same tester). She
  kneels at the window in a pose from one of ReMixed's redrawn scene pictures, which the scene picks as it runs (by
  who was taken at the camp); the port loads ReMixed's redraws from slots of their own, but only where the number is
  written in the scene, so here the remaster's own picture came in, with nothing in that pose. The picked numbers are
  moved too now (any scene of ReMixed's that picks one so; this is the only one). Seen on the laptop
  (`tests/quick/reis-after-bremondt.txt`), beside ReMixed on the PS1. *small*
- [x] Beowulf joins at the Gollund colliery at a much lower level than the party (a tester, 2026-11-28). ReMixed's
  own: its battle data makes him at the tavern at a fixed level 20 (vanilla, and the remaster, scale him with the
  party). ReMixed's Fixed or Minimum Levels option, off by default, would raise him on the PS1; the port applies that
  option to enemies only, so with it on he still joins at 20 here. Nothing changed. *small*
- [x] Long lines cut off after their first box (a tester, 2026-11-28: 1-A's troupe leader at the monster show,
  "What care is it of yours, anyway? The beast is not worth the grief..." stopped there, with no red name). The
  port shows a long line of ReMixed's in boxes of about 170 characters, one after another, but only in the two
  speech boxes; in any other box (one with no portrait, a thought bubble, narration, the 0x70 boxes of ReMixed's
  later scenes) the rest of the line never came. 26 lines in all, among them Reis's and Bremondt's long speeches in
  Beowulf's story and Algus's, Gafgarion's and Adramelk's in their scenes. Every box now goes on page by page, and the
  build stops on a line left so. On the PS1 the troupe leader has a face and his name in red, over three boxes; the
  port gives him a box with no portrait (he has no face of the remaster's), with his name over it as every speaker's
  (the remaster writes names in white). Seen in the game (the laptop, 2026-11-29,
  `tests/quick/troupe-leader-boxes.txt`): his name, then his line's second box ("I spent weeks putting it to whip and
  iron..."). The 0x70 boxes' pages aren't seen in the game yet (they come in scenes inside battles). *small*
- [x] Dragon Tech's help box (a tester, 2026-11-28: no pop-up for Dragon Tech). With the cursor on Dragon Tech the
  battle menu kept the box of the command before it (Jump's); the abilities in its list had theirs. The remaster
  puts up a command's box only for Attack, Defend, Equip Change and the unit's primary and secondary; a command the
  mod adds to the menu (Dragon Tech, Two Spells' extra magic lists, a rider's mount skillset) got none. Now each
  such command gets its box as a secondary does (`Patches/TwoSpells.cs`). Seen in the game (the laptop, 2026-11-29,
  `tests/quick/dragon-tech-help.txt`): on Jump its box, on Dragon Tech its own ("Uses special kinds of attacks
  normally exclusive to dragons and dragonkin"), then the Breaths'. *small*
- [x] Jump in the turn order's preview (asked 2026-11-30). The turn order previews where a charged spell lands
  while the cursor is on it in its list, but Jump has no list, so choosing Jump showed nothing. Now, with the cursor
  on Jump in the Abilities panel and while Jump's target is picked, the turn order shows where the Jumping unit
  lands, framed as a spell's preview (with no name on it, as the remaster draws a Jump's turn). Leaving Jump puts
  the list back with no frame left behind (`Patches/JumpPreview.cs`). Seen in the game (the laptop, 2026-11-30,
  `tests/quick/jump-preview.txt`): no preview on Attack, Ramza's landing on Jump and while aiming, kept back on the
  panel, gone on Attack and in the top menu. *small*
- [x] The turn list shows both of a pair's actions and names Jump (asked 2026-12-09). Two Spells' and Two Shots'
  second action waited in the mod's slot, out of the turn list's sight, and a Jump's row showed only the portrait.
  Now the second gets its own row at the tick it lands; while the second is chosen, the preview shows the first's
  row too; and a Jump's row says "Jump" (`Patches/TurnOrderPairs.cs`, `Patches/JumpPreview.cs`). Seen in the game
  (the PC, 2026-12-09, `tests/quick/turn-list-pairs.txt`): the first Two Shots' row, both rows while choosing the
  second, both on the next unit's turn, and "Jump" with the cursor on Jump and while aiming. *small*
- [x] The second of Two Spells missing from the turn list after the first lands (the user on the Deck, 2026-12-10, a
  priest's two spells, on Rapha's turn between them). Once the first had landed, the second waited in the mod's slot
  until the clock's next tick, and its row was only drawn beside the first's, which was gone by then. Now it gets its
  row at its own CT while the unit is still Charging (`Patches/TurnOrderPairs.cs`; the offline check has the case).
  Seen in the game (the laptop, 2026-12-10, `tests/quick/turn-list-second-after-first.txt`, Two Shots, which uses the
  same slot): on the other party unit's turn, after the first shot had landed, the second's row "Two Shots". *small*
- [ ] Damage numbers over the units an ability hits (a tester, 2026-11-28: Unholy Sacrifice showed a number over one
  enemy only, though all in its area took damage; Cloud's Limit showed none in his first battle). Not reproduced:
  in random battles on the laptop (`tests/quick/damage-numbers.txt`, 2026-11-28/29) Unholy Sacrifice showed a
  number over each ally it hit and the user's own recoil (one Max HP/3, as in ReMixed), and Braver (ReMixed's
  weapon-skill formula) its number over its target. Omnislash's animation outran the case's 32-second frames, so its
  numbers weren't caught. Waits on the tester's own case: which battle, and whether the units hit were enemies with
  reactions. *small*

- [x] Side chapter 1-A with a New Game+ party (a tester on 0.9.45). Three faults, fixed 2026-11-28. Seen in the
  laptop's game (2026-11-29, `tests/quick/side-chapter-new-game-plus.txt`): Agrias leading from Ramza's place and not
  away, one Agrias, Mustadio and Beowulf (moved up from Ramza's aside place) away, the old Alicia 1-A's, Whitney
  joined. 1-A sets the old party aside as it starts,
  but only the first 20 roster places, the PS1's; a big party's later recruits (monsters, Beowulf, Reis...) stayed
  in its battles. Now everyone goes aside, and comes back at 1-A's end. An Agrias already in the party was set aside
  too, and no new one joined, so Whitney, the first to join, took Ramza's place: the formation called her "Ramza",
  and the battles' lines came from an Agrias who wasn't there: with no face (Finath River, Bervenia), or as a line
  of caption text flashing across the screen instead of a box (Dugeura Pass, the Raise route). Finath River's scene
  in the battle (Bryn: "Do those tentacled horrors ride upon chocobos now?!", then Agrias's choice to count the
  chocobo riders as allies, strike at both, or still hold them as allies) never came: ReMixed starts it on Bryn's
  turn only with Agrias on the field (a tester on 0.9.45, who guessed as much). Grogh Heights' lines in the battle
  the same: ReMixed runs them on Agrias's own turn. Now the party's Agrias leads 1-A, at her
  level and as the Holy Knight she is (1-A's own Agrias is a Holy Knight in the port; ReMixed would have made her its
  "Lionsguard Agrias", a young knight on unit and job number 0x22, which the remaster gives Mustadio). And Mustadio came out of the lockout, as 1-A looked for its young
  Agrias by his number; not any more. And a party of 20 or more never had 1-A's offer at all (ReMixed wants its last
  two places free, which in the remaster are party places): those two units move up first. The old Lv 8 Alicia and Lavian are 1-A's knights again rather than new ones:
  that's ReMixed's own way (it takes the party's Alicia and Lavian if it has them). Past 1-A, the same run kept
  Whitney, stuck as the stand-in "Ramza" (critical for the tester): 1-A's end puts Ramza back where Agrias is, and
  sends Whitney away, but the remaster never sends away whoever is in Ramza's place. With Agrias leading, Ramza
  comes back to his place and Whitney goes; a save already like that is put right as it loads (Whitney dismissed,
  her gear to the inventory, Ramza back in his place; seen in the laptop's game, `tests/quick/whitney-as-ramza-repair.txt`). 1-A's Agrias becoming chapter 2's guest
  at her own level, with a fixed set of chapter-2 gear and her own going to the inventory (the tester's Excalibur),
  is ReMixed's own end of 1-A. *small*
- [x] (Replaced 2026-12-04 by the item above: 1-A's units come back as the last game left them, not at Agrias's
  level.) In New Game+, Alicia and Lavian join 1-A at Agrias's level (a tester's idea on 0.9.48, which the user took,
  2026-11-29: "Maybe in New Game + their levels scale with Agrias?"). Agrias leads 1-A at her own level, and the
  knights came at theirs: a new pair at 1-A's, or the party's own from the last game (Lv 8). Now, once 1-A's start
  has made its party join, each knight who is 1-A's (not set aside) and under Agrias's level is raised to it, every
  level's stats grown as the game's own level-up grows them (by her job's growth), EXP to 0. A knight at Agrias's
  level or higher keeps hers (the tester's worry: players who use Alicia and Lavian), and a first game is unchanged.
  Self-tested offline. Seen in the laptop's game (2026-11-29, `tests/quick/side-chapter-knights-level.txt`, since removed,
  `--new-game-plus`): a Lv 40 Agrias, the party's Lv 8 Alicia and a new Lavian (who joined at Lv 1) both at Lv 40 on
  the Units screen. *small*
- [x] In New Game+, 1-A's units come back as the last game left them: Alicia, Lavian, Whitney, Bryn, Lorne, Valmafra
  and Elias, with their levels, jobs, JP, abilities and stats, like any other story character (the tester's follow-up,
  2026-11-30: "The 1-A disposable units didn't sync"; the user, 2026-12-04: "these 'disposable' characters should be
  treated like any other special character and sync up between playthroughs ... instead of regressing to some level
  mean"). ReMixed has Whitney, Alicia and Lavian join at 1-A's start, Bryn and Lorne in Lesalia (0x0ED), all at Lv 1,
  and Valmafra and Elias at 0x0F3 at Lv 5 and 4; its own New Game+ has none of them join (the joins wait for var 0x6C,
  the Depths' New Game+, to be 0), its old party playing the chapter. Most of them leave before a game ends (Bryn and
  Lorne at the river camp, Elias at 0x118, Whitney at 1-A's end; Valmafra is a guest, whose slots New Game+ doesn't
  copy), so a New Game+ had nothing of theirs. Now the mod keeps the last record of each, taken as each of ReMixed's
  events loads and as the game saves, in a file beside the save (as the Poachers' Den's Buyback gear is kept), through
  a New Game+'s reset; after each of the three joins, in a New Game+, a unit behind its kept record takes it, but for
  its slot and the gear it joined with (the old unit's gear went to the inventory as it left). Alicia and Lavian, who
  stay in the party, keep what they have. This replaces 0.9.52's raise to Agrias's level (the item below). Self-tested
  offline (the take, the file's bytes read back, the restore). Seen in the laptop's game (2026-12-04,
  `tests/quick/ngplus-1a-units.txt`, `--new-game-plus`): the last game's Whitney kept at Lv 23, a new one joining 1-A's
  start at Lv 1 and back at Lv 23 on the Units screen, the party's own Alicia still Lv 8, a new Lavian Lv 1, and the
  save after keeping the three. Not seen: a title-screen New Game+ reading the cleared save's file (the save-buffer read follows
  NewGamePlusCarry's), and the Bryn/Lorne and Valmafra/Elias joins. *medium*
- [ ] 1-A's roads on the world map were drawn backwards, from the place just shown to the party (a tester on 0.9.45,
  with arrows drawn on a screenshot; the Argath campaign's two roads too). 0.9.5 had turned the road data round; the
  remaster's own roads name where the party is first. Fixed 2026-11-28. Seen in the laptop's game (2026-11-29,
  `tests/quick/side-chapter-first-roads.txt`): the first stretch ends as the tester's map has it, Zeltennia to Finnath
  Creek, Bervenia, Dugeura Pass, Grogh Heights and Lesalia, the objective on Finnath. The drawing itself isn't framed
  yet: the step's camera (to place 13) pans west of them while they're drawn. *small*
- [ ] The title's "IVALICE REMIXED" plaque ran into the menu once New Game+ is unlocked, as the menu gets a row
  more (a tester on 0.9.45). It's raised 28 pixels, into the empty band under "THE IVALICE" (fixed 2026-11-28).
  Seen in the laptop's game (2026-11-29, `tests/quick/title-plaque.txt`, `quick_test --title`): on the four-row menu
  the plaque ends a row's height above "New Game". The six-row menu didn't come: a save marked a New Game+ (its slots'
  clear mark) doesn't unlock the title's row, so the remaster reads that from elsewhere. Scaled from the tester's
  0.9.45 frame, the raise is about two thirds of a row there, leaving about a quarter row clear above "New Game".
  *small*
- [ ] Bervenia's battle in 1-A started with battle music, then changed to a town scene's music partway and kept
  it (a tester on 0.9.45, New Game+). The battle plays ReMixed's two tracks for it, 8 and then 0x55, the second the
  same one ReMixed's scene plays on that map just before; the scene itself opens on 0x53. Not heard yet (the hidden
  game is muted): to hear against ReMixed on the PS1, and to try again once Agrias leads 1-A as she should. *small*
- [x] "Objective: Defeat all enemies!" over chapter 1's end, as it hands on to 1-A's offer, with Cid alone on the
  map (a tester on 0.9.45, New Game+: "I can't beat Cid. It just ain't happening"; the offer then came up as
  expected). No fight: it was the remaster's battle banner over the scene, put there by the port. Since 0.9.8 the
  offer called up one of the remaster's screens before its question, taken for its save prompt; it is the banner
  (seen in the laptop's game, 2026-11-29, for several seconds before "Chapter 1 has been completed"). ReMixed on the
  PS1 shows neither there, so it's gone (fixed 2026-11-29; seen in the laptop's game: the explanation straight after
  the fade-in). A real save prompt there is
  the same tester's idea ("I would LOVE a save prompt right after completing chapter 1"), for you to decide on: it
  needs the remaster's save screen found. You chose it (2026-11-29); a first try handed chapter 1's end on with the
  remaster's other way of ending a scene, which turned out to be its Game Over screen, so it's back as it was and
  the save screen is still to find. *medium*
- [x] ReMixed's Extra Options and the maps paid for with Reveal Treasures start afresh in New Game+ (a tester on
  0.9.45, again in the bug doc: "ReMixed options need to be set up again on NewGame+ start. Also lost all paid
  unlocked move-find arrows"). Both New Game+ ways now keep them (2026-12-04): the options (JP and EXP rates, power
  mode, every Extra Options choice, the Nemesis System on or off) and every map paid for. Nothing else carries: the
  story, the Nemesis itself and the Depths' record start afresh as before. The Depths of Murond's New Game+ was seen
  keeping them on the laptop (`tests/quick/new-game-plus-carry-depths.txt`). The title's New Game+ is checked only
  outside the game so far: the mod reads the cleared save as the title starts it, but the test save couldn't be made
  to show the title's New Game + row (`tests/quick/new-game-plus-carry-title.txt` says what's missing). *medium*
- [x] Luso's battle at Mandalia plays again in New Game+ (a tester on 0.9.45: could it make a second Luso, or write
  the new one over the old?). ReMixed's own: its events make the battle's Luso a guest and offer his join only when
  the party hasn't him, whichever answer started the battle (the giant chocobo's or the man's), and the mod keeps a
  story character who'd join twice out. Seen in the laptop's game (2026-11-29, a New Game+ save,
  `tests/quick/mandalia-luso-again.txt`): the battle won, no join offered, one Luso after it, the old one in his slot.
  *small*
- [x] 1-A's opening (Cid and Agrias) ran straight into Bryn and Lorne's town scene, its regal track playing on
  through it (a tester on 0.9.45, New Game+; on the PS1 the opening ends on the world map and the town scene starts
  as the party leaves Zeltennia). 0.9.13 had chained the two scenes. The opening ends on the world map again, at
  Zeltennia with no road yet ("Travel to Zeltennia Castle."), and Enter there starts Bryn and Lorne's scene; 1-A's
  first roads come after it, so Finnath Creek can't be reached first. Seen in the laptop's game (2026-11-29,
  `tests/quick/side-chapter-new-game-plus.txt`): ten seconds on the world map at story 0 with nothing pressed, then
  Enter, the scene, and story 2. *small*
- [x] "To falsely claim the title title of Lionsguard" in Grogh Heights' second scene (a tester on 0.9.45): a slip in
  ReMixed's own text (its PSP script), put right in the port (fixed 2026-11-28, checked in the build). *small*
- [x] Six side-chapter scenes where ReMixed's own PSP script is a line out of step show the line ReMixed meant, in its
  speaker's box (your call, 2026-12-03: an intended difference from ReMixed's PS1 build, which shows them as below).
  Five have been in step here since 2026-11-07, found again by a scan of every scene (2026-12-03) and checked in the
  build: the cursed armory (on the PS1 its question comes a box early and its last box is empty), the doppelganger
  (an empty last box), the pickpocket and Bryn and Lorne (a line never shown), and a knight's thanks to Agrias (his
  split line in her box, her own never shown). New: in Dangerous Criminals, when a knight comes out of the building
  to find one of your units in his way, it says "I cannot believe that actually bore fruit." once he leaves, as
  ReMixed meant; the PS1 has the enemy's "T-that is not what I meant, you addlepated fool!!" whoever stands there.
  Seen in the laptop's game (`tests/quick/dangerous-criminals-door-answer.txt`). *small*
- [x] The Depths of Murond's symbols, as on the PS1 (2026-12-03; found by the same scan): the welcome ends "...making
  it! ♥ - The Lion War Team", the sale reads "CP: 200 → 230" and Transmigration's help "a full level 99 → 1 cycle"
  (they were dropped, or read "to"), and the Change Zodiac Sign chart keeps its ♥ and × columns. The CP box's corner
  brackets ("「200 CP」"), which the remaster's fonts don't have, are square ("[200 CP]"). Seen in the laptop's game
  (`tests/quick/depths-welcome-glyphs.txt`, `tests/quick/depths-notices.txt`). *small*
- [x] Luso turned down at Mandalia, or with no room for him (2026-12-03; found by a scan of every scene): his lines and
  the others' had no speaker's name, and his two long lines lost their second page ("Think I'll swing by the
  Soldier Office..."). Fixed, and the same in three other scenes (14 boxes in all). Seen in the laptop's game
  (`tests/quick/mandalia-luso-declined-lines.txt`). *small*
- [x] The speaker "Dancer" over "We are players in a company of minstrels..." in Bryn and Lorne's scene (a tester
  on 0.9.45; reopened on 0.9.51, bug 21: "Only these two lines are an issue"). The name is ReMixed's (Bryn is the
  Dancer until she gives her name), but her line's two pages showed beside Lorne's face. ReMixed swaps the line into
  box 1, Bryn's on every path that reaches it; the build followed the boxes in code order and took box 1 as Lorne's
  from the turned-away ending, which jumps to the end. The boxes are now followed through the code's branches and
  GOTOs, and the build stops on any line swapped into another speaker's box (judged by units). Four other events
  close the other speaker's box on an ELSE path now, and the dispatch tavern's training and report events open a
  list's box again when an ELSE path swaps it to a line. Checked in the laptop's game
  (`tests/quick/bryn-own-box.txt`). *small*
- [x] Mount Bervenia's dark-Agrias battle (VOLCANO) showed no move or target highlights on its lava, though
  abilities could still be aimed there, and some highlights on the ground went partly into it (the user,
  2026-11-28). The tile highlights are panels the build makes for the maps it draws itself (`tools/maps.py`), and two
  things put them in the wrong place. A lava or water tile's height is its floor, and its surface is as many steps
  above that as it is deep; VOLCANO's lava is 2 deep, so its panels were drawn under the lava. Also, VOLCANO's ground
  doesn't sit exactly on its battle grid on 30 tiles: on some it stands up to a step higher, and the panels went
  into it. Panels now go on a deep tile's surface, as the remaster's own maps have them, and follow the ground
  where it differs from the grid, as the remaster's do. On one lava tile a rock rises inside the tile, and that
  panel follows the rock. Checked offline: no panel on VOLCANO or ReMixed's 75 and TUNNEL goes under the ground.
  ReMixed's 75 (1-A's battle before it) had the lava fault too, on 38 tiles. Map 101 (0x0F9's scene) had it on
  44 water tiles. Seen in the hidden PC game (2026-11-28, `tests/quick/bervenia-lava-panels.txt`: a party unit
  given Terrain Master and Move 8): its Move range lit across the lava at the lava's surface ("Submerged 2" under the
  cursor), and the panels on the slopes and ridges on the ground. *small*
- [ ] An empty banner in the middle of the screen before Mount Bervenia's second fight's formation (a tester on 0.9.53,
  New Game+). The port's: ReMixed on the PS1 goes from the summoning scene straight to its Preparation Menu over the
  map. Seen in the laptop's game (`tests/quick/bervenia-banner-and-fall.txt`, 2026-11-29): after the scene's END
  (event 438) the battle (0x2EB) sets up on a black screen, and about 6-10 s later a wide, empty parchment box opens
  in the middle of the screen (a box's opening animation) and stays about 20 s, until the map is drawn; then the
  formation's own "Formation" banner. No event instruction runs while it's up (ReMixed's trace is quiet from 438's END
  to the formation), so the remaster puts it up during the battle's setup or map load. Not the cause: 438's END closing
  window 3, which it never opens (taken out in a test build, the box still came); not the objective row (a pause-menu
  value). Still to find: which of the remaster's screens it is (the battle-title UI with TextPlaceTitle and
  TextBattleMapTitle, 0x14F264, is a lead) and why 0x2EB's has no text, and whether other scene-to-battle hand-offs
  (0x34A, 0x34B, 0x2EA) show it too. A likely reason for the empty text (found 2026-12-02 with the Fort Zeakden name
  card, below): ReMixed's volcano map has no name in the remaster's tables, and its battle now gets Mount Bervenia's
  wherever the game asks for that map's name; whether this box asks that way isn't known yet. *medium*
- [x] "Gollund" on the name card at the start of Dangerous Criminals (the squatters at Fort Zeakden, a tester on
  0.9.73). The remaster names a battle by its map, and ReMixed fights this one on Gollund's town map under snow. The
  Algus campaign's two Hokuten battles at Fort Zeakden use the same map and said "Gollund" too. On the PS1 these
  battles show no name card at all; the place is the world map's Fort Zeakden. Now the three are named Ziekden
  Fortress (the remaster's spelling of the place) wherever the game asks for the battle's place name (the
  formation's card, the battle's System Menu), and Mount Bervenia's two fights on ReMixed's volcano map get Mount
  Bervenia the same way (before, only the formation's card had it). The build checks every ReMixed battle against
  the place it's fought at and stops on a new one that borrows another place's map, so this can't come back unseen.
  Self-tested offline. Seen in the hidden PC game (2026-12-02, `tests/quick/dangerous-criminals-place-name.txt`):
  Dangerous Criminals' card fades in as "Ziekden Fortress". The System Menu wasn't framed. *small*
- [x] Dangerous Criminals' System Menu (the menu pausing opens) still said "Gollund" after its card was fixed (a
  tester on 0.9.77). The menu asks for the place mid-battle, after the first turn has run Hirame's lines, and the fix
  only recognised the battle while it was being set up. Now it also goes by the battle being fought, which the mod
  already keeps for mid-battle saves, so every battle that names its place (the three at Fort Zeakden, Mount
  Bervenia's, Mirror Match) shows it in the System Menu as on its card. Self-tested
  offline for all of them. Seen in the laptop's game (2026-12-03, `tests/quick/dangerous-criminals-pause-place-name.txt`,
  `bervenia-pause-place-name.txt`, `mirror-match-pause-place-name.txt`): the System Menu reads Ziekden Fortress, Mount
  Bervenia and Secret Arena. *small*
- [x] Mount Bervenia's second fight (the dark Agrias on the volcano) showed an Objective heading with nothing under
  it in its System Menu (2026-12-03). The game only learns a battle's objective when the battle's opening shows its
  conditions, which ReMixed's never do, so the mod picks one for each: "Defeat all enemies!" where the battle ends
  once the enemies are down, and until now a blank line for the battles won by one particular fall. Twelve battles
  were blank. Each now names its real win, read from ReMixed's own victory conditions and the scenes they run:
  "Defeat the doppelganger!" at Mount Bervenia (new text; her lines call her a doppelganger, and the party's Agrias
  is on the field too), "Defeat Teioh!", "Defeat the Lucavi!" (the five in the Lucavi mission), "Defeat Aliste!" and
  "Defeat Bremondt!" (new text), and the remaster's own "Defeat Cletienne!", "Defeat Dycedarg!", "Defeat Zalbaag!",
  "Defeat Argath!", "Defeat Milleuda!" and "Defeat Ultima!"; Be A Beta, which ends once all its testers are down,
  says "Defeat all enemies!". The new lines are English only, like the mod's other added text. The build now stops
  on any ReMixed battle whose objective would be blank, and checks each named fall against the battle's conditions.
  The other battles that, like this one, run apart from their opening scene (Yardrow's undead room, 1-A's last
  battle, Luso at Mandalia) were already right: each ends once the enemies are down. Self-tested offline. Seen in the laptop's game (2026-12-03,
  `tests/quick/bervenia-pause-place-name.txt`): Mount Bervenia's System Menu at the first party turn reads "Mount
  Bervenia" over "Objective: Defeat the doppelganger!". The other eleven aren't framed yet. *small*
- [x] A name for the battles on maps the remaster never named, or named for something else: the Beoulve residence
  fight at Eagrose and the Secret Arena's four (the Depths of Murond's welcome, the Depths, the Treasure Wheel, Mirror
  Match) show an empty name; the Trebalt Tunnel shows "(Unused?) Lesalia Castle Perimeter", Lesalia's castle gate
  "(Unused?) Lesalia Castle - Inner Court", side chapter 1-A's start in Lesalia's main street "(Unused?) Lesalia
  Thoroughfare", and Lionel's banished fort "(Unused?) Abandoned Watchtower". Of the nine, only Mirror Match is a
  battle: the other eight are scenes that hand on (to the world map or the next scene) before a battle could begin,
  and a scene never shows the card or the System Menu, so they keep their maps' names, as Gareth's dream does (decided
  2026-12-02). Mirror Match now shows "Secret Arena", ReMixed's own title for its map, as a place name the mod adds.
  On the PS1 it goes straight to the formation with no name card. Self-tested offline. Seen in the laptop's game
  (2026-12-02, `tests/quick/mirror-match-place-name.txt`): the card fades in as "Secret Arena" before the formation.
  *medium*
- [x] No deployment squares at Of Vagrants' formation, no lit square under the cursor, and the cursor going into the
  ground (a tester on 0.9.80). ReMixed fights this mission in the remaster's Cemetery, the map of its ending's funeral,
  which the remaster only uses for scenes, so its look had none of the tile panels that the formation's squares, the
  cursor and the move ranges light up. The build now adds them to any battle's map whose look lacks them, keeping
  the Cemetery's own look (with its night lighting) for the ending's scenes, and stops on a battle whose map would
  have none. Of Vagrants was the only one: Yardrow Armory's battle, the other one on such a map, already had a look
  of the mod's. On the PS1 its formation lights its squares on the graves' tops. Self-tested offline. Seen in the
  laptop's game (2026-12-03, `tests/quick/of-vagrants-formation-panels.txt`, about 2.5 minutes): the first group's
  squares in blue and the second's in green, the lit square under the cursor, on the ground and on a grave's top as
  the cursor steps onto it, and the battle begun with a unit from each group. *small*
- [x] Two knights turning blue as the dark Agrias fades at the end of Mount Bervenia's second fight (a tester on
  0.9.53, New Game+). ReMixed's own slip, which the port carried: her fall (0x0F7's LABEL 17) shows each copy still
  standing, tints it blue and erases it, as a copy's own fall does, skipping one whose fall has set its flag. It tests
  the Valmafra copy's flag (0x84) for the two knight copies (0x84, 0x85, whose falls set 0x87 and 0x88), so knight
  copies already downed came back blue at her fall, camera and line included. The copies are knights like Alicia and
  Lavian, hence "on the player's team". The build now tests each copy's own flag (`EVENT_CODE_RUNS`). Seen in the
  laptop's game (`tests/quick/bervenia-banner-and-fall.txt`, 2026-11-29, the two knight copies downed first): with
  their flags unset, as ReMixed's wrong test reads them, both came back blue at her fall and the second said its line
  again; with the fix and their flags set as their own falls set them, only the copies still standing (Valmafra's, the
  Wizard's, one knight's) fade, then the doppelganger. Not checked beside the PS1, where the same slip runs. *small*
- [x] "Change Formation and Retry" crashed the game in 1-A's desert battle with the Tonberries (the user on the
  Deck, 0.9.45, 2026-11-28), as the formation screen came up. That battle is one of ReMixed's played after a scene:
  the mod gives its record its formation only on the run right after the scene, which it tells by a note the scene
  leaves in the variables. A battle begun again from the System Menu is set up before its variables come back, so
  the note wasn't there, the retry was taken for the scene's run, and the formation screen opened with no formation.
  Now a setup whose variables aren't back yet (a retry either way, or a battle continued from its autosave) is the
  battle's run again, with its formation, its second group and its music as its last run had them. This covers
  every battle played after its scene, not just this one. Seen on the Deck in that battle (2026-11-28: "Change
  Formation and Retry works now"), and both retries seen there on the laptop the same day, each back in the
  battle with its Tonberries and the turn going (`tests/quick/menu-battle-retry.txt`). *small*
- [x] The final battle froze as Ultima first moved (a player on Nexus, 0.9.42, again after a restart). Ultima, in both
  her forms, vanishes and reappears with an ability's effect when she teleports, where everyone else's teleport is a
  sound. ReMixed made those four slots abilities of its own (its Dark Knight's Teleport 3, Summon Angel and Summon
  Demon) and moved her teleport to four other slots, with the old effects; the port took the effects but not the move,
  so her teleport played a Dark Knight's ability and the battle waited on it for good. Her teleport now uses ReMixed's
  slots (`Patches/InPlace.cs`). Only Ultima teleports this way, so no other battle was affected. Seen in the hidden PC
  game (`tests/quick/final-battle-altima.txt`, 2026-11-27): the battle straight after its opening, the first form's
  turn hung before the fix and ends after it, Ultima teleporting and casting. The second form's teleport (the same
  change) isn't seen in the game yet: the harness can't bring on the change of form. *small*
- [ ] The lock-up a tester still had in 1-A's last battle on 0.9.35 (2026-11-23) is fixed for the way that could be
  found, a battle continued from an older build's autosave (below). A battle begun anew did not hang on the PC in any
  way tried. Still to hear from him: whether he pressed Continue or began the battle again, what the screen showed,
  and his log from the Deck. *high*
- [x] 1-A's last battle, continued from an autosave made before 0.9.35, still went wrong on 0.9.35 (a tester,
  2026-11-23: "still locked up here"). Three faults, each seen in the hidden PC game (2026-11-25) and fixed:
  - A save from 0.9.33 or earlier carries no note of which battle it is. With a Nemesis stored, the last event run
    in the battle is the Nemesis's return, which has no conditions of its own, so the continued battle had no failure
    and no victory: it went on for good, with no enemy left. A battle continued without that note is now told from
    its map and its units, and gets its own conditions back. This covers every ReMixed battle that begins under its
    own number (48 of them; two later phases that run under another battle's opening are taken for that battle), and
    the build stops if two battles could be taken for each other. The System Menu's "Retry from Start of Battle"
    reloads the battle's first turn the same way, so on such a save it had the same fault.
  - A save from before 0.9.35 keeps the faded-out picture the scene before the battle left, so each scene inside the
    continued battle still played over black, only its speech box showing. The first event of a continued battle now
    fades the picture in.
  - Once a fallen child's body had turned to a crystal or a treasure chest, the remaster no longer counted the child
    as fallen. A battle that got its conditions back in that state, with no enemy left, went to its victory scene.
    A unit whose body is gone counts as fallen, as in ReMixed.

  Tried on the PC as a player meets the battle, and working on 0.9.35 as released: from its scene, with Agrias in
  the party and a Nemesis returning, a child killed mid-turn by a goblin; the failure with the party standing on
  Dorter (the world map plays the scene again by itself five seconds later, and that second battle fails and ends
  properly too); both of the System Menu's retries; a battle saved and continued on the same build. Not tried: the
  Steam Deck itself, and a child killed by Choco Meteor or while riding. `tests/quick/dorter-old-save.txt`, then
  `dorter-old-save-load.txt`. *high*
- [x] Side chapter 1-A's two volcano battles (reported on the Deck, 2026-11-25), two empty boxes:
  Agrias's closing line after the first battle ("We ought to seek out a more secluded venue.") came up as an empty
  box with her face. ReMixed works that line's number out twice, and a leftover step made the second pass add the
  translation's offset again, so the box asked for a line past the scene's last. ReMixed's own game hits the same slip
  only with its newer translation switched on; the port always shows that translation. Fixed in the build: the
  leftover step is dropped, and the dialogue check stops on any event that has one (this was the only one in
  ReMixed's events). Seen in the hidden PC game: her line with her name and face after the battle.
  The empty box as the dark-Agrias battle fades in: the doppelganger's first turn comes right after the fade-in, and
  her scene there ends with Elias's reply ("..."). With Elias not deployed (ReMixed doesn't require him) no unit
  answers to it, so the box had his name, no face, no tail and only the dots; ReMixed on the PS1 has the same gap. A
  line of a party member who isn't on the field (Bryn, Valmafra, Lorne or Elias, in any of 1-A's battles) now takes
  the face of the battle's off-field actor of that person, where it has one (your call, 2026-11-25). Seen in the
  hidden PC game: Elias's reply with his Black Mage face (`tests/quick/bervenia-elias-stand-in.txt`). The music in
  that battle is ReMixed's own track 99, still to port (the music item below); the remaster's track 99 plays in its
  place. The harness's formation helper now fills them (2026-11-27: it backs out of the next tile's unit list when
  "Commence battle?" doesn't come up). *medium*
- [x] The scene after the dark-Agrias battle on the volcano went wrong (a player on 0.9.40, 2026-11-27: "Valmafra and
  Agrias had Ramza's portraits, a random Ramza looking over in the corner, then it soft-locked"). Since 0.9.32 that
  closing scene shared its event number with the dispatch tavern's scene, so it ran on the tavern's setup and brought
  the tavern's stand-in Ramzas onto the volcano in Agrias's, Valmafra's and the Wizard's places. It has a number of its
  own now, and the build stops if two of ReMixed's events ever share one (no other pair did). Seen in the hidden PC
  game: the closing with Agrias, Valmafra and the Wizard, each with their own face, through its last line to the world
  map (`tests/quick/bervenia-dark-agrias-closing.txt`). *small*
- [x] At the end of that closing Agrias walked in place at the edge of the screen while Valmafra and Elias had their
  last words (seen on the Deck, 2026-11-28). ReMixed walks her off to the map's last tile on her row and leaves her
  walking there, out of the PS1's narrower view; the remaster's wider one shows her. Now she's erased once she gets
  there, before "It is not time." Seen in the hidden PC game: both last lines with her gone, and the scene on to the
  world map (`tests/quick/bervenia-dark-agrias-closing.txt`). Not checked beside the PS1 or on a Deck yet. *small*
- [x] Valmafra's unit card showed no primary skillset (seen on the Deck, 2026-11-25): her Arc Witch's Spell Strike
  had its name but no icon, and the remaster leaves a skillset with no icon off the card. All 21 skillsets ReMixed
  names that the remaster had left empty had the same gap (Blue Magic, Witchcraft, Combat Skill, Sorcery, Fellblade,
  its bosses' lists and others), on a unit's primary or secondary row alike. Each gets the icon the remaster gives the
  same kind of command now: its special jobs' one, or its boss monsters' where the job had one before (the Reaver,
  the Archaeodaemon, the Ultima Demon, the Lamia). Checked offline (`tools/test_name_tables.py` and the built table)
  and seen on the PC (`tests/quick/skillset-icons-card.txt`): Blue Magic, Spell Strike and the Reaver's Bio list on
  three units' cards, each with its icon. Valmafra's own card not seen yet (the fixed table is on the Deck).

From the testers' 0.9.17 playthrough (2026-11-18, evening: chapter 2 cleared with no crashes, then side chapter 1-A;
the Lionel scene's event art and Two Shots have sessions of their own):

- [x] The dragon hunters' scene at the Gollund colliery's first floor ended after four lines and put the party back
  on the map, with Beowulf a guest in the party (a tester on 0.9.39, 2026-11-25). ReMixed's scene asks whether
  Beowulf is in the party and took its "he's not here now" way out, which also takes him off the field. The
  upgrade's "is this character in the party" test, and its lookup of a party member, looked only at the first 20
  places, which is the PS1's whole party; the remaster keeps guests in the last four of its 54, so a guest was never
  seen, and neither was anyone past the 20th place of a big party. Fixed in the upgrade (its 1.0.2): both look
  through all 54 places, as does the search that makes a battle unit from a party member, and an event can read and
  change a place past the 20th like any other. 79 of ReMixed's events ask one of the two. 42 of them run in the
  port: 41 story events and the random battles' setup, which asks about seven characters. Each was open to it
  whenever the one asked about was a guest or sat past the 20th place: Beowulf and Reis all through their quest,
  Zalbag at Eagrose, Agrias and her knights, Luso, Ashley, the Argath campaign's people among them. The three that
  only ask about Ramza never were (he is always first). Seen in the hidden PC game: on 0.9.39 the scene left for
  the world map; on the fix Beowulf answers the hunters ("I've been searching for the Holy Dragon for too long"),
  they know the heretics, and the battle starts with him on the field
  (`tests/quick/gollund-hunters-guest-beowulf.txt`). Not changed: the same test can also ask about ReMixed's units
  away on its dispatch missions, a list of its own that the port doesn't keep. *medium*
- [x] A save's own Extra Options didn't hold for a battle continued from its autosave, nor after either Retry in
  the System Menu: the mod's settings were in effect until the world map came back (a tester on 0.9.39: Mustadio
  turned to a crystal and left the party with Player Deaths on "Revive after battle", and JP came at 125% for the
  save's 200%). The game sets such a battle up before it puts the save's variables back, so the mod's check at the
  setup found no options there, took its own settings and kept them. The save itself was never changed: the game
  puts its variables back over what the check wrote (read back as the save's own every time), so no save needs
  repairing. Now the check at the setup writes nothing and leaves the options as they are, and they are read again
  as the battle's first turn comes, when the save's are there. Seen in the hidden PC game all three ways
  (Continue, "Retry from Start of Battle", "Change Formation and Retry"): the mod's settings on 0.9.39, the save's
  own on the fix (`tests/quick/options-continued-save.txt`, then `options-continued-load.txt`). One case is left
  as it is: a new game begun right after playing another save, without closing the game, keeps that save's options
  until its first battle's first turn. *medium*
- [x] Rapha's "Guest Departure" card showed Balthier's face when she left as a crystal (the same tester, on
  0.9.39). For a guest it can't find the usual way, the game names the card's face by a number in its own code,
  her old one, which is ReMixed's Balthier in the port; that number is what the card shows once her body is gone
  from the field. The mod puts her own number there. Seen in the hidden PC game: Balthier's face on her card on
  0.9.39, her own on the fix (`tests/quick/riovanes-gate-end-real-crystal.txt`). The test takes her sprite away at
  the moment the game looks her up, because the harness's copy of that battle doesn't play turns: it has not been
  played through with a body counted down to a crystal. *small*
- [x] Zalbag's mount at Eagrose Castle's gate was a black shape (a tester on 0.9.39, 2026-11-26: "looks like a
  missing sprite"). The mount is ReMixed's White Chocobo: the ordinary chocobo drawn in a fourth set of colours
  that ReMixed added to the chocobo's art. The port didn't ship that set, and the remaster's own fourth set is
  empty, so every White Chocobo drew black, wherever one appears. ReMixed's art was checked sheet by sheet for the
  same thing: one other has it, Zalbag's own, with two more outfits' colours. Both sets ship now, on the
  remaster's redrawn art (the pictures themselves are unchanged), with a face for each from ReMixed's portrait.
  Seen in the hidden PC game: the black shape on 0.9.39, the white bird on the fix
  (`tests/quick/eagrose-gate-arrival.txt`). Not seen: Zalbag in his other colours, and a White Chocobo's face on
  a unit card. *small*
- [x] Eagrose Castle's gate stood still after Ramza used the switch, and he walked in through it (the same
  tester, same scene). Fixed 2026-11-26; the port was at fault. The remaster keeps the old map under its redrawn
  one, and a scene's switch moves the old gate. Which redrawn part moves with it comes from a list built into the
  game, and the list goes by the scene's number: "in scene 434, this part of the old map raises that part of the
  new one". ReMixed's scenes run under numbers of the port's own, which the list has never heard of, so the old
  gate rose out of sight and the redrawn one stayed down. (That is also why the remaster's own script made no
  difference when it was tried in this scene's place: it ran under the port's number too. So the remaster's gate
  does rise in its own game; the game's code says so, and the offline check runs that code.) The port now tells
  the list which of the remaster's scenes each of ReMixed's stands in for.
  The same cause, everywhere it applies: eleven of ReMixed's scenes move a part of a map that the remaster moves
  by its list. Zalbag's story at Eagrose has two (the gate, and the hall inside that follows it), Beowulf's story
  one (Lionel Castle's gate), the Argath campaign five (Dycedarg's reprimand, where the doors open, among them),
  the branch where Hirame was saved one, and 1-A's end at Orbonne two. All
  eleven are told their scene now, and every other scene of ReMixed's is told "none", so a number the port
  borrowed from the remaster can't move another map by mistake. Two of them (Lionel's gate, the reprimand) also
  need a second movement that the remaster's scripts start with an instruction of their own, which ReMixed's
  scenes couldn't carry; they start it now too. The build stops if a scene of ReMixed's ever uses a moving part
  on such a map without having been given its scene, and the offline check runs the game's own list for every
  scene and compares it with the one the build goes by (30 scenes, the same).
  Seen in the hidden PC game, all eleven, ten of them side by side with ReMixed on the PS1 and the same:
  - Eagrose's portcullis going up after the switch and Ramza walking in under it
    (`tests/quick/eagrose-gate-arrival.txt`), and in the hall inside, the two doors opening for the Hokuten
    knights, one after the other (`eagrose-hall-doors.txt`).
  - The Argath campaign: the door opening for Larg in the reprimand (`argath-reprimand-doors.txt`); the Beoulve
    manor's door in both scenes there (`beoulve-manor-door-reprimand.txt`, where it opens out of the picture while
    the camera is on the roofs and stands open when the camera comes down, as on the PS1, and
    `beoulve-manor-door-farewell.txt`, where it opens in plain view and Argath walks out); the door at the top of
    the snowbound fort's slope, which the kidnapper runs through (`sluice-gate-argath.txt`); and Fort Zeakden's
    tower door shutting behind him (`zeakden-gate-argath.txt`).
  - The branch where Hirame was saved: the same fort's door opening for the knights sent in to search and shutting
    behind them (`sluice-gate-hirame.txt`).
  - 1-A's end: Orbonne's door opening and shutting as Agrias and her knights go in, opening and shutting again
    months later as a knight comes out to stand guard, and opening once more for the wounded Whitney
    (`orbonne-door-agrias.txt`); and under the monastery, the vault's door opening as Delita comes in
    (`orbonne-vault-door.txt`).
  - Lionel's gate standing open as its scene fades in on "The gate's wide open." (`lionel-gate-movements.txt`; its
    movements happen under a black screen, and it is the one without a PS1 frame beside it: the PS1's formation
    wouldn't start that battle from the test state).
  One of the eleven was wrong and is put right: Fort Zeakden's tower door. The redrawn fort is drawn with that
  door open, because the remaster's own scene opens it in its first second; the only movement it has is the
  shutting. ReMixed's scene has three lines of its own first, with the tower at the right edge of a wide screen,
  so the door stood open where ReMixed's is still shut, and the battle after the scene, which loads the map
  afresh, was fought with the door open where ReMixed's is shut. Now the door starts shut in that scene and in
  its battle and is opened at ReMixed's moment (at once: the redrawn map has no opening to play, and it happens at
  the picture's edge), then shuts on its own cue as before. Seen in the hidden PC game beside the PS1: shut at the
  start, open when the kidnapper stands in it, shutting behind him, shut in the battle.
- [x] In Dycedarg's change at Eagrose the Stone's lines ("Holder of the Holy Stone... Promise me...") sped by
  unread (a tester on 0.9.39, 2026-11-26). ReMixed shows them as words with no box, which the remaster takes down as
  soon as they've run, whatever the scene waits for. They wait for a press now in a box of their own, as ReMixed's
  wait for one. Every such line in the port was checked: the same went for the Argath campaign's opening narration
  ("During the Fifty Year War..."), fixed too, and for 1-A's prologue, fixed on 0.9.5 but lost again in 0.9.40's
  copy of the scene that runs (put back). In a box of its own the line stayed up once read, first whole and then
  as an empty frame, over the scene's next lines, since ReMixed's line closed itself on the press: each such box now
  closes after its press where the scene doesn't close it itself. Seen in the hidden PC game (2026-11-28,
  `tests/quick/eagrose-stone-zalbag-joins.txt`): the Stone's first line still up 6 s after it came with nothing
  pressed, and each of the four alone on screen. *small*
- [x] The Stone in the same scene turned into a man as the camera turned (the same tester: "the stone EVTCHR sprite
  might need to get swapped out"). A picture an event puts on the field has a second one for its other side, which
  the game shows as the camera turns; ReMixed's scenes keep the camera still while one is out, and the Stone's other
  side is someone else (ReMixed's author: the camera angle change is what does it; he drew Dycedarg's two sides
  alike for it, not the Stone's). The port's Stone shows the Stone from both sides. Seen in the hidden PC game:
  the Stone by the fallen Dycedarg in every frame of the scene; the camera didn't turn to the Stone's other side
  there, so that side is checked in the shipped picture only. *small*
- [x] Zalbag's join screen at Eagrose answered "Recruit" with the lines for "no" ("you would be of more help if you
  went your own way") (the same tester, on 0.9.39). The scene asks whether Zalbag is in the party, and the
  upgrade's test looked at the first 20 places only, where a chapter-4 party has him past them: fixed in 0.9.40 (the
  upgrade's 1.0.2, the dragon hunters' item above). Seen in the hidden PC game on 0.9.43
  (`tests/quick/eagrose-stone-zalbag-joins.txt`, the first 21 places filled): Zalbag joins into place 21, the White
  Chocobo after him, then his "Then House Beoulve is no more", and the world map after. *small*
- [ ] ReMixed's narration on a timer runs by unread, as the Stone's lines did: the Argath campaign's ending ("For the
  crime of murdering a son of House Beoulve...") and its credits roll (ReMixed's and The Lion War's credits, in the
  Depths of Murond). Each needs to stay up as long as ReMixed's does, as the Rendezvous notice does now, rather than
  wait for a press. Found reading the scenes (2026-11-26), not seen in the game. *small*
- [x] ReMixed's choice before the duel with Wiegraf inside Riovanes Castle ("Reject duel" or "Accept duel", so the
  fight needn't be fought alone), which the port didn't have (a tester, 2026-11-26). Ported (2026-11-28,
  `tools/build_mod.py` WIEGRAF_DUEL): the remaster's opening of that battle (event 285) asks after Wiegraf's "Draw your
  sword, Ramza." in ReMixed's words ("1. Not this time. (Reject duel.) / 2. ... (Accept duel.)"). Its event carries
  the PSP script's lines too ("Nay, Wiegraf"), but its code shows the PSX script's whatever the script setting: on
  the PS1 it asked "Not this time" with flag 0xB2 set. Found on the way:
  - No conversion to an upgrade event was needed: the remaster's interpreter asks and branches as vanilla's did (a
    `<cursor>` line puts the answer in var 0x18; vanilla's EQ and JumpForwardIfZero branch), and the remaster's own
    instructions in 285 and 287 (0xC6, 0xE9, 0xED and more) don't fit the upgrade's lengths (docs/REMASTER.md, "A
    question and a branch in the remaster's own scene").
  - Accepted, the remaster's scene goes on, its lines and voices ("Not in the mood? ..."), to the duel.
  - Refused, Ramza's refusal (two pages) and Wiegraf's "Very well. If you're so eager to die, I'll oblige you.", no
    voices; then the remaster's change (event 287) from Belias's arrival on, Belias's lines with their voices, the
    redrawn map's blue light, the party at the door, the demons and "Defeat Belias!". The battle's conditions
    (battle 89) read vars 0x7D (the talk at 75%) and 0x7E (the change at 25%); the refusal sets both, as ReMixed's
    does, and the stage 287 sets (1250).
  - An event reads one text file, so the lines it borrows from 287 went into 285's (scenario 1250's rows into 1240):
    they showed as empty boxes first. Every build now checks the remaster's own scripts' lines against their text
    (`check_remaster_text`: 343 scripts, 3230 lines, all there).
  - A later page of one of the new lines closes the box and opens it on the page, as ReMixed's long lines do: a
    ChangeDialog to it closed the box with no second page.
  Seen in the hidden PC game both ways (`tests/quick/wiegraf-duel-refused.txt`, `wiegraf-duel-accepted.txt`): the
  question, the refusal's pages and the answer with Ramza's and Wiegraf's faces, the change, and the first turn with
  Belias on the field and vars 0x7D and 0x7E 1; accepted, the remaster's lines, the duel's first turn with Wiegraf
  and no Belias, both vars 0. Beside ReMixed on the PS1 (`work/psx/run/shots`, wgb-, wgc-, wpf-, wpg-): the same
  question and lines, Belias coming in at once, the party standing by the door, the demons and "Defeat Velius!";
  accepted, "What's wrong? If you don't, I will." and on to "Defeat Wiegraf!". Not seen on a Deck yet.
- [ ] Left from the same tester's 1-A (2026-11-21 and 2026-11-22), each with what was found (2026-11-25):
  - The dream's knight, reported with no sprite and no portrait on the Deck: on the PC he draws, under the name
    "Knight" with a knight's own face, not Orlandeau's (the dream is played on the way in
    `tests/quick/side-chapter-roads.txt`). Not seen on a Deck.
    Later (2026-11-29), a tester saw the wrong face on his lines: a brown-haired man in armour instead of Gareth's
    fair-haired one. The build had been sending his face to another man's portrait. All of his lines now show
    Gareth's face, seen in the PC game beside ReMixed on the PS1 (`tests/quick/dream-gareth-portrait.txt`). His sprite
    is right but drawn darker than on the PS1; that goes with the missing ghostly tint (the Mount Bervenia copies'
    look), still open.
    That fix also gave Gareth's face to the line before his first, taking it for "Caught you!": the Voice's "A
    comfortable middle ground between waking and slumber." (ReMixed's message 2), which no longer showed on 0.9.53 (a
    tester, bug 37). On the PS1 it's style 9, the voice with no box and no face, in a small plain box at the top.
    It's a notice now, as the Stone's voice at Eagrose is (`NOTICE_MESSAGES`), and Gareth's own lines are as they were
    (ReMixed loads his face set before each).
  - The copies on Mount Bervenia drawn without ReMixed's slight discoloration (a tester, 2026-11-22), and Gareth
    darker in the dream: parked 2026-11-29. Found so far: ReMixed's tint command reaches the remaster's own tint code,
    and Gareth's colours had a fade under way, but the colours the game had written for drawing him were still his
    plain ones. Still to learn: whether that fade ever reaches the screen, and whether ReMixed's sprites are drawn from
    those colours at all. Next: read his colours over a few seconds, and the same on the PS1
    (`tests/quick/remixed-unit-tint-dream.txt`, `tests/quick/remixed-unit-tint-volcano.txt`). *medium*
  - Delita taking Ovelia away under Orbonne, not checked again since 0.9.70 (a tester, 2026-11-29: "Delita's
    positioning might be off... when he grabs Ovelia"; `tests/quick/orbonne-grab-positions.txt`). The rest of that
    scene is done: the duel's swords stay in the hands through every slide, pose for pose with the PS1, since 0.9.70;
    Simon, who "floats" where he slumps after the stab, now lies 5 units nearer the table, so its edge covers his
    legs as on the PS1 (`tests/quick/orbonne-vault-sprites.txt`); the red in Whitney's hair before the thrust is
    left as it is (the user, 2026-12-10). *small*
  - Agrias "walking in place while Valmafra and Elias talk on": the scene is the chapel at Riovanes, after the
    Yuguewood. She stands at the foot of the aisle seen from behind, in poses of ReMixed's own with her feet apart
    as in mid-stride, and holds each while the others speak. Seen on the PC both ways through the scene (her first
    answer, and her second, where Elias speaks, three frames in a row at seven of its lines): she never moves
    between frames. Beside ReMixed on the PS1 the staging is the same, so this is ReMixed's own, plainer to see at
    the remaster's size; nothing to fix unless the tester saw her legs actually moving on the Deck.
  - The "vessel" Valmafra seemed to draw water from, possibly missing: it is a figure in a white hooded cloak (the
    game's priest) beside the altar's candles in that chapel. On the PS1 it is bright white. On the PC it is
    there, but so dark a blue-grey that it is nearly lost against the wall. Its art and its colours are the right
    ones (the remaster's own priest, first colour set), and no instruction of the scene colours it; what darkens
    it isn't found. Still to try: the same figure on another tile or another map, to tell the map's lighting from
    the way the unit is drawn.
  - The 1-A Agrias, Alicia and Lavian kept beside chapter 2's new ones: settled for ReMixed's way and fixed
    (2026-11-27, the item on the doubled three below).

  *medium*
- [x] Two of Agrias, Alicia and Lavian in chapter 2 after side chapter 1-A, each with her gear (a player on 0.9.42,
  2026-11-27: "Doing the side story you get double Agrias/Alicia/Lavian"). In ReMixed the 1-A three carry on: 1-A's
  end puts its Agrias in the PS1's third guest slot (18; the PS1 keeps guests in 16-19), and chapter 2's opening
  skips the join of anyone the roster has by name. The port runs the remaster's own opening there (event 117), which
  has no such check: its Alicia, Lavian and Rad are generic Knights, which the remaster's skip by sprite set misses,
  and its guest Agrias is written in with no check at all, while 1-A's Agrias sat in the remaster's party slot 18
  (its guests are in 50-53). Now 1-A's Agrias goes to the remaster's third guest slot, 52, so she is chapter 2's guest
  with her levels and gear, as in ReMixed, and the remaster's later battles load her from there. And no unit made
  afresh from battle data joins as a story character (a name of its own) whom the roster already has, for every join
  of the remaster's and ReMixed's (`RosterGuard`; the remaster's guest Agrias and Rafa count as their party selves).
  None of the remaster's or ReMixed's own joins is kept out by that: read in their battle data, each such character
  joins once, or is sent away first. A save already in chapter 2 with both Agrias, up to Lionel (story progress
  0xF-0x15), is put right as it loads: 1-A's Agrias takes the guest's slot and the other goes. The extra Alicia and
  Lavian stay, as they're ordinary party members by then: a player can dismiss the ones they don't want. A save
  past Lionel: the item after the next. Seen in the hidden PC game (2026-11-28,
  `tests/quick/side-chapter-end-roster.txt`: the test save given 1-A's Agrias, Alicia and Lavian, then 0x11A at x5
  into the chapter-2 opening): 1-A's Agrias in guest slot 52, the opening's Alicia, Lavian and guest Agrias kept out
  of its join, Rad alone on the join screen, then the world map with chapter 2's objective; one of each of the three in
  the roster. The save repair is self-tested offline, not seen on a loaded save. *medium*
- [x] Beowulf didn't join at the Gollund colliery's end and was gone from the guests, with only Reis's join screen (a
  player on 0.9.44, 2026-11-28). The item above's rule was meant for units made afresh from battle data, and told them
  apart by the data's "loaded from the roster" flag (0x08), but the guest load (0x2766C8) leaves that flag out of the
  battle unit: its flags byte is the roster record's with only the data's join and save bits. So the guest Beowulf
  (entry 0x1D3, data 0x98) matched his own guest record, lost his join and save bits, and the write-back then emptied
  his guest slot, as the remaster does for any guest that isn't saved. The same was waiting for Mustadio's join at
  entry 0x19C, the only other guest of the remaster's data that joins from the formation. A unit loaded from the
  roster is now told by its roster slot (+2; 0xFF for one made from battle data, 0x27612C), and the self-test has a
  loaded guest Beowulf who joins. A save that has already lost him doesn't get him back. Seen in the hidden PC game
  (2026-11-28, `tests/quick/gollund-end-beowulf-joins.txt`): Beowulf's join screen, then the dragon Reis's, and each
  into the party (roster slots 3 and 4), no unit kept out. *small*
- [x] No chance to save between the Gollund colliery's first and second battles: the first battle (ReMixed's dragon
  hunters) went straight into the second (a tester, 2026-11-28). In ReMixed, as in the remaster's own colliery battles,
  a battle that leaves the next one queued goes back to the world map, which asks to save and then starts it. The port
  had joined such battles directly. Now each goes back to the world map with the next one queued, wherever ReMixed's
  battles do it: Gollund's first battle, Beowulf's Lionel arc (the gate battle to Bremondt's, and the ambush scene to
  the gate), Mount Bervenia's first battle to its summoning scene, and the Argath campaign's run of four battles
  to Fort Zeakden. The hunters' scene has no voices because all of its lines are ReMixed's own: the remaster's
  first colliery battle has no dialogue to keep. Seen on the laptop (2026-11-29,
  `tests/quick/gollund-first-battle-world-map.txt` and `lionel-gate-world-map.txt`): each battle ends with the next
  one queued, the world map puts up the remaster's between-battles Units screen ("Return to World Map"), and leaving
  it starts the next battle ("Colliery Slope", "Lionel Castle Oratory"). Mount Bervenia and the Argath campaign's
  battles are built the same way but weren't run. *small*
- [x] The road from the Zeklaus Desert to Dorter was drawn grey in side chapter 1-A, though the party walks it (a
  tester, 2026-11-22), and the objective's diamond stood on Dorter all through the chapter, whatever its objective line
  said. The remaster keeps its own count of the story, which only its own scenes move on. From it the world map takes
  the place the story is headed for (the diamond), the next stop on the way, and the roads it draws grey because the
  story hasn't opened them yet. 1-A is offered where chapter 1 ends, and none of ReMixed's scenes moves that count, so
  for the whole chapter the map showed chapter 2's first step: Dorter as the goal, and the roads beyond it (to Sweegy
  Woods and to the Zeklaus Desert) grey. Now, while one of ReMixed's own stories runs (1-A, the Argath campaign), no
  road is greyed, and in 1-A the diamond stands on the place its objective line names (the Argath campaign has no
  list of destinations yet, so its map shows no diamond rather than a wrong one). The same count was also left behind
  in the main story wherever a ReMixed scene stands in for the remaster's: after Araguay Woods the road on to
  Zeirchele Falls stayed grey, with the next-stop mark still on the woods, until the falls. There the count now
  follows the story. The build lists every scene of the remaster's that moved the count and is now ReMixed's (eight)
  and stops on a new one. Seen in the hidden PC game (2026-11-25): on Mount Bervenia 1-A's roads are drawn as a player
  meets them, the Zeklaus road grey with the fix switched off; with it on, after the dream there, both roads are in
  colour and the diamond is on the Zeklaus Desert under "Travel to the Zeklaus Desert."
  (`tests/quick/side-chapter-roads.txt`); and Araguay's battle, begun at the count Dorter leaves, ends on the world
  map with the count where the remaster's own scenes would leave it (`tests/quick/araguay-battle.txt`; the test
  save has none of chapter 2's roads to show, so that one is seen in the count, not on the map). *medium*
- [x] ReMixed's event art looked blocky beside the remaster's sprites (a tester, 2026-11-21). The poses ReMixed
  drew itself (a character kneeling, carrying someone, turned away) ship at twice their size for the enhanced
  sprites, and only one of the eleven pictures had been smoothed the way ReMixed's unit sprites are (0.9.27's); the
  rest were plain doubled pixels. All the pictures of people are smoothed now (nine more, used in Luso's scenes,
  all through side chapter 1-A, in the Argath campaign and in Beowulf's arc). The Treasure Wheel's chests and Reveal
  Treasures' arrows stay as they were seen beside the PS1. Seen in the hidden PC game (2026-11-25): the dream's
  knight carrying the child, before and after, in `tests/quick/side-chapter-roads.txt`'s frame of him. *small*
- [x] After Eagrose in chapter 4 the world map's objective line stayed "Meet with Dycedarg at Eagrose Castle." and its
  marker on Eagrose, where nothing more plays, until Mullonde's first scene (a tester on 0.9.39, 2026-11-26: "Nothing
  triggers if you leave and go back to Eagrose"; found 2026-11-25 reading the scenes). The remaster's own Eagrose
  scenes move its count of the story on as they play, the last with the story's progress; ReMixed's play in their
  place and set the progress alone. Now the count follows the progress as the world map comes back, to "Rescue Alma
  from Mullonde Cathedral.", as it does after Araguay (the note here before, that the progress doesn't change between
  the two, was a misreading). No road was greyed by it. Seen in the hidden PC game: back on the world map after
  Zalbag's scene the remaster's count is 1770 (`tests/quick/eagrose-stone-zalbag-joins.txt`). *small*
- [x] 1-A's last battle hung on a black screen when a child fell (a tester on the Deck, 2026-11-22: a red chocobo's
  Choco Meteor, then nothing answered, fast-forward included). ReMixed's event for the fall names the fallen child as
  the speaker of its cry one instruction too early, so it overwrote the next instruction instead. The PS1's script
  happens to fall back into step; the port's ran to its end without loading the failure, the fall started it again,
  and so on for good (seen in the hidden PC game: the event loaded afresh every 16 seconds). The child now speaks its
  line and the failure goes back to the world map (ReMixed's own game-over menu isn't ported; this is its third
  choice). Every such write in ReMixed's events was checked: this was the only one out of place, and the build now
  stops on another. Seen in the hidden PC game (`tests/quick/dorter-child-falls.txt`): the first child downed, "Child:
  M-mother...", and the world map 14 seconds later. *high*
- [x] The scenes inside 1-A's last battle played over a black screen (a tester, 2026-11-22; left open in 0.9.34). The
  scene before the battle fades the picture out, and ReMixed's Preparation Menu fades it back in; the port's battles
  that have a scenario of their own do that themselves as they start, but only Yardrow's and Mount Bervenia's had been
  given it. The battle's turns still drew, so it only showed when a scene started inside the battle. All four such
  battles fade in now (Luso's at Mandalia has its own), and the build checks each. Seen in the hidden PC game
  (`tests/quick/dorter-child-falls.txt`): the boy's cry over the map, the camera on him. *medium*
- [x] A ReMixed battle continued from its mid-battle save lost its conditions (a tester, 2026-11-22: in 1-A's last
  battle a child fell and nothing happened, then the other, then the battle went on with no enemy left while the
  children's bodies turned to treasure). The remaster doesn't save a battle's conditions: it sets a continued battle
  up again from the last event that ran in it, which in ReMixed's battles is an in-battle event (the Nemesis's
  return, a phase's scene) whose own conditions are others or none. Each ReMixed battle now keeps its scenario and the
  conditions it has loaded in the save (a variable neither game uses), and a continued battle gets both back before
  its first check. This covers every ReMixed battle (its 108 condition sets, story battles, missions and rounds), not
  only this one. Seen in the hidden PC game (`tests/quick/dorter-resume-save.txt`, then `dorter-resume-load.txt`):
  before the fix the continued battle took event 0x2FE's conditions; now it is scenario 0x34B with its own, a child's
  fall fails it, and the world map follows. A save made mid-battle on an earlier build still continued without them
  (fixed 2026-11-25, above). *high*
- [x] The two children of 1-A's last battle stood unseen except while walking or in water, with no faces (a tester,
  2026-11-22). ReMixed made its own sheets for the boy and the girl, with a battle unit's frames; the port had kept
  the remaster's art for them, which is a scene's (walking and a few poses). They now take ReMixed's sheets, smoothed
  like its other art, with faces from those sheets, wherever a boy or a girl of those two looks appears. Seen in the
  hidden PC game (`tests/quick/dorter-child-falls.txt`): both children on the field, their faces on the timeline, and
  the boy's face in his speech box. *medium*
- [x] The man's and the woman's lines in 1-A's last scene with an empty face (the user on the Deck, 0.9.55: "Tch.
  'Tis clear now what you are. Only dregs plead for dregs."). The scene turns its boy and girl into a man and a woman
  as it starts, and the remaster has no face for any of its six grown townsfolk (young, middle-aged and old, men and
  women), so their boxes kept the room for a face with nothing in it. Each now has a face made from ReMixed's portrait
  for it, as on the PS1, wherever one speaks; their sprites stay the remaster's. Seen in the game
  (`tests/quick/onea-townsfolk-faces.txt`): the man's and the woman's first lines with their faces. *small*
- [x] ReMixed's Tonberries drew as green dragons, with a Tonberry's abilities (a tester in 1-A, 2026-11-22). The
  remaster draws a monster by the look its job names, and the port had written ReMixed's look in the wrong place of the
  job, so the Tonberry kept the look of the job it replaced. The same mistake left two more of ReMixed's monster jobs
  with no look at all: its Holy Dragon (a dragon in other colours) and the big chocobo's job. All nine monster jobs
  whose look ReMixed changed now name it where the remaster reads it. Seen in the hidden PC game
  (`tests/quick/tonberry-looks.txt`): the three in 1-A's desert battle are Tonberries, with their faces on the
  timeline. The other two jobs are checked in the built table, not seen in the game. *medium*
- [x] No music in ReMixed's battles that follow their own scene (a tester, 2026-11-22: Mount Bervenia's battle had
  none, and 1-A's last lost its music partway). ReMixed's scene fades its own track out and its Preparation Menu
  starts the battle's two (one before the battle, one in it); the port has no such menu and gave those battles no
  tracks. Every such battle now has ReMixed's two: 1-A's nine battles after a scene, the Argath campaign's seven, Luso's
  at Araguay, and the four with a scenario of their own (Yardrow's armory, 1-A's last, Mount Bervenia's second, Luso's
  at Mandalia). Yardrow's second track had been set by hand to the wrong one (0x29 for 8). A continued battle starts
  its track again too, as its setup reads the same place. Seen in the hidden PC game
  (`tests/quick/bervenia-battle-music.txt`): after its scene Mount Bervenia's battle sets up with tracks 8 and 0x5C.
  The hidden game is muted, so nobody has heard it yet: to hear on the Deck. *medium*
- [x] After 1-A's opening was chained directly into Bryn and Lorne's recruitment, it returned to Zeltennia at story
  progress 2 while the world-map rows that reveal Finnath Creek and its route still required progress 0. The objective
  named Finnath, but the party had nowhere it could travel. The opening route is now eligible through progress 2,
  retaining its 1-A and one-time guards, so new runs and already-stuck saves both reveal it through the remaster's
  native world events. Verified by cold-loading the Deck's exact stuck autosave: all eleven opening world actions
  completed, traveling to Finnath selected scenario 0x1FE, and event 510 began. The generated world-event rows have a
  regression audit for the progress-2 recovery path. *high*
- [x] The 1-A offer's Agrias and Orlandeau scene ended on a black screen instead of continuing to Bryn and Lorne
  (reported from the Steam Deck on 2026-11-21). Its PSP script used a PS1 hand-off mode the remaster does not support,
  and its narration window could remain logically open after the picture faded. Both opening copies now use the
  remaster's direct-scenario mode, and every generated ReMixed event closes all three message windows before its
  terminal END. The dialogue audit checks that cleanup across all 126 generated scripts. Seen in the hidden PC game:
  event 0x2F0 finished and loaded 0x194, with the 1-A flag and party changes preserved. *high*
- [x] ReMixed's lines with no speaker's name: in 1-A's scenes most boxes showed an empty name tab. The port shows
  ReMixed's PSP script, which leaves most speakers' names out of its lines where its PSX script has them. Each such
  line now takes the name its PSX copy has (558 lines in 50 events; the 11 left are narration and the Lucavi, nameless
  in both), and a list of answers its speaker, as the remaster's own have. Seen in the hidden PC game (2026-11-18,
  `tests/quick/bryn-answers.txt`): Bryn's lines under "Dancer" with her face, Agrias's answers under her name. *small*
- [x] Answer lists that took no answer: in Bryn and Lorne's scene Agrias's second answers to Bryn ("1. I said, make
  way.") came and went unseen, so the event read the last answer and turned them away, and her answers to the money
  ("1. Aye, that shall suffice. 2. Nay, keep your coin.") showed with no cursor; only Cancel answered (testers,
  2026-11-18). ReMixed shows such a list by swapping it into the box already open, which on the PS1 takes an answer;
  the remaster makes a box a menu only as it opens. A swap to a list of answers, or from one, now opens the box again
  (eight swaps across ReMixed's events). Seen in the hidden PC game: both lists wait, with Agrias's name, face and a
  cursor; Down and Enter took "2. Very well. What troubles you?" and Bryn and Lorne came along. *small*
- [x] Riders: the river camp's Mindflayers began its battle off their chocobos, though its scene had seated them.
  ReMixed seats a battle's riders (battle ids 0xC0, 0xC2, ... on the next id) as it begins, by its random battles'
  setup (0x191), once the formation has set the units up afresh; the port never ran that there. A battle's run now
  seats the pairs its battle has, as 0x191 does: the river camp's five and 0x0FB's three goblins on chocobos
  (`tools/check_story_regressions.py` checks both). Seen in the hidden PC game (`tests/quick/river-camp-start.txt`):
  all five linked to their chocobos as the battle begins and riding them through its turns. 0x0FB's not seen in the
  game (its battle started on its own won't take a placement in the harness). *small*
- [x] The river camp's freed chocobos ignored Agrias's answer about whose side they would take (a tester, 2026-11-22).
  Her first, second and third answers are meant to give all five chocobos team 0x00, 0x10 or 0x20 before the battle;
  once a Mindflayer falls, the normal riding unlink leaves that team in place. ReMixed's source event accidentally
  replaced each UnitAddress result with the answer's message number before writing the teams, and the port also kept
  its base-team write in the event-memory safety store (that safeguard stops random-battle event 0x191 from clearing
  every enemy team). The stray assignment is now dropped, and deliberate base-team writes from every ReMixed event
  except 0x191 are mirrored into the live battle unit. Offline checks cover the choice loop, the 0x191 exception, and
  allegiance surviving a mounted rider's death or an already-completed dismount. *small*
- [x] 1-A's Agrias with no face in its battles (the thief battle's "This chase is ended.", the river camp's closing
  line, testers 2026-11-18): ReMixed's events name her by its sprite set for her, 0x22, in some 320 instructions (her
  lines' boxes, poses, walks), which in its battles finds no one, as she's the remaster's Agrias (0x1E) from the
  formation. Its conditions already took 0x22 as her; the event unit lookup now does too. Seen in the hidden PC game
  (`tests/quick/river-camp-lines.txt`): her answers to how the chocobos take the Mindflayers' fall, and her closing
  line, with her face and a tail to her. The thief battle's lines are the same lookup; not seen (as 0x0FB's). *small*
- [x] Bryn's and Lorne's abilities as they join (fixed 2026-11-18): a tester found Lorne's Bard with no songs, and
  neither could go back to their own job once they changed. In ReMixed (its scene played on the PS1 and their records
  read once they joined) Bryn knows Slow Dance and an Archer's Concentrate, with 11 JP in the Dancer; Lorne knows
  Battle Song and an Archer's Equip Crossbow, with 61 JP in the Bard; both have the Squire, the Chemist and their own
  job open, and keep that job open for good by name, however their job levels go. The port gave Lorne's song and JP
  to a man's Dancer slot (ReMixed keeps its man's Bard there), and the remaster opened only the Squire and the
  Chemist. Lorne's song and JP now go to the Bard, and Bryn and Lorne keep the Dancer and the Bard open, in the party
  menu and in battle. Bryn was already right. Checked offline; not seen in the game yet. *small*
- [x] The same mix-up elsewhere (found checking every ReMixed scene that joins a unit, gives a locked look or writes
  a job or what a unit has learned, 2026-11-18): two more scenes put a man's Bard abilities in the Dancer. Ashley's
  scene with the Lich gives him five songs (as ReMixed does, though five is the count of his Dark Knight skills),
  and the Argath campaign's scene before its last battles marks a man's Face Up learned; both now go to the Bard. The
  other joins and looks (Luso, 1-A's later recruits and its locked Black Mage look, the Argath campaign's units, Reis's
  two forms, Mirror Match's copies) write nothing a gendered slot holds. Checked offline; not seen in the game. *small*
- [x] ReMixed's Dark Knights and men's Bards made from battle data levelled the wrong job (fixed 2026-11-18): its
  battle data names the job a unit's level goes to, and ReMixed's Dark Knight and a man's Bard share slots with the
  Bard and the Dancer. 51 units in 11 of the port's battles had theirs moved (the Dark Knights of two of ReMixed's
  battles, the men's Bards of another, and story characters ReMixed builds with those levels), so their other jobs'
  levels and what they've learned came out otherwise. They now level the Dark Knight (with its Knight 8 and Black
  Mage 8) and a man's Bard as in ReMixed. Checked offline; not seen in the game. *small*
- [x] Bryn and Lorne stayed after 1-A's river camp, and Elias was stuck "On Errand" (a tester on 0.9.17; fixed
  2026-11-18): in ReMixed the two leave there and Valmafra and Elias join as guests (played on the PS1: their slots
  emptied, then the two guests in the formation, Elias a Lv 4 Wizard). ReMixed dismisses a unit by its name, and the
  remaster looked only at its look, which Bryn's, Lorne's and Elias's locked looks never match; it now looks at the
  name when no look matches. The same goes for those 1-A's end sends away (Lavian, Alicia, Whitney) and the Argath
  campaign's. Elias's join also set a roster byte ReMixed never reads back, which the remaster shows as an errand; it's
  left out. A save that's already past the river camp is put right as it loads (Bryn and Lorne leave, their gear back
  in the inventory; Elias back from his "errand"). Checked offline; not seen in the game yet. *small*
- [x] ReMixed's Dark Knight enemies knew none of their own skills: ReMixed teaches a unit made from battle data the
  abilities of each job by its level, its Dark Knight among them, and the remaster's step stopped before the Dark
  Knight (and never opened the job for these units). On top of that the two Brave Story rounds that field Dark Knights
  gave them the wrong command: five men the remaster's own story skillset, eight women the Bard's songs, which a woman
  never learns. Seen in the hidden PC game (2026-11-19) before the fix: no Dark Knight skills on any of the 13. Now,
  as in ReMixed, the Dark Knight opens when a unit's Knight and Black Mage reach 8, gets its JP from its level and
  learns from it like any other job, and those units fight with Darkness: the five men know all of it (ReMixed gives
  them its whole set), the eight women what their level buys (Night Sword and Summon Demon always, the rest by
  chance). Seen in the hidden PC game (2026-11-19, `tests/quick/remixed-dark-knight-men.txt` and `-women.txt`). Not
  seen: a Dark Knight using them, as both rounds crashed as their battle started drawing (fixed below). *medium*
- [x] Brave Story's two Dark Knight rounds went black and closed the game about 12 seconds into their battle (found
  2026-11-19, on every build): the remaster draws its Dark Knights with sprite numbers it has no art and no shape for,
  so its battle drawing read a shape that isn't there. GenericJobs, the mod that adds the Dark Knight's job-menu page,
  ships its own art for them, which a game without it doesn't have. They now draw with ReMixed's own Dark Knight
  sprites and faces, the men in ReMixed's horned armour, the women in its skull helm, with GenericJobs or without it
  (the port's art takes over from GenericJobs' for these two, as ReMixed's look). How a round starts doesn't matter:
  its units and their drawing are the same either way. Seen in the hidden PC game (2026-11-19, without GenericJobs):
  both rounds play on for minutes, a man's and a woman's turn with their faces on the unit card, a move and an action
  (`tests/quick/remixed-dark-knight-men.txt`, 5 minutes, and `-women.txt`), and a player's Dark Knight, a man and a
  woman made so by a job change, in a random battle, the formation screen and their turns
  (`tests/quick/party-dark-knight-man.txt` and `-woman.txt`). Not seen: on the Deck with GenericJobs, and reached
  from the round before (below). *small*
- [x] A performer's song through another action (ported 2026-11-19): in ReMixed a performer that takes an instant
  action (an item, an attack) goes on performing, the song kept and given back after the action (seen on the PS1: a
  Potion, then Battle Song landing again). A Math Skill ends the performance, and a spell that charges replaces it, as
  in vanilla. That's why ReMixed took out its "Performing" notice at the start of a performer's turn. The port now
  does the same: the song and how long it has left wait through the action and come back as the turn ends, and the
  remaster's notice ("The unit is performing. Using another ability will cancel the performance.") is gone. Equip
  Change still ends a performance (in ReMixed it leaves a song that never lands). Seen in the hidden PC game
  (`tests/quick/performance-through-item.txt`, 2026-11-19): Ramza sang Battle Song, used a Potion with two ticks of
  it left, had it back in the turn order right after, it landed again, and his next turn's menu came with no notice.
  *medium*
- [x] Rafa's and Agrias's speech boxes showed the faces of ReMixed's characters on their second sprite sets: Balthier's
  for Rafa in the frog scene (event 270, a tester on 0.9.22; seen again in the hidden PC game on 0.9.24). Her lines
  there name a portrait from the set of event portraits the scene loads, and the remaster gives that portrait as the
  number it keeps her face under, which the mod gives ReMixed's character his. That portrait now names her own sprite
  set, which leads to her face, with that face's colours (on its own it gave a box with no face). It was the only one
  of the remaster's 64 event portraits so affected; none of them is Agrias's. Seen in the hidden PC game (2026-11-20):
  Rafa's own face in her boxes in the frog scene, and Agrias's own in hers with Lionel in sight (her box's other way,
  through her unit, mended 2026-11-19). *small*
- [x] An answer list with a sentence before it ran past its box: the river camp's "Nay. Beasts gather often..." and
  its three answers drew their last two rows under the box, and the cursor stood two rows up (seen in the hidden PC
  game). The remaster wraps a long row itself, but the tall boxes count a text's rows by its line breaks, so the box
  stayed three rows high. A list's lead is now broken into rows of its own (only the river camp's two versions had a
  long one). Seen in the hidden PC game (2026-11-19): seven rows in the box, the cursor on "1." and, after two
  Downs, on "3.". *small*
- [x] Only four places in 1-A's battles with Bryn and Lorne along (the river camp, 0x0F1): ReMixed deploys a second
  squad of two beside the four, which the port left out because its formation screen wouldn't commence with two
  groups. The remaster takes five of the player's units at most (its formation's list of units placed and its Start
  check: with 4 + 2 Start did nothing), and ReMixed's events set six in all of 1-A's battles and in the Argath
  campaign's three Hokuten battles (2 + 4, which couldn't commence at all). Now it takes six, the sixth in a free battle
  slot from 15 down as ReMixed puts its party past five, with the battle id after the party's; the second squads are
  on, 0x0F4's and 0x0F8's too (the build had left theirs out), and a second group can be left empty, as in ReMixed
  (the remaster's own Start check refused that). `tools/check_story_regressions.py` checks every battle's places
  (34 with two groups, 13 of them six). Seen in the hidden PC game (`tests/quick/river-camp-squads.txt`, 2026-11-19):
  the river camp with Bryn and Lorne along, Group 1 of 4 and Group 2 of 2 placed, Commence, the battle with six of
  the party (the sixth in slot 15), Bryn's and Agrias's lines, the victory and the world map, and the sixth's record
  written back. Not seen in the game: the other 1-A battles with two squads and the Argath campaign's 2 + 4. *medium*
- [x] Agrias, once she joins for good, showed Ashley's face in the party menu's unit screen (her sprite there was
  hers; a tester, 0.9.17). The world menus find a roster unit's face through the PS1's portrait numbers, and both of
  Agrias's sprite sets share one portrait, which led to the face the mod gives Ashley; Rafa's was shared the same way
  with ReMixed's character on Rafa's second sprite set. Ashley and the others ReMixed put on story characters' second
  sprite sets now have portraits of their own, and the shared ones lead back to the story characters, so Agrias and
  Rafa show their own faces there (and on the formation and join screens and in the party menu's dialogs) while
  Ashley keeps hers. Checked offline through the game's own code; not seen in the game yet. *medium*
- [x] Lorne showed chapter-one Ramza's portrait in the roster and outfitter (Steam Deck report). His locked sprite
  set draws graphic 0x38, which aliases the Bard's art. The stock PS1 portrait table has no entry for that graphic
  and gives him portrait 0. The enhanced roster menus now resolve locked looks and configured character and monster
  graphics before the existing face aliases apply. They keep the game's palette and shared portrait mappings.
  The offline check covers Lorne as a Bard and after changing jobs, Bryn, Elias, Hirame and the shared story portraits.
- [x] Brave Story's pages for Gafgarion and Malak showed the faces of ReMixed's characters that share their numbers
  (ReMixed's character on Gafgarion's second sprite set, and Luso). Brave Story lists only the remaster's people, so it
  now gets their own faces back. Checked offline; not seen in the game yet. *small*
- [x] Agrias's two lines in her rescue's Raise route ("You were cast down from the crag...", "Pray, remain still...")
  flashed across the screen as caption text (a tester on 0.9.48-0.9.50, bug 29). 0.9.48 gave those lines her face by
  loading a face set (0x50 0) in front of each MESSAGE, which put it between the MESSAGE and the PATCH_NEXT that writes
  its line number in: the number went into the load, and the MESSAGE kept its template (the PSX wording the tester's
  frame has). The load goes in front of the PATCH_NEXTs now, and the build checks PATCH_NEXT targets again after its
  late passes. Agrias is off the field in her own rescue (the battle data keeps her as an off-field unit), so a speech
  box naming 1-A's Agrias with no formation Agrias on the field now names that off-field unit, as an absent Bryn's or
  Lorne's does. Seen in the laptop's game (`tests/quick/rescue-agrias-lines.txt`, the block run at once): both lines in
  boxes with her face. *small*
- [x] Bryn's in-battle line with no face, and Agrias's choice at the river camp never coming up by itself (testers,
  2026-11-18): as 1-A's battles begin ReMixed's 0x191 gives the party's Bryn or Valmafra battle id 0x9A, Lorne or
  Elias 0x9B, by name, and its lines and conditions name them so (Agrias's choice waits on 0x9A and 0x22). The port
  never runs 0x191 there, so no unit had them. The event unit lookup and the conditions now take 0x9A and 0x9B as the
  party unit of those names, and a battle-data place off the field (0x91, 0x92) as the party unit of its name. Seen
  in the hidden PC game (2026-11-19, the river camp with both squads): the choice's condition set fires by itself,
  and Bryn's line shows her face with a tail to her. *small*

Fixed from a 0.9.7 playthrough on the PC (2026-11-18; Luso's recruitment screen and the 1-A save repair are under Testing and
side chapter 1-A above):

- [x] Bryn and Lorne's scene: Lorne stood as ReMixed's grave swords with a Squire's face (still so in 0.9.8-0.9.10).
  The event's fix to his job also changed the look it gives him to a slot that now holds the swords' art; his look is
  the Bard's again. Seen in the hidden PC game: Lorne job 0x5B, graphic 0x38 (the Bard), Bryn graphic 0x83 (the
  Dancer).
- [x] Bryn and Lorne both looked like Dancers in the party screens: the menus drew their locked looks by job and
  never by ReMixed's rule, so Lorne showed as the Dancer too. The menus now draw a locked look as the battle does
  (Lorne the Bard, Bryn the Dancer, a locked generic its job's look), and leave the remaster's own characters in its
  added scenes as they were (which the battle hook had also been changing). Seen in the hidden PC game's Units and
  status screens (2026-11-18), with Bryn's and Lorne's records set as their scene leaves them. *small*
- [x] Hovering Bardsong in Lorne's Equipment & Abilities screen crashed the game (fixed 2026-11-18). The job list
  takes a special character's base job from its sprite set, so Lorne's locked look (0xB4) was asked for job 0xB4,
  past the end of the job table, and the next step read address 0. Locked looks now start their job list at the
  Squire, as generics do. Reproduced twice in the hidden PC game (the Units screen opening on Lorne's record), then
  gone with the fix: the Units screen, his status and the cursor on Bardsong, with Bryn as the Dancer beside him.
  *small*
- [x] Araguay Woods ended as soon as its battle began (fixed 2026-11-18). Its chocobo, Boco, is loaded from the
  roster when you have him and otherwise made from his own battle data; the remaster looks for such a unit only in
  the guest slots, so Boco was always an empty unit. On 0.9.7 his "HP at most 0" conditions fired at once; on
  0.9.8-0.9.11 the empty unit crashed the HP display (a divide by zero) once the battle ran. He's now made from his
  data when missing, as Agrias and Gafgarion already were. Its victory also never wrote the battle back with Luso
  already in the party (results unsaved, Boco never joining): that way now joins and writes back itself. Seen in the
  hidden PC game (`tests/quick/araguay-luso.txt`, `tests/quick/araguay-battle.txt`): Boco a real chocobo, no early
  end, the victory once the goblins fall, story 0x11, Boco in the roster. *medium*
- [x] Dispatch's Transitioning course flipped bits of the wrong byte (+6 of a roster record, not the gender at +4),
  so it did nothing to most units and changed an unrelated byte of others (fixed 2026-11-18). It now does what
  ReMixed's does: the gender, a generic's sprite set with it (its look), and a Bard becomes a Dancer and back.
  Self-tested offline. *small*
- [x] Other battles' units loaded from the roster came out empty too, as Araguay's Boco did (found auditing,
  fixed 2026-11-18): side chapter 1-A's end at Orbonne (its three knights), Hirame and Wright's scene, one of Ashley's
  battles, Mustadio's two, Rafa's and one more, wherever the character wasn't in one of the 4 guest slots. In ReMixed's
  own battles, a unique character in the party is now lent a free guest slot while the battle's units are made and
  writes back to its own slot after (as the Argath campaign's Algus already did); a generic, a monster or anyone not in
  the party is made from its own battle data. The remaster's own battles are as before. Seen in the hidden PC game:
  Hirame loaded from the party and Wright from his data (`tests/quick/roster-loads-hirame.txt`), 1-A's knights from
  theirs (`roster-loads-knights.txt`), Araguay as before (`araguay-battle.txt`). *medium*

Asked on the Deck (2026-11-18):

- [x] The Tavern's menu has its own Missions button under Dispatch Missions: ReMixed's mission postings are listed
  there under their own heading and prompt, and Rumors lists only the ordinary rumors. Dispatch Missions' posting is
  gone from both (the Tavern's Dispatch button opens it). The bartender who unlocks the first mission, and the notice
  after him, point to Missions. Seen in the hidden PC game (`tests/quick/tavern-missions.txt`). *small*
- [x] B on a controller in Dispatch's roster picker (Special Training's, seen on the Deck) pulled the catalog back to
  its main page under the picker's units. The mod's Back fallback for empty pages now acts only when the catalog's
  list was on screen as B was pressed; B on an empty page still goes back. Seen in the hidden PC game with a
  controller's B held in the pad words (`tests/quick/tavern-missions.txt`). *small*
- [x] Dispatch Missions and the Tavern's Missions no longer need Start (asked 2026-11-19; on the Deck Start is held
  to skip scenes). In Dispatch's unit picker, the confirm button on a unit already picked now sends the units picked
  (the button bar says "Confirm Units" for it); before, only Start sent fewer units than the places. The remaster's
  own days and "Dispatch" or "Cancel" still follow, both on the confirm button. In Missions, the confirm button on a
  posting asks "Accept this mission? It begins as you leave town." in the prompt line, confirm for Yes and back for
  No; Start no longer accepts one. ReMixed itself used Start for both, its mission list once a mission's text is up.
  Seen in the hidden PC game (`tests/quick/dispatch-button.txt`, `tests/quick/tavern-missions.txt`): a unit sent on
  Valor training with Enter alone, its fee paid; a posting declined with Escape, then accepted. *small*
- [x] A group sent from Dispatch Missions was never kept as ReMixed's (found 2026-11-19 while moving Dispatch off
  Start): the game names the errand it sends by the row's text, which for Dispatch's rows isn't the row (Valor went
  as errand 90), so the mod didn't recognise it and left it as one of the remaster's own errands. Its days would have
  ended in the remaster's report of that errand, not ReMixed's, and an errand number past the remaster's 96 would
  have written past their storage. Recall had the same mix-up, so it didn't find the group. Both now go by the row
  chosen in the list. Seen in the hidden PC game (`tests/quick/dispatch-button.txt`): Valor sent and kept as
  ReMixed's group, its unit away, then recalled with the unit back. *small*
- [x] The game froze as units came back from Special Training (a player on Nexus, 0.9.41). Choosing a finished group
  in Dispatch Missions asks the game for its report, and the game looks for the group by the list's row; ReMixed's
  groups keep their own mission number there, so it found none, never started the report, and the Tavern waited on
  it for good. It affected every kind of mission, not only Special Training. The group now shows the game its row
  while it's looked for, the Dispatch screens stay up through the report (they closed as it began, so its numbers
  were a remaster errand's), and the report's payout no longer writes past the remaster's 96 errands. Seen in the
  hidden PC game (`tests/quick/dispatch-training-report.txt`, which brings the group home at once with the harness's
  `dispatchhome`, 2026-11-27): Valor sent, home, its report from Recall Units played through, its Brave effect
  applied, the unit free again and the Dispatch list back. The report then paid 258 gil, the remaster's numbers for
  the row it borrows, where ReMixed's Special Training pays none: ReMixed's own report rules (from the branch
  `claude/remove-native-dispatch-text-d031b0`) are merged since 2026-12-09, below. *high*
- Dispatch Missions with nothing to send yet is ReMixed's own design: its catalog opens by the story section (var
  0x6F, which the story's events step and side chapter 1-A restarts at 1): Special Training from the start, Jobs and
  the first Mining and Exploration sets at section 3 (the Wiegraf and Gustav scene in chapter 1, or 1-A's scene at its
  progress 7), Salvaging and Investigation at 4, Combat, Odd Jobs and the monthly Contests at 5.

Reported by a player:

- [x] Dispatch Missions didn't play by ReMixed's rules (a player on 0.9.98, 2026-12-09): past Master Treasure Hunter,
  every mission's report said "Level up!"; treasures kept coming after all were found; the month's contest could be
  entered again and again; and every mission was away 3 days. Each report still paid the remaster's numbers for the
  errand row it borrows, finds included, and the remaster counted a find of a treasure already found toward its
  Adventurer and Treasure Hunter ranks, so at Master each one was a "Level up!". ReMixed's own rules, ported on
  2026-11-20 and left on a branch, are merged: its prices, its days (7 less the Exploration level), group sizes, odds
  and rolls, its reports' gil, JP, treasures, wonders, items and EXP 99, its courses, and its contest once a zodiac
  sign. A find already found isn't shown or counted again. And ReMixed's "Well, look at that! You've increased your
  ... mission level!" now comes with the report that finishes a set, once, as on the PS1 (0xE9; not before). Seen on
  the laptop (`tests/quick/dispatch-level-up.txt`, `dispatch-master-finds.txt`): Coal Mine Expedition finishing
  Mining's first set with the line and level 1, the days 6 with Exploration at level 1, the contest gone from its page
  once heard, and with every treasure and wonder found Frontier Expedition's report without the wonder's card or a
  rank "Level up!". *medium*
- [x] In Chapter 2 New Game+, Mustadio was a black shape in Goug's lowtown scene after saving his father (event 170)
  and vanished as he moved (a tester on 0.9.77, 2026-12-02, with their autosave). The party already had Mustadio,
  so the repeat join guard kept his guest copy out of Goug's battle, and the scene, which loads him from a guest
  slot, found none: the remaster then leaves his unit unbuilt, and the scene drew it from a sprite sheet the battle
  had left behind (from the world map the sheets start clear and it looked right by chance). Rafa's frog scene and
  Yuguo Woods had the same cause (0.9.63, below), fixed for her alone. Now any of the remaster's scenes that loads a
  story guest the party has instead lends the party's own record for the making, links the unit back to its party
  slot and keeps it out of the scene's join (the remaster's records that can meet it: Mustadio's here, Rafa's two,
  Agrias's chapter 2 ones, Beowulf's). Seen in the hidden PC game: the tester's autosave through Goug's battle into
  the scene, Mustadio drawn throughout as he kneels, stands and walks (black on 0.9.78), beside ReMixed's scene on
  the PS1 (its scenario 0x2A); and from the world map with a party Mustadio at level 42, through the scene's end
  with one Mustadio in the roster after (`tests/quick/goug-besrodio-new-game-plus.txt`). On the same build (2026-12-03)
  Rafa's two New Game+ cases pass again, and chapter 2's first battle (Dorter, scenario 0x76) makes its guest Agrias
  from a New Game+ party Agrias at her level, with no empty unit (`tests/quick/chapter2-party-agrias-new-game-plus.txt`,
  not played past Dorter's title). Beowulf's colliery scenarios keep their own branch, unchanged. *small*
- [x] Broken gear from Rend and Draw Out goes on sale at the Poachers' Den, as in ReMixed; stolen gear returns after
  battle. The older Broken Equipment option that could return broken gear to inventory was removed. A Draw Out preview
  once left a break behind for the same unit's next real action; fixed.
  The katana half and the preview fix are checked offline only. *small*
- [ ] Guest control set to Always, and Delita still the AI's in the second battle, at Gariland (a player on 0.9.40,
  2026-11-27). The setting gave a guest to the player in only one of the two places the game keeps a unit's side,
  and the game puts the other back over it, so no guest ever changed hands (the test mode's hand-over to the AI met
  the same, 2026-11-05). Now both are set; checked offline, not seen in the game yet. To see: Gariland with Guest
  control at Always, Delita takes orders. *small*
- [ ] The Argath campaign ticked, and a new game was the normal one (the same player). Configure Mod's settings were
  read only as the game started, so a change made there with the game open reached nothing until a restart; the
  same went for the options a new game takes as its own (Guest control among them). Now the mod reads its settings
  again when Configure Mod saves them, and the Argath campaign and a new game's options follow at once (test mode,
  separate saves and fast-forward still wait for a restart). Checked offline; whether this was the player's case
  isn't known yet (their log would say: "scenario 0x2 ... hands on to"). To see: tick it with the game open, start
  a new game, the tunnel after the chapel. *small*
- [x] In Chapter 3 New Game+, the frog scene said "? joined the party as a guest" at level 0, and Yuguo Woods showed
  that empty unit before the game crashed (a tester's 2026-11-30 report). The party already had Rapha, so the repeat
  join guard kept out her guest copy; both later scenes still tried to load that missing guest from a guest slot.
  Where a party Rafa exists and no guest does, the battle-unit maker now lends her party record to the guest load,
  links the made unit back to her party slot, and skips the redundant guest join. The frog scene completed with one
  party Rafa and no guest (`tests/quick/rafa-frog-new-game-plus.txt`); Yuguo Woods started with her at level 42 and no
  empty on-field unit, then reached victory, its next story events and the world map with one Rafa in the roster
  (`tests/quick/rafa-yuguo-new-game-plus.txt`). Both passed in the hidden PC game. The tester's own
  save was unavailable, so that save's outcome still needs confirmation. *medium*
- [x] The game closed at the end of the battle at Riovanes Castle's gate, a few seconds after "Pray let them be safe.
  Alma...and Rapha, too." (a tester on 0.9.22), and in the frog scene before it Rafa was another character's sprite
  and face, with "? joined the party as a guest" at level 0. The port moved the remaster's Rafa off sprite set 0x19
  (ReMixed's character's) onto 0x29 in its battle data, but the remaster also names a character by sprite set in two
  event instructions (AddGhostUnit, DismissUnit) and in its enhanced battle-unit overrides (OverrideEntryData: entry
  0x1AD's unit 1 loads her from the formation as 0x19, so the unit was made empty and joined as that "?"), and the
  build moved only two DismissUnits, by hand. Now every remaster event and override row is read for a moved sprite
  set and moved with its units (build_mod.py write_remaster_sprite_sets, write_entry_overrides; the build stops if one
  is left). The gate's scene then finds the guest Rafa by name (WorldUnitAddress, name id 25, which stays) for its
  "Guest Departure" screens, and the empty one could be found there: a save's guest slot with Rafa's sprite set at
  level 0 is emptied (Patches/OldGuests.cs, checked offline). Seen in the hidden PC game (2026-11-19,
  `tests/quick/rafa-frog-scene.txt`, `riovanes-gate-end.txt`): the frog scene's Rafa is 0x29 with her own sprite and
  her join screen reads "Rapha joined the party as a guest"; the gate battle won, "Rapha is no longer a guest member of
  your party" and on to the next scene. Reported again on 0.9.31: the repair ran only on a world-map frame, so a gate
  battle autosave could resume with 0.9.22's level-0 Rafa still present; and if the repair had run, event 281 still
  passed WorldUnitAddress's zero result to its six Guest Departure pages. The first regression supplied a healthy
  Rafa and missed both routes. Event 281 now validates the record at its point of use, clears a corrupt one, and runs
  the pages only for a valid record. The focused case injects the corrupt record after battle setup (past both earlier
  repair opportunities) and reaches event 282. The later rooftop entry supplies Rafa anew, so affected saves continue
  in place and do not need a rollback. (That check in the scene was itself at fault and is out again: the next
  entry.) *medium*
- [x] The battle at Riovanes Castle's gate still couldn't be finished (a tester on 0.9.38, the game closing a few
  seconds after the last enemy fell, three times on one save, 2026-11-25). Two faults sat at the same spot. First, his
  guest Rafa had fallen during the battle and turned to a crystal; the scene after the battle shows her leaving the
  party, and for a Rafa who is a crystal or a chest the game looks for her by her sprite, by a number written into
  the game's own code. The port has her on another sprite (ReMixed's own character has hers), so no one was found and
  the game closed. Second, 0.9.32's repair for the earlier report had put instructions into that scene which only
  ReMixed's own scenes can use; the game ends a scene when it meets one, so with an ordinary living Rafa the scene
  stopped after "Pray let them be safe. Alma...and Rapha, too." and stayed on a black screen for good. From 0.9.32 to
  0.9.38 nobody could get past this battle. Now the scene is the game's own again, the code mod has the game look for
  her on the sprite the port gave her, and a Rafa who can't be found at all (a save an earlier build left an empty
  one in) is passed over instead of closing the game. A search of the game's code found no other place that names a
  moved character's sprite this way. Seen in the hidden PC game, the battle won each time: on 0.9.38 with her a
  crystal the game closed at the tester's spot (the same crash line), and with her alive it stayed black; on the fix,
  alive, a crystal, and with an earlier build's empty Rafa, the scene goes through "Guest Departure", she is out of
  the party, and the next scene starts (`tests/quick/riovanes-gate-end-healthy.txt`, `riovanes-gate-end-crystal.txt`,
  `riovanes-gate-end.txt`). A battle autosave made at the gate on an earlier build continues from where it is.
  *medium*
- [x] The remaster's enhanced battle-unit overrides undid the port's units where they met: four story units got the
  remaster's secondary skillset and abilities back over ReMixed's (entries 0x14A, 0x183, 0x185, 0x197), and two of
  ReMixed's own battles (0x1E6, 0x1EE) gave units 2-5 a weapon of the remaster's choosing. The cells that meet the
  port's changes and every cell in ReMixed's entries are left out now (16 cells; checked in the built table). *small*
- [x] Elias joined at 1-A's river camp with no name and Ramza's chapter 1 face (a tester on 0.9.22). The menus take a
  unit's portrait from its sprite set, and a locked look (Elias's 0x9C, a Black Mage) read entry 0, Ramza's: every
  locked look now takes the portrait of the look it draws as (Patches/UnitLooks.cs, checked offline through the game's
  own function: a man's Black Mage, as a generic's). His name id (0x6B) is a blank row in the remaster's names, as were
  Aliste's, Bremondt's, Valens's, Govis's, Teioh's and the workers'; every blank row a unit of the port's battle data
  names takes ReMixed's name now (build_mod.py unit_name_rows, 20 rows). Not seen in the game yet. *small*
- [x] Milleuda's unit in the Argath campaign's battle at location 17 was named Gaffgarion. ReMixed gave some of vanilla's
  name numbers to other characters, and the remaster still names the old owner there: Milleuda read Gaffgarion (in
  that battle, the scene after it and one of ReMixed's missions), Brave Story's hydra Zodiark read Serpentarius, and
  An Ill Wind's ten Algus read Wright. They take the remaster's row for the same character now (Milleuda, Argath) or
  one of their own (Zodiark), and the build stops if any of ReMixed's units reads a name other than ReMixed's or the
  remaster's spelling of it (build_mod.py REMIXED_NAME_IDS, check_unit_names). Milleuda's card seen on the laptop
  (tests/quick/milleuda-name-argath.txt), beside the PS1's Miluda; Zodiark and the Algus not seen in the game yet.
  *small*
- [x] Yardrow Armory (ReMixed's scenario 0xF4, the mod's event 511): Agrias's "So these are the fiends?" showed no
  portrait before its battle, where the scene before had them all (a tester on 0.9.22). After the town scene's "yes"
  the scene changes to the armory's map, which also brings in the units of the battle the scene names: on the PS1 the
  armory's enemies, Agrias, Balmafula and the Wizard, and the line is Agrias's own, with her face. The port keeps
  ReMixed's battles under other numbers, so the armory got another battle's units (one of Brave Story's rounds) and no
  Agrias to give the line a face. Now the armory gets its battle's units; the build checks that every such change of
  map brings in the units its lines name (only this one names its battle so). Seen in the hidden PC game (2026-11-20,
  `tests/quick/yardrow-armory-faces.txt`, about 2 minutes, the town scene fast-forwarded): Agrias, Balmafula and the
  Wizard at the armory's stairs and Agrias's face in her box, as on the PS1; then on to the battle. *small*
- [x] The game froze on the line "Rendezvous missions are now posted among the Rumors in taverns." (reported
  2026-11-17 with a screenshot, Auto-proceed on, most likely on 0.9.5; the report's screenshot and folder of files are
  kept outside the repo). It's the last line of ReMixed's 0x0A4, Biggs and Wedge's bartender. On 0.9.5 its box's wait
  never ended (0.9.6 fixed that, NOTICE_MESSAGES); since then the notice waited for a press after ReMixed's 400-frame
  hold, which Auto-proceed doesn't give. ReMixed's notice is timed, so now it closes when its 400 frames are up
  (TIMED_NOTICES, 2026-11-18). Seen in the hidden PC game with Auto-proceed on and no key pressed
  (`tests/quick/biggs-wedge-notice.txt`): the notice for its 400 frames, then the scene's end and flag 0x92. *medium*
- [x] Boco joined with no join screen after Araguay Woods: the scene ended and he was simply in the party (reported
  2026-11-18; Luso's join at Mandalia was the same a few releases before). ReMixed shows "JOIN UP!" for each recruit
  in the middle of the scene, and the scene's lines follow whether they joined (Luso: "a nice new entry in my
  Grimoire", or Ramza: "not right now"; after Araguay: "We will take that Chocobo"). The remaster's join screen asks
  it: "A unit wishes to join your party", Recruit or Refuse. The port had swapped that for the remaster's silent join,
  which asked nothing and always took them, in Luso's thanks after Araguay (Luso and Boco: it plays when Luso isn't in
  the party), Luso's recruitment at Mandalia, Zalbag's at Eagrose and the chapter-3 branch's, and in Araguay's ending
  without the thanks scene (Boco, when Luso is in the party). All of them keep ReMixed's join now, the remaster's "New
  Party Member" screen; the build checks it stays so (built 2026-11-18). Seen in the hidden PC game (2026-11-19,
  `tests/quick/araguay-boco-join-screen.txt`): on Araguay's world-map way, Boco's screen (him in the middle, Ramza at
  the side offering Recruit and Refuse), "JOINED!", then Boco in the party. Seen too, on the 0.9.18 build: Luso's and
  Boco's screens in the thanks scene, which goes on over its map (`araguay-thanks-join-screen.txt`), Luso's at Mandalia
  (`mandalia-luso-join-screen.txt`) and turning him down (`mandalia-luso-declined.txt`). Not seen yet: Zalbag's and the
  chapter-3 branch's. *small*
- [x] Brave Story's rounds handing on (2026-11-19). A round's win runs its event, which loads the next round's units
  (the battle entry stepped by one, then the map again with them) and its conditions. Each mission's second round
  loaded another battle's units: its first round had a slot among the location battles, not the one before its
  second round's (Brave Story 0x1E3 and 0x1ED, The Shrine Knights 0x1DF and 0x1EA). Their rounds now take runs of
  slots in ReMixed's order. The test's `defeat` left a unit its Reraise (Brave Story's 0x19 has an Angel Ring), and
  ReMixed's events run after the turn, not between actions, so it was up again before the win could run. Seen in the
  hidden PC game: Brave Story from its formation, its first round won, its second round's units and scene, its second
  round won and the third's five Dark Knights with their scene, the party's unit back on the field after each
  (`tests/quick/brave-story-first-rounds.txt`), and the second round started on its own handing on to the third
  (`brave-story-round-handoff.txt`); The Shrine Knights from its formation through its four rounds, round 2's and
  round 4's reinforcements coming in as their first ones fall, the party back after each hand-off, and round 4's win
  handing on to the Treasure Wheel (`shrine-knights-rounds.txt`, with the crash below fixed). Not seen yet: Brave
  Story's rounds 4 to 10 and its end. *medium*
- [x] The Shrine Knights' last round crashed the game as its reinforcements came in (fixed 2026-11-19): when its first
  three Knights fall, its event brings three Dragoons in where they stood, the camera on each in turn, and its third
  camera named unit 0x8B, which the round hasn't (ReMixed's slip: 0x85 on 0x85, 0x86 on 0x86, 0x87 on 0x8B). The
  remaster's camera instruction (0x1F) looks both units up; with one missing, the battle's drawing soon wrote through a
  null (exe 0x257F8B: a frame's 2 MB of GPU commands overflowed), most readily with Enter pressed through the scene.
  The build names 0x87 there. Seen in the hidden PC game: the round started on its own with Enter pressed every quarter
  second, which crashed every time before, plays its scene to its end (`tests/quick/shrine-knights-last-round.txt`,
  1.5 minutes), and the whole mission goes on from round 4's win to the Treasure Wheel (`shrine-knights-rounds.txt`).
  Not proven: that a missing unit is all it takes, as the remaster turns the camera that follows it off (writes 0xC0,
  a no-op, over its 0x19); a wider look at ReMixed's other cameras on units its battles haven't is still to do.
  *medium*
- [ ] The remaster's spare copy of the party's leader comes on with each round of The Shrine Knights and Brave Story:
  battle unit 20 holds one (sprite set 1, battle id 0, off the field), and the rounds' events put back each of units
  16-20 whose sprite set isn't 0 (the map's reload has just taken the party off the field), so it comes on with no
  sprite (whether it takes turns isn't known), its name tag ("Guest") in the screen's top left corner (seen on the
  PC, 2026-11-19). Taking a place by its +1 alone left the real party off too (tried and reverted the same day). Where
  the remaster makes that copy, and whether to clear it before the round's step, is still to find. *small*
- [x] The Dark Knight's unit card showed no job name without GenericJobs: the remaster's job table has no name for its
  Dark Knight (nor its command), which GenericJobs filled (seen on the PC, 2026-11-19, on both Brave Story rounds'
  Dark Knights). The port now gives it its name, Darkness and its icon itself (below, the job menu's page).
- [x] The Dark Knight's job menu page without GenericJobs (asked 2026-11-19: the mod needed cipherxof's GenericJobs
  installed for it). The mod pages the job menu itself, from GenericJobs' MIT code for the Dark Knight alone (not its
  Onion Knight, its art or its fixes for the remaster's own Dark Knight abilities): scroll down past the grid's last
  row for the second page, the first page's last row and then the Dark Knight. It opens by ReMixed's rule, Knight 8
  and Black Mage 8 (War of the Lions' 20 kills and six jobs before), and has its name, Darkness, the generic jobs'
  JP curve, a job help page and icons drawn from ReMixed's own Dark Knight sheet. With GenericJobs still installed
  the mod leaves the page to it and keeps ReMixed's rule. Checked offline (the unlock on made-up levels) and seen in
  the hidden PC game without GenericJobs (2026-11-19, `tests/quick/dark-knight-page.txt`): the second page, the
  Dark Knight locked with ReMixed's requirements, back to the first page, and roster Dark Knights in ReMixed's
  armour with "Dark Knight", Darkness and their icons. Not seen: the slot opened (a poked level doesn't open it;
  levels follow JP). *medium*
- [x] The job menu lost its place with Dark Knights (reported 2026-12-09: "sometimes greyed out", Next Unit "not
  focusing correctly"). A Dark Knight's menu opened with no job picked (the game only points at a unit's job among the
  first page's 19), so the first press landed anywhere on the first page. And until the first page change, the menu
  kept the first unit's job list and page for every unit after it (a setting carried over from GenericJobs), so Next
  Unit showed a Dark Knight that unit's list, its Dark Knight locked and greyed. Now a Dark Knight's menu opens on the
  second page with its Dark Knight picked, each unit gets its own list, and a unit's own job is never shown locked.
  Seen in the hidden game on the laptop (`tests/quick/dark-knight-focus.txt`). *small*


ReMixed's in-place patches are all reviewed: BATTLE.BIN, SCUS, WORLD and the EVENT overlays (analysis/
battle-in-place-review.md, scus-in-place-review.md, world-in-place-review.md, overlays-in-place-review.md, the last
with BUNIT.OUT and WLDCORE). Each save keeps its own settings, changed on the ReMixed tab of the in-game Settings;
Configure Mod in Reloaded-II (README, step 9) gives a new save's. Improved Level Scaling's choice of deployed units or
the roster is its own setting. (JP Scroll Glitch needs none: the remaster has no
such glitch.)

## Waiting for the display, text and art port

What ReMixed shows rather than what it does. Each needs the remaster's rebuilt battle or party menus, its text tables
or new art, none of which the offline check can exercise; the rules behind them are ported.

- [x] ReMixed's Brave Story character pages (a tester, 2026-11-28, reading ReMixed's 1-A event: "Not sure what these
  rumors and Bio info are"). ReMixed's events set each character's page state, and ReMixed rewrote pages and added its
  own characters' (Balthier, Ashley, Luso and more), but the remaster's Brave Story picks its pages by its own story
  progress, so after 1-A Agrias's and Orlandeau's pages showed the remaster's text and ReMixed's characters had none.
  The Chronicle's Encyclopedia now shows ReMixed's page for each state with new text: Agrias and Orlandeau in 1-A,
  Zalbaag living, joining or leaving, Alma joining after the final battle, Argath's two, Valmafra's in 1-A, ReMixed's
  ending to Beowulf's and Reis's quest. Where a state only brings back a page the remaster has (Delita, Zalbaag,
  Tietra, Elmdore, Alma), the remaster's own text shows. ReMixed's own people are added with their faces and sprites:
  Ashley, Balthier, Luso, Bryn, Lorne, Elias, Bremondt and Aliste. The rewordings of pages whose story is the remaster's
  keep the remaster's text. The rumor in the same event (the Lionsguard, 0x2EC) is ReMixed's tavern rumor 0x1B, posted
  since 2026-11-28 (REMIXED_RUMORS). Seen on the laptop (2026-11-29, `tests/quick/brave-story-pages.txt`): Agrias's
  and Orlandeau's 1-A pages and Ashley's, Balthier's and Luso's, beside ReMixed on the PS1. Not seen in the game: the
  later states, the departures, and the five other new people. The new people with a face (Ashley, Balthier, Luso,
  Bryn, Lorne, Elias) have small portraits in the list too, cells the build adds to the remaster's list picture (seen
  on the laptop for the first three, 2026-11-29). *medium*
- [ ] The status chance tier in the battle info window. The hit chance the remaster shows already follows the ported
  tiers, as its preview runs the same formula code (simulated); only ReMixed's tier label is missing. Looked at 2026-11-28: ReMixed draws the
  tag as a UI sprite from 0x8015C540, reached from the info window's draw (0x8013527C, every redraw); the remaster's
  window is its own UI, so the label needs a text or icon of the remaster's there (a UI hook, as Reveal Treasures'
  dialog has). Not started.
- [ ] Two Spells' remaining menu extra: Cancel Casting between the two spells (a new battle-menu command; the remaster
  has no Cancel Casting). The spells themselves work without it; the second charge's turn-list row is done. The generic
  "readying" notice is hidden between the two spells while normal charging notices remain (2026-11-30, offline
  checked; needs an in-game look).
- [ ] Previews and markers (turn and charge previews settled: the remaster's turn order shows charges; Move-Find's
  hidden-item panels done 2026-12-03): zodiac markers and cycling targets in a preview (three changes in the
  target-selection code).
- [x] Ability animations by unit type (read 2026-11-12): ReMixed gives 41 abilities a second animation for another
  kind of unit, so its monsters' reactions (A Save, Regenerator, Counter Magic and others) and its people's monster
  skills (the chocobos', Goblin Punch, Tentacle and others) move as that unit can, and 55 abilities another animation
  outright. The remaster plays its own animation for each ability, made for the units vanilla gave it. It shows in
  the ported battles: nine of the monster families' reactions are among those (Bull Demons' A Save, Ghouls' Sunken
  State, Dragons' Dragon Spirit, Morbols' Regenerator, Hydras' HP Restore, Bombs' Critical Quick, Flotiballs' Counter
  Magic, Juravis' Counter Steal, Woodmen's Distribute). To check first: what a monster shows when one goes off. Done 2026-11-28: ReMixed picks the variant by the shape
  type of the acting unit's graphic (2 a chocobo's set of animations, 3 a monster's; the remaster keeps the same
  table), and the port had only the defaults, so a Chocobo using Choco Attack got the people's new animation: seen in
  the hidden PC game, it stands still through the attack (its set has nothing there), and a monster's A Save and the
  others got the people's reaction pose. 38 abilities' variants now go into the remaster's table row as the acting
  unit's action is set up (the other 3 are the default again or use values vanilla never has, as the defaults are
  kept to). Seen in the hidden PC game beside a PS1 Chocobo's peck: the Chocobo's Choco Attack pecks and the hit
  lands (`tests/quick/chocobo-ability-looks.txt`, 176 s, which also plays it the old way). The 55 abilities changed
  outright came with the defaults (AbilityTypeData). Not seen yet: a monster's reaction (A Save and the others). *medium*
- [ ] The monster dismissal's messages: ReMixed's own confirmation, and a result naming the item (parked 2026-11-05:
  the dialog draws its text from a copy the mod hasn't found; what's known is in `Patches/Dismissal.cs`). The poach
  itself is ported and seen working on the Deck. Read again 2026-11-28 for
  another way in: the dialog builder (0x121144) picks the dialog by the kind it's given, UIDialog 0x37, 0x38 or 0x39
  (kinds 0 to 2), set through 0x29C6E0 on the box at +0x228, the name as its string. So the messages can come as new
  UIDialog rows with ReMixed's texts, swapped in by number after the builder (Reveal Treasures' way: the build adds a
  row like an existing one, the code mod sets it with 0x29C6E0), rather than by finding the text's copy. Still to
  read in the game: which kind the confirmation and the result use, and ReMixed's two texts (WORLD's dialog 0x16).
- [x] Per-job portraits (settled 2026-11-12): ReMixed's portrait number for each job is the WLDFACE portrait its world
  menus show for that job's units. The remaster draws every face (speech boxes, unit cards, unit lists) by the unit's
  graphic, so a generic or a monster already shows its own job's face there, the remaster's redraw of the same
  picture, and ReMixed's own characters now show their sheets' portraits (the item below), which are the pictures
  ReMixed put in WLDFACE for them (Hirame's, the Tonberry's, the Lamia's). The numbers stay held back for good: in the
  remaster that byte is a monster unit's graphic, its sprite and face both (monsters showed Lucavi faces on the Deck).
- [x] Locked looks and ReMixed's gendered jobs' looks (built 2026-11-15; not seen in the game yet): ReMixed lets a generic lock its look to a job (sprite sets 0x90
  up) and gives Bryn and Lorne their own looks once they join (sprite sets 0xB5 and 0xB4 in the roster); the remaster
  gives a sprite set past 0xA9 the graphic of its job + 0x28, which has no sheet, so they draw as dark silhouettes, with
  no face. The unit-look hook now decodes those sprite sets as ReMixed does, including Bryn's 0xB5 to the female
  Dancer graphic (0x83), Lorne's 0xB4 to the male Bard graphic ReMixed uses (0x38, aliased to the remaster's Bard art),
  and the job-locked generic sets by gender. The port already maps their jobs to the remaster's gendered Bard, Dancer
  and Dark Knight jobs. Checked offline for a locked male Squire, Lorne and Bryn. Battles only until 2026-11-18,
  when the menus got the same rule (Open, "Fixed from the same playthrough"); Lorne's scene look is there too.
  *medium*
- [x] ReMixed's own unit art where the remaster has none (asked 2026-11-12: "for any art not in the remaster, just
  use the psx remix sprites", with a filter to bring them nearer the remaster's art): nine of ReMixed's sprites come
  from its disc, for the slots nothing of the remaster's draws: its purple-haired fighter, a figure in a dark hooded
  cloak, an orange-haired woman, a blond man in red, a knight in a red hood, swords standing in the ground, a Lamia
  (in the Hydras' place, as in ReMixed) and a Tonberry. With the enhanced sprites they're drawn at twice the size,
  smoothed with Scale2x, the filter that came closest to the remaster's own redraws of the sprites ReMixed kept.
  ReMixed's special monster jobs (Byblos, Steel Giant, Apanda, Serpentarius, Holy Dragon and the two Demons) now
  get their ReMixed looks too, which the build held back; those draw the Lamia, the Tonberry, and the remaster's
  Byblos, Demon and Steel Giant. Seen on the PC (2026-11-12, enhanced sprites): the Lich (a hooded skeleton in grey
  armour) and his two Dark Crusaders in their battle at Zeklaus, its opening and its turns, in ReMixed's colours under
  the map's dusk light (purple in the battle: they're Undead, which the remaster tints), where the Lich drew as the
  game's red stand-in figure before; and in 1-A's rescue, the woman climbing the cliff, beside ReMixed on the PS1:
  the same sprite, colours and poses. Not seen yet: the Lamia, the Tonberry and the special monster jobs. Each now
  moves with ReMixed's own set of animations for its slot (built 2026-11-12, not seen in the game yet): until then
  the Lamia moved as the Hydras do, the blond man in red as a monster, and the purple-haired fighter and the knight
  in the red hood with the other set of poses vanilla gave those slots. *medium*
- [x] Luso's "Big Chocobo" at Mandalia is drawn larger, as in ReMixed (reported from the Deck, 2026-11-15; done
  2026-11-28). Its boss stats were already ported. ReMixed makes Koco 1.25 wide and 1.5 tall through his sprite's own
  size, which the remaster never used; `Patches/SpriteScale.cs` now draws his sprite at that size in the Mandalia scene
  and battle. Measured in the battle against the ordinary chocobo behind him: 1.23 wide and 1.60 tall (the PS1, same
  battle: about 1.35 and 1.48). In the scene too, seen in the laptop's game on 2026-11-29 (a tester on 0.9.45 saw two
  chocobos of one size there): Koco behind Luso, larger than the chocobo in front
  (`tests/quick/mandalia-koco-scene.txt`). The first two tries did nothing in the game (claimed seen at first, wrongly), and the
  third crashed the game at the battle's start; each was found and fixed, with an offline check for each.
- [x] ReMixed's characters in the story characters' second sprites (built 2026-11-12, not seen in the game yet):
  ReMixed gave each story character one sprite and put its own characters in the others. The remaster's own battles
  and scenes now draw their characters from the first ones, as ReMixed does: the guest Agrias of chapter 2, the guest
  Rafa at Riovanes and the enemy Gafgarion, with their jobs, in its story battles and in its own added scenes; the
  tutorial's units become the White Mage, Black Mage and Mystic they copied, as in ReMixed; and Poeskas Lake's undead
  Mystic and Summoner keep their jobs on the generic sprites they copied. They look as before (the same art). So
  ReMixed's characters there draw its own art: Ashley in Agrias's second, Luso in Malak's (since the rooftop Malak
  moved), eight more in Gafgarion's, Rafa's, Celia's and Lede's seconds and in two of the tutorial's and both of
  Poeskas Lake's slots, and its Bard's look in the tutorial's third, which draws the remaster's own Bard (ReMixed's
  is vanilla's). Each has its own face from its sprite too, kept apart from the story characters' faces, which the
  remaster files under those second sprites (Agrias's, Rafa's, Celia's and Lede's stay theirs); the Bard's look
  shows the Bard's face. Young Agrias, in Mustadio's second, is ReMixed's Agrias sprite and drew
  as the remaster's Agrias already. The remaster's two events that send a guest away name the moved sprites, and a
  save from an earlier build with a guest on the old sprite has it moved over as a battle starts. Before this, the
  guest Agrias had Ashley's job in chapter 2. To see in the game: Ashley in the Lich's battle and her scene, Agrias
  as a guest in chapter 2 and her return at Bariaus Valley, beside ReMixed on the PS1. *medium*
- [x] ReMixed's dragon and hydra in Brave Story's rounds (a grey dragon in round 7, a hydra, Serpentarius, in round
  3), in sprite slots the remaster animated as people: they now come from ReMixed's sprites with a monster's animations
  there, as ReMixed gives them (the dragon moves as the Dragons do, the hydra as the Hydras). The dragon is drawn at
  twice the size like the other art from ReMixed; the hydra is vanilla's Hydra art, which ReMixed moved to make room
  for its Lamia, so it gets the remaster's own redraw of it. Neither needs the second sheet some monsters use for
  their attacks: ReMixed gives them none, as the remaster doesn't. Seen on the PC (2026-11-12), beside ReMixed on the
  PS1: the hydra standing, facing the camera and taking its turn in round 3, and the dragon standing and taking its
  turn (moving, then acting) in round 7, in ReMixed's poses and colours. Round 7 was started on its own with the
  dragon placed by hand, as its opening (where Reis rides in on it) can't be reached yet (Brave Story's first
  round, above). *medium*
- [x] The new characters' portraits (asked 2026-11-12: Hirame showed a generic boy's face): the remaster draws a face
  in speech boxes, unit cards and unit lists by the unit's graphic, and turned the graphics ReMixed's characters have
  into others' (Hirame's into a male Squire's, Luso's into Malak's, the Tonberry's into a Dragon's). Each graphic drawn
  with ReMixed's sheet now has a face of its own made from that sheet's portrait, the way its sprite is made: Scale2x,
  then doubled, which matched the remaster's own faces of 23 portraits ReMixed kept as closely as doubling the pixels
  and with a closer outline: Luso, Hirame, the Lich and his Dark Crusaders, the Lamia, the Tonberry and the others
  drawn from ReMixed's sheets (twenty with the dragon and hydra in Brave Story and the characters in the story
  characters' second sprites; the swords have no portrait). Built 2026-11-12; seen on the PC the same day (Hirame,
  Luso, the Lich and Ashley; the rest under Testing). *medium*
- [x] Ashley's unit card said "Agrias" in the Lich's battle (seen on the PC, 2026-11-12): she's on Agrias's second
  sprite set, whose name the remaster's character names give as Agrias. She now has a name of her own, "Ashley", as
  Luso has (a blank row of the remaster's names; ReMixed's events find her by her sprite set, never her name), in
  each of her battles and scenes, so her card, and her roster entry once she joins, say Ashley. Her face and job
  (Riskbreaker) were hers already, and her speech boxes say "Strange Man" and then "Ashley", as ReMixed has them.
  Seen on the PC (2026-11-13): her card in the Lich's battle and the join screen say Ashley, as the PS1's do.
  *small*
- [x] Hirame's and Wright's unit-card names: their CharaName rows were blank in the remaster. Their units now use
  dedicated rows 0x36 and 0x37, including Hirame's crossed name bytes between 1-A's rescue and the Fort Zeakden
  branch. Checked offline; not seen in the game yet. *small*
- [x] The remaster's join screen ("New Party Member", "JOINED!") for Ashley (seen on the PC, 2026-11-13: Ramza on the
  pedestal; the PS1 has no such sprite, its "JOIN UP!" is over her status screen). Ramza at the side is the stock
  layout (Boco's and Luso's show it too, the joiner in the middle). Checked again 2026-11-28: she didn't join at all
  any more. The Lich's battle writes her back into guest slot 52, and since 2026-11-27 the rule against a story
  character joining twice counted that guest copy, kept her scene's join out, and the copy went with the scene. A
  guest copy now keeps out only another guest's join (one that saves its formation, as chapter 2's Agrias); party
  slots still keep out every repeat. Seen in the hidden PC game beside ReMixed on the PS1: the join screen with Ashley
  in the middle in her own sprite, "JOINED!", and Ashley in the roster after her scene
  (`tests/quick/lich-ashley-join-screen.txt`, 224 s with the fast-forward). Luso's and Boco's (2026-11-19 and 24)
  showed their own sprites too; Luso's passed again with the change (2026-11-28). *medium*
- [x] ReMixed's redraws of the ten vanilla event graphics its currently shipped scenes load (built 2026-11-15; 0x10
  seen in Mandalia on 2026-11-16): each goes where none of the remaster's own scenes looks for it, so those scenes
  keep their art. 0x10 (Luso's scenes) ships under its own number, which no remaster scene loads; the other nine
  have private slots, and the port rewrites only ReMixed's own scenes to load them there. All ten have their art at
  twice the size for the enhanced sprites. The build checks every pose ReMixed's shipped scenes show against its art,
  and that no remaster scene loads any slot ReMixed's art is in. Fixed 2026-11-18: 0x10 had been put in a slot the
  remaster's chapter 2 scene of Agrias and Ovelia with Lionel in sight uses, so Agrias's hand-to-brow pose and
  Ovelia's reach for the tree drew in ReMixed's art (an orange-haired man in her place). Not seen in the game yet.
  *medium*
- [ ] ReMixed's remaining vanilla event-graphic redraw, 0x7A: only its event 0x09F loads it, and that event isn't in
  the currently shipped scenarios. Give it a private enhanced-texture slot when that scene is ported (0x7A shares
  vanilla's texture with ReMixed's already-custom 0x6F, so it can't replace that texture in place). *small*
- [x] Reveal Treasures' arrows (asked 2026-11-12): once Reveal Treasures is paid for (or free on a map paid for
  before), ReMixed's long arrow stands over each hidden item with something left while the formation screen is up, as
  its Preparation Menu stands them: in its colours by item (green, red, teal and purple; grey where only the common
  item is left), each with its shadow, at the item's height. They come off as the battle begins. A tile is marked
  yellow instead only when an arrow can't be had (the game has sixteen unit sprites; an arrow gives its own back to a
  unit placed when all are taken). With the enhanced sprites they draw from ReMixed's own art at twice the size,
  which the Treasure Wheel's work ships. Seen on the PC (2026-11-12, Chocobo Defense, enhanced sprites): the four
  arrows after Yes, units placed in both groups beside and under them, all four gone as the battle opened with no
  extra units left, and again in a second battle.
- [x] ReMixed's own event graphic 0x6F, the Treasure Wheel's chests and the arrows its Preparation Menu stands over
  hidden items: a graphic vanilla's events never load, which the remaster drew from its own art with the enhanced
  sprites, where ReMixed's chests have nothing (only their shadows showed). It ships with ReMixed's art at twice the
  size as that texture (2026-11-12). Seen on the PC: the Wheel's twelve chests in their four colours, each opening
  as on the PS1 (the arrows: above).
- [x] Reveal Treasures at a battle's start (asked 2026-11-11), from ReMixed's Preparation Menu (event 0x192): when a
  battle's formation screen opens on a map whose hidden items still hold a rare one, it asks "Reveal item locations
  for N gil? Current gil: N." in the box that asks "Commence battle?". The price is ReMixed's: a quarter of the
  rare and common item prices of the panels whose rare item is left, at most gil × those panels / 40. Yes takes the
  gil and marks the hidden items' tiles yellow for the formation, where ReMixed stands arrows over them in its
  menu; a deployment tile among them stays one, and the game clears the marks as the battle begins. A map paid for
  once (flag 0x100 + the map, as in ReMixed), or with its rare items found, shows them without asking. Seen on the
  PC (2026-11-11, Chocobo Defense): 1025 gil asked of 19180; Yes (18155 left, four tiles marked, Ramza placed on
  one); No (nothing taken, "Commence battle?" back); the paid map's tiles shown for free. The payment lasts past the
  battle (2026-11-12): the remaster copies the event variables back as a battle begins, from the copy its formation
  screen took as it opened, which took the gil and the paid flag back (a second Chocobo Defense after the first was
  won asked again, with the gil from before paying), so the port pays into that copy too. ReMixed's menu runs after
  the formation, and the PS1 copies nothing back. Seen on the PC in the regression pass (2026-11-12): the gil (18155)
  and the paid flag kept after "Commence battle?" and after the won battle, and the second Chocobo Defense showing its
  four arrows for free.
- [x] Maps 97, 99 and 101 for side chapter 1-A's scenes (0x0F2, 0x0ED, 0x0F9): the enhanced game draws a map from a
  look of its own, and had none for these (vanilla maps no vanilla scenario uses, which ReMixed does), so those scenes
  showed their units on the sky. The build makes a look for each from the classic map (`tools/maps.py`): its polygons
  where the classic map has them, its texture in each palette, flat lighting. Seen on the PC (2026-11-06): the street
  of 0x0ED, the castle gate of 0x0F2 and the stone floor of 0x0F9.
- [x] ReMixed's own map VOLCANO (119) for side chapter 1-A's battle 0x0F8 and scene 0x117: its classic files in
  place of the remaster's map 119 (its battle grid; the mesh without its render properties, which the look carries,
  to fit the file the game reads), a look built from ReMixed's files, and highlight panels on every built look (the
  enhanced game draws move and target highlights on them). Seen on the PC (2026-11-06): its volcanic ground, the
  deployment tiles drawn on the panels, the battle through its closing scenes back to the world map.
- [x] ReMixed's edits to MAP075, for 1-A's battle 0x0F7 (the only scenario on 75; vanilla's story never fights
  there): ReMixed reshaped it (120 tiles' heights and water, its polygons, lights and palettes, in its default mesh
  and nine time and weather variants). Those ten files go in place of the remaster's (each the same size), and a look
  built from them replaces the remaster's HD volcano (ReMixed's ground over the HD look, chosen 2026-11-06); the HD
  look's lava-bubble animations go with it, and the units keep its volcano lighting. Seen on the PC (2026-11-06):
  0x0F7's formation and opening on ReMixed's 75, its lava and rocks.
- [x] ReMixed's TUNNEL (118), for the Algus campaign's start (0x0FD): on map 98 (the remaster draws no built look
  on map 33), its mesh cut to the file's size without its moving parts' animations. Seen on the PC (2026-11-06).
- [x] ReMixed's descriptions (2026-11-06): its abilities', jobs' and skillsets' help (EVENT/HELP.LZW, read by
  `tools/remixed_help.py`: FFT's text compression, ReMixed's two-letter codes and its font's parentheses) where it
  changed vanilla's text or the remaster's slot has a placeholder: 205 abilities (Momentum, Banditry, Two Spells,
  Counter Steal, Pass; Waterbreathing had "DESCRIPTION UNUSED"), 98 jobs (ReMixed names each job's innate abilities:
  "Innate: Banditry") and 55 skillsets. One paragraph each, as the remaster writes them; an action ability's stat
  lines are left out (the remaster's panel shows range, MP and speed) but for its weapon requirement; vanilla's names
  in them become the remaster's where that's unambiguous ("Gil Taking" is "Steal Gil"). Not seen in the game yet.
  Two run longer than the remaster's longest (Jump 236 characters, Two Spells 290; the remaster's reach 211).
- [x] Items' descriptions (HELP.LZW's section 13, 256 items) and ReMixed's battle help (ATCHELP.LZW), settled
  2026-11-12: nothing to port. Of the 70 items ReMixed rewrote, 40 change the description's words, all proofreading
  of vanilla's English ("stick" to "pole", "Mythril?Platinum" to "Mythril/Platinum"), which the remaster's own
  translation replaced; the rest, and the stat lines of all of them ("WP:4 EV:5% Dual Wield 25% Add:Darkness",
  Genji Shield's "Half:All Elements"), say what the remaster's item panel shows from the ported data, but for an added
  status's chance (the tier label item above) and ReMixed's Rare tag. ATCHELP holds the same texts for the battle
  menus, and a section of its own (135 texts) for the skillsets of ReMixed's special jobs (Arc Witch, Black Knight,
  Fellblade, General...), which come with those jobs (the story port). Item names: of ReMixed's 10 renames the
  remaster has 8 already (the Glacial and Blaze Guns the right way round, Lamia's Harp, the poles); its "Javelin II"
  (106) and "Escutcheon II" (143), the second of each (the remaster names both alike), are in since 2026-11-06
  (`ITEM_RENAMES`).
- [x] The "???" entries in the Thief's and Monk's ability lists (seen on the Deck, 2026-11-06, and on the Monk's
  again 2026-11-12): ReMixed gives them the assassins' Shadow Stitch and Stop Bracelet with no way to learn them (no
  JP cost, a learn rate of 0), for enemies that use their skillset, and the remaster shows such an ability as "???"
  until a unit has it. The remaster builds its ability lists in three places; the first fix (2026-11-06) left it off
  only one of them, so the "???" stayed. All three leave it out now (2026-11-12). A unit that has one (learned on
  hit, say) still lists it. Seen on the PC (2026-11-12): eight Monk and eight Thief abilities, no "???".
- [x] ReMixed's longer lines in the remaster's speech boxes (2026-11-07): a speech box holds three rows of about 62
  characters and keeps the size its first line opened it with, while ReMixed swaps later lines into an open box
  (0x51) and has lines up to 815 characters; in 0x0F9 two ran past their boxes' bottom edge. Now a swap to a longer
  line opens the box again at that line's size (64 swaps), and a line past 170 characters shows in pages of up to 170,
  each a box of its own after the one before (168 pages). Seen on the PC in 0x0F4's scene: the knight's 480-character
  plea in three full boxes, his thanks in two; and in 0x0F9's (2026-11-07, later), Gareth's three rows in a box opened
  again and a line's second page in a box after its first, once the build followed which of ReMixed's two scripts an
  event shows (some put the one the port reads first: they had been fitted to the other's lines).
- [x] ReMixed's two changed effect files (built 2026-11-15; not seen in the game yet): E331, which ReMixed rebuilt for
  its Cleave (0x0B5, a wide weapon swing) and Scratch, and E306 (three bytes) for Rally and Composure. The remaster's
  `effect_eNNN_bin` and `efc_eNNNdat_data` are byte copies of vanilla's PS1 files; the build verifies that and ships
  ReMixed's E306 and E331 under both names. ReMixed rebuilt E331's data, not just its code: its header's later sections
  all start 0x1C bytes further on. Cleave, Scratch, Rally and Composure remain in Testing to prove which name the
  remaster draws. *small*
- [x] ReMixed's remaining music track: track 99, a new piece ReMixed
  plays only in side chapter 1-A's volcano battle (0x0F8).
  The remaster streams its own recordings (`sound/music/music_00099.sab`), not the PS1's sequences. Done 2026-11-28:
  the piece recorded from ReMixed on the PS1 (its 0x0F8 Preparation Menu plays it) and encoded as the remaster's
  music is, a looping HCA stream (`tools/music.py`, `tools/hca`), into the remaster's own file for track 99, which held
  a piece that plays once. The whole piece loops (182 s); its level is the remaster's for a piece both have (track 42).
  Its frames match the recording closely (29 dB), and the loop's seam is crossfaded. Seen in the hidden PC game: the
  battle runs with it (`tests/quick/volcano-track-99.txt`; the harness mutes the game). Heard and approved by you
  (2026-11-28, "track 99 sounds good"): the shipped HCA decoded back, two loops.
  Settled, the remaster drawing its own: the menu frames (FRAME.BIN), the font, the title and opening pictures
  (OPEN/), the tutorials (MENU/TUTO*, the remaster's text), the map titles (MAPTITLE.BIN), the item pictures
  (ITEM.BIN), the town backdrops (WLDBK.BIN) and the Bonus Content pictures (BONUS.BIN, its missions are posted in the
  taverns); the portraits (EVTFACE, WLDFACE): ReMixed's new ones are its sheets' portraits, which its characters'
  faces are made from (the portraits items above). *medium*
- [x] Brave Story's grey Dark Knight drew blue and gold (round 3; found beside ReMixed on the PS1, 2026-11-19, and
  first put down as the round's first knight, which is the Red Dark Knight and was right). ReMixed colours two of
  its five knights with colours 5 and 6 of their sheet, grey and orange with gold; the remaster draws any colour
  past the fifth of a generic's or Dark Knight's sheet as the first, blue and gold, where the PS1 draws them all. The
  port now lets those units keep all eight of their sheet's colours; no other unit in ReMixed's battles or the
  remaster's uses one past the fifth, so nothing else changes. Seen in the hidden PC game (2026-11-19): the five drawn
  in their own colours, the grey one beside the PS1's (`tests/quick/brave-story-dark-knight-palettes.txt`, 81 s,
  which also reads each knight's colour from the game). *small*
- [x] Brave Story's fifth Dark Knight (round 3, orange with gold, standing behind the purple one) showed faint and
  see-through in its opening scene, where ReMixed on the PS1 draws it solid (seen 2026-11-19). It wears a Vanish
  Mantle: the remaster gives a unit its items' start statuses as a scene builds it, so it was Transparent, where the
  PS1's scene units have none (all five status bytes 0 in that scene, Transparent only once the battle began). Now a
  scenario of ReMixed's run as a scene (no formation in its record) builds its units without item start statuses,
  their innate ones kept (2026-11-28). Seen in the hidden PC game beside the PS1's frame: solid, its status byte 0
  (`tests/quick/brave-story-dark-knight-faint.txt`, 56 s). *small*

## Waiting for the story port

What's known (2026-11-04, docs/REMASTER.md "Event scripts"): the remaster runs the PS1's event bytecode, one file per
event (`script/enhanced/eventNNN.e`, the PS1 event's code without its text), with edits of its own (new opcodes such
as 0xC5, likely its voices and subtitles, and changed camera and timing steps). Its event text isn't the PS1's: it's a
new translation, in a 7.6 MB `fftpack/event_test_evt.en.bin` of a different layout. ReMixed rewrote its events
wholesale: of 500 slots, 179 events are rewritten, 112 identical to vanilla, 8 changed only in their text, the rest
empty; none are light edits. So the port brings ReMixed's events over whole rather than patching the remaster's.
In order:

1. ~~Whether the remaster runs an event it didn't write.~~ It does: the mod shipped the remaster's own event401.e
   (random battles' event, 0x191, found through the test mode's event log) with an instruction in front that adds
   0x1234 to an unused event variable, and the Deck's game ran it (2026-11-04). The mod loader serves
   `FFTIVC/data/enhanced/script/enhanced/eventNNN.e`; the loader (0x2F3BC4) takes the event number × 5.
2. (Decided 2026-11-04: the remaster's names, dialogue and voice acting stay; ReMixed's PSX text and spellings
   aren't ported, only its event logic. Where a ported event shows a message, it uses the remaster's line or none.)
   The event text file's layout, and how an event finds its text; then ReMixed's text for its rewritten events (in
   ReMixed's own English, beside the remaster's translation elsewhere). First look: `event_test_evt.en.bin` is 930 × 0x2000
   bytes but not one block per event (375 blocks start non-empty); it uses the PS1's character encoding ("Delita"
   0D 28 2F 2C 37 24 shows 419 times, "Agrias" 132), with the remaster's spellings ("Gafgarion" never appears).
   Its layout: event N at N × 0x2800 (5 sectors of 0x800; the event loader's id is N × 5), laid out like the PS1's
   (u32 text offset, code, text), and the text is the remaster's new translation in the PS1's format, a space being
   0x95 where the PS1 has 0xFA (event 2: "Father, abandon not Your wayward children of Ivalice…"). The code in it
   matches the `.e` only for some events (401), so the game likely takes code from `.e` and text from here. So a
   ReMixed event ports as its code in a `.e` and its text in its block here.
3. ReMixed's opcodes come first, though: it adds or changes 44 (its interpreter's length table, BATTLE.BIN
   0x8014D170: 0x02, 0x05, 0x06, 0x0A, 0x0C–0x0F, 0x14, 0x17, 0x2F, 0x8D, 0x9B–0x9F, 0xAC–0xAF, 0xBF, 0xC1–0xC7,
   0xCC–0xCF, 0xE0, 0xE6–0xEF), and nearly all its rewritten events use them, random battles' 0x191 included (0xC2,
   0xC4, 0xC7, 0xCF and the variable sets, for the level scaling variables 0x70–0x72). Some clash with the
   remaster's own (both use 0xC5). Each needs its handler read from ReMixed's interpreter, then either translated at
   build time into instructions the remaster has (ReMixed's variable sets 0xAC–0xAF become vanilla's clear and add,
   with multiplies for the high word), or taught to the remaster's interpreter under a free number (REMASTER.md, "The
   event interpreter": 20 clash, 3 repurpose vanilla's, the rest are free). This is the bulk of the story port.
   Decoded (2026-11-04, docs/analysis/remixed-event-opcodes.md): ReMixed's interpreter runs its own compare chain
   before vanilla's (BATTLE.BIN 0x801588BC, from 0x80143D3C). Beyond control flow (IF/ELSE, SWITCH/CASE, functions
   with CALL/RETURN, GOTO/LABEL) and the variable sets, its scripts work on the PS1's memory: 0xC1/0xC4 read and
   write PS1 addresses (4,674 times: about 200 battle unit fields, roster fields, about 240 absolute addresses),
   0xCF calls ReMixed's MIPS code (five routines), 0xE6 patches the next instruction with a variable, and three
   opcodes read disc sectors. Only 17 of the changed events avoid all of that. So build-time translation covers
   the control flow and variable sets only; the rest needs an interpreter for ReMixed's instructions in the
   remaster with a map from PS1 addresses to the remaster's memory, and C# ports of the five routines.
   Started (2026-11-04): the remaster's fetch is 0x23AFD8; the mod hooks it and the length helper for code marked
   as ReMixed's, and runs ReMixed's control flow, sets, PEEK/POKE (through a map of unit and roster fields) and five
   more opcodes in C# (`Patches/RemixedEvents.cs`). The first event shipped is random battles' 0x191: on the Deck
   it runs to its END and the battle plays with its enemies (2026-11-04, the third try: the first two found the
   code at the wrong offset, then the remaster's 16-bit setter and var 0 scratch, then the base team). Done since: the native routine 0x80151000, Improved Level
   Scaling's re-run, goes to the port's own (var 0x70 0xFEFE turns it off; the enemy level sums follow the rebuild);
   seen on the Deck (2026-11-04: the event's call, then the first countdown's rebuild).
   Done 2026-11-05 with the decompiled exe: 0xCD (the per-event map settings), ReMixed's words (its variables
   0xB00–0xB7F, which ended a remaster-run event, and the list 0x9A–0x9E), and the unit fields +0x1B8/+0x1B9 (166
   events), +0x4E–0x71 and +0x15C–0x162, 0x14 (the music change, 88 events), 0x8D (the item counts, 21), unit
   +0x163/+0x164 (22), 0xCE (the battle event conditions, 262 events: ReMixed's presets off its disc into the
   remaster's tables), the buttons (165) and the event variables as memory; 188 of the 290 changed events need
   nothing more (docs/generated/story-readiness.md). What blocks the most now is 0xE0 (17 events), two native
   routines (9 each) and a few BATTLE.BIN places.
   Still to do for it: (was: the native routine 0x80151000, which saves the
   units' fields, calls SCUS 0x8005E644 with a count from var 0x52 and 0x8008E7B8, and puts them back: likely the
   enemy count for the party's size), 0xE0's spawns on four maps, and 0xCD.
   How the port goes from here (2026-11-04, `python -I tools/story_readiness.py` writes
   docs/generated/story-readiness.md, each changed event's needs): the remaster added its own instructions to 181
   of the 290 events ReMixed changed (its voice cues and timing, around the dialogue; corrected 2026-11-05, the
   count had read the leftover bytes after each `.e`'s END), and ReMixed re-staged its
   story scenes (80–95% of a scene's instructions rewritten: camera, walks, waits); a three-way merge of the two
   conflicts in 189 events. So the remaster's story events stay (their voice acting with them), and the port
   brings ReMixed's in where the remaster has none to lose: events without dialogue (random battles' 0x191),
   its new events in slots vanilla left empty, and the gameplay in its battle data. ReMixed's options menus
   (0xC9, 0x11C) could come back the same way. What the events need most: opcodes 0xCE (262 events) and 0xCD
   (257), the unit fields +0x1B8/+0x1B9 (166), opcode 0x14 (88).
   The battle data didn't reach the game until 2026-11-05: the mod loader's replacement of fftpack files (the ENTD
   files) finds no pattern in this version of the game, so battles read the stock files; ReMixed's builds in the story
   entries and its random battles' units never applied. The code mod now gives the game the mod's files itself
   (`Patches/PackFiles.cs`; seen on the PC: ReMixed's units in the battle it reads them for).
   Which to ship (2026-11-05, docs/analysis/story-ship-plan.md): nothing more. ReMixed renumbered its events (it
   rewrote 464 of the 480 scenario records and merged vanilla's runs of short scenes: its event 2 is vanilla's 3–6),
   so its event N is rarely the remaster's N, and its battle setup (0xCE's conditions, 0xCD's map settings) belongs
   to its own event code. ReMixed's story-battle gameplay comes over through its battle data and the mechanics.
   Its own content comes next (planned 2026-11-05, docs/analysis/story-flow-plan.md; the rule now: the remaster's
   scenes and voices stay where ReMixed tells the same story, ReMixed's own content comes with its text): 86 new
   events, 1,854 lines (Agrias's storyline, Zalbag and Algus, single scenes with Ashley, Balthier, Luso and others,
   the location battles, its systems' menus), renumbered into scenario ids the remaster leaves free.
4. The battles: ReMixed's reorganized battle entries (ENTD) go with its events, then the jobs, skillsets, presets
   and AI flags below. ReMixed renumbered its story battles; 68 story entries whose exact cast it moved to one
   other entry now give their units its builds from there (31 units: the generic enemies of 7 battles, such as
   Bariaus Valley and the Archaic and Ultima Demons of Riovanes, Elmdor II and Goland, and the special
   characters' builds: Delita and Algus as guests with ReMixed's gear and levels, Beowulf's Rune Blade and Aegis
   Shield in the colliery, Rofel's and Meliadoul's Divine Knight jobs, Zalbag's Battle Axe). Vanilla's palette
   stays (ReMixed's 0 is for its tint code), and vanilla's job where ReMixed's is 0 (its loader copies the job as
   it is, SCUS 0x8005B358; those are cutscene actors, Larg and Draclau).
   A scene and its battle with one cast may share ReMixed's entry (90 entries, 34 units in all now). And 22
   story battles whose cast ReMixed changed as well as moved are matched by how alike the casts are (special
   characters, generics by job, tiles, teams; clearly ahead of the next entry, both ways), and give the units
   surely the same their builds (23 units: Delita and Algus as guests through chapter 1, with fixed levels and
   gear and Algus an Archer, then a Knight; Gafgarion at Zirekile; Ramza's Move-Find Item at Orbonne; Riovanes'
   war trophies; the final battle's levels and Finger Guard); units ReMixed added or dropped stay as vanilla has
   them. The battle's entry is the world's 0x800D4574 (WLDCORE), set by the world code, the same in both games.
   Since then the matching knows a special character by name, so its alternate sprite sets are one (ReMixed has
   Mustadio's 0x16 where vanilla has 0x22, Agrias' 0x1E for 0x34, Gafgarion's 0x17 for 0x11; the battle data keeps
   vanilla's sprite either way), takes a tie with an identical entry, and pairs the generics left by sprite, job
   and team: 29 changed battles, 41 units, the guest chapters among them (Dorter 2, Araguay Woods, Zaland, Bariaus
   Hill, Zigolis Swamp, Golgorand, Lionel Castle Gate: Agrias' Gold armor and White Magic, Mustadio's Maintenance,
   fixed levels). ReMixed added few enemies to the matched battles (9 units in 3). Three more paired by reading
   their casts (REVIEWED_BATTLES: Yuguo Woods with Rafa's build, Poeskas Lake, the Chapel of St Murond Temple):
   45 units in 32 battles. The 12 left are scenes (Military Academy, Family Meeting, Besrodio Saved, Reviving
   Malak and others, where builds don't matter), the Deep Dungeon's end and unnamed entries.
   Original plan:    and AI flags below.

- [x] 273 story battles, scenes and tutorials, tied to ReMixed's event scripts: settled (2026-11-05). The
  remaster's story events stay; ReMixed's unit builds come over in 122 of its story entries (item 4 above), and its
  own events through the story port (Story port progress).
- [x] 16 jobs and 5 skillsets, settled (2026-11-12): rows ReMixed emptied once it had moved their characters to
  other jobs (scene actors such as the Duke, the Bishop and the Cardinal, Delita's Arc Knight, the Lucavi's
  Knight, Archer, Wizard, Time Mage, Oracle and Summoner, Mustadio's Snipe), and two it changed but uses nowhere
  (the Arc Duke, the Wildbow). None of ReMixed's battles or events makes a unit with them, and the remaster's
  story battles still do, so the remaster's rows stay. ReMixed's own monsters' sprites wait for the art port (the
  new characters' sprites, above).
- [x] ReMixed's AI flags (2026-11-12): its story units that hold a post (Defensive and Stay Near XY, with a
  battle-data bit) don't run away, neither as their way of fighting nor when Critical, a Frog or unable to act;
  in the port, an enemy Thief in side chapter 1-A's second battle and two AI-run units on your side in its last.
  And what an ability is worth to the AI against a target, which turned out to be for every unit: ReMixed's AI counts giving Protect, Shell or Wall
  (vanilla's never did), and doesn't count Berserk or Chicken on a target that's stopped or asleep. Ported
  offline and self-tested; not seen in the game yet.
- [x] Unit presets (2026-11-12): ReMixed's 24 presets, picked by a battle-data unit's byte 37, which its story and
  mission battles use: a unit that starts Dead (Hirame in 1-A's rescue), a corpse, an undead, a treasure chest,
  immunity to Invite (nearly every mission enemy), Monster Skill, stats and class evade scaled. The build sends each
  scenario's units' presets to the code mod, which applies them as ReMixed does whenever a unit's stats are worked
  out. Seen on the PC: Hirame Dead as the rescue begins, Treasure Hunt's chest and its Rogues immune to Invite. Not
  ported: their tints (dark, gold, grey, bronze; the art port). Since 2026-11-12 the remaster's own battles that take
  ReMixed's units get their presets too: Marach lies dead on the Rooftop of Riovanes as ReMixed's corpse, on his usual
  sprite slot (Luso has his old job and slot, for Luso's own art), and Gafgarion at Golgorand and Lionel's gate has
  ReMixed's immunities. Not seen in the game yet.
- [x] Weapon skillsets and monster lists (2026-11-25): Magic Blade, Spell Strike and Fellblade use the remaster's
  ordinary list and action path because it has no type-5 handler. Their targeting calls Attack's weapon range and
  area; their queued CT is zero, and their selected ability runs ReMixed's MA and weapon-power strike formula.
  Monster Skill and ReMixed's eight monster lists use the remaster's monster-list type 6. Elemental is ordinary
  instead of terrain substitution. Spell Strike's list, weapon targeting and a Fire strike were checked in a PC battle.
- [x] Some story battles skip the level options (2026-11-12): three of ReMixed's story events set their units up with
  the Enemy Level Boost, Enemy Job Settings and fixed-or-minimum levels off. Only one of those battles is in the
  remaster's story, the opening battle at Orbonne; its units ignore those settings now. The other two are battles of
  ReMixed's own in scenes the remaster plays without one. Self-tested offline.
- [x] The Argath campaign's way to its end (2026-11-12): roads on the world map where ReMixed shows them and the
  remaster doesn't (from Mandalia, where the campaign starts the party, on to Eagrose, then back to Gariland), the
  last battle's own conditions (it had none, so it couldn't end), and its last two hand-offs (on to the final battle,
  then back to the world map after the ending, where ReMixed's post-game rooms would go). The build walks the whole
  campaign now and stops on anything that would block it. Not seen in the game yet. *medium*
- [x] **The Depths of Murond post-game hub** (2026-11-15; ReMixed events 0x0A2 and 0x0A3): after ReMixed's final
  battle and ending, both the Argath campaign and Hirame's chapter-3 branch now open its welcome and credits, then
  its Completion Points rooms on map 116. The two events and their text use the free scenario numbers 0x1B2 and
  0x1B4; their self-return, New Game+, Continue+, regular ending and world-map exits are kept, and Reis's stat- and
  ability-preserving Morph changes her job without the event instruction the remaster port lacks. The build's offline
  campaign walk reaches the hub and its world-map exit. Seen in the game through the main hub, Spend CP, its named
  unit picker and a unit's upgrade menu; both story entrances, completing each kind of purchase and each exit still
  need an in-game pass. *large*
- [x] The Depths of Murond after the main story's ending, and again from the taverns (2026-11-28; a tester asked
  where it was). Until now only the Argath campaign and Hirame's chapter-3 branch led there, and once you left you
  couldn't go back. Now the remaster's funeral goes on to the Depths' welcome and credits as ReMixed's does, and the
  remaster's staff roll and clear save come from the Depths' Regular Ending, as on the PS1. After the first visit
  the Tavern's Missions list the Depths of Murond and the Lion War's credits, as ReMixed's Bonus Content does;
  choosing one asks "Go there?" and it starts as you leave town, with Leave in its menu in place of New Game+,
  Continue+ and Regular Ending. Seen in the hidden PC game (2026-11-28): the funeral on to the Depths, its menu
  with New Game+, Continue+ and Regular Ending, Regular Ending on to the remaster's epilogue and staff roll; the
  posting, its "Go there?", the Depths from it with Leave in its menu, and Leave back to the world map
  (`tests/quick/depths-from-funeral.txt`, `tests/quick/depths-posting.txt`). Found on the way and fixed: the
  Depths' Formation went on to the remaster's own Tchigolith Fenlands scene afterwards instead of back to the
  Depths, as ReMixed's way of queuing the next scene kept ReMixed's numbers (the Treasure Wheel's way back to the
  tavern had the same fault); now it comes back to the Depths. *small*
- [x] The Depths of Murond's Learn Abilities buys the ability (2026-12-20; a player on 0.9.117: "purchase abilities is
  not working", only Recruit Special Units did anything). Choosing an ability did nothing at all: no CP taken, no
  message, nothing learned, because the shop looks the ability up in the unit's jobs' skillsets and the port never
  gave it the skillsets to look in. Now it finds the ability, takes its CP, says "Success!", and the ability is
  learned; bought again it says "You already have this!". It was the only one of ReMixed's events that reads the
  skillsets so. Seen on the laptop 2026-12-20 (`tests/quick/depths-learn-abilities.txt`): Shadowbind bought for
  Ramza for 50 of 200 CP, "Success!", learned in his Thief abilities, and "You already have this!" the second time. *small*
- [x] New Game+ and Continue+ from the Depths of Murond, as often as the story is finished (2026-12-02; a tester
  asked whether New Game+ could be looped, and its author answered that both loop without end on the PS1). They do
  here too: both are in the Depths' menu every time the ending brings the party there (the tavern's posting has
  Leave in their place), once the next item's fix is in: until then the ending often never reached that menu. Continue+ puts the party back on the world map at Dorter with the final sequence ready to
  start again at Orbonne, and New Game+ starts the story over with the party and its goods kept. Three things the
  Depths' New Game+ missed in the remaster, fixed: the remaster wasn't told it was a New Game+ (so chapter 1 would
  have put the starting potions and other consumables back to their starting counts and had the starting recruits
  join again, the saves weren't marked, and 1-A's knights didn't get their New Game+ levels), a unit in a big
  party's later slots that was out on an errand stayed away, and hidden items already found stayed found. Seen on
  the laptop, on a first game and on one that was a New Game+ already: Continue+ back to the world map with the
  ending's start at Orbonne ready; New Game+, "Are you sure?", Yes, and the opening at Orbonne with those three
  done (`tests/quick/depths-new-game-plus.txt`). Not seen in the game: chapter 1's join in the second story (read
  in the remaster's code: it keeps the party's goods once the mark is set, as after its own New Game+). A save
  that took the Depths' New Game+ on an older build stays unmarked. *small*
- [x] 1-A's offer in a New Game+ from the Depths of Murond (2026-12-04; a tester on 0.9.84: at chapter 1's end, after
  the save screen and the roster, the scene began dark, faded out and chapter 2 came, with no offer). The Depths' New
  Game+ kept the Depths' own record (the clears counted, ReMixed's Extra Options), and with it ReMixed's events took
  the ways ReMixed keeps for its own replays: no explanation, and 1-A turned down at once for a party of 19 or more.
  The story's events now see a New Game+ from the Depths as one from the title (the user's choice: "Same as title
  NG+"); only the Depths and its welcome, with the credits' skip, still read that record. Seen on the laptop with a
  party of 19 or more: the explanation, the question at Orlandu, and each answer (chapter 2, or 1-A on to Zeltennia)
  (`tests/quick/chapter-1-offer-depths-loop*.txt`). *small*
- [x] The ending going back to the world map instead of on to the Depths of Murond (2026-12-02; a tester's New
  Game+ clear: after the credits they were on the world map with Orbonne gone and nothing left to do, with no New
  Game+, Continue+ or Regular Ending, which is why they asked whether New Game+ could be looped). The Depths tell a
  visit from the tavern's list from the ending's own by a mark: from the list they show the credits unasked, go
  back to the world map and offer only Leave. ReMixed's funeral takes that mark off; the port plays the remaster's
  funeral, and the mod's own step for it waited for a moment that never comes (the game sets the funeral up under
  one scenario number and plays it under the next). So once the tavern's scene or one of the Depths' postings had
  been used, the ending never reached the Depths' menu. Fixed: the mark comes off as the funeral sets up and as its
  scene loads. A save already left on the world map that way now has the Depths of Murond and the credits in any
  Tavern's Missions, whatever is unlocked, and they open as the ending's own visit, with New Game+, Continue+ and
  Regular Ending. Seen on the laptop (2026-12-02), on a game that was a New Game+: with the mark left on, the
  funeral started as the story reaches it took it off, and the ending went on through the welcome and the credits to
  the Depths' menu with New Game+, Continue+ and Regular Ending
  (`tests/quick/ending-to-depths-from-the-menu-flag.txt`); a save in that left-behind state took the Depths of
  Murond from a Tavern's Missions and got the same menu (`tests/quick/depths-posting-ending-left-open.txt`); and
  the ordinary posting still opens with Leave (`tests/quick/depths-posting.txt`). Not seen in the game: the posting
  listed in a first game that never reached the Depths (the offline check has it), and the whole ending played from
  the final battle. *small*
- [x] The Depths of Murond's windows gone before they could be read (a tester on 0.9.64 and 0.9.65): the first-clear
  bonus flashed by, "200 CP" flashed at every change of menu, and the sale's summary showed with its numbers blank.
  ReMixed puts every Depths box where the remaster draws none, so they all went to its narration layer, which closes
  as soon as the text has typed. Fixed (2026-12-02): its notices (the first-clear bonus, the Forbidden Tome's modes,
  "Can't Morph right now.", the level and CP notices, "Success!") are framed boxes at the top that wait for a press,
  and the CP box, the chosen unit's box, the sale's summary and the Morph and Transmigration descriptions stay above
  their menu until it's answered, as on the PS1. The summary reads "CP: 200 to 230" (an arrow on the PS1), and a menu
  under a box of more than three lines now goes below it instead of under its last lines. Seen in the hidden PC game
  (`tests/quick/depths-notices.txt`). Left as it was: the zodiac chart beside Change Zodiac Sign. *small*
- [x] The Argath campaign's guests from a new game (2026-11-12): its battles and scenes take Delita (and Algus in two
  scenes, Alma in the final battle) as guests the story saved, which from a new game nobody had saved, so the second
  battle had an empty unit where Delita stands and crashed as it began (the regression pass). On the PS1 ReMixed makes
  him from his battle data, and the port does too now; the build's walk of the campaign checks it. Not seen in the
  game yet. *small*
- [x] Algus as your own unit in the Argath campaign's first battle, as on the PS1 (2026-11-15): 0x006's entry keeps
  ReMixed's load-from-roster and player-control bits. Because the remaster normally searches only guest slots for that
  load flag, the unit-maker bridge presents the Algus whom the opening swapped into roster slot 0 there temporarily,
  relinks the made battle unit to slot 0, then restores the guest slot. His menu, EXP, JP and battle-end write-back
  therefore stay with the campaign leader. Self-tested offline; not yet seen in the game.
- [ ] Six deployed units in three Zalbag and Algus battles (events 0x0FF, 0x100, 0x101: two groups of 2 and 4). The
  formation screen keeps how many were deployed (var 0x52, vanilla's too), and ReMixed's battle setup places up to
  nine of them where vanilla placed five; no other battle deploys more than five. Whether the remaster's setup takes
  a sixth isn't known yet. *small*
- [x] Move-Find's rare items locked until a story point per map (2026-11-12): before ReMixed's point for a map (the
  story progress against its table), a hidden item's panel gives its common item, and that find uses the rare one
  up for good, as in ReMixed. 92 maps have a point. Ported offline and self-tested; not seen in the game yet.
- [ ] Two abilities ReMixed turned into others (0x088, 0x0F8). Their combat formulas are ordinary/available, but
  handing them out is still deliberately blocked: ReMixed's 0x088 name is blank or undecodable in its source list,
  and 0x0F8 uses an animation tuple the remaster has no existing equivalent for. Substituting the remaster's old
  name or animation would expose a different-looking ability, so this needs a chosen replacement name/animation or
  new presentation support rather than a mechanics patch.
- [x] Unlock all jobs (2026-11-15): it widens which jobs generated enemies pick at random when either of the low two
  bits in var 0x6C byte 2 is set. Event 0x0A3, the Completion Points room restored by the port, carries those flags;
  the random-secondary hook now lends the remaster's picker ReMixed's 0xFEFFFF all-jobs mask for that pick and restores
  the unit's actual unlocked mask afterwards. Self-tested offline; not yet exercised from the room in game.
- [ ] Dispatch Missions (redesigned 2026-11-17, needs a Deck play-through): the faithful PS1 event-menu port was
  retired after repeated input lock-ins and crashes. The Tavern keeps its native Rumors and Errands entries, every
  one of its 96 errands, and its history. The extra "Dispatch Missions" Rumors posting opens a separate view using
  the remaster's controller navigation, roster picker, cancellation, time away, recall, and reports. From 0.9.7 its
  virtual catalog restores all 92 Propositions, four repeatable Jobs, all seven Special Training courses, and the
  current monthly Contest; active groups stay visible for reports and Recall. The menu follows the PSX hierarchy:
  five main choices, six Proposition kinds, then the first story-eligible set not yet completed; Back returns through
  each parent screen. Since 2026-11-20 it follows ReMixed's own rules (read again from its tavern's events): its
  prices, days, group sizes and odds; reports that pay ReMixed's gil and JP, its treasures, wonders and items, and set
  EXP to 99; the Brave and Faith courses' steps (to 80 and 20); Training's up to 3 levels toward the party's highest;
  Retraining's new stats at the party level; Transitioning's abilities and gear off. Seen in the hidden PC game for
  each course, a Job, a Proposition and a Contest (2026-11-20); the rest not yet in the
  game. Existing
  records recognizably made by the retired screen are recalled before the native day step sees them. The native
  Profit scan is bounded to its original 96 rows while the appended text table is active, avoiding event-variable
  ids beyond the engine's 0x3BF storage limit. Seen in the hidden PC game (2026-12-01,
  `tests/quick/dispatch-level-training.txt` and `dispatch-level-retraining.txt`): David rose from level 7 to 10,
  and Retraining replaced deliberately inflated raw HP with the current job's rebuilt value.
  The original faithful-port work below is retained as history and as a source for later mission-data improvements.
  ReMixed's original system bought Propositions of six kinds in sets and sent groups of up to three on them, with
  odds from the units' levels,
  Brave or Faith and jobs. It also has repeatable Jobs, Special Training (Brave, Faith, levels, gender), a Contest
  each month, and Recall. Groups come back after some days or a won battle, with gil, JP, items and treasures. In
  ReMixed you reach it from its mission list and its pre-battle menu; the port would post it in the taverns like the
  missions. The original five-phase plan is in analysis/dispatch-missions-plan.md. Its old decision to replace the
  remaster's Errands was superseded by the additive 0.9.6 design above. Read (Phase 0): the remaster keeps vanilla's errand records, day step and nibbles, so the
  tavern's groups go where its errands are. Built (Phase 1): its events run in the remaster, with their menus' rows,
  names and prices filled in as they show; seen on the PC, from its menu to Mining's first set, its prices and
  missions, and out to the world map. Then (Phase 2, in part): a group sent out, kept in the save, and the tavern's
  menus and boxes drawn as ReMixed's; a won battle brings groups home, and a Job's report pays (2026-11-12, seen on
  the PC). Posted from 2026-11-12 with a mission's reports (not seen in the game yet). From 2026-11-15 the remaining
  Special Training/Contest data paths are implemented too: job levels and live JobData (including relocated Bard and
  Dark Knight rows), mapped roster and battle stats, Transitioning writes, and the level-change routine. Formation
  and Eureka's Treasure Wheel are wired back to the renumbered tavern but still need their in-game runs. Entry from a
  battle's formation screen remains a separate Preparation Menu problem: leaving and resuming an arbitrary formation,
  especially a random battle with no scenario to return to, has no port mechanism yet. *large*

## Testing

- [x] Be A Beta crashed, and so did every mid-battle autosave of it (a tester, 2026-12-22: the crash came as the
  auto-played Ramza moved). Three units were treasure chests (the chocobos), and a battle continued from a save shows
  each unit's status again, so three chest sparkles started at once; that effect keeps its particles in one list
  shared by every copy (with two other effect kinds), so each copy drew them all, the frame's draw list looped and
  the game wrote past its 2 MB command buffer. Two bodies turning to chests in the same tick do the same in play.
  Built 2026-12-23 (`Patches/SharedEffects.cs`): one effect of those kinds at a time, the others skipped. Seen on the
  laptop with the tester's save (`tests/quick/be-a-beta-resume.txt`): two sparkles skipped, no loop, the battle on to
  the party's turn; before, a crash 12 s into every load.
- [x] In Be A Beta, Drazureal stood where nothing could target him and never moved; only counter-attacks hurt him
  (the same tester's report, 2026-12-22, in the bug doc under "Be a Beta"). The mod had put him on one of the pillars
  beside the testers' rise, a tile no unit can stand on. Built 2026-12-23: he starts on the rise's walkway instead,
  north of OronJoker, where the party can reach him, and the build now refuses a tile no unit can stand on. Seen on
  the laptop (`tests/quick/be-a-beta-drazureal-target.txt`, 2.5 minutes): a Fire from the party hits him on his tile,
  and on his own turn he moves off it.

- [x] No unit could master the Thief, Time Mage, Monk or Summoner, nor Ramza his own job (a tester's report,
  2026-12-03). ReMixed puts an enemy-only ability in each of those lists (Shadow Stitch, Teleport 2, Stop Bracelet,
  Non-charge, and its enemies' Ultima and All-ultima for Ramza) that nobody can buy or learn on hit. The PS1 has no
  mastery, so in ReMixed they block nothing; the remaster calls a job mastered only when every ability in its list is
  learned, these too. Built 2026-12-03: mastery now leaves out what nobody can learn. Zodiac and Ultima, learned by
  being hit, still count, as in the remaster. Seen on the laptop (2026-12-03, `tests/quick/job-mastery.txt`): with
  only that ability unlearned, the Thief and Monk show the mastery stars in Ramza's job menu and the game's own
  mastery test passes all four; the Knight with everything learned still has its stars and the Archer one short
  doesn't; the Summoner without Zodiac isn't mastered.

- [x] Random/ReMixed battle results retain the battlefield (fixed and seen on the PC, 2026-11-17). Generated battle
  exits had jumped straight to display state 7, which tears down the map, so the results UI appeared over black as
  soon as the final enemy fell. They now run the stock state 2-6 sequence before the roster writer. A Mandalia
  victory showed “THE ENEMY IS VANQUISHED”, Spoils of War and gil over the still-rendered battlefield.
- [x] The end of chapter 1 offered a save before the 1-A / chapter-2 decision (built 2026-11-17). It never did: the
  screen it called up is the remaster's battle objective banner, taken out 2026-11-29 (the item in Open).
- [x] Luso's Mandalia/Araguay return scenes defer their roster writer to the scene's join (2026-11-17). This was
  meant to let the remaster's join screen show him, but the join it used then never shows one (found 2026-11-18, when
  Boco was reported joining with no screen); the scenes keep ReMixed's own join now, which does (Reported by a
  player, above).

- [x] Retest Luso's Mandalia encounter from the choice through combat and recruitment (fixed and seen on the PC,
  2026-11-15): scenario 0x7B hands to split battle 0x34D and its formation screen appears. The split originally reused
  the scene's ENTD carrier, retaining scene state: Ramza appeared as the guest, Luso and all nine enemies were absent,
  the plain-victory condition fired, and event 124 ran over a black screen. The battle now has a distinct carrier and
  setup receives ReMixed's inclusion flags 0xC1-0xCC before it prepares Luso and battle ids 0x80-0x88, then the opening
  visibly activates that prepared cast. A first fix used AddUnit without the pre-setup flags: the
  units fought, but unloaded graphic resources made the monsters invisible and made Luso draw as Ramza. Pre-setup
  construction followed by activation initializes graphics, placement and turn state together; the activation must use
  immediate-visible mode because the source scene's hidden additions were already revealed before this fresh battle.
  Carrying hidden mode across the hand-off left portraits and HP bars but no monster models. Raw unit-id restoration did
  not initialize the actors and crashed at a turn start. In the harness the
  fight waited for all nine enemies to be defeated, ran recruitment once, put Luso in roster slot 3, and returned to
  the world map without a new crash. The build audits all seven generated direct scene-to-battle hand-offs for distinct
  carriers, and the staging audit checks AddUnit groups in every generated upgraded event. A later Deck report
  (2026-11-16) found the split carrier still retained the opening scene's data-built Ramza (battle id 0x90), so the
  formation deployed the player's roster Ramza alongside a second guest Ramza in a corner. Split 0x34D now omits that
  scene-only record; recruitment resolves actor 1 to the deployed Ramza. All seven scene-to-battle carriers are also
  audited for any retained data-built Ramza. Seen in the hidden PC runtime with the same one-unit formation: only the
  roster-backed Ramza was present, Luso and all nine enemies remained, event 124 completed, Luso joined roster slot 3,
  the game returned to the world map, and no crash was logged. A second Deck report exposed a black map and blank
  Luso/Ramza boxes on Luso's first turn. Two independent hand-off bugs were fixed on 2026-11-16: the direct split now
  fades the opening scene's full-screen colour away, and every generated text event is removed from any stock
  ScenarioId row before receiving its own. Battle 0x34D had been claimed both by stock row 1813 (unrelated
  Orlandeau/Folmarv text) and ReMixed row 5140, so its correct line ids resolved against the wrong file. The ownership
  audit found the same latent collision at 0x375 and 0x376 (Hirame/Wright) and now requires one owner for all 122
  generated text events. Seen in the hidden PC runtime: map 85 remained drawn and Luso's message 51 and Ramza's message
  52 both showed their full text during combat. Recruitment event 124's later message 49 is now an exact harness
  checkpoint: it skips combat, queues phase 5 through the real condition walker, and captures that runtime message.
  The checkpoint exposed and then verified fixes for two enhanced event-art failures: 0x10's private alias originally
  sampled the unit sheet (split body parts), then its PSP texture number selected an unrelated palette companion (black
  silhouettes). The final frame has the visible Mandalia map, coherent coloured actors, Luso's full line, and no game
  crash. A 2026-11-16 hidden real-victory pass then captured natural recruitment messages 30/35/40/45/49 and the
  post-event frame: the map stayed rendered throughout, the actors' poses remained coherent and coloured, and no crash
  was logged. This is the 0.9.4 regression gate; a Deck retest remains useful.

- [x] Play battles and watch the ported rules (looked at 2026-11-12): the test mode's reports hold 35 battles played
  on the Deck (2026-11-04 to 11-07) and 60 run on the PC (to 11-11), with no errors. Seen at work there: ReMixed's
  formulas (the gun skills, the stat Breaks, Focus and the other stat raisers, the weapon skills, Gil Taking), Counter
  Steal (a counter that took gil and an armor), the monster reactions by family, Banditry's back attacks, First Move
  and Move-MP Up, knockbacks, Move-Find's finds, the Nemesis System remembering names, strikes reaching bodies, the
  level scaling, the EXP and JP rates, Two Spells' lists and the unlearning screen. The items below are what the
  reports haven't shown.
- [ ] The Argath campaign from its start to its end, in one run (for the regression pass; not seen in the game yet past
  its battle in the woods). Turn on Argath campaign under Configure Mod (Story) and start a new game: the chapel at
  Orbonne goes on to Algus's ambush in the tunnel (seen again on the PC, 2026-11-12, where the tunnel scene showed
  black figures the PS1 doesn't have: its 0x1B event graphic now uses ReMixed's redraw in a private slot, built
  2026-11-15 but not seen in the game yet; Argath's second battle crashed as it began: Delita's empty unit, fixed
  offline the same day). Seen on the PC after the fix (2026-11-12, late): Delita beside Algus in 0x006's battle, which
  plays through to Argath's introduction (0x007), back on the world map at Mandalia with the road on to Eagrose drawn,
  as on the PS1; then Dycedarg's scene and the bridge scene at Eagrose (0x008, 0x105, started there by the harness, as
  the PC can't travel the map), back with the story at 4. 0x00A's formation screen has Ramza kept out, and it won't
  commence: "Ramza is required but has not been placed." (Story port progress), so the run stops there. Still to watch
  for: the road back to Gariland (drawn at Eagrose, where the harness's start didn't take the party); each later
  battle's formation screen; the three Hokuten battles before Fort Zeakden, each with two groups (six units deployed in all);
  the last battle at Fort Zeakden ending both ways (won: on to the final battle; Algus falls and gives up: the
  remaster's end of chapter 1, with Ramza back at the head of the roster); the final battle, the ending, and the world
  map after it. Since 2026-11-13 its battles write their units back at their end, as ReMixed's do: Delita joins once
  after 0x006's battle, and the EXP and JP its units earn stay. *large*
- [ ] ReMixed's characters in the story characters' second sprites (built 2026-11-12, not seen in the game yet), beside
  ReMixed on the PS1: Ashley's sprite and face, in the Lich's battle (2026-11-12) and in her scene after it
  (2026-11-13), are seen on the PC beside the PS1; still to see: ReMixed's others drawn with its art where its own
  battles bring them (the ones in Gafgarion's, Rafa's, Celia's and Lede's seconds, the
  tutorial's and Poeskas Lake's slots, and its Bard's look); and the remaster's characters as before, sprites and
  faces (Agrias, Rafa, Celia and Lede keep theirs): Agrias as a guest in chapter 2 (Orbonne,
  Dorter, Zeirchele, Zaland, Bariaus Hill), leaving at Lionel and back for good at Bariaus Valley; Rafa as a guest at
  Riovanes and back after the rooftop; the enemy Gafgarion at Golgorand and Lionel's gate; Poeskas Lake's undead; a
  save from before with Agrias as a guest. Seen on the PC (2026-11-12): Golgorand's Gafgarion on his own sprite set,
  as the remaster's hooded Executioner. The guests need a save from chapter 2 or 3 with them in the party; the PC's
  test save is from chapter 1. *medium*
- [x] Ashley joining after her scene (fixed 2026-11-13): in ReMixed the Lich's battle has her as a guest it saves,
  its after-battle event writes the battle's units back into the roster (which puts her in a guest place), and her
  scene takes her from there and has her join. The port skipped that after-battle event, so the battle never wrote
  her back: her scene found no guest, left her a black figure with no face, and nothing joined (seen on the PC,
  2026-11-12, and 2026-11-05 before that). The Lich's battle now writes its units back as that event does before
  going on to her scene. Seen on the PC (2026-11-13), beside ReMixed on the PS1: her card in the battle says Ashley,
  Riskbreaker, Lv 25, Guest; after the battle she's in a guest place of the roster; her scene shows her own sprite
  and face; at its end "Ashley has joined your party" at Lv 25 with the battle's EXP kept, as the PS1's "JOIN UP!"
  shows, and she's in the party on the world map. The remaster shows its own join screen where the PS1 shows her
  status, and its pedestal draws Ramza (below, under the display port); the PS1's "Bonus Money" after the battle
  isn't shown (event 8's results screens aren't run). *small*
- [x] ReMixed's battles keeping what they leave behind (built 2026-11-13). Seen on the PC the same day, beside ReMixed
  on the PS1: a unit's EXP and JP set in the middle of a battle are in its roster record after it, in a mission
  (Desert Minefield, on through the Treasure Wheel to the world map) and in side chapter 1-A's battle with the six
  mages (written back as it's won, then its scene after the battle, then the world map with 1-A's story on). On the
  PS1 ReMixed's after-battle event writes them back at the same points (the Lich's battle before Ashley's scene, 1-A's
  rescue before its scene). The test mode's report now counts both battles as won (before, ReMixed's battles never
  reached the battle end). The Argath campaign's battles are left to its own run (below). *medium*
- [ ] The formulas ReMixed rewrote in place (2026-11-12, self-tested offline): Repeating Fist's damage (a trace line
  "formula 0x32"), Wish on an ally (the caster loses a fifth of its Max HP), Lava Ball curing its user, Seal Evil on
  an Undead or Blood-Sucked enemy, a Knight with Momentum breaking an item (the target knocked back), and a Counter
  Steal (its steal's YA is twice X).
- [ ] The dispatch tavern's last changes (2026-11-12, built and checked offline, not seen in the game yet): its
  posting among the Rumors ("Dispatch Missions", from Chocobo Defense's unlock) and going there on leaving town; a
  mission's own report (Propositions, then a group back: "Here's the info on Mission N" with the report under it, as
  on the PS1); Special Training's and Contests' description boxes; the rewards' job names in red, and a row for each
  unit of a group of two or three; Contests reading the units' job levels; the remaster's own Errands list empty in a
  town tavern ("No errands available."); and a group's days passing on the world map. Seen on the PC already: only
  Ramza at the counter while the unit picker is up, and a won battle bringing a group home. Compare each with
  ReMixed on the PS1 (work/psx/run/shots rmg-* for a mission's report). Seen on the PC (2026-11-12, evening): a Job's
  report with the job's name in red ("Mining", "Geomancer JP:"), as on the PS1; a mission's report for a group of
  three back from Mission 17 (the list, "Here's the info on Mission 17: "Abandoned Mine Expedition"", what the units
  earned and the gil, then a box per unit with a red row for each job's JP, two boxes up at once, and "That's all of
  'em"; the PS1's reference is a group of one). Not right yet: the mission's report under its line, and Special
  Training's and Contests' descriptions, show as bare text over the scene, with no box, and go before any press,
  where the PS1 puts them in a box under the Tavernmaster's line until a press (work/psx/run/shots rmg-00080,
  rgp-vt-*); Special Training costs 300 gil there and 100 in the PS1's save. Since (2026-11-12): those boxes framed
  in the bottom window under the Tavernmaster's line, closed after their press; seen on the PC the same evening for
  Mission 17's report and Valor Training's description, each in its box until the press. Not right yet: the box
  shows four lines and the PS1's fifth is missing ("There was more to it than we'd imagined!", and Valor Training's
  "But overcoming your fears can be hard without the proper conditioning.", its red words with it). Since: those
  lines are no longer cut into pages, so the box holds all of them (up to seven); seen on the PC (2026-11-13, the
  spot check) for Mission 17's report, all five lines in one box ending "There was more to it than we'd imagined!",
  as on the PS1. The 300 gil is ReMixed's own price for the save's later story section (prices rise with it, 100 to
  15,000; the harness sets it to 5, the PS1's save is earlier). Still to exercise: save/load and days from a town;
  Valor, Detection, Theology and Evolutionary changing Brave/Faith; Transitioning changing gender/job/equipment;
  all three Contest placings and JP; Formation
  returning to the tavern; and Eureka's Treasure Wheel returning to the reports. The Errands, posting and days need
  a town's tavern (travel on the world map), which the PC's runs didn't reach yet. *medium*
- [x] The test mode's RecordAndAutoBattle: the AI plays your units. Seen on the PC (2026-11-05) once the control bit
  is cleared in the base team (+0x1EE) as well as the current one (+5); with +5 alone the units stayed the player's.
- [ ] Evasive Stance after moving (asked from the Deck, 2026-11-07): it ends the turn, as Defend always has; ReMixed's
  "doesn't consume Act" ("next turn comes sooner") means the turn's end counts it as not acting. To check the unit's
  CT after a move and Evasive Stance against a move and Wait.
- [ ] The ReMixed tab of Settings with a controller on the Deck (Y, the Options tab, Settings, RB to the last tab):
  pick a group, change an option, leave and come back, then see it at work in a battle. Restore Defaults there
  should put the shown group's options back to the mod's settings (the PC's test run couldn't open its question).
- [ ] Reveal Treasures on two buttons instead of a question (asked 2026-11-29, built the same day): the formation
  screen no longer asks the price as it opens. Holding L1 and R1 together (LB and RB, the Deck's bumpers; Q and E on
  the keyboard, the keys that turn the map) on the screen asks it, in the same box as before. The screen's button bar
  shows the two buttons' icons with "Reveal Treasures", beside "Commence Battle". A map paid for before, or with its
  rare items found, still shows its items as the screen opens, with no buttons. Seen on the laptop the same day
  (`tests/quick/reveal-treasures-buttons.txt`, a Mandalia random battle): "Q E Reveal Treasures" bottom left on the
  bar, no question as the screen opened, Q alone turning the map with nothing asked, Q + E asking (declined, then
  asked again and paid), ReMixed's four arrows standing. Still to see: the Deck's bumpers; the hint in the bar's
  other layouts (six of them get a slot the game didn't have, among them two groups with Commence Battle); the
  question not coming up while a unit's list or "Commence battle?" is open. The first of the two still turns the map
  a step, and the hint shows on every map, also where nothing is hidden. The test harness asks with `--reveal yes`
  (or `decline`). *small*
- [ ] Reveal Treasures' buttons on the Deck were wrong (seen on the Deck on 0.9.55, 2026-11-29): the bar showed the
  game's "dummy" glyph and a B for the two buttons, and L1 + R1 asked nothing (the log had no button held). The two
  actions it used, the map's turns, are Q and E on the keyboard but have no pad button in the remaster's layout. Now
  L1 and R1 are also read as the actions that are L1 and R1 on the pad (and Q and E on the keyboard), and the bar
  shows those, so it should read LB RB on the Deck and Q E on the PC. The build's check passes for the keyboard's,
  the pad's and mixed. Seen on the laptop (2026-11-30, `tests/quick/reveal-treasures-buttons.txt`): the bar "Q E
  Reveal Treasures", Q held as 42 and 226, Q + E as all four and asking, declined, asked again, paid, four arrows.
  Still to see: the Deck's bar (LB RB) and L1 + R1 asking there; its log now says which actions were held. *small*
- [ ] Paying for Reveal Treasures at Lionel Castle's gate, Gaffgarion's last fight, crashed the game (a player on
  0.9.53). Seen on the laptop (2026-11-29): the game faulted the frame after the arrows began, also on a map shown
  for free. The formation screen looks up the sprite under its cursor every frame and reads that sprite's unit
  without checking it. An arrow takes the game's unit loader more than a frame to make, and until it was finished it
  wasn't on the list the lookup passes over. There the cursor starts on a hidden item's tile, so the half-made arrow
  was found and the game read nothing. The same could happen on any map with the cursor on a hidden item's tile as
  its arrow is made. Now the arrow being made is passed over from the moment its sprite exists. Seen on the laptop
  the same day (`tests/quick/reveal-treasures-lionel-gate.txt`): paid at the gate, four arrows standing, taken off as
  the battle began, and the battle going on to Ramza's first line; the Mandalia case (`reveal-treasures-buttons.txt`)
  still passes. Still to see: the Deck. *small*
- [ ] Reveal Treasures with a controller on the Deck: a battle on a map with hidden items left offers the price on its
  formation screen (L1 + R1 ask it, from 2026-11-29); A and B answer it (the PC's run answered with the keyboard), Yes stands ReMixed's arrows
  over the hidden items until the battle begins, and a later battle on that map shows them without asking, the gil
  still paid (on the PC, 2026-11-12, a second Chocobo Defense after the first was won asked again, its gil back as
  before paying: the battle's start put the payment back; the fix that keeps it was seen working on the PC in the
  regression pass the same day).
- [ ] Fast-forward as a toggle on the Deck's controller (asked 2026-11-18): with the mod's Fast-forward setting at
  Toggle, a press of the fast-forward button should turn it on and leave it on after it's let go, until the next press;
  the faster speed is that button held with another (the pad's 0x1E). Seen on the PC the same day with the keyboard
  (Araguay's battle, the hidden harness, the speed level read from GlobalWork): Ctrl turned ×3 on in the battle and in
  its opening scene and it stayed on after the key was let go; 5 switched to ×5 and Ctrl back to ×3; Ctrl turned it
  off, in the battle and in the closing scene; one turned on in the battle went on into the closing scene (×3 after
  the scene's own couple of seconds, as when held). A press in the second or so between a battle's states, when the
  game has no fast-forward, now waits for it (one was lost before). The setting is on the ReMixed tab of Settings too
  (its last group, Controls: Fast-forward, While held or Press on, press off), kept in the mod's settings for every
  save; seen on the PC: set there it went into Config.json at once and Ctrl toggled in the next battle with no restart.
  Still to see: the controller (the harness's LT and RT aren't the fast-forward button, game button 0x12), and the
  game's own Fast-forward option at Off.
- [ ] Random battles field one unit a tile (asked from the Deck, 2026-11-11: two monsters on one tile at Mandalia
  Plains): ReMixed's random-battle event took the unit flags an earlier battle had left set, and added the units
  of that battle's slots onto tiles the game had filled (analysis/remixed-event-opcodes.md, "Flags 0xC0–0xCF").
  It clears them first now. To see on the Deck: a few random battles in a row, on different maps.
- [ ] A battle resumed from its autosave keeps its enemies as saved (asked from the Deck, 2026-11-07): their HP went
  back to full, as Improved Level Scaling's re-run rebuilt them again at the first countdown (the Deck's test mode,
  Record, re-runs it every battle; its log showed the loaded enemies redone 4 → 4). The re-run now skips a battle set up
  without the formation screen. That test missed (a player on 0.9.98, 2026-12-09: an enemy's HP back to full by its
  turn; the hidden PC game's log, 2026-12-07, has the re-run after "a battle resumed from a save"), so now it skips a
  battle read from a mid-battle save (Patches/SaveFiles.cs). The same save now keeps the mod's own battle state: a Two
  Spells caster's second spell, gear broken or stolen in the battle (and the Den's stock), First Move's turn counts,
  the unit presets (`tests/quick/midbattle-save-mod-state.txt`). To see on the Deck: load a mid-battle autosave with
  hurt enemies, a second spell charging and a piece of gear broken.
- [x] ReMixed's characters' faces (built 2026-11-12). Seen on the PC the same day: in 1-A's rescue, Hirame's own
  purple-haired portrait in her speech box where a boy's showed, as on the PS1; Luso's at Mandalia (red cap) where
  Malak's showed; the Lich's in his lines and on his unit card at Zeklaus; Ashley's in her lines and on her card in
  that battle. The uncompressed pictures load and show. The rest is the next item.
- [ ] The faces not seen yet: Hirame's unit card (her revival plays the way where she lives again, 2026-11-13), the
  Dark Crusaders', a Lamia's and a Tonberry's, each beside ReMixed on the PS1. *small*
- [ ] The Fort Zeakden branch from a save where Hirame lived: its tavern rumor appears from chapter 3, names Hirame
  and Wright on their unit cards, disappears after the battle, and the whole branch plays through beside ReMixed on
  the PS1. *small*
- [x] Luso's in-battle Mandalia lines (fixed 2026-11-16): the hidden PC runtime showed Luso's introduction and Ramza's
  answer on the drawn map, with event 845 reloaded for its text and a unique ScenarioId owner.
- [ ] Algus's "Reinforcements? Thank God!" in the Argath campaign's second battle, beside the PS1. *small*
- [ ] Two Spells: a Calculator casts two cheap spells in one turn (Act stays open after the first), the second
  fires right after the first, and an enemy Calculator casts each spell twice.
- [x] Two Shots: an Archer queues it twice in one turn and both shots fire, the second right after the first. A
  player reported only one firing (2026-11-18): the second shot replaced the first whenever the unit had already
  moved, which a Charge always counts as (a Calculator's second spell after moving too). Fixed the same day and seen
  on the PC (tests/quick/two-shots.txt, the turn's two shots chosen by the harness's act): the second goes to the
  slot as the turn ends, the unit keeps Charging when the first fires, and the second fires on the next tick.
- [x] The Knight's Rends inflicted statuses (a player's report, 2026-11-19: a second Rend Helm on a helmetless
  target dealt damage and silenced; a Rend Armor turned a unit into a frog). ReMixed keeps an equipment slot number
  in the Rends', Steals' and Mighty Sword's status byte for its own slot pick; the remaster picks the slot by the
  ability's id but reads the byte as statuses, so the preview listed added effects and a Rend with nothing to break
  inflicted them. Those 13 abilities now keep vanilla's byte. Seen on the PC (`tests/quick/rend-helm-statuses.txt`):
  Rend Helm on a chocobo, with no helm to break, hit with the action's status set 0 and added no statuses.
- [x] Elemental Strike aims at range 7 with its own preview. A player reported it as a melee ability with a 0% hit
  chance (2026-11-19): the battle menu still handed Geomancy's choice over as "no ability", for the terrain to fill
  in as in vanilla, so the targeting and the preview were worked out for no ability (the panels round the unit), and
  the command read "Geomancy: " with the terrain's old ability (Chef's Knife, now). Fixed the same day and seen on the
  PC (tests/quick/elemental-strike.txt, through the menus): the command reads "Geomancy" with the
  Geomancer's help, Strike's targeting covers range 7, and its strike lands. The preview's hit chance over a foe
  isn't framed yet.
- [ ] Spot-check: Samurai's Two Hands innate, the four Geomancy abilities (each as chosen, on any terrain), and the
  Dark Knight slot's requirement (Knight 8 and Black Mage 8).
- [x] No "???" in the ability lists (asked 2026-11-12). Seen on the PC the same day: the Monk's Job Abilities and
  learn list in the Job menu (eight actions, Cyclone to Revive; the cursor wraps after Revive, its description
  matching), and View Abilities for the Thief's Steal and for Martial Arts as a secondary (eight each). Still to see
  on the Deck once deployed.
- [x] The learn screen: choosing a learned ability unlearns it and gives its JP back (no dialog, as on the PS1),
  and an equipped one stays. Works on the Deck (2026-11-04), in the remaster's own Job menu, where it took finding
  the ability list's A press; its price shows again after.
- [ ] The party menu: dismissing a monster with a Secret Hunt user in the party adds its item to the Poachers' Den,
  and a job change to Chemist takes off an equipped Throw Item (and to the Mediator, Peacemaker). (added 2026-11-04; needs a save with a recruited monster and a Secret Hunt user).
- [ ] Dragon Tech: a Lancer who has learned Lancet sees Dragon Tech after Jump and can cast it, Jump still jumps,
  and the Lancer's learning screen lists the four after the Jump Range +1s, Lancet at 600 JP. The JP costs are the
  build's first write of those columns, so check the build log too.
- [ ] Cone abilities: a Breath or Elemental Wave can be aimed at a tile off the caster's row and column (but not on
  a diagonal), and the cone points the way of the target.
- [ ] The party menu with a unit away on an errand: it can change equipment but not its job, and whether it can set
  abilities (ReMixed: no). Which menus let it in tells which lock-check caller is which (MECHANICS.md, Job and
  equipment locks).
- [ ] Riding in the battle menu: after boarding, take one mounted Move and use a rider action and a chocobo skill
  (including Choco Cure) in either order. Acting on foot first should leave only the chocobo skill after boarding.
- [ ] Riding: a unit with Pass and Train can stop on an enemy's chocobo and wins it at its next turn (it joins after
  the battle); without them it can't board one. The White Chocobo can be ridden.
- [ ] Move-Find: a unit with Move-Find Item finds an item on a hidden panel, and the same panel gives its common item
  again in the next battle on that map (vanilla: nothing).
- [ ] Move-Find's panels on the Deck and in Midlight's Deep (built 2026-12-03): a unit with Move-Find Item opening
  Move sees the hidden items in its range in yellow (red where there's only a trap), with or without Reveal
  Treasures paid for; the squares go when the range closes and don't show for a unit without it. Seen on the
  laptop the same day (`tests/quick/move-find-panels.txt`, a Mandalia random battle, not paid for): three yellow
  and a red in Ramza's range, gone with Escape, back with Move, gone with Move-Find Item taken off. Still to see:
  the Deck, a real map's own panels (Midlight's Deep), and stepping on one (the item found, the square gone once
  both its items are taken). *small*
- [ ] Errands: a special character or a guest sent on an errand comes back, and the errand reports as usual.
- [ ] The Nemesis System: after a won battle with a downed (not finished off) generic enemy, an enemy a few battles
  later has that name. The save's variable it uses is free: none of the remaster's 1,061 event scripts touches it
  (checked 2026-11-12), nor vanilla's events.
- [ ] The roster takes more than 24 units (the remaster's code allows 50; one guide says 24).
- [ ] Dark Knight: a man and a woman with Knight 8 and Black Mage 8 can become a Dark Knight, its list shows Night
  Sword, Dark Sword and the rest, and it can equip katanas; the Bard sings ReMixed's songs and men still can't be
  Dancers. Check whether the remaster asks more of its Dark Knight than the job levels. Waits for the job menu (above).
- [ ] Bonus EXP & JP on Victory (set it to Both): after a win each unit is a level up with its stats grown and has
  the JP in its job; after a loss and a retry, nobody got anything.
- [ ] Stolen equipment: an enemy Thief steals a party member's weapon or armor; after the win it's back in the
  inventory (and the battle-end hook runs once, after the results).
- [ ] The bow path: an archer shooting past an ally standing in the line of fire can hit the ally (vanilla picks
  the other arc).
- [ ] Reset Move against ReMixed's move undo: after a Teleport that fails its roll, Reset Move shouldn't let the
  unit roll again (ReMixed blocks it); and see whether Reset Move is offered after Move-HP Up, a found item or a trap
  (ReMixed allows it and undoes them).
- [ ] Hitting bodies: a Raise or Phoenix Down thrown, struck or shot at a body lands on it (an archer's shot at a
  body over a living unit's shoulder hits the body), and a body between the archer and its target doesn't block.
- [ ] Riding, the rest: a rider charging a spell can use Choco Cure and still casts the spell on time, whether or
  not it moved first; the chocobo gets the EXP and JP for its skill; when a rider dies, its chocobo takes its next
  turn where the rider would have. Found reading the code and fixed (2026-11-19): the spell was always lost, as the
  game's tidy-up after the chocobo's skill cleared the rider's charging. Seen in the hidden PC game since
  (`tests/quick/riding-charge.txt`, the harness picking the actions, no menus): Ramza, set on an enemy chocobo as
  its rider, began charging Fire, used Choco Cure (the chocobo acting for him and getting the EXP), had Fire back in
  the timeline as his turn ended, marked as having moved or not, and cast it before his next turn. Still to see by
  hand: the menus, a real move first, and a rider's death.
  Also see what ReMixed shows that isn't ported: the action window naming the chocobo, and a rider boarding a
  chocobo that has already moved (ReMixed counts the rider as moved).
- [ ] Trick Shot: the target window. ReMixed shows only Abandon or Weapon Guard there while aiming Trick Shot (the
  reactions it doesn't block); if the remaster's target panel shows a reaction at all, it still shows any. Display
  only: Trick Shot blocks the reactions either way.
- [ ] Errands: a special character (Mustadio, Agrias…) or a guest shows up as a candidate at the bar, and a story
  event that needs that character waits while it's away.
- [ ] One-handing: a unit with Equip Shield can equip an axe or a bow with a shield, and Optimize keeps the shield.
- [ ] Athlete and Pass: a unit with Athlete shows and gets one more Jump, with Pass one more Move.
- [ ] Equipment start statuses: a unit with a Stone Gun and a Ribbon doesn't start the battle Petrified.
- [ ] Check the party's equipment screen follows ReMixed's equip supports (a bow with Equip Crossbow, a katana with
  Two Hands).
- [ ] ReMixed's own sprites move with ReMixed's poses (2026-11-12, not seen in the game yet): the Lamia (in the Hydras'
  place; it moved as a Hydra before), the blond man in red (he moved as a monster), the purple-haired fighter and the
  knight in the red hood, and ReMixed's characters in four of the story characters' second sprites (Rafa's,
  Celia's, the tutorial's second and Poeskas Lake's first), each beside ReMixed on the PS1. The dragon and hydra in
  Brave Story were seen on the PC; still to see is round 7's opening, where Reis rides in on the dragon, once the
  rounds play through (Brave Story's first round, above). Seen on the PC (2026-11-12), with no PS1 save state to put
  beside them yet: Hirame (the purple-haired fighter) standing and walking in 1-A's rescue as on the PS1, and the Lich
  (the knight in the red hood) moving and acting in his battle. *small*

## Done

- The Dark Knight in the job menu on a second page of its own (the mod's since 2026-11-19, from cipherxof's GenericJobs before), with d-pad up and down and "Change Page" in the job menu's button bar (the game's UIButtonGuide table, screen 1023's slot 4). Seen on the Deck with GenericJobs (2026-11-04).
- Improved Level Scaling's default, deployed units only: the remaster builds the enemies while the formation screen is
  still up (seen on the Deck), so at a battle's first countdown each enemy that scaled with the roster's party level
  gets a level from the deployed units' highest instead, its stats redone by the game's own steps (base stats,
  level-ups, recalculation); its place and equipment stay. A setting picks deployed units (default) or the entire
  roster. Seen working on the Deck (2026-11-04: five deployed units, four enemies redone).

**Battle rules**

- ReMixed's small AI changes, settled: a monster's Attack record set to range 1 and a score that starts at 99 have
  no reader in the battle code, so nothing to port; the rest is its story units' AI flags (story port).
- Errands, the town menus, settled: ReMixed hides the pubs' entries for finished errands and errands under way (its
  finished count always reads 0), with no other report found in its code, so the remaster's own town menus and errand
  reports stay.
- The Nemesis System (setting, on by default): a downed generic enemy is remembered after a battle, and 3 to 5
  battles later its name comes back on a new generic enemy of the same gender; kept in the save's event variable 0x40.
- Unit presets, mapped: they come from a battle-data unit's byte 37 and only ReMixed's story battles use them, so
  they moved to the story port's list.
- Roster reorder, settled: the remaster's unit list and formation menu reorder units already.
- Bigger roster and unit storage, settled: the remaster's roster has 50 regular slots (and 4 for guests), more
  than ReMixed's 17 plus 10 in storage.
- ReMixed's Dark Knight is the remaster's own Dark Knight job (its gear, skills and unlock: Knight 8 and Black Mage
  8), for men and women; Bard and Dancer keep their own slots, with ReMixed's songs and the two-job innate. The job
  menu doesn't offer it yet (below, waiting for the display port).
- [x] Broken gear at the Poachers' Den: the remaster's 96 monster carcass counts remain in their save slots.
  ReMixed's gear buyback has its own stock, saved beside the mod's settings for each game save, and listed by the Den's
  Buyback button. Stolen gear still returns after battle. Fixed 2026-12-03 (a tester on 0.9.73): the stock was cleared
  after every battle and never kept by a manual save, and leaving Buyback renamed Sell Carcasses and emptied Process.
- [x] Verify a full Den purchase: done 2026-12-03 on the laptop from the chapter-1 test save, with var 0x90 set (the
  remaster lists a town's Poachers' Den once it is, in a town whose row allows one, as Dorter's does; the PS1's
  are Dorter, Warjilis and Sal Ghidos), in
  `tests/quick/den-buyback-menus.txt`: Buyback lists the Grand Helm, buying it charges its price and takes it out of
  stock, and the Den goes back to its top menu (Buyback's list ignored Escape after a purchase).
- [x] The Den's lists show their own headings, column heads and icons: Buyback opened after Sell was headed "Sell
  Carcasses", Sell opened after Buyback had Buyback's "Equipment" column head and the gear's icon on its carcass rows,
  and a purchase's amount box showed the gil as after a sale (gil + price). Fixed 2026-12-03 and seen in
  `tests/quick/den-buyback-menus.txt`'s shots.
- [x] The Den's tradesman asks a buyer's question in Buyback: its confirm asked the Sell list's "Are you certain
  you'd rather sell it?" (a tester, 2026-12-05). Buyback now has Process's lines, the remaster's stand-in for the PS1
  Den's Buy, in his own voice: "This is what I'll need, and my price. Seem fair to you?", then "This is yours..." or
  the like. Sell keeps its own lines. Seen on the laptop 2026-12-10 (`tests/quick/den-buyback-line.txt`). *small*
- [ ] Buying back gear you can't afford: the Den takes the order and thanks you, but nothing is bought and the gil
  stays (the purchase is refused after the game's sale step, so the screens go on as for a sale). The amount box
  could stop at what the gil buys, or the offer refuse it.
- Sexuality and Charm, settled: ReMixed's setting reaches Charm only through zodiac compatibility (already
  ported); the menu's other Charm differences have no code behind them.
- The party level that enemies scale to leaves out units away on errands (ReMixed's rule; vanilla counts the whole
  roster).
- Move-Find: a hidden item's panel gives its common item again in every later battle; its rare item only on its
  first find (by the Brave roll).
- Move-Find's panels shown (asked 2026-12-03, a tester in Midlight's Deep): while the unit whose turn it is has
  Move-Find Item, its move range shows the hidden items in yellow and a panel with only a trap in red (ReMixed's
  magenta, which the remaster's panels don't have), in every battle, paid for or not, as on the PS1.
- Bonus EXP & JP on Victory (setting, off by default): after a win every unit on your side gets a level and/or ten
  times an action's JP base in its job, through the game's own level-up and JP add.
- ReMixed's own battles keep what they leave behind (found and built 2026-11-13; seen on the PC in a mission and a
  side chapter 1-A battle, beside the PS1):
  ReMixed ends each of its battles with an after-battle event that writes the battle's units back into the roster, as
  the remaster's own battles do at their end. The port skipped that event, so after a mission, a side story's or a
  campaign's battle the EXP, levels, JP and abilities learned, a unit lost for good and one invited were lost, and
  the after-battle rules (the Nemesis, Bonus EXP & JP, stolen gear back, the tavern's groups home) waited for the next
  battle. Every one of its battles now writes back at its end, as that event does: the missions before the Treasure
  Wheel, side chapter 1-A's (before their scenes after the battle), the Argath campaign's and the side stories'. Its
  results screens (Bonus Money, the spoils) aren't shown.
- Equipment stolen from your units comes back to the inventory after the battle (a roster unit or a guest you
  control; each item up to 99 owned and equipped).
- The bow path: the Arc solver no longer steers a shot around the shooter's allies (an ally in the way can be hit),
  and Jumping units count as obstacles.
- Move snapshot, settled: it's ReMixed's move undo (Cancel after moving puts the unit back, HP, statuses and a
  boarded mount included); the remaster's enhanced mode has its own Reset Move, so nothing is ported.
- Hitting bodies: a melee or spear strike aimed at a dead unit's panel reaches the body, and so does a bow shot
  (the body stands full height on the aimed panel, and blocks nothing elsewhere); sprite sets 0x4A and 0x4B are 24
  high for weapon paths, not 36.
- Brave lowers damage taken: a physical attack on a target under 50 Brave loses (50 − Brave)% (Bravery/Wariness
  setting).
- Knockback: Immortal units and the party leader can be knocked back (Knockback setting), only an attack's last strike
  knocks back, and knockbacks can land in water (falls cut or drown, Float takes none) and on lava (999). A body on
  lava or in deep water moves to a free tile.
- Weapon evasion counts for every unit, not only with Weapon Guard.
- Waterbreathing lets a unit standing in deep water react, and AI units with it don't keep out of deep water.
- AI units see Transparent units (vanilla's AI leaves them alone).
- A job change keeps a usable secondary: taking the job whose skillset was the secondary makes the old job's
  skillset the secondary (vanilla left it empty).
- A job change takes off an equipped reaction, support or movement ability that the new job has innately (vanilla
  only knew four job and support pairs, which ReMixed's jobs no longer match).
- Unlearning for JP: on the learn screen, choosing a learned ability unlearns it and gives its JP back (the JP refund
  setting: all, half or none), unless it's equipped.
- Dismissing a monster while a party member has Secret Hunt poaches it: its common or rare item, at the battle
  poach's odds (by the poacher's Brave with the Poaching odds setting), goes to the Poachers' Den.
- Momentum's knockback: a basic melee attack after moving is a critical hit with a knockback (no extra damage), not
  for counters.
- The Archer's gun skills: Gunk Shot (Darkness and Oil), Hook Shot (pulls the target a tile), Trick Shot (no
  reactions), Two Shots (two weaker shots a turn), Aimed Shot (no evasion) and Disruptive Shot (cancels charging),
  with ReMixed's charge times and XA bonuses, for Charge +1–7 too.
- Draw Out's katana break: a katana breaks only for Draw Out, never for a Samurai or with Maintenance or Adeptness,
  and with one roll per target until one breaks (none without a target, as in the remaster). Bizen Boat's MP damage goes through the damage rules.
- Two Spells (the Calculator's innate): extra White and Black Magic commands with spells of MP 1–15 and CT 1–5; a
  first spell keeps the action, the second charges alongside it and fires right after; AI Calculators cast each
  spell twice. Its learned Equip Sword, Equip Shield, Half of MP and Short Charge come with it.
- A strike that skips the evade check (a gun's Mug) can't count as from behind because of an earlier attack.
- Evasion and statuses: a Dead target has no evasion; a Transparent one keeps its evasion against magic while
  asleep or stopped, and dodges physical attacks from visible units unless disabled; a blind attacker's target gets
  +50 evasion (+25 against Concentrate or a Transparent attacker), a confused attacker's +25, in place of vanilla's
  doubled evasion.
- Magic damage: a Transparent target takes a third less, like Shell, and a Defending one another third less.
- Evasion by angle: from the side, a weapon's evasion needs Weapon Guard, and Weapon Guard with empty hands keeps
  the class evasion.
- An invited unit is yours to control for the rest of the battle.
- No minimum weapon range: bows, crossbows and guns can hit the nearest tiles (Minimum weapon range setting).
- Unevadable attacks (Transparent attackers), team-only targeting, same-team damage that heals, Defense and Warding
  Aura.
- Status chance tiers, with vanilla's 19% roll dropped where ReMixed drops it. A set whose statuses roll one by one
  rolls each at its tier's chance, where the remaster rolled 24%.
- Death counter: units are lost for good by default, with the Player Deaths (revive after battle) and General Deaths
  (crystal or treasure) settings.
- EXP and JP rates (100% and 125%) and Spillover JP (a quarter by default), without Gained EXP Up's and JP Up's boosts.
- Power Modes (Knight, Squire, Tactician, Chemist or Custom percentages) and Cast Time ("Cast instantly").
- Poison and Regen on MP, Auto Renew and Starting MP (settings, off by default).
- Zodiac compatibility by gender, as on the PS1 (Sexuality and Zodiac compatibility settings).
- Poach odds by Brave: a low-Brave poacher gets the rare item more often (Poaching odds setting).
- Learning an ability on hit through the secondary skillset, and a unit the action reaches again keeps its chance
  to learn. Seen on the Deck (2026-11-18): Blue Magic learned by a unit that isn't a Blue Mage, with Blue Magic as its
  secondary.

**Abilities, jobs and supports**

- 13 reworked formulas, including Slap lowering the target's CT by 40 and Geomancy by terrain.
- The formulas ReMixed rewrote in place (2026-11-12): a Knight's Break that Momentum helped knocks the target back,
  Repeating Fist's total goes through the damage rules (Power Modes and the damage supports), Wish and Energy cost the
  caster a fifth of its Max HP and heal two fifths (a dead target gets Phoenix Down's formula instead), Lava Ball heals
  a fifth and cures, Seal Evil petrifies Blood-Sucked units as well as the Undead, Counter Steal's steals have double
  the chance, and Steal Exp gets Banditry's +10. Draw Out's, the "Back" skills' and the punches' changes were already
  in.
- Stat and status abilities follow the ability's data, as in ReMixed: the Knight's Breaks, Talk Skills (Rally raises
  CT by 30), songs and dances (healing and damage by (stat × Y) / 8), the Alters (up for allies, down for enemies),
  and Secret Fist, Eye Gouge and Beak as statuses. Maintenance blocks the lowering ones. Before this the Breaks and
  Alters were far off (low hit chance, stats down by 50 or more) and Rally stole gil.
- Focus, Tailwind, Steel, Shout and Gather Power raise the stats their data names (formula 0x3B, ReMixed's: Tailwind
  Speed, Focus PA, Steel Brave by 5). Before this Tailwind raised Brave by 0 and PA, MA and Speed by 1 (seen in the
  game, 2026-11-07), and Focus raised PA, MA and Speed.
- The Knight's Head, Armor, Shield and Weapon Break always deal their damage: in full with nothing to break, and
  without the break on a target with Maintenance (vanilla missed; the remaster halved the damage with nothing to
  break).
- Elemental is an ordinary skillset: Geomancers pick Elemental Strike, Lance, Pulse or Wave from the list (the remaster
  swapped the choice for the terrain's ability, which was often a different skill now), and the battle menu aims the
  one picked, with its range and preview, under the plain "Geomancy" (2026-11-19).
- Talk Skills work on monsters with Peacemaker (ReMixed moved that from Monster Talk, now Vehemence).
- Return 2 misses a target with Maintenance; Worker 8's skills go through the damage rules and can inflict
  statuses (Compress).
- Adeptness, Vehemence and Momentum's damage; First Move, Move-Cleanse and MP Rage.
- Banditry: Thieves' back attacks are critical hits, steals get +10% with it, and AI Thieves use Mug.
- Gil Taking steals once per use, as in ReMixed (the port stole twice before).
- Beaking lowers Speed, PA and MA, and can be dodged like an attack.
- Phoenix Down follows ReMixed's new check: Immortal story units are always revived, even Undead ones, and a
  vampire (Blood Suck) gets its current HP back instead of a random revive.
- Move-Find Item's learned movement: Move in Water, Fly, Float and the best Jump+N the unit has learned.
- Monster Skill and Train from anywhere on the field.
- Limit charges faster when hurt, in the menu and its turn-order preview too.
- Jump rework: the Lancer's Jump plus five Jump Range +1, up to range 8, at almost any height.
- Dragon Tech: Lancet and Ice, Fire and Thunder Breath, learned in the Lancer's Jump skillset, are used from a Dragon
  Tech command after Jump (greyed until one is learned); Jump's own list holds Jump alone, and AI Lancers use them too.
- Weapon requirements for 53 abilities, in the action menu and for the AI.
- AI units with two weapons plan their Attack with the right hand's (vanilla took the left's).
- Cone areas: the Breaths, Elemental Wave, Cleave and Abyssal Blade hit a cone in front of the caster (a Breath 4
  tiles, Elemental Wave 9) where the remaster hit a straight line. They can aim at any tile in range off the
  diagonals (not only the caster's row and column), and their targets are hit ring by ring. Line abilities can't
  target the caster's own tile.
- Movement abilities in their ReMixed slots: Terrain Master (0x1F6) stops on lava where Momentum (vanilla Move on
  Lava's slot) did, and Move-Cleanse (vanilla Any Ground's slot) no longer crosses any ground at a cost of 1.
- Pass (vanilla Silent Walk's slot) lets a unit move through enemies, AI units too.
- Movement modes: Waterbreathing moves in water like Swim (so ReMixed's Chocobos keep their water movement), and
  so does a rider; Chicken and Frog lose Teleport as well as Fly.
- Guest Control: with the setting at Always, every guest on the player's side is the player's to control (the default,
  guests deployed by hand, waits for the bigger roster).
- A charge started before moving locks the move: a charged ability aimed from where the unit stands (by weapon
  range, an area round it, and the gun skills) uses up its move, unless it has Non-charge.
- Every post-move ability applies, and Move-Get Exp and JP use the rates.
- Two-job stat growth: the Bard's and Dancer's innate.
- Equip supports: what each support lets a unit equip (bows with Equip Crossbow, katanas with Two Hands, everything
  with Armsmaster).
- Arrow Guard blocks guns too.

**Reactions**

- Counter Steal (was Gilgame Heart): a counter that steals.
- The Reflect reaction (White Magic's) reflects spells like the Reflect status, and a reflected spell lands back on its
  caster's panel (vanilla's went as far again past the reflector).
- Composure (was Finger Guard) gives 30 CT when it blocks a Talk Skill.
- An equipped reaction wins over an innate one.
- Monster reactions by family: a monster with a random reaction gets its family's (Chocobos Counter, Behemoths
  Hamedo…).
- A human with Move-Find Item reacts at least half the time: every reaction that rolls on Brave, and the guards show
  that chance.

**Enemies, units and gear**

- Job and equipment locks by the errand byte: a unit away on an errand can re-equip but not change job; locked
  units (0x40) can do neither.
- Riding, step 3: a charging rider that uses its mount's skill keeps its charge; the mount gets the EXP and JP for
  its skill; a dead rider's mount takes over its CT. With steps 1 and 2, the riding rework is in.
- Riding, step 2: a rider can use its mount's skillset once a turn as an extra action (instant, the mount as the
  attacker); after its own action, that's all it has left.
- Riding, step 1: the White Chocobo can be ridden, an enemy's chocobo only by a unit with Pass and Train, and a
  rider with Train wins an enemy mount at its turn start.
- Special characters and guests can go on errands, and an event's "in the party" check skips anyone away.
- One-handing: with Equip Shield or ReMixed's 0x1CC, axes and bows go with a shield or another weapon (the menus,
  optimize and random gear).
- Athlete adds 1 to Jump and Pass 1 to Move.
- A recruited monster keeps its reaction, support and movement through the party menu.
- A split formation's second group can be left empty.
- The ability lists mark a job's innate abilities as not equippable by the job's own data.
- Units away on an errand sit out the daily monster step (no breeding or hatching), and a poacher away on one doesn't
  poach a dismissed monster.
- Equipment start statuses: an item's start status doesn't take on a unit immune to it (the Stone Gun's Petrify with
  a Ribbon), and innate statuses count as current.
- Six characters' starting ages as ReMixed has them (new games).
- Random gear as ReMixed picks it: the best item of a random type the unit can use, Iga and Koga Knives in pairs, and
  the Rare equipment setting (rare items on random units; then no stealing them and no invited humans joining).
- The random weapon follows ReMixed's equip supports.
- Steals and breaks refuse an item that can never be taken.
- Job Level Settings (more jobs at level in later chapters), Enemy Job Settings and the random secondary skillset's
  three tries.
- A battle unit's fixed ability of the wrong kind is picked at random, and a fixed one is marked learned, so an
  invited unit keeps it.
- Fixed or Minimum Levels and Enemy Level Boost (settings).
- 230 random battles ported whole.

**Settings and data**

- ReMixed's Extra Options in the game (asked 2026-11-11): each save keeps its own where ReMixed keeps them (flags
  0xD6-0xF9, vars 0x14 and 0x16, a bit of var 0x40), a new save taking the mod's settings in Reloaded-II (Configure
  Mod, at ReMixed's defaults out of the box). They're changed on a ReMixed tab of the game's Settings, laid out as
  ReMixed's own menu: its first row picks a group (Levels, Jobs & Gear; Permadeath; JP and EXP; Spellcasting; Combat
  Adjustments; Nemesis System) and the group's options follow, with ReMixed's wording. Seen on the PC: the tab, the
  groups, a change kept in the save and after leaving Settings, and the game's own tabs as they were. ReMixed's
  Monster Reactions option turned out to be read by nothing, so it has no setting.
- JP costs: ReMixed's 90 changed prices (Lancet 600, each Breath 150), in the English ability table the game charges
  from (other languages keep the remaster's).
- Data: jobs, skillsets, abilities, items, weapons, equipment bonuses, status sets, statuses, Move-Find items, names,
  animations and visual effects.
