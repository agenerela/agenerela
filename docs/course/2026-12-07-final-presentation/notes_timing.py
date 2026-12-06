# Times each slide's script (its speaker notes) at 130 words a minute and sums each part, rounding each
# slide to 5 s. Slide 12 adds the 274 s explainer video. Gives the times in the README's slide map.
# Run: python notes_timing.py Agenerela-Final-Presentation.pptx   (needs python-pptx)
import sys, pptx

PART = {**{n: "A" for n in range(1, 6)}, 6: "B", 7: "B", 8: "C", 9: "C", 10: "C", 11: "D", 12: "D",
        13: "E", 14: "E", 15: "E", **{n: "F" for n in range(16, 20)}}
VIDEO = {12: 274}

p = pptx.Presentation(sys.argv[1])
parts = {}
for i, s in enumerate(p.slides, 1):
    t = s.notes_slide.notes_text_frame.text if s.has_notes_slide else ""
    w = len(t.split())
    sec = int(5 * round((w / 130 * 60 + VIDEO.get(i, 0)) / 5))
    if i in PART: parts[PART[i]] = parts.get(PART[i], 0) + sec
    print(f"{i:2}  {w:4} words  {sec // 60}:{sec % 60:02d}")
tot = sum(parts.values())
for k in sorted(parts): print(k, f"{parts[k] // 60}:{parts[k] % 60:02d}")
print("total", f"{tot // 60}:{tot % 60:02d}")
