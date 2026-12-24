What does each setting do?

Press **F6** to change them in the game. The names below are the ones in the config file.

**Custom sounds**

| Setting | Default | What it does |
|---|---|---|
| Sound names | empty | Sounds that get their own mute slider, separated by commas, for example: sfx_wolf_howl, sfx_fire. A part of a sound name is enough (it matches every sound whose name contains it; with several matches the longest name counts). Turn on [Sound list] Log Sounds to see the names of the sounds that play around you. Every name gets a slider in this section (0 = full loudness, 100 = muted, multiplied with the other sliders); take a name out of the list to remove its slider. |

**DebugLog**

| Setting | Default | What it does |
|---|---|---|
| Enable | false | Writes detailed lines about everything the mod does to the BepInEx log (for bug reports). Leave off while playing normally. |

**Game menu sounds**

| Setting | Default | What it does |
|---|---|---|
| Master mute | 0 | Master mute level in percent: 0 = every sound at full loudness, 100 = everything muted. Scales all the sliders. |
| Music mute | 0 | Mute level in percent for the music (the game's own music slider): 0 = full loudness, 100 = muted. |
| Sound Effects mute | 0 | Mute level in percent for all sound effects that have no slider of their own (the game's own sound effects slider follows it): 0 = full loudness, 100 = muted. |

**General**

| Setting | Default | What it does |
|---|---|---|
| Enable Mod | true | Switches the whole mod on / off while playing. Off: no effects from this mod; things already built stay in the world. |
| Enable Game Menu Sounds | true | The sliders of [Game menu sounds] (Master, Music, Sound Effects mute) work. Off = they do nothing and the game's own volumes stay as they are. |
| Enable Special Adjustments | true | The sliders of [Special adjustments] (Portal, Shield Generator, Weather, Wolf Pup, Chicken Love mute) work. Off = those sounds are left alone. |
| Enable POI Music Adjustments | true | Points of interest (memorials, villages, ruins ...) that are close together no longer play their music on top of each other: [Music] POI music overlap decides which one plays. Off = the game's own behaviour. |
| Enable Custom Sounds | true | The sliders of [Custom sounds] (one mute slider for each sound name you write there) work. Off = those sounds are left alone. |
| EqualizeLoudness | true | Match the loudness of sounds: every sound clip is measured once and scaled toward one target loudness, so loud sounds come down and quiet ones come up. Off = the game's own balance. |
| DefaultsApplied | false | Set to true once the first world entry has set the category sliders to 50%. Set it to false to apply those starting values once more. |
| Enable Music Extras | true | The settings of [Music] that add to the game's music work: a track that plays all the time, the fade between two points of interest, and your own music file. Off = the game's music is left alone. |

**Music**

| Setting | Default | What it does |
|---|---|---|
| POI music overlap | Closest | What happens when you stand near two points of interest that both play music. Closest: only the one nearest to you plays. KeepPlaying: the track that is playing is played to its end and the other one waits. Both: the game's own behaviour, the tracks overlap. Boss music always wins over point of interest music. |
| POI music fade seconds | 0 | How long the music takes to change from one point of interest to the next (when POI music overlap picks the nearer one). 0 = the game's own change. |
| Always Play Music | empty | A music track that plays all the time, whatever place you are in: the music of a biome, Sailing or a place. Boss and event music do not play over it unless you tick the two settings below it. Empty = the game chooses. |
| Boss Music Plays Over Always Music | false | Boss music plays over that track, which comes back when the boss music ends. |
| Event Music Plays Over Always Music | false | Event music (raids and other random events) plays over that track. |
| External Music File | empty | Your own music file to play instead of the game's music (.wav, .ogg or .mp3). Write the whole path, or just a file name: then it is looked for in BepInEx/config/SuperSoundSliderThingPlus/Music. |
| External Music Equalize | true | Matches the loudness of your music file to the other game sounds. Off = the file plays as it is. |

**Sound list**

| Setting | Default | What it does |
|---|---|---|
| Log Sounds | false | Every different sound that plays around you is written once to the BepInEx console / log and to BepInEx\cache\SuperSoundSliderThingPlus\sounds-heard.txt (one line each: kind and name). Use the names for [Custom sounds]. Leave off while playing normally. |

**Special adjustments**

| Setting | Default | What it does |
|---|---|---|
| Portal mute | 0 | Mute level in percent for portal sounds: 0 = full loudness, 100 = muted. |
| Shield Generator mute | 0 | Mute level in percent for shield generator sounds: 0 = full loudness, 100 = muted. |
| Weather mute | 0 | Mute level in percent for world weather sounds (rain, wind, thunder): 0 = full loudness, 100 = muted. |
| Wolf Pup mute | 0 | Mute level in percent for wolf pup sounds: 0 = full loudness, 100 = muted. |
| Chicken Love mute | 0 | Mute level in percent for the chicken love sound: 0 = full loudness, 100 = muted. |
