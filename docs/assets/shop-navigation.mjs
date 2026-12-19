export function createNavigationState({
  position = [0, 1.65, 6.2],
  yaw = 0,
  pitch = 0,
  speed = 3.2,
  maxFrameSeconds = 0.1,
  minPitch = -0.85,
  maxPitch = 0.85,
} = {}) {
  return {
    position: [...position],
    yaw,
    pitch,
    speed,
    maxFrameSeconds,
    minPitch,
    maxPitch,
    pressed: new Set(),
  };
}

const MOVEMENT_KEYS = new Set([
  "w", "a", "s", "d",
  "arrowup", "arrowdown", "arrowleft", "arrowright",
]);

export function setNavigationKey(state, key, isPressed) {
  const normalized = String(key).toLowerCase();
  if (!MOVEMENT_KEYS.has(normalized)) return false;
  if (isPressed) state.pressed.add(normalized);
  else state.pressed.delete(normalized);
  return true;
}

export function clearNavigationInput(state) {
  state.pressed.clear();
}

export function stepNavigation(state, deltaSeconds, isBlocked = () => false) {
  const forward =
    (state.pressed.has("w") || state.pressed.has("arrowup") ? 1 : 0) -
    (state.pressed.has("s") || state.pressed.has("arrowdown") ? 1 : 0);
  const strafe =
    (state.pressed.has("d") || state.pressed.has("arrowright") ? 1 : 0) -
    (state.pressed.has("a") || state.pressed.has("arrowleft") ? 1 : 0);

  if (!forward && !strafe) return state.position;

  const length = Math.hypot(forward, strafe);
  const f = forward / length;
  const s = strafe / length;
  const distance = state.speed * Math.max(0, Math.min(deltaSeconds, state.maxFrameSeconds));
  const fx = Math.sin(state.yaw);
  const fz = -Math.cos(state.yaw);
  const rx = Math.cos(state.yaw);
  const rz = Math.sin(state.yaw);
  const nextX = state.position[0] + (fx * f + rx * s) * distance;
  const nextZ = state.position[2] + (fz * f + rz * s) * distance;

  // Resolve axes independently so sliding along walls remains possible.
  if (!isBlocked(nextX, state.position[2])) state.position[0] = nextX;
  if (!isBlocked(state.position[0], nextZ)) state.position[2] = nextZ;
  return state.position;
}

export function rotateNavigation(state, deltaX, deltaY) {
  state.yaw -= deltaX * 0.004;
  state.pitch = Math.max(
    state.minPitch,
    Math.min(state.maxPitch, state.pitch - deltaY * 0.003),
  );
  return { yaw: state.yaw, pitch: state.pitch };
}

export function navigationViewDirection(state) {
  const cosinePitch = Math.cos(state.pitch);
  return [
    Math.sin(state.yaw) * cosinePitch,
    Math.sin(state.pitch),
    -Math.cos(state.yaw) * cosinePitch,
  ];
}

export function resetNavigation(state, position = [0, 1.65, 6.2]) {
  state.position = [...position];
  state.yaw = 0;
  state.pitch = 0;
  clearNavigationInput(state);
  return state;
}
