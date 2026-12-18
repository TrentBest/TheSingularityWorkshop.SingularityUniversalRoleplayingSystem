# The Missing Ledger — Hermit quest source packet

<small>Authoring state: **source-grounded draft / preview only** · Owner acceptance: **not requested or recorded** · Canonical StoryBuilder identity: **unassigned**</small>

This packet turns the existing Missing Ledger scenario into a reviewable first quest candidate for the Adventure Forge. It is a SURPS-authored source packet, not a Hermit-generated artifact. It is not a new scenario runtime, a second story schema, or a claim that Hermit has authored or accepted it. It deliberately reuses the existing SURPS experience graph and book selection.

## Quest brief

**Working title:** The Missing Ledger  
**Premise:** Grain intended for the town's winter stores is being diverted. A clerk has copied part of the records and needs help getting evidence to a trusted recipient before dawn.  
**Player-facing hook:** A source asks the player to help move evidence without exposing the source or mistaking rumor for proof.  
**Objective:** Establish what can be verified about the diversion and preserve evidence for an independent review.  
**Stakes:** The winter stores remain vulnerable; the source may be exposed; the investigation may alert those responsible; a premature accusation may harm uninvolved people.  
**Time pressure:** One night, represented in play by the referee's scene-pressure decisions. The current graph does not encode a clock duration or automated scheduler.

### Completion, failure, and withdrawal

- **Strong completion:** The copied record and independent corroboration are preserved for review (ending-evidence-secured).
- **Partial completion:** A recipient or handoff is identified and reported without claiming the diversion is proven (ending-partial).
- **Protective completion:** The source is moved to safety and the operation ends before evidence is complete (ending-mara-safe).
- **Failure / unresolved:** The trail goes cold or the operation is abandoned without sufficient evidence (ending-unresolved).
- **Withdrawal:** The player may decline at the briefing or later choose to protect the source and end the operation. Withdrawal is a valid player choice, not an adjudication failure.

These are authored narrative destinations already present in the graph; a human referee still decides whether the fiction and accepted evidence justify reaching them.

## Participants and place references

| Role | Current source-backed description | Canonical identity |
|---|---|---|
| Mara | Source / clerk who copied part of the records | Awaiting StoryBuilder assignment |
| The recipient | Person connected to the handoff | Unassigned; may remain unknown until play |
| Boat repairer | Optional market contact with river-traffic knowledge | Awaiting StoryBuilder assignment if promoted to canon |
| Player characters | Participating investigators | Supplied by the owning session/character contract |

The market, clerk's office, storehouse, and river landing are descriptive scene labels in the current graph, **not canonical place IDs**. No place, character, quest, adventure, or campaign identity is minted by this packet. StoryBuilder's authored records and export are required before these references can be promoted to canonical narrative links.

## Choices and branching

The existing [story graph](../../experiences/missing-ledger/story-graph.json) contains the briefing, alternate observation/conversation/market/storehouse approaches, the river handoff, evidence review, and four ending nodes. It already demonstrates branching and convergence, including a four-way outcome map for follow-the-contact.

Player selections record intent. Referee-resolution choices do not advance the graph or apply state effects until a human referee accepts a decision. The graph's playerPresentation fields are the public projection. The graph is not a secure referee store.

## SURPS rules and exact source references

- Experience book selection: [experience-books.json](../../experiences/missing-ledger/experience-books.json), selecting surps.core.spying with version range ^0.1.0.
- Owning MicroBundle: [CORE Spying descriptor](../../.surps/microbundles/core-spying.microbundle.json), surps.microbundle.core.spying@0.1.0 (**playtest**).
- Source content: [CORE Spying content](../../.surps/microbundles/content/core-spying.content.json).
- Uncertain action rule: surps.core.spying.resolution.uncertain-action.
- Outcome vocabulary: surps.core.spying.resolution.outcome-bands, with source-specific outcomes strong-success, success, mixed-result, and miss.
- Evidence semantics: surps.core.spying.information-evidence-states — Observed, Inferred, Claimed, Verified, and Reported.

The selected 2d6 procedure is a provisional tabletop playtest adapter. It is not a production digital evaluator. SURPS defines the rules and references; the human referee adjudicates uncertain actions until an authoritative evaluator is available.

## Referee-only information boundary

No referee secrets are included in this public repository packet or the public Pages preview. The referee must maintain any private world facts, hidden motives, actual diversion mechanism, recipient knowledge, and unrevealed consequences in an appropriate private channel/store. The public graph and player page must never be treated as that store. This packet specifies the separation requirement; it does not pretend to implement secure referee storage.

## Provenance and maturity

- Source experience: surps.demo.missing-ledger@0.1.0.
- Source graph: experiences/missing-ledger/story-graph.json.
- Source book/MicroBundle: surps.core.spying / 0.1.0 (playtest).
- Source snapshot used for this packet: SURPS development at b528d051cdc6b3b59ab04dcd6d175b085087f401.
- Draft authoring packet: SURPS-owned source-grounded assembly for Hermit workflow evaluation; **not** a Hermit-generated artifact.
- StoryBuilder identity and canonical revision: not yet assigned.
- Owner acceptance: not recorded.
- Runtime execution, persistence, digital adjudication, and live Hermit submission: not implemented by this packet.

## Next acceptance gates

1. StoryBuilder assigns or explicitly defers canonical participant/place/quest identities and supplies its exportable scene/beat/continuity references.
2. Hermit maps this packet into its existing draft → preview → revise → submit workflow, preserving exact source references and participant-scoped knowledge.
3. SURPS validates the selected book/MicroBundle and graph semantics without introducing another character, rule, or narrative identity schema.
4. The owner reviews the candidate. Only explicit acceptance promotes it to the next authoring stage.
5. An adventure may reference the accepted quest; a campaign may reference the accepted adventure. Neither copies canonical records or invents chronology.

## Related contracts

- [Scenario story graph contract](../scenario-story-graphs.md)
- [Hermit-assisted shop authoring contract](../singularity-games-shop-experience.md#hermit-assisted-content-creation)
- [StoryBuilder integration boundary](../storybuilder-integration.md)
- [SURPS quest → adventure → campaign work item](https://github.com/TrentBest/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/issues/21)
- [Hermit's companion / creator workflow](https://github.com/TrentBest/TheSingularityWorkshop.Hermit/issues/8)
