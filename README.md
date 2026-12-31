# Duck Duck Moose: the opening, level select and all 12 levels

1. In Unity Hub choose **Add > Add project from disk** and pick this folder. Any Unity 6 version should do.
2. Open `Assets/DuckDuckMoose/Scenes/House` to start from the beginning, or `Scenes/LevelSelect` to go straight to the worlds.
3. Press **Play**. The scene looks empty until then, because everything is built when it starts.

To use it in a project you already have, copy `Assets/DuckDuckMoose` into its `Assets` folder.

**Controls:** arrow keys, WASD or a gamepad stick turn the paper duck to any of 8 directions and fly it to the puck in that direction. Enter, Space or the bottom gamepad button chooses a level. The sketched arrows beside each world can be clicked or tapped to change worlds, and H, the ? key or the ? button shows the controls.

**Locked pucks:** the duck can land on any puck, but only an unlocked one can be chosen. The first puck in Cozy Cove starts open, and finishing a level unlocks the next puck, in order through all five worlds. To skip a level while testing, press **F** on a puck to count it as finished. To start over, choose **Duck Duck Moose > Forget Saved Progress** in Unity's menu bar.

**Click "Level Select" in the Hierarchy to change:**
- each world's name, and how many pucks it has and where they sit
- whether every level can be played right away, which is handy for testing
- the time between trains

**The art:** `Resources/MallardPaper.bytes` holds the duck's 45 drawings, and `Resources/SurfaceDetail.bytes` holds the realistic rock, sand, soil, wood, bark, floorboard, snow and water surfaces. Grain and cracks are drawn in a deep shade of each material's own colour, never black, and so are the thin edges around objects (`DDM_Ink.shader`). Only the characters are pixel art. Their white outline is added while drawing: `outline` in `PaperFigure.cs` is its width in pixels of the drawing, and `Walkers.cs` sets the moose's. The land itself is sculpted by the scripts in `Scripts/Worlds`.

**The skies behind the worlds** are real cloud photos made into matte paintings that loop and scroll. They are `SkyCove`, `SkyDesert`, `SkyMountains`, `SkyGrasslands` and `SkyCrescent` in `Resources`, and `SkySources.txt` says where each photo came from. They are ordinary JPEG files with the ending `.bytes`, so you can swap in your own picture if its left and right edges match. `SkyName` and `SkyTint` at the top of each script in `Scripts/Worlds` pick the painting and lay a colour over it, and `SkyDrift` in `LevelSelectScreen.cs` sets the scrolling speed.

**The lettering** is one picture, `SketchLetters`, with `SketchLayout.txt` saying where each letter sits. It is drawn from the open font Shantell Sans, and `SketchFont.cs` turns words into it.

**The five worlds** each have a file in `Scripts/Worlds`. Their rock, sand, steel and water are real photos (`RockPhoto`, `SandPhoto`, `SteelPhoto`, `WaterPhoto` and `FoamPhoto` in `Resources`) wrapped around the models, so swapping one of those pictures changes the material everywhere it is used. `Flyer.cs` has the gulls, crows and butterflies.

**The camera angle** is the `away` line in `LevelSelectScreen.cs`. The first number is how far it stands to the side, the second how high and the third how far back.

**The journey** runs from Cozy Cove to Dismal Desert, Meteor Mountains, Crescent Clouds above the mountains, and then Gale Grasslands. The order is set at the top of `Awake` in `LevelSelectScreen.cs`. Older saves are moved to it by themselves.

**Crescent Clouds** is the fourth world. Its peaks use a real cliff photo (`CliffPhoto`) and its cloud is made of soft pieces cut from a real cloud photo (`CloudPuffs`).

## Auto play: the game plays itself

Demo mode for watching the game, or for a helper that can only take screenshots. It uses the same controls as a player: it walks, hops, glides, swaps, headbutts, collects everything, turns the camera in the open level, finishes each level and goes on to the next.

**To turn it on or off,** use whichever is easiest:
- press **P** while playing, or click the small sign at the bottom left
- choose **Duck Duck Moose > Auto Play** in Unity's menu bar, before or after pressing Play. It stays on until you turn it off
- start a finished build with `-autoplay`
- set `AlwaysStartOn` to `true` at the top of `Scripts/AutoPlay/AutoPlay.cs`

**What it plays:** open `Scenes/House` for everything in order, about 34 minutes: the house, the level select screen, all 12 levels, open Cozy Cove with the gem cave, and round again. To watch one level, open its scene and press Play. A level takes about two to three minutes, and the journey goes on from there.

**For screenshots:** the red sign shows that it is on, the time since this scene started, and what it is doing. The Console says the same in lines that start with `[AutoPlay]`.

**Good to know:**
- It keeps its own progress and forgets it when the game closes, so your real save stays as it is.
- Turning it on in the middle of a level starts that level over. Turning it off hands you the controls right there.
- If it gets stuck it writes `[AutoPlay] STUCK` with the reason, starts the level over, and after three tries moves on to the next one.

