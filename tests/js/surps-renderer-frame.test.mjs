import test from "node:test";
import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
import { spawnSync } from "node:child_process";
import { fileURLToPath } from "node:url";
import { dirname, resolve } from "node:path";
import { parseVisualizerBrowserSubmission } from "../../dependencies/Visualize/samples/ArrayFirstWorkload/WebGpuRunner/browser-submission.mjs";

const root = resolve(dirname(fileURLToPath(import.meta.url)), "../..");
const framePath = resolve(root, "docs/assets/generated/surps-walkable-shop-frame.json");

test("SURPS shop frame is an exporter-produced Renderer to Visualize browser submission", async () => {
  const parsed = parseVisualizerBrowserSubmission(await readFile(framePath, "utf8"));
  assert.equal(parsed.schema, "visualize.browser-submission.v1");
  assert.equal(parsed.source.sourceId, "surps.shop.walkable");
  assert.ok(parsed.source.sourceRevisionId.includes("catalogue-sha256:"));
  assert.deepEqual(parsed.observer, { observerId: "surps.shop.visitor", observerRevision: 1 });
  assert.ok(parsed.commands.length >= 140, `expanded shop should contain every canonical book plus architecture; got ${parsed.commands.length}`);
  assert.equal(new Set(parsed.commands.map(command => command.entityId)).size, parsed.commands.length);
  assert.ok(parsed.commands.every(command => command.representation === "interactive" ||
    command.representation === "near" || command.representation === "distant" ||
    command.representation === "semantic" || command.representation === "aggregate"));
  assert.equal(parsed.geometries.length, 1);
  assert.ok(parsed.materials.length >= 1);
  assert.ok(parsed.commands.every(command => parsed.geometries.some(resource => resource.id === command.geometryId)));
  assert.ok(parsed.commands.every(command => parsed.materials.some(resource => resource.id === command.materialId)));
});

test("SURPS Renderer frame exporter source retains the actual sibling integration path", async () => {
  const source = await readFile(resolve(root, "samples/SurpsCatalogueSceneProof/WalkableShopFrameExport.cs"), "utf8");
  assert.match(source, /ObserverRepresentationPolicy/);
  assert.match(source, /ObserverRepresentationCoordinator/);
  assert.match(source, /coordinator\.Evaluate\(/);
  assert.match(source, /pendingRefreshes\.Add\(\(evaluation\.Bucket, ticket\)\)/);
  assert.match(source, /TryCompleteRefresh\(pending\.Ticket/);
  assert.match(source, /RenderSceneSnapshot/);
  assert.match(source, /ObserverPresentationRequest/);
  assert.match(source, /new ObserverPresentationFrame\(snapshot, view, presentationRequest, observerRevision\)/);
  assert.match(source, /RendererFrameAdapter/);
  assert.match(source, /VisualizerFrameSubmissionExporter\.Export/);
  assert.match(source, /instances.Length != categories.Count/);
  assert.match(source, /Matrix4x4.CreateRotationY/);
  assert.match(source, /surps.shop.environment.checkout.register/);
  assert.match(source, /surps.shop.environment.digiten.head/);
  assert.match(source, /new Vector3\(7\.0f,\.30f,5\.2f\)/);
});

test("Renderer-backed shop page syntax-checks and loads staged Visualize modules", async () => {
  const page = await readFile(resolve(root, "docs/game-store-renderer.html"), "utf8");
  const marker = '<script type="module">';
  const start = page.indexOf(marker);
  const end = page.indexOf("</script>", start);
  assert.ok(start >= 0 && end > start, "the Renderer-backed page must contain its module host");
  const moduleSource = page.slice(start + marker.length, end);
  assert.match(moduleSource, /const liveView=Object\.freeze\(/, "each observer update must create an immutable view snapshot");
  assert.match(moduleSource, /const liveFrame=Object\.freeze\(/, "the derived frame must preserve the immutable-submission contract");
  assert.match(moduleSource, /submission.commands.length<140/);
  assert.match(moduleSource, /position=\[0,1\.7,10\.5\]/);
  const syntax = spawnSync(process.execPath, ["--check", "--input-type=module"], {
    input: page.slice(start + marker.length, end), encoding: "utf8"
  });
  assert.equal(syntax.status, 0, syntax.stderr || syntax.stdout);
  for (const file of [
    "docs/assets/visualize-browser-submission.mjs",
    "docs/assets/visualize-browser-webgpu-backend.mjs"
  ]) {
    const content = await readFile(resolve(root, file), "utf8");
    assert.ok(content.length > 1000, file + " must be staged from Visualize");
  }
});
