How do I give one sound its own slider?

1. Open F6 (or the config manager, F1) and go to the **Sound list** tab. Turn on **Log Sounds**.
2. Play. Every different sound that plays around you is written once to the BepInEx console / log and to `BepInEx/cache/SuperSoundSliderThingPlus/sounds-heard.txt`, one line each, with its English name where there is one, like `sound: sfx_wolf_haul - Wolf howl`.
3. Go to the **Custom sounds** tab and write the name in **Sound names**, for example `sfx_wolf_haul, sfx_fire_loop`. Write the game's own name (the part before the dash); a part of a name is enough: it matches every sound whose name contains it (with several matches the longest name counts). Spaces count as underscores.
4. Every name gets its own mute slider in the same tab (0 = full loudness, 100 = muted). The slider shows up at once in the F6 tab, in the F1 config menu and in the cfg file. Take a name out of the list to remove its slider. Names are saved in lower case, and the slider's description shows the English name.

The sliders apply to sound effects. Music tracks and the weather loops are listed too, but they have their own sliders (Music, World weather). **Enable Custom Sounds** in the General tab switches all of it off.
