# 009: Painted Realm footage for the framework explainer

Status: done (5 December 2026, [results](results.md))

**Why.** A second explainer video for the final presentation is being made on the RTX 5080 machine: about
4:40, about the framework itself, with each framework feature proved by a real shot from Painted Realm. It
needs the game's footage **without** the demo video's callouts, chapter cards and titles, because the
explainer draws its own labels over the shots. The shots must show the painted court and event pictures. They
replay from a cache that only the machine which played the 1 December game has; the 5080 machine has no cache.

This is a recording, not a measurement: no model is called (the replay is a kept game), and nothing here goes
into `findings.md`.

**Machine.** The lead's machine that recorded the demo video, with this game's painted-art cache in
`%USERPROFILE%\AppData\LocalLow\DefaultCompany\GreyBoxStrategy\painted-realm-art\`.

## What to deliver

| # | File | Why |
|---|---|---|
| 1 | `framework-3840x2160.mp4`: the timeline [`framework.demo.txt`](framework.demo.txt) recorded at 3840×2160, 60 fps | The shots. The timeline is `realm.demo.txt` with every overlay step removed (callout, note, title, chapter, dim, clear) and everything else kept, so each shot holds as long as its callout did |
| 2 | `painted-realm-art.zip`: the whole `painted-realm-art` folder above | So the 5080 machine can record more shots itself later, with the real pictures |
| 3 | `demo-video-4k60.mp4` from `.scratch/final-deck/`: the demo video's silent 4K60 master | A fallback, if a shot is missing from file 1 |

None of these goes into git. Put them where the lead can carry them to the 5080 machine, which reads them from
`D:\Unity_Projects\agenerela\.scratch\explainer-animation\footage\`.

## Steps

1. Pull `test`. Copy `framework.demo.txt` from this folder to
   `Demos/GreyBoxStrategy/Assets/GreyBoxStrategy/Screen/Demo/Timelines/framework.demo.txt`. **Don't commit it, or
   the `.meta` Unity makes for it.** Delete both when you're done.
2. Open the game in the editor through the Unity CLI (`unity open Demos/GreyBoxStrategy`), as
   [`environment.md`](../../llm-wiki/environment.md#the-unity-cli-in-game-checks) describes, and wait for the
   import to finish.
3. Record, as `Screen/Demo/Editor/DemoCapture.cs` documents:
   ```
   unity command script eval -- --code 'return GreyBoxStrategy.Realm.Demo.Editor.DemoCapture.Prepare(3840, 2160);'
   unity command editor.playmode start
   unity command script eval -- --code 'return GreyBoxStrategy.Realm.Demo.Editor.DemoCapture.Begin("framework", 3840, 2160, 60);'
   ```
   Progress is in `Demos/GreyBoxStrategy/Logs/Demo/status.txt`; the file is
   `Demos/GreyBoxStrategy/Logs/Demo/framework-3840x2160.mp4`. The timeline runs about 4½ minutes of game time.
   Recording is slower than real time, because the clock is the frame count.
4. Check the file before sending it:
   - it plays from the title roll to the tale's end, 3840×2160 at 60 fps (`ffprobe` it);
   - **no callout, note, chapter card or title appears anywhere**;
   - the court's faces and the event cards are the paintings, not the art pack's fallback faces. If they are
     fallbacks, the cache isn't being read: stop and say so in `results.md`.
5. Zip `painted-realm-art` (file 2) and copy the demo master (file 3).
6. Write `results.md` in this folder from the template below, set this file's status to done, and push both to
   `test` (docs only, one commit).

## The shots the explainer cuts from file 1

In the timeline's order. The explainer cuts them by timecode, so a list of when each starts helps, but is
optional (the third column of the template).

| Shot | What it shows | Timeline section (from `realm.demo.txt`) |
|---|---|---|
| G1 | The map at turn 1, the realms and their capitals | the opening roll |
| G2, G3 | Kharaz's agent header in the Realms panel, then its Ruler tab with the persona | "1 · RULERS" |
| G12 | The painted court: the rivals' faces, your sea-queen and her banner | "2 · PICTURES" |
| G9, G6a | The advisor's plan in the inspector's Answer tab, then what it was told (Told tab) | "3 · YOUR ADVISOR" |
| G10 | The storyteller's event card: its title, story, picture and the struck realm | "4 · THE STORYTELLER" |
| G4, G5, G6b | Mornath's war decision: the reply field by field, the legal-move chips and a left-out move, the memory lines | "5 · A RULER'S TURN" |
| G8 | Turns 14 to 19 at speed, on the whole map | "6 · WAR" |
| G7 | Kharaz's peace offer, the guard line and the meter under 1% | "7 · GUARDS" |
| G11 | The tale: the pretender's dilemma and "Vaelthorin defied him" | "8 · A TALE" |

## results.md template

```
# 009 results

Machine: <name>, <date>. Code: test at <commit>.

| File | Size | Notes |
|---|---|---|
| framework-3840x2160.mp4 | | duration, resolution, frame rate |
| painted-realm-art.zip | | number of files |
| demo-video-4k60.mp4 | | |

Overlays seen: none / <where>.
Paintings: all painted / fallback faces at <where>.
Timeline errors or changes: none / <what and why>.

Shot start times (optional): G1 0:00, G2 …, …
Where the files are: <path or how they were carried>.
```
