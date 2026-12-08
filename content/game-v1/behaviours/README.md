# Behaviour modules

Shared transitions that the agents in `agents/` include (`{ "include": "<module>", "with": { "to": "<state>" } }`). Modules are written by hand: add a module by writing a file here and including it from an agent. `{npc}` is the agent's NPC id (the shopkeeper's agent writes its pools as `shopkeeper.<name>`, so its `{npc}` is `shopkeeper`) and `{to}` is the state the transitions lead to. Pool names follow `<owner>.<name>`: the owner is an NPC id, a lesson id or the shared module `small_talk` (CL09). An include expands where it stands, so the order of transitions is the agent's.

- `repeat-and-weather`: the repeat and slower requests, then the weather questions and host events.
- `small-talk`: weather, the NPC's work and its name.
- `introductions`: the greeting, the NPC's name and its work.
- `request-answers`: a negated or plain want or action answered, without a deal.
- `wellbeing-thanks-farewell`: the learner's wellbeing, thanks and goodbye.
- `thanks-farewell-wellbeing`: the same three in the other order.
- `courtesy-closing`: greeting, both wellbeings, thanks, goodbye and the not-understood reply.
- `acknowledgements`: the understood and true host events and the greeting after them.
- `wont-trade`: the host events for a trade the NPC will not make.
- `hand-over-receiving`: the start of a state where the NPC takes what the learner hands over.
- `order-reply`: the answers to an offered order.
