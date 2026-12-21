# Agent Profiles

An Agent Profile says who an agent is and what it can do. Every agent that uses it shares it, so
ten village guards can read one profile.

Make one with **Create → Agenerela → Agent Profile**, then select it to edit it.

## Identity

**Name**, **Role**, **Personality** and **Goals** describe the agent. The model reads them on
every call. **More** holds **Knowledge** (facts the agent always knows, one per line) and
**Statement Rules**.

## Actions

The list is everything the agent can ever do. Your code still decides what it may do at any
moment.

- **Add one:** drag Action assets from the Project window onto **Drag Action assets here**, or
  press **+ Add** to make a new one next to the profile.
- **Reorder:** drag a row by its handle.
- **Remove:** press ✕. This only takes the action off the profile; the asset is kept.
- **Edit:** open a row to edit the action right there ([actions.md](actions.md)).

Actions written in a script with `[AgentAction]`, as the New Agent wizard writes them, are listed
too, as locked rows saying which file and line they are on, such as `GateGuard.cs:12`. Edit them in
the script. They are found on the GameObjects in the open scenes whose **Agent Behaviour** uses this
profile, so an agent only in a prefab or a closed scene does not show its script's actions here.

## `none` and the idle example

Every agent can also choose `none`: do nothing. The framework adds it for you, so its row is
locked and always last.

Open it to write the **idle example**: something that happens where the right answer is to do
nothing, such as `Nothing has changed since last time.` The model is shown it as an example.
**Idle Example Statement** is what the agent says then, and is optional. Leave the stimulus empty
to show no idle example.

## What it warns about

- **A description much longer than the others.** The model may pick that action more often, so
  keep descriptions about the same length.
- **An empty name, an empty row or an action listed twice.** These are shown in red, one at a
  time. An empty row, left when an Action asset is deleted, has a **Remove empty rows** button.
