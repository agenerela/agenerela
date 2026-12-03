// Builds Agenerela-Final-Presentation.pptx: the COMP 490 final presentation, 7 to 11 December 2026.
//
// Needs Node with pptxgenjs, react, react-dom, react-icons and sharp installed somewhere on
// NODE_PATH (they are not project dependencies):
//     npm install pptxgenjs react react-dom react-icons sharp      (in any scratch folder)
//     NODE_PATH=<that folder>/node_modules node build-deck.js
//
// The style is our October deck's (../2026-10-15-design-presentation/build-deck.js). The course
// template's design is not used; its instructions are, and the README lists each one with the
// slide that meets it. The font is Arial only (the wordmark on the title and Q & A slides is an
// image, in the logo's Bahnschrift),
// because the team edits the deck in Google Slides. Every figure except the game frame is drawn
// here as shapes and charts, so it stays editable after the import. The logo and wordmark
// (figures/agenerela-logo-wordmark.png) are drawn from tools/branding's traced geometry.
//
// Every number on a slide is in numbers.md beside this file, with the command or page it came
// from. Change it there and here together.

const fs = require("fs");
const path = require("path");
const pptxgen = require("pptxgenjs");
const JSZip = require("jszip"); // ships with pptxgenjs
const React = require("react");
const RDS = require("react-dom/server");
const sharp = require("sharp");
const fa = require("react-icons/fa6");

const HERE = __dirname;
const FIG = (n) => path.join(HERE, "figures", n);
const OUT = process.env.DECK_OUT || path.join(HERE, "Agenerela-Final-Presentation.pptx");
// The demo video: not committed loose; it lives inside the .pptx once built. Default: the repository root's .scratch (README, "Rebuilding").
const VIDEO = process.env.DEMO_VIDEO || path.join(HERE, "..", "..", "..", ".scratch", "realm-demo-video", "realm-v2-1080p60.mp4");

// ---------- design tokens ----------
const C = {
  ink: "111111", ink2: "333333", ink3: "595959", line: "BFBFBF", rule: "D9D9D9",
  fill: "F1F3F7", blue: "1F5FD1", blueLt: "E3ECFC", blueDk: "123C8C", white: "FFFFFF",
  dark: "1C1C1C", navy: "1B2433", cyan: "26D9FC", dark2: "2A2D33", onDark: "D5D8DE", onDark2: "A3A8B0", blueOnDark: "9DBDF7",
  green: "1E7B45", greenLt: "E2F2E8", amber: "8A5A00", amberLt: "FCF0D9", grey: "6B6B6B", greyLt: "EEEEEE",
};
const F = { sans: "Arial" };
// One type scale for every slide (rubric: consistent font size). Nothing below 10 pt.
const S = { title: 26, kicker: 11, head: 16, body: 14, table: 12, small: 12, cap: 11, src: 10 };

const TEAM = ["Yevhen Mishchenko", "Hunter Hudson", "Timothy Brustinov", "Tigran Kolsuzyan", "Hero Jaiyen", "Maxim Goloubitsky"];
const TBD = "TBD";
// Who presents each part (README "Slide map"); decided 1 December, part D on 3 December.
const PRESENTER = { A: "Tigran Kolsuzyan", B: "Hunter Hudson", C: "Maxim Goloubitsky", D: "Yevhen Mishchenko", E: "Timothy Brustinov", F: "Hero Jaiyen" };
let TOTAL = 0; // set before the slides are drawn
let videoSlide = 0; // the full-screen video slide's number, for the timing added after the build
const VIDEO_MS = 270634; // the video's length (ffprobe), the timing's play duration

const pres = new pptxgen();
pres.layout = "LAYOUT_16x9"; // 10 x 5.625 in, the template's size
pres.title = "Agenerela: COMP 490 Final Presentation";
pres.author = "Agenerela team";
pres.company = "California State University, Northridge";