**When you change a level,** change its route too. Routes are lists of steps with places in the level (x and z): `LevelPlayer.cs` has the eleven levels and open Cozy Cove, `CrashPlayer.cs` The Crash, `HousePlayer.cs` the house and `SelectPlayer.cs` the level select screen. The routes look up some of the levels' fields by name, so a renamed field needs renaming there as well. A new level needs a route added to `LevelPlayer.cs`.

**Before releasing the game,** set `Available` to `false` in `AutoPlay.cs` to leave it out.

## Open Cozy Cove: a trial

Open `Scenes/OpenCove` and press **Play**. This is one open version of Cozy Cove to try out walking anywhere. It is not on the level select screen, and finishing it does not change saved progress. The 12 levels are unchanged.

The camera follows close behind and turns by itself as you walk. To turn it yourself, use **Z and C**, hold the **right mouse button** and move the mouse, use the **right stick**, or on a phone slide a finger on the right half of the screen. All other controls are the same as in The Crash.

The compass points at everything left to do: yellow beads for things to collect, brown for the moose before you meet, and red for the exit puck once it opens. The nine places can be done in any order.

**The Gem Cave** is a mini level inside it. Swim to the gleaming hole in the lagoon and press Space to dive. The cave is dark, and each of its 12 gems lights up part of it. Nine wake when somebody comes close, and the moose has to headbutt the three inside rocks. Waking all of them wakes the big one. Swim back to the pool and press Space to leave. The cave is optional and does not hold the exit puck shut. `GemCave.cs` has its shape, gems and lights, and `OpenCoveCave.cs` has the way in and out.

**Click "Open Cozy Cove" in the Hierarchy to change** how far back the camera stands and how quickly it turns by itself.

**Where things are**, in `Scripts/Levels/Open`: `OpenLevel.cs` has the camera, compass, footprints and all-round sky that any open level can use, and `OpenCove.cs` is the bay. `Resources/SkyOpen.bytes` and `SandOpen.bytes` are made from the sky and beach sand in the Headspce project.

## The House: the opening

The house opens like a dollhouse. You are the child: hide while Gramps counts to ten, get found, go up to the attic and pick a book. The book opens and leads to the level select screen.

**Controls:** arrows, WASD or the left stick to walk. Space or the bottom gamepad button hides, comes out again, giggles, picks the book and moves talk along. Escape or the right gamepad button skips to the level select screen.

**Hiding places:** the coats, the cupboard under the stairs, the box in the garage, behind the car, under the kitchen table, Gramps' wardrobe and the tent. Gramps looks in two wrong places first, unless you giggle. If you aren't hidden by ten, he keeps counting.

**Click "The House" in the Hierarchy to change** how long each count takes, which scene comes next, and whether to skip the front of the house opening.

**Where things are**, in `Scripts/Levels/House`: `HouseLevel.cs` has the story and dialogue. `StoryHouse.cs` is the building and `StoryRooms.cs` the furniture and hiding places. `HousePerson.cs` moves the child and Gramps, and `HomemadeBook.cs` is the book. `Resources/ChildPaper.bytes` and `GrampsPaper.bytes` hold their 30 drawings each.

**For the ending:** every room has its own light. `house.SetLight(Room.Kitchen, 0f)` turns one off.

## Cozy Cove 1: The Crash

Choose the first puck on the level select screen, or open `Scenes/CozyCove_1` and press **Play** to go straight there.

| | Keyboard | Gamepad |
| --- | --- | --- |
| Move | Arrows or WASD | Left stick |
| Duck: hop, and hold to glide. Moose: headbutt | Space | Bottom button |
| Duck: turn sideways (hold) | Shift | Left button |
| Collect one thing at a hotspot (tap) | E | Right shoulder |
| Swap between duck and moose | Tab or Q | Top button |
| Back to level select | Escape | Right button |

**What happens:** the duck crashes, slips sideways through the driftwood and meets the moose. The moose pushes the beach ball into the pool so the duck can hop across on it. Collecting every seashell, bottle cap and sand dollar opens the exit puck.

**Collecting:** there are three hotspots each of seashells, bottle caps and sand dollars, spread along the beach. When you come close, a yellow star jumps out of the ground with the face of whoever can harvest there, and it sinks away again when you leave. The duck's spots are up high. The moose's have something heavy on top, which it moves out of the way before it digs. The rest suit either, so they show whoever you are playing. There are three spots of each sort. Stand on one and tap the button to pick things up one at a time until the spot is bare. Each spot holds 20, which makes 60 of each. To change that, click **The Crash** in the Hierarchy and set **Per Hotspot**. The spots are listed near the top of `CrashLevel.cs`, and `Keepsakes.cs` has the hotspots and what lies in them.

