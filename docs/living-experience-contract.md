# Living Experience Contract

**Status:** design contract for SURPS presentation and experience work. It does not claim that a browser FPS runtime, Renderer integration, or a shared StoryBuilder handoff is implemented merely because a visual prototype exists.

## North star

A SURPS book is a navigable, inspectable, playable representation of the rules and the world they govern. Where the selected host supports it, the destination should be an immersive first-person experience. A conventional page remains a useful index, accessibility surface, fallback, and reference—not the intended final experience.

Every mechanic must remain legible when the computer is absent. Digital presentation may animate, simulate, calculate, validate, and explain consequences, but it must not make the tabletop procedure depend on hidden software state.

## Three presentation fidelities

Do not conflate these layers. Label the current fidelity honestly.

1. **Living illustration:** an accessible animated visual demonstrates a concept, sequence, scale, or consequence. It is not a simulation and does not claim authoritative physics.
2. **Interactive demonstration:** the visitor changes inputs and observes outputs in a bounded model. Inputs, assumptions, rules, and limitations are visible. It is not a canonical rules engine unless it consumes canonical rule definitions and is tested against them.
3. **Playable experience:** an actual runtime owns input, world state, collision/interaction, and outcomes. An FPS view is one possible host/presentation; it must not fake a runtime by placing a first-person camera over a static illustration.

An experience may combine all three, but its UI and documentation must say which layer is active in each scene.

## Rule-to-action record

Each illustrated or playable mechanic should be traceable to a compact record:

- **Intent:** what the participant is trying to do, expressed as a verb and a clear goal.
- **Actor and target:** who acts and what or whom the action affects.
- **Inputs:** only the ratings, choices, equipment, conditions, and resources that matter.
- **Reach and space:** range, area, line of sight, contact, or other spatial boundary when relevant.
- **Procedure:** the human-executable sequence, including any roll, comparison, or deterministic step.
- **Effect:** what changes if the action works, including scale, duration, and affected entities where relevant.
- **Cost and risk:** resource spend, exposure, delay, counterplay, or consequence.
- **Track:** the small set of persistent values a player or referee must record.
- **Digital assistance:** optional calculations, visualization, simulation, validation, and provenance.
- **Fallback:** the complete pen-and-paper method, including a worked example or compact reference table.

Distinguish required inputs from optional detail. If a value is not needed to make a fair, repeatable decision at the table, do not force the group to track it.

## Human-first tracking

The paper game must not require a shared API, specialist software, or a referee who can remember a dozen hidden modifiers. Prefer a few stable, visible tracks: character capability; current resource or condition where the rule uses it; target/defence or difficulty; range/zone where spatial position matters; short-lived statuses with clear start/end conditions; and consequence clocks only when they change meaningful choices.

Use checkboxes, tokens, a small number line, or a compact table. State exactly when a track changes and resets. Avoid duplicate counters for the same fact, continuous coordinates, frame counts, hidden simulation variables, or unnecessary intermediate calculations.

Digital assistance should reduce cognitive load, not create a second game. Show the inputs, result, and procedure used. Permit a human to reproduce the result from the printed procedure. Preserve underlying inputs for review when the computer performs a complex calculation.

## What “living” means

### Attacks
Show an identifiable actor performing the action against a target: wind-up, contact or release, response, and resulting state. Communicate direction, reach, timing, and whether the action hit, missed, was blocked, or remains unresolved. A diagram can teach the sequence; only the owning runtime can claim collision simulation or authoritative hit resolution.

### Projectiles and area effects
Show supported sizes or tiers side by side and in motion. Communicate projectile scale, affected area, travel, impact, and only the damage/effect bands defined by the actual rule. Numbers must come from canonical rule data or be clearly labelled illustrative—never invent a damage ladder for impressive art. The paper view should reduce this to the smallest usable choices and lookup.

### Physical games and skills
A ping-pong entry should show a living rally: paddle movement, ball trajectory, bounce/contact, and point boundary. A diagrammatic rally is not full physics simulation. If playable, the host must own collision, input timing, scoring, and reset behavior.

### Conditions and consequences
Animate only the state change the rule describes. A clock fills because a defined event advanced it; a status expires because its duration or removal condition was met. Motion must not imply a hidden random outcome or automatic campaign decision.

## First-person Pages destination

The intended visitor journey is an experience, not a long scroll:

1. Arrive at a diegetic scene or staging space with a clear identity and accessible fallback.
2. Orient through visible landmarks, diegetic prompts, and concise guidance.
3. Enter or inspect the playable space.
4. Encounter rule concepts in context, with living visuals available as inspectable teaching aids.
5. Open a compact rule/character/track overlay without losing the scene.
6. Leave with a reproducible paper procedure and a clear route back to the experience.

First-person controls must never be the only way to read or use a rule. Provide keyboard navigation, pointer alternatives where practical, reduced-motion behavior, readable text, and a non-FPS fallback. Do not require audio or trap visitors in pointer lock.

## Ownership and truth boundaries

- SURPS owns roleplaying semantics, rule definitions, player-facing procedures, and rulebook views.
- StoryBuilder owns authored narrative canon, campaign continuity, scenes, and participant-choice history.
- Experiences owns portable Experience identity and composition requirements.
- The selected host and domain providers own runtime behavior, physical simulation, persistence, authorization, and consequential outcomes in their domains.
- Renderer/Visualize and other presentation providers may render richer assets; a static SVG is not evidence that runtime integration exists.
- FSM and execution layers may coordinate state and behavior but do not become the authority for narrative meaning or game rules.
- Hermit may narrate and propose bounded actions; it does not adjudicate rules or commit consequential campaign state.

The first FPS prototype should prove one narrow end-to-end loop before claiming a general-purpose runtime: enter a scene, perform one defined action, observe a grounded result, update a small track, and reproduce the same procedure with paper and dice. Record every unimplemented handoff as a gap, not a feature.

## Acceptance checklist

- [ ] The destination feels like an experience rather than a conventional scrolling brochure.
- [ ] At least one actor performs a recognizable action in a living visual.
- [ ] Each visual is labelled as illustration, interactive demonstration, or playable simulation.
- [ ] Every demonstrated mechanic cites its actual source rule or labels its numbers as illustrative.
- [ ] A paper procedure can be completed without software or a shared API.
- [ ] Required paper tracks fit on a compact character/scene sheet.
- [ ] A reader can reproduce a digital result from visible inputs and the written procedure.
- [ ] Accessibility and reduced-motion alternatives remain available.
- [ ] Runtime ownership, persistence, and integration status are explicit.
- [ ] Build/test evidence validates the experience; deployment remains governed by the development Pages workflow.
