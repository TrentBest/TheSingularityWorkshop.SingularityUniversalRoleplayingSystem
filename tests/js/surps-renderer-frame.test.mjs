import test from "node:test";
import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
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
  assert.equal(parsed.commands.length, 226);
  assert.equal(new Set(parsed.commands.map(command => command.entityId)).size, 206);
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
  assert.match(source, /RenderSceneSnapshot/);
  assert.match(source, /CreateFrame\(view, ObserverId, observerRevision: 1\)/);
  assert.match(source, /RendererFrameAdapter/);
  assert.match(source, /VisualizerFrameSubmissionExporter\.Export/);
});
