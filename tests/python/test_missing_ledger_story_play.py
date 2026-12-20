from __future__ import annotations

import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SOURCE_GRAPH = ROOT / "experiences" / "missing-ledger" / "story-graph.json"
PUBLISHED_GRAPH = ROOT / "docs" / "experiences" / "missing-ledger" / "story-graph.json"
PLAYER_PAGE = ROOT / "docs" / "experiences" / "missing-ledger" / "index.html"


class MissingLedgerStoryPlayTests(unittest.TestCase):
    def test_pages_graph_is_an_exact_copy_of_the_canonical_experience_graph(self) -> None:
        source = json.loads(SOURCE_GRAPH.read_text(encoding="utf-8"))
        self.assertEqual("surps.demo.missing-ledger", source["experienceId"])
        if PUBLISHED_GRAPH.exists():
            published = json.loads(PUBLISHED_GRAPH.read_text(encoding="utf-8"))
            self.assertEqual(source, published)
        else:
            # The general content-test workflow does not stage Pages output.
            # The Pages workflow must copy this exact canonical source before
            # running this same test and uploading the static artifact.
            pages_workflow = (ROOT / ".github" / "workflows" / "pages.yml").read_text(encoding="utf-8")
            self.assertIn(
                "cp experiences/missing-ledger/story-graph.json docs/experiences/missing-ledger/story-graph.json",
                pages_workflow,
            )

    def test_player_page_loads_the_published_graph_and_starts_at_its_entry(self) -> None:
        page = PLAYER_PAGE.read_text(encoding="utf-8")
        graph = json.loads(SOURCE_GRAPH.read_text(encoding="utf-8"))
        self.assertIn('fetch("story-graph.json")', page)
        self.assertIn("storyNodeId=graph.entryNodeId", page)
        self.assertIn('storyElements.choices.append(button)', page)
        self.assertIn(graph["entryNodeId"], page)

    def test_referee_choices_are_pending_until_explicit_acceptance(self) -> None:
        page = PLAYER_PAGE.read_text(encoding="utf-8")
        self.assertIn('if(choice.resolution==="direct"){applyStoryTransition(choice,null);return}', page)
        self.assertIn("pendingStoryChoice=choice", page)
        self.assertIn('$("storyAccept").addEventListener("click"', page)
        self.assertIn("applyStoryTransition(choice,branch)", page)
        self.assertIn("storyHistory.push(authority", page)
        self.assertIn("...storyHistory.map(item=>\"Story: \"+item)", page)
        self.assertIn("this page does not roll or adjudicate it", page)

    def test_outcome_mapped_choice_uses_only_a_declared_branch(self) -> None:
        graph = json.loads(SOURCE_GRAPH.read_text(encoding="utf-8"))
        office = next(node for node in graph["nodes"] if node["id"] == "office-watch")
        follow = next(choice for choice in office["choices"] if choice["id"] == "follow-the-contact")
        self.assertEqual(
            {
                "surps.core.spying.outcome.strong-success",
                "surps.core.spying.outcome.success",
                "surps.core.spying.outcome.mixed-result",
                "surps.core.spying.outcome.miss",
            },
            set(follow["outcomeBranches"]),
        )
        page = PLAYER_PAGE.read_text(encoding="utf-8")
        self.assertIn('choice.outcomeBranches[$("storyOutcome").value]', page)
        self.assertIn("Transition blocked: select a declared outcome branch.", page)


    def test_player_session_persists_locally_and_restores_story_continuity(self) -> None:
        page = PLAYER_PAGE.read_text(encoding="utf-8")
        self.assertIn('id="sessionContinuity"', page)
        self.assertIn('localStorage.setItem(STORAGE_KEY,JSON.stringify(state))', page)
        self.assertIn('localStorage.getItem(STORAGE_KEY)', page)
        self.assertIn('schemaVersion:2', page)
        self.assertIn('experienceId:EXPERIENCE_ID', page)
        self.assertIn('story:{nodeId:storyNodeId,flags:[...storyFlags]', page)
        self.assertIn("function restoreStory()", page)
        self.assertIn("storyGraph.nodes.some(n=>n.id===s.nodeId)", page)
        self.assertIn('$("clearSession").addEventListener("click",clearSession)', page)
        self.assertIn('$("clearSessionInline").addEventListener("click",clearSession)', page)
        self.assertIn("storyNodeId=destination;pendingStoryChoice=null;storyElements.pending.hidden=true;renderStory();persistSession();", page)
        self.assertIn("not authoritative campaign state", page)
        self.assertIn("not a shared campaign save", page)

    def test_local_restore_validates_fields_clocks_notes_and_story_flags(self) -> None:
        page = PLAYER_PAGE.read_text(encoding="utf-8")
        self.assertIn("allowedValues[id]", page)
        self.assertIn("Number.isInteger(v)&&v>=0&&v<=4", page)
        self.assertIn("n.text.length>500", page)
        self.assertIn("known.has(v)", page)
        self.assertIn("saved.history.slice(-200)", page)

    def test_graph_is_reachable_and_endings_are_terminal(self) -> None:
        graph = json.loads(SOURCE_GRAPH.read_text(encoding="utf-8"))
        nodes = {node["id"]: node for node in graph["nodes"]}
        reached: set[str] = set()
        pending = [graph["entryNodeId"]]
        while pending:
            current = pending.pop()
            if current in reached:
                continue
            reached.add(current)
            for choice in nodes[current]["choices"]:
                if choice.get("nextNodeId"):
                    pending.append(choice["nextNodeId"])
                pending.extend(
                    branch["nextNodeId"]
                    for branch in choice.get("outcomeBranches", {}).values()
                )
        self.assertEqual(set(nodes), reached)
        for node in nodes.values():
            if node["kind"] == "ending":
                self.assertEqual([], node["choices"], node["id"])

    def test_public_graph_and_page_do_not_publish_referee_secrets_or_fake_host_authority(self) -> None:
        page = PLAYER_PAGE.read_text(encoding="utf-8").lower()
        graph = SOURCE_GRAPH.read_text(encoding="utf-8").lower()
        for secret in ("blue oilcloth folder", "corrupt clerk", "watch sergeant"):
            self.assertNotIn(secret, page)
            self.assertNotIn(secret, graph)
        self.assertNotIn("game master view", page)
        self.assertIn("not a saved or authoritative campaign session", page)
        self.assertIn("human referee", page)


if __name__ == "__main__":
    unittest.main()
