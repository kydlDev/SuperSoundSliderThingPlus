# Changelog

## 1.0.4

### New
- **Music that plays all the time.** ``[Music] Always Play Music`` is a list with readable names (they are in ``English.json`` so they can be translated): the music of every biome (Meadows, Black Forest, Swamp, Mountain, Plains, Mistlands, Ashlands, Deep North), the sea (Sailing, Sailing (Ashlands)) and the places (Home, Trader Haldor, the crypts, frost caves, towers, Ashlands ruins and fortresses, the Deep North sites). The track keeps playing wherever you are. Boss and event music do not play over it unless you tick ``Boss Music Plays Over Always Music`` / ``Event Music Plays Over Always Music`` (both off by default). Empty = off.
- **Fade between two points of interest.** `[Music] POI music fade seconds` (0 to 6, steps of 1): the old track gets quieter and goes away while the new one fades in up to the music volume. 0 = the game's own behaviour.
- **Your own music file.** `[Music] External Music File`: a `.wav`, `.ogg` or `.mp3` (a full path, or a file name in `BepInEx\config\SuperSoundSliderThingPlus\Music`) plays on repeat instead of the game's music. An `.ogg` or `.mp3` stays compressed in memory, so a long song needs little memory and does not have to be unpacked in one go. `[Music] External Music Equalize` (default on) brings it to the loudness of the other game sounds. Empty = off.
- New switch `[General] Enable Music Extras`.

### Changed
- The code that starts the mod, adds its F6 page and reads the settings of older versions comes from KydlCore 1.3.0 instead of an own copy. Nothing changes while you play.
- Needs KydlCore 1.3.0 or newer.
- The settings page (F6) shows every section name, setting name and description in your language too, including the sliders you add in `[Custom sounds]`: they are in `English.json` next to the other texts, and the `.cfg` file itself stays English.
- Every caught error is written to the log with its exact error.
- With the debug log on, lines that come in every frame are written at most once every two seconds.

### Fixed
- **Portal hum and far sounds with FiresEasyBakeMeshes.** That mod skips the game's own volume update for a finished portal hum and for sounds more than 60 m away. With a slider between 0 and 100 the sound then got quieter in every frame until it was silent. It now stays at the volume the slider says.

### Testing
- Unit tests: 370 passed.
- Integration tests: 71 passed.
- Property-based tests (FsCheck, included in the unit tests above): 9 property checks with generated inputs.
- Coverage of the testable code: 98.3%. Mutation testing (Stryker): 97.3% of the mutants are caught by the tests.
- Performance benchmarks (BenchmarkDotNet): 32. In game with large amounts: 40 custom sliders, a song of ten minutes.
- Static analysis (SonarQube): no Medium or High issues.
- TestLab tests (in game with DrakesTestLab): the full suite of 36 tests per run, run 3 times in a row on the release build, all green (the release requirement). New: the music that plays all the time, the fade and your own music file.
- Visual tests: 0 (the mod has no icons or 3D views of its own); the tabs in the KY hub (F6) were checked by eye.

## 1.0.3

