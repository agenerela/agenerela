# 009 results

Machine: the lead's laptop (RTX 4060), 5 December 2026. Code: test at `2bc7a5e5`, in the detached worktree the demo
video was recorded in, with that game's library already imported.

| File | Size | Notes |
|---|---|---|
| framework-3840x2160.mp4 | 449 MB | 4:15.5 (255.5 s, 15,328 frames), 3840×2160, 60 fps, H.264, silent; recorded in 336 s |
| painted-realm-art.zip | 285 MB | 273 files: world 7's court and lore, and the event pictures |
| demo-video-4k60.mp4 | 488 MB | the demo video's silent 4K60 master, 4:31, unchanged |

Overlays seen: none. Checked on frames every 6 s across the whole take. The only boxes on screen are the game's own
hover cards (a ruler's quote over the map), which `realm.demo.txt` shows too.
Paintings: all painted. The court's six faces and banners, the Kharaz header, and the three event cards (The Shadow
at the Gates, The Weeping Crown, Salt and Shadow) are the cached paintings.
Timeline errors or changes: none to the timeline. **One setup step the request did not list:** the court is cached
under the local image model's key, so the editor must find that model, or 11 of its 12 pictures fall back to the art
pack while the event cards still look right. A first take on 5 December had an empty court for that reason and was
discarded. The second take ran with `AGENERELA_SDCPP_MODELS` and `AGENERELA_SDCPP_LIBRARY` set to the laptop's copy of
the model, and the log read 2 pictures from the cache behind the loading card and the other 10 from the cache in the background, none left to the art pack. Another machine recording more shots from
`painted-realm-art.zip` needs the same: Settings → Painted art on Local, with the model's files where
`com.agenerela.sdcpp` looks for them, even though nothing is painted.

Shot start times, read from a frame every 2 s (so each within about 2 s): G1 0:00, G2 0:03, G3 0:11, G12 0:22,
G9 0:59, G6a 1:12, G10 1:21, G4 1:47, G5 2:05, G6b 2:17, G8 2:30 (with The Red Comet's and Tides of Jorvholm's cards at
2:30 and 2:42), G7 2:53, G11 3:13 (turn 29's card, then turn 31's at 3:32, what the storyteller was told at 3:44 and the
Tales panel at 4:00), fade out 4:14.

Where the files are: on the lead's laptop in `.scratch/explainer-footage/out/` of the main checkout, for the lead to
carry to `D:\Unity_Projects\agenerela\.scratch\explainer-footage\footage\` on the 5080 machine.
