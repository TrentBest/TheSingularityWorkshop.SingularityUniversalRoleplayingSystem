import test from "node:test";
import assert from "node:assert/strict";
import {
  clearNavigationInput,
  createNavigationState,
  navigationViewDirection,
  resetNavigation,
  rotateNavigation,
  setNavigationKey,
  stepNavigation,
} from "../../docs/assets/shop-navigation.mjs";

test("movement is yaw-relative and normalized for diagonals", () => {
  const straight = createNavigationState();
  setNavigationKey(straight, "w", true);
  stepNavigation(straight, 0.1);
  assert.ok(Math.abs(straight.position[2] - 5.88) < 1e-9);

  const diagonal = createNavigationState();
  setNavigationKey(diagonal, "w", true);
  setNavigationKey(diagonal, "d", true);
  stepNavigation(diagonal, 0.1);
  assert.ok(Math.abs(Math.hypot(diagonal.position[0], diagonal.position[2] - 6.2) - 0.32) < 1e-9);
  assert.ok(Math.abs(diagonal.position[0] - 0.2262741699796952) < 1e-9);
});

test("movement caps frame delta and resolves collisions per axis", () => {
  const state = createNavigationState();
  setNavigationKey(state, "w", true);
  stepNavigation(state, 4);
  assert.ok(Math.abs(state.position[2] - 5.88) < 1e-9);

  const blocked = createNavigationState();
  setNavigationKey(blocked, "w", true);
  setNavigationKey(blocked, "d", true);
  stepNavigation(blocked, 0.1, (x, z) => x > 0.1);
  assert.equal(blocked.position[0], 0);
  assert.ok(blocked.position[2] < 6.2, "unblocked axis should still slide");
});

test("look is independent, bounded, and produces a unit view direction", () => {
  const state = createNavigationState();
  rotateNavigation(state, 100, -10000);
  assert.equal(state.yaw, -0.4);
  assert.equal(state.pitch, 0.85);
  const direction = navigationViewDirection(state);
  assert.ok(Math.abs(Math.hypot(...direction) - 1) < 1e-9);
});

test("keyboard aliases, blur cleanup, and reset do not leave stuck movement", () => {
  const state = createNavigationState();
  assert.equal(setNavigationKey(state, "ArrowUp", true), true);
  assert.equal(state.pressed.has("arrowup"), true);
  assert.equal(setNavigationKey(state, "e", true), false);
  clearNavigationInput(state);
  assert.equal(state.pressed.size, 0);
  setNavigationKey(state, "a", true);
  resetNavigation(state, [1, 1.65, 2]);
  assert.deepEqual(state.position, [1, 1.65, 2]);
  assert.equal(state.yaw, 0);
  assert.equal(state.pitch, 0);
  assert.equal(state.pressed.size, 0);
});