### New
- **Point of interest music no longer overlaps.** Points of interest (memorials, villages, ruins ...) that are close together used to interrupt each other so that their songs played on top of each other. `[Music] POI music overlap` decides: `Closest` (default: only the point of interest nearest to you plays), `KeepPlaying` (the track that is playing is played to its end) or `Both` (the game's own behaviour). Boss music always wins. New switch `[General] Enable POI Music Adjustments`.
- **Your own sliders for single sounds.** Write sound names in `[Custom sounds] Sound names` (for example `sfx_wolf_howl, sfx_fire`); every name gets its own mute slider in the same section, at once, in the F1 manager, the F6 hub and the cfg file. A part of a name is enough. New switch `[General] Enable Custom Sounds`.
- **List of heard sounds.** `[Sound list] Log Sounds` writes every different sound that plays around you once to the BepInEx console and to `BepInEx/cache/SuperSoundSliderThingPlus/sounds-heard.txt` (kinds: sound, music, ambient), so you know which names to write in Custom sounds. Every line also shows an English name where there is one (for example `sound: sfx_wolf_haul - Wolf howl`), and the slider's description shows it too.
- **Generic sounds can be told apart.** Some sounds are called just `SFX` (the sounds of hens and others) or `RandomAmbientBase` (every random ambient sound: wind, birds, insects). They are now listed as `sfx/hen/<clip>` and `randomambientbase/<clip>`, so each one can get its own slider.

### Changed
- Needs KydlCore 1.2.2 or newer.
- The README and the FAQ are brought up to date; the FAQ has 17 questions.

### Testing
- Unit tests: 257 passed.
- Integration tests: 56 passed.
- TestLab tests: 28 in the full suite, three green full runs in a row on this build (runs cfg-1, cfg-2, cfg-3, 2026-12-02), all KydlDev mods loaded, no errors from SuperSoundSliderThingPlus.
- Visual tests: 0 (no own icons or viewers).

## 1.0.2

### Changed
- Needs KydlCore 1.2.0 or newer (the version check on joining a server comes from KydlCore, as before: only when both sides have the mod the versions must match).
- Debug log (`[DebugLog] Enable`): much more detailed. Every step says what it did and with which values, every early stop says why, and frequent lines are throttled so the log stays readable.

### Docs
- The FAQ has 11 questions.

### Testing
- Unit tests: 159 passed.
- Integration tests: 55 passed.
- Property-based tests (FsCheck, included in the unit tests above): 3 property checks with generated inputs.
- Coverage of the testable code: 100%. Mutation testing (Stryker): 99.4% of the mutants are caught by the tests.
- Performance benchmarks (BenchmarkDotNet): 5.
- Static analysis (SonarQube): no Medium or High issues.
- TestLab tests (in game with DrakesTestLab): the full suite of 22 tests per run, run 3 times in a row on the release build, all green (the release requirement).
- Visual tests: 0 (the mod has no icons or 3D views of its own to check).

## 1.0.1

- Changed: the menus of this mod take their text sizes, text colours and font from KydlCore. Needs KydlCore 1.1.1 or newer.
- Changed: all the **Enable** switches are now together in `[General]` and have new names: `Enable Mod` (was `EnableAll`); the category switches are listed below. The values you had set are taken over; the old entries are removed from your config file.
- Changed: `Enable Mod` is now the first setting of `[General]`, in the F1 menu and in the F6 hub (your value is taken over).
- Changed: the sliders are in two new categories: **Game menu sounds** (`Master mute`, `Music mute`, `Sound Effects mute`) and **Special adjustments** (`Portal mute`, `Shield Generator mute`, `Weather mute`, `Wolf Pup mute`, `Chicken Love mute`). Each category has its own switch in `[General]` (`Enable Game Menu Sounds`, `Enable Special Adjustments`). Your values are taken over.
- Changed: the separate **Sound** tab in the F6 hub is gone. The sliders were shown twice; they are now only in the **Game menu sounds** and **Special adjustments** tabs (same values, nothing to do).

### Testing
- Unit tests: 159 passed. Integration tests: 47 passed.
- Property-based tests (FsCheck, included in the unit tests above): 13 property checks with generated inputs.
- Coverage of the testable code: 100%. Mutation testing (Stryker): 100% of the mutants are caught by the tests.
- Performance benchmarks (BenchmarkDotNet): 5.
- Static analysis (SonarQube): no Medium or High issues.
- In game with DrakesTestLab: the full suite of 22 tests per run, run 3 times in a row on the release build, all green (the release requirement).

## 1.0.0
- First release: master, music, sound effects, world weather, wolf pups, shield generator, chicken love and portal sliders in the KY hub (F6).
- Master, Music and Sound effects follow the game's own audio settings both ways.
- Loudness matching (on by default).

