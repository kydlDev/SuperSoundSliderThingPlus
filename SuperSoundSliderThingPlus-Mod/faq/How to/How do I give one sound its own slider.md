How do I give one sound its own slider?

1. Open F6 (or the config manager, F1) and go to the **Sound list** tab. Turn on **Log Sounds**.
2. Play. Every different sound that plays around you is written once to the BepInEx console / log and to `BepInEx/cache/SuperSoundSliderThingPlus/sounds-heard.txt`, one line each, like `sound: sfx_wolf_howl`.
3. Go to the **Custom sounds** tab and write the name in **Sound names**, for example `sfx_wolf_howl, sfx_fire`. A part of a name is enough: it matches every sound whose name contains it (with several matches the longest name counts).
4. Every name gets its own mute slider in the same tab (0 = full loudness, 100 = muted). Take a name out of the list to remove its slider. Names are saved in lower case.

The sliders apply to sound effects. Music tracks and the weather loops are listed too, but they have their own sliders (Music, World weather). If the new slider does not show in the F6 tab at once, close and open F6 again. **Enable Custom Sounds** in the General tab switches all of it off.
