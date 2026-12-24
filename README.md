# SuperSoundSliderThingPlus

Mute sliders for the sounds that annoy you most, music that plays when you want it, and a slider for any single sound of the game.

## Features
- **Eight mute sliders** (0 % = full loudness, 100 % = muted): Master, Music, Sound effects, Weather, Wolf pups, Shield generator, Chicken love and Portals. The first three move the game's own volumes.
- **Your own sliders:** turn on **Log Sounds** to see the name of every sound around you, write a name in **Custom sounds**, and it gets a slider of its own.
- **Loudness matching:** loud sounds come down and quiet ones come up. Switch it off if you prefer the game's own balance.
- **No overlapping music** when two points of interest are close together, and a fade from one to the other if you like.
- **Music that plays all the time:** choose the music of a biome, the sea or a place, and it plays wherever you are.
- **Your own music file** (.ogg, .mp3 or .wav) instead of the game's music.

The five group sliders start at 50 % the first time, so you hear that they work.

## Settings
Press **F6** and pick SuperSoundSliderThingPlus: every slider has its place there and works at once. The same values are in `BepInEx/config/com.kydldev.SuperSoundSliderThingPlus.cfg`.

| Section | What you find there |
|---|---|
| General | Enable Mod, one switch per part, EqualizeLoudness |
| Game menu sounds | Master, Music and Sound effects |
| Special adjustments | Portals, shield generator, weather, wolf pups, chicken love |
| Music | POI music overlap and fade, Always Play Music, External Music File |
| Custom sounds | Sound names, separated by commas; a part of a name is enough |
| Sound list | Log Sounds: writes the names to the console and to `BepInEx/cache/SuperSoundSliderThingPlus/sounds-heard.txt` |
| DebugLog | Detailed log lines for bug reports |

Put your own music in `BepInEx/config/SuperSoundSliderThingPlus/Music` or enter the full path. Boss and event music do not play over music that plays all the time, unless you tick it.

The FAQ on the mod page explains every setting and answers the how-to and troubleshooting questions.

## Good to know
- Menu sounds follow only the Master slider, music follows Master and Music.
- Custom sliders work for sound effects, not for music or weather.

## Multiplayer
Only you need it, together with KydlCore, on any server. Nobody else hears a difference.

---

![KydlDev](https://raw.githubusercontent.com/kydlDev/.github/main/branding/KydlDev-banner-960x240.png)

## Get help and stay in touch
Questions, bug reports, ideas or mod requests? Come say hi in the **KydlDev Discord**: **https://discord.gg/tX2CcTNC4W**
Everyone is welcome, and it is the quickest way to reach me. Source code and issues: https://github.com/kydlDev
