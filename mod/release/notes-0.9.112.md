## Fixes

- Picking units for a Tavern errand or mission could count the roster wrong, skip units, or hang, depending on how the mod's code happened to run: the mod's check of which units can go could disturb the game's own count. It no longer does. Thanks to the player who found it by reading the game's code.
- The same kind of problem could put stray data into an entry of the Tavern's lists. Fixed the same way.