**The beach** is about 200 meters long from the crash to the end of the dock, where the exit puck is. To change the length, edit `SandEnd` and `DockLength` at the top of `CrashBeach.cs`. `Heavy.cs` has the rowing boat and the boulder.

**Running:** past the pool, holding one direction for a moment turns the walk into a run. Letting go, turning or coming near a hotspot goes back to a walk.

**The sea** is `Resources/DDM_Sea.shader`. Its first settings are the gap between waves, their speed, their height and how far they wash up the sand, followed by the three water colours.

**The duck and water:** the duck glides on its wings and floats like a real duck. It paddles its feet as it swims. It can't hop off water, and the far bank of the pool is a stone ledge, so it still needs the ball to get across.

**Gramps and the child** speak once, when the moose first stands up. Click **The Crash** in the Hierarchy to change **Child Line** and **Gramps Line**. **Skip Opening** starts on the beach.

**Where things are:** `CrashLevel.cs` has the story, dialogue and rules. `CrashBeach.cs` has the scenery and where everything stands. `Walkers.cs` has the duck and moose, and `Stage.cs` the walls and floors, all ready for the next levels. `Resources/MoosePaper.bytes` holds the moose's 40 drawings.

**Adding another level:** make a scene named after its world and puck, such as `CozyCove_1` or `DismalDesert_2`, and add it to the build's scene list. Its puck then loads it. Until then the screen says COMING SOON. When the player wins, call `DuckDuckMoose.LevelProgress.Finish(1, 1)` with the world and level number.

## The other eleven levels

Every level works like The Crash: three kinds of thing, three hotspots of each, 20 in each hotspot, and a red puck that opens when everything is collected. Each also hides something of its own.

| Scene | Name | What it is about | To collect |
| --- | --- | --- | --- |
| CozyCove_2 | Tide Pools | The sea breathes in and out: low water bares the reef, high water floats the duck up. A sleepy turtle ferries the moose | Sea glass, rope knots, glass floats |
| CozyCove_3 | The Shell Arch | Shell steps lead to a blowhole that throws the duck up onto the arch | Angel wings, spiral shells, pearls |
| DismalDesert_1 | The Railroad | A rockfall blocks the way. The duck slips into the loading pen, the moose throws the switch, and the train clears the line | Northbound tickets, signal glass, railroad spikes |
| DismalDesert_2 | Tumbleweed Pass | The duck shelters from the wind behind the moose. Quicksand, and a giant tumbleweed | Unsent postcards, desert roses, telegraph wire |
| MeteorMountains_1 | The Foothills | Meteors always fall on the lodestone, so wherever the moose rolls it, something breaks | Ember stones, trail markers, purple crystals |
| MeteorMountains_2 | The Long Climb | Straight up. Hot vents lift the duck, and winches bring up the moose | Meteor iron, ice lenses, echoes |
| CrescentClouds_1 | Soft Steps | Clouds carry the duck. Bouncing on a rain cloud makes a rainbow, and a rainbow carries the moose | Cloud wool, flock feathers, rainbow pieces |
| CrescentClouds_2 | Join The Stars | Light the seven stars in order. The lines between them carry the moose | Star sparks, silver thread, moonstones |
| CrescentClouds_3 | The Moon Boat | It leans and sails toward the end the moose stands on. The other end lifts the duck | Fallen wishes, moon dust, comet ribbons |
| GaleGrasslands_1 | The Open Field | Gusts flatten the grass, carry the duck over creeks and stop it in its tracks | Dandelion clocks, maple keys, kite tails |
| GaleGrasslands_2 | The Windmill | Free the sails, ride them up, and find the last lost duck | Barley stalks, cattails, brass gears |

**To play one straight away,** open its scene and press **Play**, or press **F** on pucks in the level select screen until it is unlocked. All the scenes are already in the build list. If any go missing, choose **Duck Duck Moose > Create The Other Level Scenes** in the menu bar.

**On a phone:** the left thumb is the stick, anywhere on the left half. The buttons at the right are HOP (BUTT for the moose), GRAB, SWAP, THIN (turn sideways) and X (leave). On a phone they are always there, and elsewhere they appear at the first touch, and the hints change their wording. The layout is the list of spots at the top of `TouchPad.cs`.

**To change a level,** click it in the Hierarchy: **Per Hotspot** is how much each spot holds, and **Skip Opening** goes straight to playing.

**To rename or swap a collectible,** edit its line in `Finds.cs`. The picture on screen is the same model.

**The ending:** when The Windmill is finished it loads a scene named `Ending` if the build has one, and the level select screen if not.

**Where things are,** in `Scripts/Levels/Mini`: one file per level, plus `MiniLevel.cs` (the rules they share), `Gadgets.cs` (things that move) and `Props.cs` (scenery).

**For phones:** each level draws its land in a few large pieces, has no post-processing, and uses a plainer sea on phones. Not yet measured on a real one.
