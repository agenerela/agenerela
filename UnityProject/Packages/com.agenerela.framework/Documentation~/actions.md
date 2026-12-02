# Actions

An action is one thing an agent can do, such as `move_to` or `speak_only`. The model picks one of
them, and your code carries it out.

## Two ways to write one

- **In code.** Put `[AgentAction]` on a method. The method's attribute holds the words the model
  reads, and the method runs when the model picks it:

  ```csharp
  [AgentAction("move_to", "Walk to a named place.", RequiresTarget = true)]
  void MoveTo(Transform place) { ... }
  ```

- **As an asset.** **Create → Agenerela → Action** makes a file holding only the words. Add it to an
  Agent Profile's **Actions** list. A method or handler still has to run it.

If both use the same id, the asset's words are used and the method still runs the action. Use an
asset when you want to change the wording without touching code, or share one action between
profiles.

## The Action Inspector

Select an Action asset to edit it.

- **Id** is the word the model picks. Lower case, no spaces, such as `move_to`.
- **Description** tells the model when to pick it. Keep it to one short sentence, about as long as
  your other actions' descriptions, or the model may pick it more often than it should.
- **Target** says whether the action is about something: **Needs one** (such as a place),
  **Optional**, or **Never**.
- **Example Stimulus** is something that should lead to this action, such as `Proceed to the {0}.`
  `{0}` stands for the target. It is filled only when Target is **Needs one**; otherwise the model
  sees `{0}` as written, and the Inspector warns.
- **Preferred example targets** are the targets that make a sensible example, such as `tower` for
  `move_to`. The example names the first one the agent is offered at that moment; with none
  offered, the model sees no example of the action. **Add** takes only an id a Targetable could
  have, once. **▾** lists the Targetables in the open scene that the action can take, marking the
  inactive ones. They only shape the example: the agent can still pick any target it is offered.
- **More** holds the rest: the example's statement and observations, a counter-example, target
  categories and parameters ([parameters.md](parameters.md)).

## What the model sees

Each action's example is shown to the model before it decides. The Inspector shows that exact line
under **Example the model sees**:

```
Player: "Proceed to the tower." -> action: move_to, target: tower
```

The example is the only teaching the model gets for the action, so write it as a player or event
really would. An action that needs a target and lists no preferred one gets no example at all; the
Inspector then shows the line with `tower` standing in, under a warning saying so.

**Used by** lists the Agent Profiles that include the action.
