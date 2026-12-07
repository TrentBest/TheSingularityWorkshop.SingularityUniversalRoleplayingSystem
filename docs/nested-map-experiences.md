# SURPS nested map experiences

## Purpose

A map may host another SURPS map as a nested experience. The child is not copied into the parent and does not lose its own identity, coordinate space, or detailed content. The parent stores a stable link and a presentation placement: how the child is represented on the parent surface and where a participant can enter it.

This is the map equivalent of a book being shown on a shelf: the parent displays a compact representation, while the referenced child retains its complete domain data.

## Identity and ownership

- Every map has a stable, non-empty map ID.
- A map owns its detailed features and its own coordinate space.
- A hosted-map link has its own stable ID, parent map ID, child map ID, display label, and parent-surface placement.
- Parent placement is presentation metadata. It does not rewrite child coordinates or child feature data.
- The parent-facing projection exposes the child ID, name, label, and placement. A host resolves the child ID to inspect or enter its full experience.
- Nested map links form an acyclic directed graph. A map cannot host itself directly or indirectly.

The current HostedMapGraph is a validated in-memory domain contract. It rejects duplicate map/link/feature IDs, missing map references, self-hosting, cycles, non-finite placements, and non-positive display dimensions. It defensively snapshots feature collections and returns separate parent-facing projections.

## Implemented API

SurpsMapDefinition holds the map ID, name, coordinate space, and detailed SurpsMapFeature records.

HostedMapLink connects a parent and child while carrying a MapSurfacePlacement (X, Y, Width, Height, rotation, and layer). The placement describes only how the child appears within its parent.

HostedMapGraph.GetHostedMaps(parentMapId) returns compact HostedMapProjection values. GetMap(childMapId) retrieves the independently identified child definition and its detailed features.

The tests prove that a parent can display a nested map through a compact portal while the child retains its own coordinate space and detailed features; invalid references and recursive nesting are rejected.

## Relationship to interactive tabletop play

This map graph is the identity and composition foundation for later table interactions:

- A SURPS experience can reference a campaign/world map by ID.
- A parent map can show a nested dungeon, encounter, building, region, or other map as a placed portal/region.
- Entering the child switches the active map context without flattening its detailed data into the parent.
- Books and character sheets can reference SURPS entity IDs. MiniatureCatalog and MapMiniatureBoard now provide typed selection bins and stable miniature instances placed in a referenced map's own coordinate space, without flattening nested map data. SceneSession separately governs adjudicated object handling and book spread state.
- The parent surface's display size and rotation are not the child's local measurement system.

The existing SceneSession remains the separate authority for revisioned scene entities and adjudicated take interactions. The map graph does not yet implement map switching, persistence, map editing, grid snapping, line-of-sight, miniature selection, character-sheet editing, or physical hand tracking.

## Host and presentation boundaries

SURPS owns map identity, nested-map relationships, feature semantics, and validation. The experience host owns navigation and active-map lifecycle. Renderer/Visualize own spatial representation and presentation. FSM_UserIO carries semantic input. The host validates and commits accepted changes against authoritative state.

A static parent-map SVG can show a child-map portal, but it cannot securely authorize entry or conceal private child data. A trusted host must provide observer-authorized projections and validate navigation and interaction requests.

## Validation

The HostedMapGraphTests suite covers:
- independent child detail and parent-surface presentation;
- stable child identity through the parent projection;
- cycle rejection and unknown-reference rejection;
- invalid placement rejection.

This is an implemented in-memory domain contract, not yet a connected interactive map host.
