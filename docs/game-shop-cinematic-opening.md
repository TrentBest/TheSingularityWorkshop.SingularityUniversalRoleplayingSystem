# SURPS Game Shop — Cinematic Opening Brief

**Status:** authored production brief; not yet an implemented cinematic  
**Owner:** SURPS Experience presentation  
**Narrative coordination:** StoryBuilder  
**Presentation targets:** Visualize for scene composition, Renderer for representation/execution, CreatorNetwork for rights-cleared music/SFX/voice assets  
**Implementation boundary:** the current shop is an illustrated browser prototype, not a walkable 3D/FPS host.

## Creative intent

The shop is the visitor's first tangible invitation into tabletop roleplaying. Do not open on a catalogue, a logo animation, or a conventional website hero. Let the visitor arrive somewhere that feels inhabited and worth exploring.

**Working title:** *The Adventure Is Waiting*

**Promise:** worlds are made tangible here: ideas become books, books become campaigns, and a table becomes a place where people make a story together.

The opening is a short, skippable, diegetic arrival. It should explain the shop's purpose without taking control away from the visitor. The last frame must hand off cleanly into the existing shelf/table experience.

## Opening sequence — proposed 24-second cut

| Time | Picture / camera | Sound / narration | Narrative purpose |
|---|---|---|---|
| 0–3s | Fade up from near-black on the shop sign and warm light spilling through the doorway. Slow, deliberate push toward the entrance. | Quiet room tone; distant page turn; a soft door chime. | Establish arrival, not a menu. |
| 3–7s | Door opens; camera crosses the threshold. Shelves emerge from shadow in layers. | Door and floor ambience; restrained musical motif begins if rights-cleared audio exists. | Invite the visitor inside. |
| 7–11s | Glide past sourcebook spines; pause on a few distinct covers, then reveal the wider shelves. | A page riffle; subtle shelf/room ambience. | Show that the catalogue is a collection of authored worlds, not generic products. |
| 11–15s | Pass the miniature/terrain display as a clearly staged future-facing glimpse; do not imply unimplemented inventory is selectable or for sale. | Music opens slightly; no fabricated character dialogue. | Hint at the wider tabletop destination while preserving implementation truth. |
| 15–20s | Camera arrives above the central table. A map, a few dice, and selected sourcebooks resolve into a composed tabletop arrangement. | Narration: “Every world begins with an idea. Every adventure begins around a table.” | Explain the transformation from source material to play. |
| 20–24s | Camera settles at participant eye level facing the shelves/table. Title resolves: “The Adventure Is Waiting.” A clear “Enter the shop” affordance appears. | Music resolves; ambience remains alive after the cut. | Hand control to the visitor. |

The sequence may be shortened by skip at any point. Respect reduced-motion preferences, mute settings, keyboard navigation, and touch. Never autoplay voice at a disruptive volume.

## Handoff into play

The final camera composition becomes the initial shop presentation state. The visitor can then:
- browse the canonical SURPS sourcebook projection;
- inspect a sourcebook and follow its source link;
- bring a selected book to the central tabletop;
- prepare and export a tabletop draft.

The current implementation does **not** support walkable 3D navigation, authoritative inventory, checkout, purchase, ownership, multiplayer, or persistent shared campaigns. The cinematic must not imply those capabilities are live.

## Authorship and authority

- **StoryBuilder:** owns the authored narrative spine, beat order, copy/voice script, continuity, provenance, and proposal-versus-canon status. This shop introduction is an Experience introduction, not an assertion that the fictional shop has a canonical history.
- **SURPS:** owns roleplaying meaning, book identities/catalogue projection, campaign composition, and the shop's domain-specific semantic interactions.
- **Experience host:** owns camera/input lifecycle, skip/continue behavior, focus, and transition into the running scene.
- **Visualize:** composes the scene/camera journey from structured scene data; it must not invent authoritative stock or world facts.
- **Renderer:** chooses and executes supported representations; the current SVG illustration is not evidence of a GPU/3D cinematic pipeline.
- **CreatorNetwork:** supplies optional music, sound effects, voice, and other creator assets with explicit rights/provenance. No external or generated asset is treated as cleared merely because it is available.

Keep the engineering build record separate from fictional canon. Label every shot as implemented, generated, conceptual, or awaiting a host capability.

## Production stages

1. **StoryBuilder narrative package:** stable Experience/scene identity, ordered beats, timing, authored copy, visual intent, sound cues, provenance, and explicit proposal status.
2. **Visualize scene proof:** deterministic camera/scene timeline using stable object and beat identities. First target can use the existing shop illustration and layered SVG/HTML composition; label it as a 2D cinematic proof, not 3D.
3. **Renderer handoff:** map the same scene semantics to available representations without changing story meaning.
4. **CreatorNetwork media pass:** attach rights-cleared music/SFX/voice only when asset identity, creator attribution, license, and intended use are verified.
5. **Host integration:** skip, reduced-motion, mute, keyboard/touch access, deterministic timing, and seamless handoff into the shop.
6. **Evidence:** test beat ordering, timing bounds, skip behavior, reduced-motion behavior, missing-media fallback, and truthful capability labels.

## Acceptance criteria

- A first-time visitor understands that this is a place to discover SURPS books and prepare tabletop adventures.
- The sequence ends at the actual shop experience, not a disconnected landing page.
- All beats and assets have stable identities and provenance.
- The same authored sequence can be represented by more than one host/renderer.
- Missing audio or visual assets degrade gracefully.
- Skip and accessibility paths are first-class.
- No claim of walkable 3D, GPU-rendered cinematic, selectable miniatures, commerce, or shared persistence until those capabilities are independently verified.

## Current answer to “do we have an opening cinematic?”

**Not yet.** We have an illustrated shop interior and a working catalogue/tabletop preparation slice. This brief is the authored direction for the missing shop-specific opening. The Site K-17 cinematic opening is a separate SURPS experience and does not serve as the game shop's introduction.
