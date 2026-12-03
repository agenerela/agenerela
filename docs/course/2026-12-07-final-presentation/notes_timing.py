# Times each slide's speaker notes at 140 words a minute, and sums each part (README, "Who presents what").
# Leaves out "If asked", TEAM NOTE and bracketed lines, and slide 12's chapter lines, said over the 271 s video.
# Run: python notes_timing.py Agenerela-Final-Presentation.pptx   (needs python-pptx)
import sys, re, pptx
p = pptx.Presentation(sys.argv[1])
parts = {}
for i, s in enumerate(p.slides, 1):
    t = s.notes_slide.notes_text_frame.text if s.has_notes_slide else ""
    lines = t.split("\n"); head = lines[0]
    m = re.search(r"\(part (\w)\)", head)
    sp = []
    for l in lines[1:]:
        if not l.strip() or l.startswith(("If asked", "TEAM NOTE", "Likely", "- (")): continue
        if i == 12 and re.match(r"- \d:\d\d", l): continue   # said over the running video
        sp.append(re.sub(r"^HAND-OFF: ", "", l))
    w = sum(len(l.split()) for l in sp); sec = w / 140 * 60
    if i == 12: sec += 271
    r5 = int(5 * round(sec / 5))
    if m: parts[m.group(1)] = parts.get(m.group(1), 0) + r5
    print(f"{i:2} {w:4} words -> {r5:4} s | {head[:80]}")
tot = 0
for k, v in sorted(parts.items()):
    tot += v; print(k, f"{v//60}:{v%60:02d}")
print("total", f"{tot//60}:{tot%60:02d}")
