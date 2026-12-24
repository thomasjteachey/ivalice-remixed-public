# Releasing

How to publish a build on Nexus Mods. This game has no Steam Workshop; its mods run through Reloaded-II and the
FFT Mod Loader, and players get them from Nexus.

## Before the first release

- **Permission.** ReMixed is someone else's work, and the mod ships its data (its tables, event scripts, story text
  and battle setups). Granted: its author, Nyzer, said yes to publishing the port on Nexus (2026-11-12, "Sure, go
  nuts", on Discord), with no conditions. The credits are in [nexus-page.md](nexus-page.md).
- **The page.** Copy the fields and the BBCode description from [nexus-page.md](nexus-page.md), and add screenshots
  (a mission posting, a ReMixed scene, the Extra Options).

## Each release

1. Raise `RELEASE_VERSION` in `tools/build_mod.py` (0.7.0 was the first; the ReMixed version is added after it).
   The build writes it on the title screen too ("IVALICE REMIXED 0.9.13" on the plaque under the logo,
   `tools/title_plaque.py`), so the title always shows the release; check the build's "Title screen" line says it.
2. Build the package (the game needn't be running):
   ```bash
   python -I tools/build_mod.py --package
   ```
   Check the output has no `WRONG`, `error` or `Traceback`. It also writes `mod/steam-deck/update/`: for each of our
   two mods the package and the release metadata that Reloaded-II's own updates download (see "Updates inside
   Reloaded-II" below).
3. Make `mod/release/IvaliceReMixed-<version>.zip` from the two zips of ours in `mod/steam-deck/`,
   `fftivc.gameplay.ivaliceremixed.zip` and `fftivc.utility.eventinstructionupgrade.zip` (the Event Instruction
   Upgrade, which ReMixed depends on), with both mods' folders at the zip's top: the GitHub release's file. The other
   zips the build writes there are the loader and its libraries, other people's mods.
   For Nexus, where the upgrade has its own page, cut it in two in `mod/release/nexus/`: `IvaliceReMixed-<version>.zip`
   with only ReMixed's folder, and `EventInstructionUpgrade-<its version>.zip` with only the upgrade's (its
   `ModVersion`). Upload the upgrade's only when it changed.
4. Install the zip once on a machine that has never had the mod (the Steam Deck will do): drag it onto Reloaded-II,
   enable it with the loader, and start a new game.
5. Update the page's "What's in it" and "Not ported yet" lists from [GAMEPLAY_TODO.md](../GAMEPLAY_TODO.md).
6. Commit the release, write its notes (Markdown, a few lines for players), and publish it on the public repo,
   https://github.com/thomasjteachey/ivalice-remixed-public:
   ```bash
   python -I tools/release_public.py <version> notes.md --dry-run
   python -I tools/release_public.py <version> notes.md
   ```
   The public repo's history is one snapshot commit a release: the script puts HEAD's tree on top of its main and
   pushes only that commit and its tag, refusing a tree that holds the game's files (the disc, `FFT_enhanced.exe`,
   the ReMixed `.ppf`). It makes the public release with the zip from step 3 and the four update files from
   `mod/steam-deck/update/`, after checking they are that zip's build (`python -I tools/update_package.py --check
   <version>` runs the check alone); if it refuses, build the package again and remake the zip from it.
7. Release the same zip on the private repo (thomasjteachey/ivalice-remixed), which holds the Nexus key: an annotated
   tag `v<version>` on its main, pushed, then a release of that tag with the zip and the notes (made as a draft, the
   zip uploaded, then published). Publishing it starts the Nexus upload below. The pages: Ivalice ReMixed https://www.nexusmods.com/finalfantasytacticstheivalicechronicles/mods/187, Event
   Instruction Upgrade https://www.nexusmods.com/finalfantasytacticstheivalicechronicles/mods/186 ([nexus-page-eiu.md](nexus-page-eiu.md)).

## Updates inside Reloaded-II

From the first release built with it, an installed copy updates itself: Reloaded-II checks the public repo's releases
as it starts and offers the new version (both mods' `ModConfig.json` name that source under `PluginData`,
`GitHubRelease`; `tools/update_package.py` has the details). Each public release therefore carries four more files
beside `IvaliceReMixed-<version>.zip`:

- `fftivc.gameplay.ivaliceremixed.update.zip` and `fftivc.gameplay.ivaliceremixed.ReleaseMetadata.json`: Ivalice
  ReMixed's.
- `fftivc.utility.eventinstructionupgrade.update.zip` and `fftivc.utility.eventinstructionupgrade.ReleaseMetadata.json`:
  the Event Instruction Upgrade's. Its version is its own, so it's offered only when its `ModVersion` rises: raise
  that whenever a release changes the upgrade's files.

Reloaded-II reads each mod's version on offer from its metadata file on the latest release, not from the release's
tag: Reloaded-II 1.31.0 takes a tag only when it is a bare version (`1.7.5`), and ours are `v0.9.120`. 0.9.120 was
built to read the tag, so a copy of 0.9.120 is never offered an update on that Reloaded-II; 0.9.121 is the first
that is.

An update package lists every file of the mod with its hash, and Reloaded-II deletes installed files the list hasn't
got (but `crash.txt` and a private build's `DEV-MENU`), so a file a release drops doesn't linger in players' folders.

Things to keep true:

- A release without the four files isn't offered to anyone (Reloaded-II finds no version on the latest release), and
  neither is a later one until a release has them again. Publish with `tools/release_public.py` from a checkout that
  has this, never by hand.
- A draft or a pre-release isn't offered. Players can't be moved back: a bad release is fixed by a higher version.
- Nexus is unchanged: its files are still uploaded by the workflow, and a copy from Nexus updates itself the same way
  (through GitHub, not Nexus).
- Seen with Reloaded-II 1.31.0's own code, not yet in its window (2026-12-24): its GitHub resolver, pointed at the
  public repo, offered the published release to an older version and nothing to the same one, with the package's
  download address, for both mods; and its update library applied the packages (a leftover file removed, `crash.txt`
  kept, the hashes verified). Left to see: Reloaded-II's own window offering a release to an installed 0.9.121 or
  later; note the date here.

## Automated Nexus upload

The `publish-nexus.yml` GitHub workflow publishes Ivalice ReMixed without controlling a local browser. It runs for a
new non-prerelease GitHub release, or manually for an existing release version. It downloads the combined, tested
GitHub release asset, validates its two top-level mod folders, and uploads `fftivc.gameplay.ivaliceremixed` to Nexus
mod 187 and `fftivc.utility.eventinstructionupgrade` to Nexus mod 186.

The key is an Actions secret named `NEXUSMODS_API_KEY` in the private repository, where every upload so far has run
(0.9.14 on); the public repository has none, so its copy of the workflow fails, as expected. Without it
the workflow fails at "Find Event Instruction Upgrade file". Create a personal
key on the Nexus Mods API Access page and paste it directly into the GitHub secret; never commit it or put it in a
release log. The workflow resolves the Event Instruction Upgrade's active file group through the Nexus v3 API and
uses file-group ID 8389512 for ReMixed. It archives each previous version, makes the new version primary, and updates
both Nexus mod versions.