// ---------- helpers ----------
// "**bold**" and "`code`" inside a string become runs.
function runs(str, base) {
  const out = [];
  const re = /(\*\*[^*]+\*\*|`[^`]+`)/g;
  let last = 0, m;
  while ((m = re.exec(str))) {
    if (m.index > last) out.push({ text: str.slice(last, m.index), options: { ...base } });
    const t = m[0];
    if (t.startsWith("**")) out.push({ text: t.slice(2, -2), options: { ...base, bold: true } });
    else out.push({ text: t.slice(1, -1), options: { ...base, bold: true } });
    last = m.index + t.length;
  }
  if (last < str.length) out.push({ text: str.slice(last), options: { ...base } });
  return out;
}

function text(s, str, o) {
  const base = { fontFace: F.sans, fontSize: o.size || S.body, color: o.color || C.ink };
  if (o.bold) base.bold = true;
  if (o.italic) base.italic = true;
  s.addText(runs(str, base), {
    x: o.x, y: o.y, w: o.w, h: o.h, margin: o.margin ?? 0, valign: o.valign || "top",
    align: o.align || "left", isTextBox: true, paraSpaceAfter: o.psa || 0,
    lineSpacingMultiple: o.lsm || 1.0, charSpacing: o.cs,
  });
}

// Bulleted list: items are strings ("**bold** rest") or [string, level].
function bullets(s, items, o) {
  const paras = [];
  items.forEach((it, i) => {
    const [str, lvl] = Array.isArray(it) ? it : [it, 0];
    const base = { fontFace: F.sans, fontSize: lvl ? (o.size2 || S.small) : (o.size || S.body), color: lvl ? C.ink2 : C.ink };
    const r = runs(str, base);
    r[0].options = { ...r[0].options, bullet: lvl ? { indent: 14 } : { indent: 16 }, indentLevel: lvl, paraSpaceBefore: i && !lvl ? (o.gap ?? 6) : 2 };
    r[r.length - 1].options = { ...r[r.length - 1].options, breakLine: i < items.length - 1 };
    paras.push(...r);
  });
  s.addText(paras, { x: o.x, y: o.y, w: o.w, h: o.h, margin: 0, valign: "top", isTextBox: true });
}

let slideNo = 0;
function header(s, kicker, title, part) {
  slideNo++;
  s.background = { color: C.white };
  text(s, kicker, { x: 0.4, y: 0.24, w: 6.6, h: 0.22, size: S.kicker, bold: true, color: C.blue, cs: 1.5 });
  text(s, title, { x: 0.4, y: 0.47, w: 6.9, h: 0.55, size: S.title, bold: true });
  if (part) {
    s.addText([{ text: "Presenter: ", options: { color: C.ink3 } }, { text: PRESENTER[part], options: { bold: true, color: C.ink } },
               { text: `  ·  part ${part}`, options: { color: C.ink3 } }],
      { shape: pres.shapes.ROUNDED_RECTANGLE, rectRadius: 0.15, x: 6.6, y: 0.2, w: 3.05, h: 0.32,
        fill: { color: C.fill }, line: { color: C.fill }, fontFace: F.sans, fontSize: S.cap, align: "center", valign: "middle", margin: 0 });
  }
  text(s, `${slideNo} / ${TOTAL}`, { x: 8.85, y: 5.3, w: 0.8, h: 0.2, size: S.src, color: C.ink3, align: "right" });
}

// Source and caption line at the bottom (template: "Source: ...").
function source(s, str) {
  text(s, str, { x: 0.4, y: 5.12, w: 8.35, h: 0.4, size: S.src, italic: true, color: C.ink3, valign: "bottom" });
}

// Status of what the slide shows: built, work (In work), planned, partly.
const STATUS = {
  built: ["Built", C.green, C.white, C.green, null],
  work: ["In work", C.white, C.blue, C.blue, null],
  partly: ["Partly", C.white, C.green, C.green, null],
  planned: ["Planned", C.white, C.grey, C.grey, "dash"],
};
function tag(s, status, x, y, w = 0.85, h = 0.26) {
  const [label, fill, color, line, dash] = STATUS[status];
  s.addText(label, {
    shape: pres.shapes.ROUNDED_RECTANGLE, rectRadius: 0.12, x, y, w, h,
    fill: { color: fill }, line: { color: line, width: 1.25, dashType: dash || "solid" },
    fontFace: F.sans, fontSize: S.cap, bold: true, color, align: "center", valign: "middle", margin: 0,
  });
}

function num(s, x, y, n, d = 0.3, fill = C.blue, color = C.white) {
  s.addText(String(n), {
    shape: pres.shapes.OVAL, x, y, w: d, h: d, fill: { color: fill }, line: { color: fill },
    fontFace: F.sans, fontSize: 12, bold: true, color, align: "center", valign: "middle", margin: 0,
  });
}

function box(s, x, y, w, h, fill = C.fill, line = null, dash = null, r = 0.06) {
  s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x, y, w, h, rectRadius: r, fill: { color: fill },
    line: line ? { color: line, width: 1.25, dashType: dash || "solid" } : { color: fill } });
}

function arrow(s, x1, y1, x2, y2, color = C.ink3, width = 1.75, dash) {
  const flipH = x2 < x1, flipV = y2 < y1;
  s.addShape(pres.shapes.LINE, { x: Math.min(x1, x2), y: Math.min(y1, y2), w: Math.abs(x2 - x1), h: Math.abs(y2 - y1), flipH, flipV,
    line: { color, width, endArrowType: "triangle", dashType: dash || "solid" } });
}

// A table with a dark header row. rows: arrays of strings ("**bold**" works).
function table(s, head, rows, o) {
  const fs = o.size || S.table;
  const cell = (str, extra = {}) => ({ text: runs(String(str), { fontFace: F.sans, fontSize: fs, color: C.ink }), options: { valign: "middle", ...extra } });
  // A status cell: { status: "built" } shows the status word in its colour, so it moves with the row.
  const statusCell = (st, extra) => {
    const [label, fill, color, line] = STATUS[st];
    const solid = fill !== C.white;
    return { text: label, options: { ...extra, bold: true, align: "center", valign: "middle", fontFace: F.sans, fontSize: fs,
      color: solid ? C.white : line, fill: { color: solid ? fill : extra.fill.color } } };
  };
  const data = [head.map((h) => ({ text: h, options: { bold: true, color: C.white, fill: { color: C.dark2 }, fontFace: F.sans, fontSize: fs, valign: "middle" } }))];
  rows.forEach((r, i) => data.push(r.map((c) => {
    const extra = { fill: { color: i % 2 ? C.white : C.fill } };
    return c && c.status ? statusCell(c.status, extra) : cell(c, extra);
  })));
  s.addTable(data, { x: o.x, y: o.y, w: o.w, colW: o.colW, rowH: o.rowH || 0.3, border: { type: "solid", pt: 0.5, color: C.rule }, margin: o.margin || [3, 6, 3, 6], autoPage: false });
}

async function icon(Comp, color = "#FFFFFF") {
  const svg = RDS.renderToStaticMarkup(React.createElement(Comp, { color, size: "256" }));
  const buf = await sharp(Buffer.from(svg)).png().toBuffer();
  return "image/png;base64," + buf.toString("base64");
}
async function iconDot(s, x, y, d, data, fill = C.blue) {
  s.addShape(pres.shapes.OVAL, { x, y, w: d, h: d, fill: { color: fill }, line: { color: fill } });
  const pad = d * 0.24;
  s.addImage({ data, x: x + pad, y: y + pad, w: d - 2 * pad, h: d - 2 * pad });
}

// Speaker notes are the script: only the words the presenter says (the lead, 3 December).
// Times, sources and questions to be ready for are in the README's slide map.
const notes = (s, lines) => { if (lines.length) s.addNotes(lines.join("\n")); };

// ---------- the parts, for the outline and the notes ----------
// Six parts of roughly three minutes; part D is the recorded demo.
const PARTS = [
  ["A", "Introduction", "1–5", "2:55"],
  ["B", "Requirements: then and now", "6–7", "1:40"],
  ["C", "Design updates", "8–10", "2:15"],
  ["D", "Demo: Painted Realm (video 4:31)", "11–12", "5:35"],
  ["E", "GitHub repository", "13–15", "2:15"],
  ["F", "Group management, thanks", "16–19", "2:55"],
];

// ---------- slides ----------
async function build() {
  TOTAL = 21;
  const ic = {
    pen: await icon(fa.FaPenToSquare), shield: await icon(fa.FaShieldHalved), cloud: await icon(fa.FaCloud),
    repeat: await icon(fa.FaRepeat), check: await icon(fa.FaCheck), play: await icon(fa.FaPlay),
  };


  // 1 ── Title ───────────────────────────────────────────────────────────────
  {
    const s = pres.addSlide();
    slideNo++;
    s.background = { color: C.navy };
    const lh = 2.95, lw = lh * 1393 / 1023;
    s.addImage({ path: FIG("agenerela-logo-wordmark.png"), x: (10 - lw) / 2, y: 0.45, w: lw, h: lh, altText: "Agenerela logo and name" });
    text(s, `${TEAM[0]}  ·  ${TEAM[1]}  ·  ${TEAM[2]}`, { x: 0.6, y: 3.78, w: 8.8, h: 0.28, size: 14, bold: true, color: C.white, align: "center" });
    text(s, `${TEAM[3]}  ·  ${TEAM[4]}  ·  ${TEAM[5]}`, { x: 0.6, y: 4.08, w: 8.8, h: 0.28, size: 14, bold: true, color: C.white, align: "center" });
    text(s, "COMP 490 Senior Design Project  ·  Department of Computer Science, California State University, Northridge",
      { x: 0.4, y: 4.6, w: 9.2, h: 0.24, size: S.small, color: C.onDark, align: "center" });
    text(s, "Final presentation, December 2026", { x: 0.6, y: 4.88, w: 8.8, h: 0.24, size: S.small, color: C.onDark2, align: "center" });
    notes(s, [
      "Hello everyone. We're the Agenerela team: Yevhen, Hunter, Tim, Tigran, Hero and Maxim. Today we'll show you what we built since our design presentation in October, a demo, and how we worked as a team.",
    ]);
  }


  // 2 ── Outline ─────────────────────────────────────────────────────────────
  {
    const s = pres.addSlide();
    header(s, "OUTLINE", "Outline", "A");
    const cards = [
      ["Introduction", "What Agenerela is, one decision through it, and our goals"],
      ["Requirements", "The six we started with, and the ones we added"],
      ["Design updates", "What the design gained, our decision records, the phase plan"],
      ["Demo", "Painted Realm, our strategy game, in a 4½-minute video"],
      ["GitHub", "Branches and merge rules, the work in numbers, git problems"],
      ["Group management", "Our tools, who did what, group problems, thanks"],
    ];
    cards.forEach(([h, d], i) => {
      const x = 0.4 + (i % 3) * 3.12, y = 1.15 + Math.floor(i / 3) * 1.9;
      box(s, x, y, 2.97, 1.75, C.fill);
      num(s, x + 0.2, y + 0.2, i + 1, 0.36);
      text(s, h, { x: x + 0.2, y: y + 0.66, w: 2.6, h: 0.3, size: S.head, bold: true });
      text(s, d, { x: x + 0.2, y: y + 0.98, w: 2.6, h: 0.48, size: S.small, color: C.ink2 });
      text(s, `${PRESENTER["ABCDEF"[i]] === TBD ? "Presenter: TBD" : PRESENTER["ABCDEF"[i]]} · ≈ ${PARTS[i][3]}`, { x: x + 0.2, y: y + 1.46, w: 2.75, h: 0.2, size: S.cap, bold: true, color: C.blue });
    });
    source(s, "About 17½ minutes in all, then 3 minutes of questions. Times are the scripts in the speaker notes, read at about 130 words a minute.");
    notes(s, [
      "Our talk has six parts. First, what Agenerela is. Then how our requirements and our design changed. Then a demo of our strategy game, how we used GitHub, and how we managed the group.",
    ]);
  }


  // 3 ── Introduction: what Agenerela is ─────────────────────────────────────
  {
    const s = pres.addSlide();
    header(s, "1 · INTRODUCTION", "What Agenerela is", "A");
    box(s, 0.4, 1.2, 9.25, 1.0, C.blueLt);
    text(s, "A **Unity framework** that lets a language model decide what game agents do, choosing only from **actions the developer registered**.",
      { x: 0.65, y: 1.2, w: 8.75, h: 1.0, size: S.head, valign: "middle" });
    text(s, "WHAT IT GIVES A UNITY DEVELOPER", { x: 0.4, y: 2.5, w: 9.25, h: 0.22, size: S.cap, bold: true, color: C.ink3, cs: 1.2 });
    const cards = [
      [ic.pen, "No prompt plumbing", "Register actions; the framework writes the prompt and reads the reply"],
      [ic.shield, "Only legal answers", "Impossible actions and made-up targets never reach your code"],
      [ic.cloud, "A local model", "Runs beside the game, with no bill per request"],
    ];
    for (let i = 0; i < 3; i++) {
      const [img, h, b] = cards[i];
      const x = 0.4 + i * 3.12;
      box(s, x, 2.85, 2.97, 2.0, C.fill);
      await iconDot(s, x + 0.2, 3.03, 0.5, img);
      text(s, h, { x: x + 0.2, y: 3.68, w: 2.6, h: 0.3, size: S.head, bold: true });
      text(s, b, { x: x + 0.2, y: 4.02, w: 2.6, h: 0.7, size: S.small, color: C.ink2 });
    }
    source(s, "A recap of our design presentation of 15 Oct 2026; build plan §0 [1].");
    notes(s, [
      "A quick reminder from October. Agenerela is a Unity framework that lets a language model decide what game agents do, but only from actions the developer registered.",
      "",
      "For a developer, that means three things. No prompts to write. Only legal answers reach your code. And it runs on a local model, right beside the game.",
    ]);
  }

  // 4 ── Introduction: how it works ──────────────────────────────────────────
  {
    const s = pres.addSlide();
    header(s, "1 · INTRODUCTION · BACKGROUND KNOWLEDGE", "One decision, start to finish", "A");
    const y0 = 1.25, h0 = 2.55;
    // the game
    box(s, 0.4, y0, 2.2, h0, C.white, C.ink2);
    text(s, "YOUR GAME", { x: 0.55, y: y0 + 0.12, w: 1.9, h: 0.22, size: S.cap, bold: true, color: C.ink3, cs: 1.5 });
    num(s, 0.55, y0 + 0.45, 1);
    text(s, "**Asks** an agent, when its own systems decide", { x: 0.95, y: y0 + 0.42, w: 1.55, h: 0.75, size: S.small });
    num(s, 0.55, y0 + 1.6, 5);
    text(s, "**Runs** the chosen action in its own handler", { x: 0.95, y: y0 + 1.57, w: 1.55, h: 0.75, size: S.small });
    // agenerela
    box(s, 3.0, y0, 3.9, h0, C.blue);
    text(s, "AGENERELA", { x: 3.15, y: y0 + 0.12, w: 3.5, h: 0.22, size: S.cap, bold: true, color: C.white, cs: 1.5 });
    const steps = [
      [2, "Offers only what is legal now", "Actions from the agent's state, targets it can see"],
      [4, "Checks the answer", "Guards turn an illegal or ungrounded choice into none"],
    ];
    steps.forEach(([n, h, b], i) => {
      const yy = y0 + 0.45 + i * 1.15;
      num(s, 3.15, yy, n, 0.3, C.white, C.blue);
      text(s, h, { x: 3.55, y: yy - 0.02, w: 3.25, h: 0.3, size: S.body, bold: true, color: C.white });
      text(s, b, { x: 3.55, y: yy + 0.3, w: 3.25, h: 0.5, size: S.small, color: C.white });
    });
    // the model
    box(s, 7.3, y0, 2.35, h0, C.white, C.ink3, "dash");
    text(s, "THE MODEL", { x: 7.45, y: y0 + 0.12, w: 2.0, h: 0.22, size: S.cap, bold: true, color: C.ink3, cs: 1.5 });
    num(s, 7.45, y0 + 0.45, 3);
    text(s, "**Chooses** one action, one target and a line to say", { x: 7.85, y: y0 + 0.42, w: 1.7, h: 0.9, size: S.small });
    text(s, "Local, through Ollama; never touches the game", { x: 7.45, y: y0 + 1.6, w: 2.1, h: 0.7, size: S.small, italic: true, color: C.ink3 });
    // arrows
    arrow(s, 2.62, y0 + 0.6, 2.98, y0 + 0.6, C.blue, 2.25);
    arrow(s, 6.92, y0 + 0.6, 7.28, y0 + 0.6, C.blue, 2.25);
    arrow(s, 7.28, y0 + 1.75, 6.92, y0 + 1.75, C.blue, 2.25);
    arrow(s, 2.98, y0 + 1.75, 2.62, y0 + 1.75, C.blue, 2.25);
    // example strip
    text(s, "IN OUR DEMO, PAINTED REALM: A STRATEGY GAME WHERE EVERY RULER IS AN AGENT", { x: 0.4, y: 3.98, w: 9.25, h: 0.22, size: S.cap, bold: true, color: C.ink3, cs: 1.0 });
    const flow = ["**Asked:** a ruler's turn and what it sees", "**Offered:** fortify, recruit, declare war, …", "**Chosen:** one order and a chronicle line", "**Checked**, then the game carries it out"];
    const fw = 2.05, fg = 0.35;
    flow.forEach((f, i) => {
      const x = 0.4 + i * (fw + fg);
      box(s, x, 4.28, fw, 0.62, C.fill);
      text(s, f, { x: x + 0.12, y: 4.28, w: fw - 0.24, h: 0.62, size: S.small, valign: "middle" });
      if (i < 3) arrow(s, x + fw + 0.05, 4.59, x + fw + fg - 0.05, 4.59, C.blue, 2.0);
    });
    source(s, "Figure 1. One decision through Agenerela; our drawing of the build plan's architecture [1, §2]. The example is Painted Realm's court orders, shown in the demo.");
    notes(s, [
      "Here is one decision, in five steps.",
      "",
      "One. The game asks an agent, whenever its own systems decide to. When and why an agent is asked always stays the developer's choice.",
      "",
      "Two. Agenerela offers the model only what is legal right now. If a country has no neighbours, declare war is not even on the list.",
      "",
      "Three. The model chooses one action, one target, and a line to say. We don't trust it, and it never touches the game.",
      "",
      "Four. We check the answer. A target the model isn't sure of, or an action that isn't allowed, becomes no action at all.",
      "",
      "Five. The game runs the action in its own code.",
      "",
      "In our demo, Painted Realm, every ruler is an agent. On its turn it is offered orders, like fortify or declare war. It picks one, with a line for the chronicle, and the game carries it out.",
    ]);
  }

  // 5 ── Goals and approach ──────────────────────────────────────────────────
  {
    const s = pres.addSlide();
    header(s, "1 · INTRODUCTION · GOALS AND APPROACH", "Goals and where they stand", "A");
    const goals = [
      ["Any game entity can be an agent", "built"], ["Developers define the actions", "built"],
      ["Only legal actions, no made-up targets", "built"], ["Agents remember what happened", "built"],
      ["Any model, even inside the game", "partly"], ["The game stays responsive", "built"],
      ["Every accuracy claim is measured", "built"], ["A working agent in under 15 minutes", "work"],
    ];
    goals.forEach(([g, st], i) => {
      const col = i % 2, row = Math.floor(i / 2);
      const x = 0.4 + col * 4.65, y = 1.2 + row * 0.62;
      box(s, x, y, 4.5, 0.52, C.fill);
      num(s, x + 0.12, y + 0.11, i + 1);
      text(s, g, { x: x + 0.55, y, w: 2.9, h: 0.52, size: S.body, valign: "middle" });
      tag(s, st, x + 3.5, y + 0.13);
    });
    box(s, 0.4, 3.78, 9.25, 1.0, C.blueLt);
    text(s, "**Approach.** The framework is the scaffolding around a small, swappable model: legal options in the request, checks on the answer, and an A/B measurement before any claim. Built in phases, each with a gate of tests we must pass.",
      { x: 0.6, y: 3.83, w: 8.9, h: 0.9, size: S.body, valign: "middle" });
    source(s, "Goals from our system design (24 Sep 2026) and October deck; status on test, 3 Dec 2026: 5 partly = Ollama only, 8 = Phase 5, in work [1, §3].");
    notes(s, [
      "These are the eight goals we set in September, and seven of them are built.",
      "",
      "Any model is partly there. Ollama works today. Cloud models, and a model shipped inside the game, come next year.",
      "",
      "Every accuracy claim is measured: that was our evaluation harness, and it closed on December third. A working agent in fifteen minutes is the editor tooling we're building now. It's due in February.",
      "",
      "Our approach in one line: the model is replaceable, the scaffolding around it is the product, and nothing counts until we measure it against a control.",
      "",
      "Now Hunter will walk you through how our requirements changed.",
    ]);
  }

  // 6 ── Requirements: the initial version ───────────────────────────────────
  {
    const s = pres.addSlide();
    header(s, "2 · REQUIREMENTS · INITIAL VERSION", "Our six starting requirements", "B");
    const rows = [
      ["3.1", "**Agents and decision requests**", "Hunter Hudson", "built"],
      ["3.2", "**Developer-authored action vocabulary**", "Timothy Brustinov", "built"],
      ["3.3", "**Action availability and the decision schema**", "Tigran Kolsuzyan", "built"],
      ["3.4", "**Target registry and target grounding**", "Hero Jaiyen", "built"],
      ["3.5", "**Swappable language-model providers**", "Yevhen Mishchenko", "partly"],
      ["3.6", "**Decision telemetry and outcome classes**", "Maxim Goloubitsky", "built"],
    ];
    table(s, ["SRS", "Requirement (one feature each)", "Owner", "Status, 3 Dec"],
      rows.map((r) => [r[0], r[1], r[2], { status: r[3] }]),
      { x: 0.4, y: 1.15, w: 9.25, colW: [0.6, 4.75, 2.3, 1.6], rowH: 0.42, size: S.table });
    text(s, "3.5 is partly built: the Ollama provider passed its Phase 2 gate on 25 October; cloud providers (Phase 6) and a model inside the shipped game (Phase 6b) are 2027 work.",
      { x: 0.4, y: 4.2, w: 9.25, h: 0.55, size: S.small, color: C.ink2 });
    source(s, "Source: Software Requirements Specification, 10 Sep 2026 (one feature per member) and build plan §6.6 [1, 2].");
    notes(s, [
      "In September, each of us owned one major requirement. These six were the first version.",
      "",
      "They cover how a game asks, what an agent can do, which options are legal, what an action aims at, which model answers, and what gets recorded.",
      "",
      "Five of the six are built and tested. Providers is partly built. Ollama works, and it runs everything you'll see in the demo. Cloud models, and a model inside the shipped game, come next year.",
    ]);
  }

  // 7 ── Requirements added since ────────────────────────────────────────────
  {
    const s = pres.addSlide();
    header(s, "2 · REQUIREMENTS · ADDED SINCE", "Requirements we added, and why", "B");
    const rows = [
      ["**Observations and memory**", "Knows what it sees and what it just did", "DR-012 · #90, #91", "built"],
      ["**Outcomes**", "Memory records what really happened", "DR-018 · PR #195", "built"],
      ["**Decision rounds**", "Many agents decide, then act in your order", "DR-021 · PR #243", "built"],
      ["**Typed parameters**", "Numbers, choices and short text beside the target", "DR-023, DR-030", "built"],
      ["**Guards**", "Checks every answer; add your own", "Phase 3 · #106–#109", "built"],
      ["**Evaluation harness**", "209 labelled prompts and A/B runs", "Phase 4", "built"],
      ["**Prompt budget**", "Measures prompts; trims only what you list", "#151 · PR #392", "built"],
      ["**Provider retry, profiles**", "Waits out a busy server; settings profiles", "DR-026 · PR #395", "built"],
      ["**Image providers**", "An action can ask for a picture: a server or a local model", "DR-025, DR-028", "built"],
      ["**Speech provider**", "A line read aloud by a voice provider", "DR-024, in review", "work"],
    ];
    table(s, ["New requirement", "What it gives the developer", "Status"],
      rows.map((r) => [r[0], r[1], { status: r[3] }]),
      { x: 0.4, y: 1.12, w: 9.25, colW: [3.0, 4.85, 1.4], rowH: 0.34, size: S.table });
    source(s, "Framework features only; the games' own features are not listed. Status on test, 3 Dec 2026. Sources: build plan §2.8, §2.9, §3, DR-012, DR-018, DR-021, DR-023 to DR-026, DR-028, DR-030 [1]; GitHub (numbers.md).");
    notes(s, [
      "These are the features we added since September. Each one came from a demo game, or from a measurement, that showed the framework was missing something.",
      "",
      "The game now reports what its action really did, and memory records that. Many agents can decide at once, then act in the order the game chooses. And actions can take parameters, like a number of troops.",
      "",
      "The guards became a pipeline, and developers can add their own. Our evaluation harness, two hundred and nine labelled test prompts and an A/B runner, was finished on December third.",
      "",
      "The prompt budget trims only what the developer marked optional. Providers wait out a busy server. An action can ask for a picture, even from a model running inside Unity. And speech is designed, and in review.",
      "",
      "Now Maxim will show how the design changed to support all of this.",
    ]);
  }

  // 9 ── Design: then and now ────────────────────────────────────────────────
  {
    const s = pres.addSlide();
    header(s, "3 · DESIGN UPDATES · ARCHITECTURE", "What the design gained", "C");
    const mods = [
      ["Agent", "Who it is, the request", ["Observations", "Memory", "Execution outcome"]],
      ["Actions and targets", "Registry, availability", ["Target categories", "Typed parameters", "Choice calls"]],
      ["Schema and prompt", "Action → target → statement", ["Prompt budget", "Options listed in prompt", "Examples with situation"]],
      ["Queue and providers", "One interface, Ollama", ["Model lifecycle", "Retry, profiles", "Image providers"]],
      ["Guards", "The grounding check", ["Guard pipeline", "Your own guards"]],
      ["Result and telemetry", "Outcome classes", ["Decision feed, log", "A/B evaluation"]],
    ];
    const bw = 2.97, bh = 1.84, gx = 0.17, gy = 0.14, pad = 0.15, ch = 0.3, cg = 0.07;
    mods.forEach(([t, sept, adds], i) => {
      const col = i % 3, row = Math.floor(i / 3);
      const x = 0.4 + col * (bw + gx), y = 1.12 + row * (bh + gy);
      box(s, x, y, bw, bh, C.white, C.ink2);
      text(s, t, { x: x + pad + 0.083, y: y + 0.1, w: bw - 2 * pad, h: 0.28, size: S.body, bold: true });
      text(s, "Sept: " + sept, { x: x + pad + 0.083, y: y + 0.4, w: bw - 2 * pad, h: 0.24, size: S.cap, color: C.ink3 });
      adds.forEach((a, j) => {
        const cy = y + 0.72 + j * (ch + cg);
        box(s, x + pad, cy, bw - 2 * pad, ch, C.blue, null, null, 0.05);
        text(s, "+ " + a, { x: x + pad + 0.083, y: cy, w: bw - 2 * pad - 0.17, h: ch, size: S.small, bold: true, color: C.white, valign: "middle" });
      });
      if (col < 2) arrow(s, x + bw + 0.01, y + bh / 2, x + bw + gx - 0.01, y + bh / 2, C.ink3, 1.5);
    });
    source(s, "Figure 2. Agenerela's modules then and now, our own drawing from build plan §2 and DR-012 to DR-032 [1]. Grey: September; blue: added since. Status on test, 3 Dec 2026.");
    notes(s, [
      "This is our design: six modules, in the order a decision flows. The grey line in each box is what we had in September. The blue chips are what we added.",
      "",
      "The agent gained observations, memory, and outcomes. The game now tells the framework what actually happened, so memory records that, not just the choice.",
      "",
      "The prompt now lists the options, because a local model never reads the schema. And providers gained retries, settings profiles, and pictures.",
      "",
      "Every chip is a framework feature that any game can use.",
    ]);
  }

  // 10 ── Design: decision records ───────────────────────────────────────────
  {
    const s = pres.addSlide();
    header(s, "3 · DESIGN UPDATES · DECISION RECORDS", "Twenty-four design decisions", "C");
    const rows = [
      ["SEPTEMBER", [["DR-009", "One library: JSON"], ["DR-010", "A project per demo"], ["DR-011", "Actions: code or asset"],
        ["DR-012", "Agents' own observations"], ["DR-013", "One provider config"], ["DR-014", "Targets from the scene"], ["DR-015", "Developer picks when"]]],
      ["OCTOBER", [["DR-016", "Guard reads confidence"], ["DR-017", "Prompt tools in package"]]],
      ["NOVEMBER", [["DR-018", "Game reports outcomes"], ["DR-019", "Optional warm-up, unload"], ["DR-020", "Targets have categories"],
        ["DR-021", "Decide all, then order"], ["DR-022", "Options with the call"], ["DR-023", "Typed parameters"], ["DR-024", "Speech, image providers"]]],
      ["", [["DR-025", "Images, cached"], ["DR-026", "Retries and profiles"], ["DR-027", "Prompt lists the options"],
        ["DR-028", "Local image models"], ["DR-029", "Thinking off by default"], ["DR-030", "Short free-text values"], ["DR-031", "Claim rule, opt-in"]]],
      ["DECEMBER", [["DR-032", "AI-assisted second label"]]],
    ];
    const cx = 1.6, cw = 1.08, cg = 0.065, rh = 0.62, rg = 0.12;
    rows.forEach(([m, items], r) => {
      const y = 1.15 + r * (rh + rg);
      if (m) text(s, m, { x: 0.4, y, w: 1.15, h: 0.26, size: S.cap, bold: true, color: C.blue, cs: 1 });
      items.forEach(([id, d], j) => {
        const x = cx + j * (cw + cg);
        box(s, x, y, cw, rh, C.fill);
        text(s, id, { x: x + 0.08, y: y + 0.05, w: cw - 0.12, h: 0.2, size: S.src, bold: true, color: C.blueDk });
        text(s, d, { x: x + 0.08, y: y + 0.24, w: cw - 0.12, h: 0.36, size: S.src, color: C.ink, valign: "top" });
      });
    });
    source(s, "Source: build plan §7, decision records DR-009 to DR-032, dated September to 1 December 2026 [1]. DR-001 to DR-008 predate the course.");
    notes(s, [
      "When a design choice would take more than an hour to undo, we write a decision record. It says what we chose, why, what we measured, and what would change our mind. We've written twenty-four since September.",
      "",
      "In October, the big one was the guard. It checks the model's own confidence in its target, because checking the player's words refused good requests.",
      "",
      "November's records added what the games needed, like outcomes, decision rounds, parameters, and image providers.",
      "",
      "And in December we recorded that our second set of test labels was checked with AI help, not by a second person working blind. We say so whenever we quote it.",
    ]);
  }

  // 11 ── Design: the phase plan ─────────────────────────────────────────────
  {
    const s = pres.addSlide();
    header(s, "3 · DESIGN UPDATES · PLAN", "Phases: planned and done", "C");
    // timeline Sep 2026 – Apr 2027, x from 2.6 to 9.6
    const months = ["Sep", "Oct", "Nov", "Dec", "Jan", "Feb", "Mar", "Apr"];
    const x0 = 2.75, x1 = 9.55, y0 = 1.12, rh = 0.38;
    const mw = (x1 - x0) / 8;
    const X = (m, d) => x0 + (m + (d - 1) / 30) * mw; // m: months since Sep
    months.forEach((m, i) => {
      text(s, m, { x: x0 + i * mw, y: y0 - 0.02, w: mw, h: 0.22, size: S.cap, color: C.ink3, align: "center" });
      s.addShape(pres.shapes.LINE, { x: x0 + i * mw, y: y0 + 0.25, w: 0, h: rh * 9 + 0.05, line: { color: C.rule, width: 0.75 } });
    });
    // [label, startM, startD, endM, endD, state, note]
    const ph = [
      ["0 · Skeleton", 0, 3, 0, 6, "done", ""],
      ["1 · Core, actions, schema", 0, 6, 1, 11, "done", "Closed 11 Oct"],
      ["2 · Provider, queue, memory", 1, 11, 1, 25, "done", "Closed 25 Oct"],
      ["3 · Validation", 1, 25, 2, 3, "done", "Closed 3 Nov"],
      ["4 · Evaluation harness", 2, 3, 3, 3, "done", "Closed 3 Dec"],
      ["5 · Editor tooling", 3, 3, 5, 22, "now", "Due 22 Feb"],
      ["6 · Cloud providers", 5, 22, 6, 8, "plan", ""],
      ["6b · In-process model", 6, 8, 6, 29, "plan", ""],
      ["7, 8 · Samples, demos", 6, 29, 7, 26, "plan", ""],
    ];
    ph.forEach(([l, sm, sd, em, ed, st, note], i) => {
      const y = y0 + 0.3 + i * rh;
      text(s, l, { x: 0.4, y, w: 2.3, h: rh - 0.06, size: S.small, valign: "middle", bold: st === "now" });
      const xa = X(sm, sd), xb = Math.max(X(em, ed), xa + 0.08);
      const fill = st === "done" ? C.blue : st === "now" ? C.blueLt : C.white;
      s.addShape(pres.shapes.RECTANGLE, { x: xa, y: y + 0.05, w: xb - xa, h: rh - 0.16, fill: { color: fill },
        line: { color: st === "plan" ? C.grey : C.blue, width: 1.25, dashType: st === "plan" ? "dash" : "solid" } });
      // labels go left of the bar where the "today" line would cross them
      const left = i === 2 || i === 3 || i === 4;
      if (note) text(s, note, { x: left ? xa - 1.25 : xb + 0.06, y, w: 1.19, h: rh - 0.06, size: S.cap, color: st === "now" ? C.blueDk : C.ink3, valign: "middle", bold: st === "now", align: left ? "right" : "left" });
    });
    // today
    const xt = X(3, 3);
    s.addShape(pres.shapes.LINE, { x: xt, y: y0 + 0.22, w: 0, h: rh * 9 + 0.1, line: { color: C.amber, width: 1.75, dashType: "dash" } });
    text(s, "Today, 3 Dec", { x: xt + 0.06, y: y0 + 0.3, w: 1.2, h: rh - 0.06, size: S.cap, color: C.amber, bold: true, valign: "middle" });
    source(s, "Figure 3. Phase plan, our drawing from build plan §3 and GitHub milestone dates [1]; phases 5 to 8 are COMP 491.");
    notes(s, [
      "Our plan is a set of phases, and each one has a gate of tests it must pass. Solid blue is closed. Light blue is where we are now. Dashed is next semester.",
      "",
      "Phase four, the evaluation harness, closed on December third, when its gate passed.",
      "",
      "Phase five, the editor tools, is under way. Eight of its thirteen issues are done, including a decision log window and a new agent wizard. It's due in February.",
      "",
      "Other providers, samples and the polished demos follow next semester.",
      "",
      "Now Yevhen will show you what all of this looks like in a game.",
    ]);
  }

  // 12 ── Demo: what to watch for ────────────────────────────────────────────
  {
    const s = pres.addSlide();
    header(s, "4 · DEMO · PAINTED REALM", "What to watch for in the demo", "D");
    s.addImage({ path: FIG("painted-realm-storyteller.jpg"), x: 0.4, y: 1.15, w: 5.3, h: 5.3 * 1080 / 1920, altText: "Painted Realm: the storyteller's event on turn 3, with its painted picture and the model's choice behind it" });
    text(s, "Figure 4. A frame from the demo video: the storyteller's event on turn 3, its picture painted while the game played by the framework's local image provider (Z-Image Turbo).",
      { x: 0.4, y: 4.18, w: 5.3, h: 0.5, size: S.cap, italic: true, color: C.ink3 });
    text(s, "ALL OF IT RUNS ON AGENERELA", { x: 5.95, y: 1.15, w: 3.7, h: 0.22, size: S.cap, bold: true, color: C.ink3, cs: 1 });
    bullets(s, [
      "**0:07 Rulers:** every realm is an agent with a persona",
      "**0:28 Pictures:** portraits and banners the framework painted",
      "**0:57 Advisor:** a plan for your turn, and what it was told",
      "**1:30 Storyteller:** an event it invents, painted as the game plays",
      "**1:52 A ruler's turn:** its answer, the legal moves, its memory",
      "**2:35 War:** turns 14 to 19, sped up",
      "**3:00 Guards:** a peace offer a guard stopped",
      "**3:20 A tale:** a chain of events that follows your choices",
    ], { x: 5.95, y: 1.45, w: 3.7, h: 3.3, size: S.small, gap: 5 });
    source(s, "Times are the video's chapters (README, \"The demo video\"). Painted Realm is Demos/GreyBoxStrategy; its pictures come from Z-Image Turbo (Demos/README.md).");
    notes(s, [
      "This is Painted Realm, our strategy game. There are six realms on a generated map. Five are ruled by a language model through Agenerela. The sixth is ours, and an advisor speaks for it.",
      "",
      "While you watch, look for the framework, not the game. Every ruler is an agent with a persona. The pictures are painted by the framework's image provider. A storyteller invents events and links them into tales. And the guards stop a bad answer.",
      "",
      "The video replays a game we played live, so you won't wait for the model.",
    ]);
  }

  // 13 ── Demo: the video ────────────────────────────────────────────────────
  {
    // "Demo: Painted Realm", part D (README, slide map). The video and nothing else, full screen: no
    // title, pill or page number; it plays in PowerPoint's full screen (the timing added at the end).
    const s = pres.addSlide();
    slideNo++; videoSlide = slideNo;
    s.background = { color: "000000" };
    if (!fs.existsSync(VIDEO)) throw new Error("Demo video not found: " + VIDEO + " (set DEMO_VIDEO; README, \"Rebuilding\")");
    const poster = "data:image/png;base64," + fs.readFileSync(FIG("painted-realm-video-poster.png")).toString("base64");
    s.addMedia({ type: "video", path: VIDEO, cover: poster, x: 0, y: 0, w: 10, h: 5.625, objectName: "Painted Realm demo video" });
    notes(s, [
      "Here is the video. It has no sound, so the captions on screen explain each part. It runs about four and a half minutes.",
      "",
      "That was Painted Realm. Every ruler, picture and story in it came from one Unity package. Now Tim will show how we used GitHub.",
    ]);
  }

  // 15 ── GitHub: branches and merge rules ───────────────────────────────────
  {
    const s = pres.addSlide();
    header(s, "5 · GITHUB · BRANCHES", "Branches, and the rules for merging", "E");
    // lanes
    const lane = (y, label, sub, color) => {
      text(s, label, { x: 0.4, y: y - 0.16, w: 1.55, h: 0.3, size: S.body, bold: true, color });
      text(s, sub, { x: 0.4, y: y + 0.12, w: 1.55, h: 0.4, size: S.cap, color: C.ink3 });
      s.addShape(pres.shapes.LINE, { x: 2.0, y, w: 7.6, h: 0, line: { color, width: 3 } });
    };
    lane(1.45, "Feature", "One per issue", C.ink3);
    lane(2.45, "test", "Default, integration", C.blue);
    lane(3.45, "main", "Releases only", C.dark);
    // feature branches merging into test
    [2.3, 3.4, 4.5, 5.6, 6.7, 7.8].forEach((x) => {
      s.addShape(pres.shapes.OVAL, { x: x - 0.07, y: 1.38, w: 0.14, h: 0.14, fill: { color: C.ink3 }, line: { color: C.ink3 } });
      arrow(s, x, 1.55, x + 0.35, 2.36, C.ink3, 1.25);
    });
    text(s, "PR and a green check", { x: 8.15, y: 1.75, w: 1.5, h: 0.4, size: S.cap, color: C.ink3 });
    // releases test -> main
    const rel = [[3.05, "v0.2.0", "18 Oct"], [4.15, "v0.3.0", "25 Oct"], [5.25, "0.4.0-preview.1", "29 Oct"], [7.4, "preview.2", "16 Nov"]];
    rel.forEach(([x, t, d]) => {
      arrow(s, x, 2.52, x + 0.3, 3.36, C.dark, 1.5);
      s.addShape(pres.shapes.OVAL, { x: x + 0.22, y: 3.37, w: 0.16, h: 0.16, fill: { color: C.white }, line: { color: C.dark, width: 2 } });
      text(s, t, { x: x - 0.35, y: 3.62, w: 1.3, h: 0.22, size: S.cap, bold: true, align: "center" });
      text(s, d, { x: x - 0.35, y: 3.83, w: 1.3, h: 0.22, size: S.cap, color: C.ink3, align: "center" });
    });
    // rules
    box(s, 0.4, 4.15, 9.25, 0.85, C.fill);
    bullets(s, [
      "**333** branches have opened a pull request so far.  **test:** pull requests only, the **Hygiene checks** must pass, no force-push or delete.  **main:** only the repository owner pushes, through release PRs.",
      "Big demo work had its own integration branches: **69-living-vale** (19 PRs), **153-gbv-v2** (5), **gbv-lab** (2).",
    ], { x: 0.55, y: 4.2, w: 9.0, h: 0.8, size: S.small, gap: 3 });
    source(s, "Figure 5. Our branch model (own drawing). Source: GitHub branch protection and tags, 3 Dec 2026; AGENTS.md \"Working conventions\" [4]; docs/RELEASING.md.");
    notes(s, [
      "We use three kinds of branch. Every piece of work starts on a feature branch named after its issue, and comes back through a pull request.",
      "",
      "Test is our default branch, where everything comes together. To merge into it, a pull request must pass our hygiene checks, and nobody can force-push to it or delete it.",
      "",
      "Main is protected. Only the repository owner can push there, through a release pull request. Each release is a tag on main, one per closed phase, and we have four so far.",
      "",
      "Our big demo games also had their own integration branch for a while, and we merged each one into test once it was stable.",
    ]);
  }

  // 16 ── GitHub: the work in numbers ────────────────────────────────────────
  {
    const s = pres.addSlide();
    header(s, "5 · GITHUB · THE WORK IN NUMBERS", "Pull requests and commits", "E");
    const stats = [["338", "Pull requests merged"], ["1,021", "Commits on test, merges excluded"], ["97", "Issues, 64 closed as done"], ["4", "Release tags on main"]];
    stats.forEach(([n, l], i) => {
      const y = 1.15 + i * 0.92;
      box(s, 0.4, y, 3.1, 0.8, C.fill);
      text(s, n, { x: 0.55, y, w: 1.15, h: 0.8, size: 26, bold: true, color: C.blue, valign: "middle" });
      text(s, l, { x: 1.65, y, w: 1.8, h: 0.8, size: S.small, valign: "middle" });
    });
    s.addChart(pres.charts.BAR, [{ name: "Merged pull requests", labels: ["Sep", "Oct", "Nov", "Dec"], values: [28, 46, 251, 13] }], {
      x: 3.75, y: 1.1, w: 3.3, h: 3.75, barDir: "col", chartColors: [C.blue],
      showValue: true, dataLabelFontSize: 12, dataLabelFontFace: F.sans, dataLabelColor: C.ink, dataLabelPosition: "outEnd",
      catAxisLabelFontSize: 12, catAxisLabelFontFace: F.sans, valAxisHidden: true, valGridLine: { style: "none" },
      showTitle: true, title: "Merged pull requests a month", titleFontSize: 12, titleFontFace: F.sans, titleColor: C.ink,
    });
    text(s, "MERGED INTO", { x: 7.3, y: 1.15, w: 2.3, h: 0.22, size: S.cap, bold: true, color: C.ink3, cs: 1 });
    table(s, ["Base", "PRs"], [["test", "306"], ["demo branches", "26"], ["main", "6"]],
      { x: 7.3, y: 1.42, w: 2.35, colW: [1.6, 0.75], rowH: 0.36, size: S.table });
    source(s, "Source: GitHub API through gh, and git on origin/test, both 3 Dec 2026; December to the 3rd; first pull request 3 Sep 2026 (numbers.md).");
    notes(s, [
      "In numbers: three hundred and thirty-eight merged pull requests, over a thousand commits, and ninety-seven issues, sixty-four of them done.",
      "",
      "Most pull requests went straight into test. Twenty-six went through the demo branches first, and six went into main.",
    ]);
  }

  // 17 ── GitHub: problems and fixes ─────────────────────────────────────────
  {
    const s = pres.addSlide();
    header(s, "5 · GITHUB · PROBLEMS AND FIXES", "Git problems, and our fixes", "E");
    const rows = [
      ["Unity `.meta` files missing, or regenerated with new GUIDs, broke asset references", "**Hygiene checks** in CI and a pre-commit hook (#41, 21 Sep)", "Required on test and main; 17 checks today"],
      ["A merge with test **silently dropped** #90's memory tests and docs", "Restored in c9d6160 (24 Oct); diff against the branch's head after every merge", "A rule in AGENTS.md \"Lessons\""],
      ["`git reset --soft` onto a moved test would have **reverted** #342 and a UI slice", "Read both `git diff origin/test...HEAD` checks before every push", "Caught before merge, 17 Nov"],
      ["A commit pushed to #37 **after it merged** never reached test", "Check a PR is still open before pushing to it", "The commit landed as #38"],
      ["A new test that **could not fail** (#61)", "Break the rule once and watch the test go red", "Fixed in #62; used on the Phase 1 gate"],
    ];
    table(s, ["Problem", "Fix", "Result"], rows,
      { x: 0.4, y: 1.12, w: 9.25, colW: [3.65, 3.4, 2.2], rowH: [0.4, 0.7, 0.7, 0.7, 0.7, 0.7], size: S.table });
    source(s, "Source: AGENTS.md \"Lessons\" and \"Before opening a pull request\" [4]; tools/ci/hygiene.py; pull requests #37, #38, #41, #61, #62, #342 and commit c9d6160.");
    notes(s, [
      "Here are five problems we hit, and what each one taught us.",
      "",
      "First, Unity's meta files. If one is missing, or comes back with a new ID, every link to that asset breaks. So our checks look for it on every pull request, and the same script runs before each commit.",
      "",
      "Second, a merge once dropped a teammate's tests, with no conflict at all. We restored them, and now we compare the branch before and after every merge.",
      "",
      "Third, a soft reset nearly undid two merged pull requests. Two checks before every push caught it.",
      "",
      "Fourth, a commit pushed after its pull request had merged never arrived. Now we check first. And fifth, a test that could never fail. Now every new test has to be seen failing once.",
      "",
      "Now Hero will tell you how we managed the group.",
    ]);
  }

  // 18 ── Group management: tools ────────────────────────────────────────────
  {
    const s = pres.addSlide();
    header(s, "6 · GROUP MANAGEMENT · TOOLS", "How we tracked the work", "F");
    const cards = [
      ["GitHub Projects", "One board, \"Agenerela\": status, start and target dates, priority; the Roadmap and Insights views"],
      ["Issues and milestones", "97 issues, which name the files their owner touches; one milestone a phase, ten in all; labels ready, blocked, research"],
      ["Gates and records", "A gate issue per phase lists the tests it must pass; decision records for design; findings.md for every measurement"],
      ["Shared rules", "AGENTS.md: one rules file for every teammate and every AI coding agent; REVIEWING.md for reviews"],
    ];
    cards.forEach(([h, b], i) => {
      const col = i % 2, row = Math.floor(i / 2);
      const x = 0.4 + col * 4.68, y = 1.15 + row * 1.9;
      box(s, x, y, 4.57, 1.75, C.fill);
      text(s, h, { x: x + 0.18, y: y + 0.12, w: 4.2, h: 0.3, size: S.head, bold: true });
      text(s, b, { x: x + 0.18, y: y + 0.5, w: 4.2, h: 1.1, size: S.body, color: C.ink2 });
    });
    source(s, "Source: GitHub project \"Agenerela\" and milestones, 3 Dec 2026; course submission of 20 Oct (docs/course/2026-10-20-github-roadmap); AGENTS.md [4].");
    notes(s, [
      "We ran everything on GitHub, so the plan sits right next to the code.",
      "",
      "We had one project board, with dates and priorities. Every task is an issue that names the files its owner touches, so two people rarely edit the same file. Each phase is a milestone, and its gate issue lists the tests it must pass.",
      "",
      "Design decisions go into decision records, and every measurement goes into our findings page. And one rules file is read by every teammate and every AI coding agent we use.",
    ]);
  }

  // 19 ── Group management: contribution ─────────────────────────────────────
  {
    const s = pres.addSlide();
    header(s, "6 · GROUP MANAGEMENT · CONTRIBUTION", "Who did what, from GitHub", "F");
    const who = [
      ["Yevhen Mishchenko", "Draganoider", 912, 306, 27, 28],
      ["Hero Jaiyen", "phupanawat", 20, 10, 11, 0],
      ["Maxim Goloubitsky", "MaximGolubitsky", 57, 8, 6, 0],
      ["Timothy Brustinov", "TimBrustinov", 23, 8, 8, 0],
      ["Tigran Kolsuzyan", "JaySlifer", 6, 5, 6, 0],
      ["Hunter Hudson", "Hunaveli", 2, 1, 2, 0],
    ];
    table(s, ["Member", "GitHub", "Commits", "PRs", "Issues", "Reviews"],
      who.map(([n, g, c, p, i, r]) => [`**${n}**`, g, c, p, i, r]),
      { x: 0.4, y: 1.12, w: 5.7, colW: [1.6, 1.4, 0.86, 0.45, 0.62, 0.77], rowH: 0.38, size: S.cap, margin: [3, 4, 3, 4] });
    box(s, 0.4, 3.95, 5.7, 1.0, C.blueLt);
    text(s, "**We used agentic AI throughout.** Coding agents (Claude Code, Codex) helped write, test and review much of the work, inside the same pull requests and checks. Their commits count toward the member who ran them.",
      { x: 0.55, y: 3.95, w: 5.4, h: 1.0, size: S.small, color: C.ink, valign: "middle" });
    const pieColors = ["1F5FD1", "1E7B45", "8A5A00", "7A3FB0", "B23A3A", "4A4F57"];
    const names = ["Yevhen", "Hero", "Maxim", "Tim", "Tigran", "Hunter"];
    s.addChart(pres.charts.DOUGHNUT, [{ name: "PRs merged", labels: names, values: who.map((w) => w[3]) }], {
      x: 6.25, y: 1.05, w: 3.45, h: 1.95, chartColors: pieColors, holeSize: 50, showLegend: true, legendPos: "r", legendFontSize: 10, legendFontFace: F.sans,
      showValue: false, showPercent: false, dataLabelColor: C.white, showTitle: true, title: "PRs merged (338)", titleFontSize: 11, titleFontFace: F.sans,
    });
    s.addChart(pres.charts.DOUGHNUT, [{ name: "Issues done", labels: names, values: who.map((w) => w[4]) }], {
      x: 6.25, y: 3.05, w: 3.45, h: 1.95, chartColors: pieColors, holeSize: 50, showLegend: true, legendPos: "r", legendFontSize: 10, legendFontFace: F.sans,
      showValue: false, showPercent: false, showTitle: true, title: "Issues done, by assignee (60 of 64)", titleFontSize: 11, titleFontFace: F.sans,
    });
    source(s, "Source: git log origin/test and the GitHub API through gh, 3 Dec 2026 (numbers.md). One commit by \"Claude\" is not in the table; 4 done issues had no assignee.");
    notes(s, [
      "Here is the work as GitHub records it, for each member: commits, merged pull requests, issues done, and reviews.",
      "",
      "The numbers are lopsided, and here is why. We used AI coding agents a lot, for code, tests and reviews, and an agent's commits go under the name of the person who ran it. Yevhen ran the most agents, so Yevhen's column counts that work too.",
      "",
      "The rest of us built the pieces in our own areas: targets and memory, telemetry and the prompt set, actions and profiles, availability and guards. The next slide shows how we tried to balance it.",
    ]);
  }

  // 20 ── Group management: problems ─────────────────────────────────────────
  {
    const s = pres.addSlide();
    header(s, "6 · GROUP MANAGEMENT · PROBLEMS", "Group-work problems", "F");
    const rows = [
      ["Most of the core was built by one person (risk R01)", "From 27 Oct each member owns a **research area**: memory, targets, evaluation, observations, guards", "Areas own extension points; the core stays with the lead"],
      ["Review before merge was agreed, **not enforced** (R12)", "Review after merge, with a follow-up issue per defect: #61 → #62, #65 → #66", "17 of 338 merged PRs had a formal review"],
      ["Labelling 200+ test prompts by hand is slow (R05)", "A Prompt Set window to write and label them, and an AI-written interim set to measure on meanwhile", "209 labelled prompts; Phase 4 closed on 3 Dec"],
      ["A framework plus several demo games is too much (R08)", "A cut order: art polish and the smaller demos go first, never the strategy game or evaluation", "Two small demos deferred; the strategy game kept its time"],
    ];
    table(s, ["Problem", "What we did", "Result"], rows,
      { x: 0.4, y: 1.12, w: 9.25, colW: [3.0, 3.85, 2.4], rowH: [0.4, 0.8, 0.8, 0.8, 0.8], size: S.table });
    source(s, "Source: risk management plan of 29 Oct 2026, risks R01, R05, R08, R12 (docs/course/2026-10-29-risk-management); build plan §6.6 [1]; GitHub review data (numbers.md); Demos/README.md.");
    notes(s, [
      "These are four problems from our risk plan, and what came of them.",
      "",
      "The biggest was that one person built most of the core. You saw it in the numbers. So from late October, each of us owns a research area: memory, targets, evaluation, observations, or guards.",
      "",
      "Second, we agreed to review before merging, but we never made GitHub enforce it. Only seventeen of three hundred and thirty-eight merged pull requests had a formal review. So we found defects after merging, and each one got a follow-up issue.",
      "",
      "Third, labelling hundreds of test prompts by hand was slow. So we built a window for writing and labelling them, and measured on an AI-written set until ours was ready.",
      "",
      "Fourth, scope. A framework plus several games is a lot for two semesters. We agreed early what to cut first, so two small demos waited, and the strategy game got the time.",
      "",
      "What we'd do differently: turn on required reviews from day one.",
    ]);
  }

  // 21 ── Acknowledgement ────────────────────────────────────────────────────
  {
    const s = pres.addSlide();
    header(s, "ACKNOWLEDGEMENT", "Acknowledgement", "F");
    bullets(s, [
      "Our **COMP 490 instructor** and the **Department of Computer Science**, California State University, Northridge, for the course and their feedback",
      "The people we interviewed for our requirements in September",
      "The engine, tools and open models we build on: **Unity**, **Ollama**, the **Qwen3.5** models, **Newtonsoft JSON**, **LLMUnity**, **ComfyUI**",
      "The AI tools we used: **Claude Code** and **Codex** for code and review; **Z-Image Turbo**, **stable-diffusion.cpp**, **ComfyUI** and **OpenAI's image model** for game art",
    ], { x: 0.4, y: 1.2, w: 9.25, h: 3.5, size: S.body, gap: 14 });
    source(s, "Tool and model licences are listed in Demos/README.md and tools/comfyui/README.md.");
    notes(s, [
      "We'd like to thank our instructor and the department, the people we interviewed, and the open-source projects and AI tools we built on.",
      "",
      "Thank you for listening. We're happy to take your questions.",
    ]);
  }

  // 22 ── References ─────────────────────────────────────────────────────────
  {
    const s = pres.addSlide();
    header(s, "REFERENCES", "References", "F");
    const refs = [
      "[1] Agenerela team, \"AI Agent Framework for Unity: Build Plan,\" docs/FRAMEWORK_BUILD_PLAN.md, GitHub: agenerela/agenerela, 2026.",
      "[2] Agenerela team, Software Requirements Specification and design figures, Sep. 2026, docs/course and docs/design.",
      "[3] Agenerela team, \"Findings,\" docs/llm-wiki/findings.md: every measurement, Oct.–Dec. 2026.",
      "[4] Agenerela team, AGENTS.md and REVIEWING.md, the repository's rules.",
      "[5] GitHub, agenerela/agenerela: pull requests, issues, milestones and branch protection, read with gh on 3 Dec. 2026.",
      "[6] Ollama. https://ollama.com (version 0.40.14 in our runs).",
      "[7] Qwen Team, Qwen3.5 model family. https://ollama.com/library/qwen3.5",
      "[8] undreamai, LLMUnity. https://github.com/undreamai/LLMUnity",
      "[9] Unity Technologies, Unity 6 (6000.3.23f1). https://unity.com",
      "[10] COMP490_L Final Presentation Template, course Google Slides, 2026.",
    ];
    const col = (list, x) => s.addText(list.map((r, i) => ({ text: r, options: { breakLine: i < list.length - 1 } })), {
      x, y: 1.15, w: 4.5, h: 3.85, fontFace: F.sans, fontSize: S.small, color: C.ink2, valign: "top", margin: 0,
      paraSpaceAfter: 10, isTextBox: true,
    });
    col(refs.slice(0, 5), 0.4);
    col(refs.slice(5), 5.15);
    source(s, "Every figure, chart and the video are our own work; the game's pictures in Figure 4 and the video were painted by Z-Image Turbo (Demos/README.md).");
    notes(s, []);
  }

  // 23 ── Q&A ────────────────────────────────────────────────────────────────
  {
    const s = pres.addSlide();
    slideNo++;
    s.background = { color: C.navy };
    const lh = 2.6, lw = lh * 1393 / 1023;
    s.addImage({ path: FIG("agenerela-logo-wordmark.png"), x: (10 - lw) / 2, y: 0.4, w: lw, h: lh, altText: "Agenerela logo and name" });
    text(s, "Thank you! Questions?", { x: 0.6, y: 3.4, w: 8.8, h: 0.7, size: 36, bold: true, color: C.white, align: "center" });
    text(s, "The model chooses. Validated code acts.", { x: 0.6, y: 4.12, w: 8.8, h: 0.35, size: 18, color: C.onDark, align: "center" });
    text(s, "github.com/agenerela/agenerela", { x: 0.6, y: 4.85, w: 8.8, h: 0.25, size: S.small, color: C.onDark2, align: "center" });
    notes(s, [
      "Why a small local model? It fits beside a game on an eight gigabyte graphics card, and a shipped game can't pay for every decision. The same interface takes a bigger model, or a cloud one, with no change to the framework.",
      "",
      "How fast is a decision? About half a second, warm, on a two-billion-parameter model.",
      "",
      "How accurate is it? On our 209 test prompts, 88 percent with the four-billion-parameter model, and 71 percent with the two-billion one. Our noise floor at that size is about 5 points. The set is hard on purpose: impossible requests, situations, and several turns.",
      "",
      "Do the guards help? Not on the score. With the guards on and off, both models scored the same: 184 and 149 of 209. What the guards do is stop bad answers, and every answer they stopped was a wrong one.",
      "",
      "How do you know the labels are right? A second pass agreed with 55 of Maxim's 58 labels, and with all 15 of Yevhen's. That pass was AI-assisted, not blind, and we say so. Two blind AI passes agreed with 203 and 197 of the 209.",
      "",
      "What if the model ignores the schema? We never trust it. The guards check every answer, and the framework checks again before the game's code runs.",
      "",
      "Is this a chatbot framework? No. Most calls come from the game itself: turns, events and timers. A player's line is just one kind of input.",
      "",
      "Why so many commits by one person? Yevhen ran AI coding agents under that account, as you saw on slide 17. The rest of us own research areas.",
      "",
      "What's next? The editor tools, due in February, and eight of their thirteen issues are done. Then cloud and in-process models, samples, and polished demos next semester. Four more A/B tests are running on our GPU server, with no results yet.",
    ]);
  }

  // pptxgenjs writes no timing for a video, so PowerPoint would play it in its frame. Add the timing
  // PowerPoint itself writes for "Start: In Click Sequence" with "Play Full Screen" on.
  const zip = await JSZip.loadAsync(await pres.write({ outputType: "nodebuffer" }));
  const sp = `ppt/slides/slide${videoSlide}.xml`;
  let xml = await zip.file(sp).async("string");
  const m = xml.match(/<p:cNvPr id="(\d+)" name="Painted Realm demo video"/);
  if (!m) throw new Error("video shape not found in " + sp);
  const tgt = `<p:tgtEl><p:spTgt spid="${m[1]}"/></p:tgtEl>`;
  const timing = '<p:timing><p:tnLst><p:par><p:cTn id="1" dur="indefinite" restart="never" nodeType="tmRoot"><p:childTnLst>' +
    '<p:seq concurrent="1" nextAc="seek"><p:cTn id="2" dur="indefinite" nodeType="mainSeq"><p:childTnLst>' +
    '<p:par><p:cTn id="3" fill="hold"><p:stCondLst><p:cond delay="indefinite"/></p:stCondLst><p:childTnLst>' +
    '<p:par><p:cTn id="4" fill="hold"><p:stCondLst><p:cond delay="0"/></p:stCondLst><p:childTnLst>' +
    '<p:par><p:cTn id="5" presetID="1" presetClass="mediacall" presetSubtype="0" fill="hold" nodeType="clickEffect"><p:stCondLst><p:cond delay="0"/></p:stCondLst><p:childTnLst>' +
    `<p:cmd type="call" cmd="playFrom(0.0)"><p:cBhvr><p:cTn id="6" dur="${VIDEO_MS}" fill="hold"/>${tgt}</p:cBhvr></p:cmd>` +
    '</p:childTnLst></p:cTn></p:par></p:childTnLst></p:cTn></p:par></p:childTnLst></p:cTn></p:par>' +
    '</p:childTnLst></p:cTn><p:prevCondLst><p:cond evt="onPrev" delay="0"><p:tgtEl><p:sldTgt/></p:tgtEl></p:cond></p:prevCondLst>' +
    '<p:nextCondLst><p:cond evt="onNext" delay="0"><p:tgtEl><p:sldTgt/></p:tgtEl></p:cond></p:nextCondLst></p:seq>' +
    `<p:video fullScrn="1"><p:cMediaNode vol="80000"><p:cTn id="7" fill="hold"><p:stCondLst><p:cond delay="indefinite"/></p:stCondLst></p:cTn>${tgt}</p:cMediaNode></p:video>` +
    '</p:childTnLst></p:cTn></p:par></p:tnLst></p:timing>';
  if (xml.includes("<p:timing")) throw new Error(sp + " already has a timing");
  xml = xml.replace("</p:clrMapOvr>", "</p:clrMapOvr>" + timing);
  zip.file(sp, xml);
  fs.writeFileSync(OUT, await zip.generateAsync({ type: "nodebuffer", compression: "DEFLATE" }));
  console.log("wrote " + OUT + " (" + slideNo + " slides)");
}

build().catch((e) => { console.error(e); process.exit(1); });
