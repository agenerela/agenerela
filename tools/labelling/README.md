# Blind labelling in the browser

A second person's answers to the evaluation set, labelled blind, without opening Unity. It is the
Prompt Set window's **Label** mode (#134; the package's `Documentation~/evaluation.md`,
"Labelling blind") as a small local page, and it writes the same files:
`UnityProject/Assets/Evaluation/labels/<your name>/<category>.json`, with their `.meta` files.

Who is asked what is [`assignments.json`](assignments.json):

| Name | Prompts | Why |
|---|---|---|
| Hunter, Hero, Tim | the 76 prompts of the agreement cohort (`agreement-subset.json`) | #148: a blind second label for agreement |
| Maxim | half A of the prompts outside the cohort (67) | #147: a person's check of the AI-written labels |
| Tigran | half B of them (66) | the same |
| Yevhen | all 133 prompts outside the cohort, as many as time allows | a second person's check beside Maxim's or Tigran's; he wrote the cohort, so not that |

## Steps (about 20–30 minutes)

1. Get the latest `test` and make a branch for your answers:
   ```
   git checkout test
   git pull
   git checkout -b labels-<yourname>
   ```
2. Start it from the repository root. It needs only Python 3, no packages:
   ```
   python tools/labelling/label.py
   ```
   Your browser opens at `http://127.0.0.1:8765/` (or the next free port; the terminal prints it).
3. Pick **your own name**, and answer each prompt: what should the village guard do? Number keys
   pick an action, then click a target if it needs one; **Enter** saves and moves on. If two answers
   seem equally right, pick one and tick **Unsure**; a note is optional. You can stop and come back:
   run it again and it carries on where you left off.
4. When you're done, press **Ctrl+C** in the terminal, then commit your folder, `.meta` files
   included, and open a pull request into `test`:
   ```
   git add UnityProject/Assets/Evaluation/labels/<YourName> UnityProject/Assets/Evaluation/labels/<YourName>.meta
   git commit -m "Blind labels: <YourName>"
   git push -u origin labels-<yourname>
   ```

## Rules it keeps

- **Blind.** The page is sent only what the agent is told: the label, the stimulus, the
  observations, whether it is following, and a multi-turn prompt's earlier turns. No expected
  answer, note, category or anyone else's answer leaves `label.py`. The prompt files are in the
  repo, so this holds only if you don't open them before you finish.
- **What the agent would be offered.** `stop_following` only while following; `move_to` takes a
  place and `attack_target` a creature.
- **First answers stand.** A saved answer is never replaced, as in the Unity window: agreement is
  measured on first answers. Look back with **Previous** or the numbers at the bottom.
- **An order of your own**, so prompts of one category don't arrive together.

The page and the script listen on `127.0.0.1` only. To change who labels what, edit
`assignments.json`: `set` is `cohort`, `ai-a`, `ai-b` or `rest` (all prompts outside the cohort).
