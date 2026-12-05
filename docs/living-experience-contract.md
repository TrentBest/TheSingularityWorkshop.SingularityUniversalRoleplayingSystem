# Living Experience Contract

**Status:** design contract for the next SURPS presentation and experience work. It does not claim that a browser FPS runtime, Renderer integration, or a shared StoryBuilder handoff is already implemented.

## North star

A SURPS book is not merely a page that describes a world. It is a navigable, inspectable, playable representation of the rules and the world those rules govern. Where the selected host supports it, the destination should be an immersive first-person experience deployed through Pages. A conventional page remains a useful fallback, index, accessibility surface, and reference—not the intended final experience.

Every mechanic must remain legible when the computer is absent. Digital presentation may animate, simulate, calculate, validate, and explain complicated consequences, but it must not make the tabletop procedure depend on hidden software state.

## Three presentation fidelities

Do not conflate these layers. Label the current fidelity honestly.

1. **Living illustration:** an accessible, animated SVG or equivalent visual demonstrates a concept: an attack pose, a projectile's flight, a ping-pong rally, a pressure clock. It teaches shape, sequence, scale, or consequence. It is not a simulation and does not claim authoritative physics.
2. **Interactive demonstration:** the visitor can change inputs and observe outputs in a bounded model. Inputs, assumptions, rules, and limitations are visible. A demonstration is not a canonical rules engine unless it explicitly consumes the canonical rule definition and is tested against it.
3. **Playable experience:** an actual runtime owns input, world state, collision/interaction, and outcomes. An FPS view is one possible host/presentation. The experience must identify the owning systems and must not fake a runtime by placing a first-person camera over a static illustration.

An experience may combine all three, but its UI and documentation must say which layer is active in each scene.

## Rule-to-action record

Each illustrated or playable mechanic should be traceable to a compact record with these concepts. A book may present them in friendly language; the names here are a shared design vocabulary, not a demand that players learn an API.

- **Intent:** what the participant is trying to do, expressed as a verb and a clear goal.
- **Actor and target:** who acts and what or whom the action affects.
- **Inputs:** only the ratings, choices, equipment, conditions, and resources that actually matter.
- **Reach and space:** range, area, line of sight, contact, or other spatial boundary when relevant.
- **Procedure:** the human-executable sequence, including any roll, comparison, or deterministic step.
- **Effect:** what changes if the action works; include scale, duration, and affected entities where relevant.
- **Cost and risk:** resource spend, exposure, delay, counterplay, or consequence.
- **Track:** the small set of persistent values a player or referee must record.
- **Digital assistance:** optional calculations, visualization, simulation, validation, and provenance.
- **Fallback:** the complete pen-and-paper method, including a worked example or compact reference table.

A record should distinguish required inputs from optional detail. If a value is not needed to make a fair, repeatable decision at the table, do not force the group to track it.

## Human-first tracking

The paper game must not require a shared API, specialist software, or a referee who can remember a dozen hidden modifiers. Prefer a few stable, visible tracks:

- character capability or rating;
- current resource or condition, only where the rule uses it;
- target/defence or difficulty;
- range/zone when spatial position matters;
- a short-lived status with a clear start and end condition;
- consequence clocks only when they change meaningful choices.

Use checkboxes, tokens, a small number line, or a compact table. State exactly when a track changes and when it resets. Avoid duplicate counters for the same fact. Do not make players record continuous coordinates, frame counts, hidden simulation variables, or every intermediate calculation when zones or a simple lookup will answer the question.

Digital assistance should reduce cognitive load, not create a second game. Show the inputs it used, the result, and the rule/procedure that produced it. Permit a human to reproduce the result from the printed procedure. When the computer performs a complex calculation, expose a short human-readable summary and preserve the underlying inputs for review.

## Examples of what “living” means

### Attacks

Show an identifiable actor performing the action against a target: wind-up, contact or release, response, and resulting state. The visual should communicate direction, reach, timing, and whether the action hit, missed, was blocked, or remains unresolved. Do not use a generic glowing icon where the rule is about a character's action. A diagram can teach the sequence; only the owning runtime can claim to simulate collision or authoritative hit resolution.

### Projectiles and area effects

Show distinct supported sizes or tiers side by side and in motion. For a fireball, communicate projectile scale, affected area, travel, impact, and the damage/effect bands that the actual rule defines. The displayed numbers must come from the canonical rule data or a clearly labelled illustrative example—never invent a damage ladder to make the art look impressive. The paper view should reduce this to the smallest usable choices, such as a tier, a range/area template, and a damage/effect lookup.

### Physical games and skills

A ping-pong entry should show a living rally: paddle movement, ball trajectory, bounce/contact, and the point boundary. It should teach what a legal return or point means in the selected ruleset. A diagrammatic rally is not a claim of full physics simulation. If playable, the host must own collision, input timing, scoring, and reset behavior.

### Conditions and consequences

Animate only the state change that the rule describes. A clock fills because a defined event advanced it; a status expires because its duration or removal condition was met. The motion must not imply a hidden random outcome or an automatic campaign decision.

## FPS Pages destination

The intended visitor journey is an experience, not a long scroll:

1. arrive at a diegetic scene or staging space with a clear identity and an accessible fallback;
2. orient through visible landmarks, diegetic prompts, and concise voice/text guidance where available;
3. enter or inspect the playable space;
4. encounter rule concepts in context, with living SVG/visual callouts available as inspectable teaching aids;
5. open a compact rule/character/track overlay without losing the scene;
6. leave with a reproducible paper procedure and a clear route back to the experience.

First-person controls must never be the only way to read or use a rule. Provide keyboard navigation, pointer alternatives where practical, reduced-motion behavior, readable text, and a non-FPS fallback. Do not require audio. Avoid trapping visitors in pointer lock or an inaccessible scene.

## Ownership and truth boundaries

- SURPS owns roleplaying semantics, rule definitions, player-facing procedures, and rulebook views.
- The Experiences contract owns portable Experience identity and composition requirements.
- StoryBuilder owns authored narrative canon, campaign continuity, scenes, and participant-choice history.
- The selected host and domain providers own runtime behavior, physical simulation, persistence, authorization, and consequential outcomes in their domains.
- Renderer/Visualize and other presentation providers may render richer assets; a static SVG is not evidence that a runtime integration exists.
- FSM and execution layers may coordinate state and behavior but do not become the authority for narrative meaning or game rules.

The first FPS Pages prototype should prove one narrow, end-to-end loop before claiming a general-purpose runtime: enter a scene, perform one defined action, observe a grounded result, update a small track, and reproduce the same procedure with paper and dice. Record every unimplemented handoff as a gap, not as a feature.

## Acceptance checklist

- [ ] The destination feels like an experience rather than a conventional scrolling brochure.
- [ ] At least one actor performs a recognizable action in a living visual.
- [ ] Each visual is labelled as illustration, interactive demonstration, or playable simulation.
- [ ] Every demonstrated mechanic cites its actual source rule or labels its numbers as illustrative.
- [ ] A paper procedure can be completed without software or a shared API.
- [ ] The required paper tracks fit on a compact character/scene sheet.
- [ ] A reader can reproduce a digital result from visible inputs and the written procedure.
- [ ] Accessibility and reduced-motion alternatives remain available.
- [ ] Runtime ownership, persistence, and integration status are explicit.
- [ ] Build/test evidence validates the experience; deployment remains human-authorized.
