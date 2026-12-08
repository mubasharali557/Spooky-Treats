/** Placement data (viewBox 360 × 640) for bats, pumpkins and treats. */
export const BATS_SKY = [
  { x: 80, y: 36, size: 0.75, rotate: -8 },
  { x: 110, y: 82, size: 0.55, rotate: 10 },
  { x: 86, y: 110, size: 0.42, rotate: -15 },
  { x: 163, y: 38, size: 0.38, rotate: 5 },
  { x: 236, y: 54, size: 0.36, rotate: -6 },
  { x: 272, y: 64, size: 0.6, rotate: 12, flip: true },
  { x: 300, y: 88, size: 0.45, rotate: -10 },
  { x: 306, y: 34, size: 0.5, rotate: 8, flip: true },
  { x: 255, y: 150, size: 0.28, rotate: -4 },
];

export const BATS_TITLE = [{ x: 268, y: 176, size: 0.32, rotate: -10, ax: 5, ay: 3 }];

export const BATS_LOW = [
  { x: 92, y: 428, size: 0.85, rotate: -10 },
  { x: 233, y: 436, size: 0.55, rotate: 8, flip: true },
  { x: 270, y: 404, size: 0.48, rotate: -6 },
];

export const PUMPKINS_SIDE = [
  { x: 58, y: 268, size: 0.47, rotate: -4 },
  { x: 312, y: 271, size: 0.4, rotate: 5 },
];

export const PUMPKINS_GROUND = [
  { x: 300, y: 497, size: 0.42, rotate: 6 },
  { x: 165, y: 510, size: 0.62, rotate: 4 },
  { x: 86, y: 500, size: 1.0, rotate: -3 },
  { x: 282, y: 577, size: 0.95, rotate: 3 },
];

export const TREATS = [
  // left cluster
  { type: 'cane', x: 15, y: 540, s: 0.9, rotate: -12 },
  { type: 'lolli', x: 40, y: 562, r: 7.5, rotate: 20, c1: '#ffffff', c2: '#ff7a1a' },
  { type: 'wrap', x: 30, y: 583, r: 5.5, rotate: -20, c1: '#9b4dff', c2: '#d9b3ff' },
  { type: 'wrap', x: 62, y: 556, r: 6, rotate: 15, c1: '#18c9b4', c2: '#9ff5e9' },
  { type: 'wrap', x: 94, y: 553, r: 5.5, rotate: -10, c1: '#ff8a1a', c2: '#ffd08a' },
  { type: 'skull', x: 82, y: 586, s: 1.25, rotate: -8 },
  { type: 'wrap', x: 112, y: 598, r: 6, rotate: 25, c1: '#8b3dff', c2: '#ff7ad9' },
  { type: 'lolli', x: 128, y: 552, r: 6.5, rotate: 0, c1: '#7a2fe0', c2: '#ffd23a', stick: false },
  { type: 'wrap', x: 150, y: 560, r: 5, rotate: -25, c1: '#ff5ea8', c2: '#8b3dff' },
  { type: 'wrap', x: 182, y: 552, r: 5, rotate: 10, c1: '#ff8a1a', c2: '#3de06b' },
  { type: 'wrap', x: 200, y: 540, r: 3.8, rotate: -30, c1: '#3de06b', c2: '#ffe066' },
  { type: 'corn', x: 58, y: 600, s: 0.9, rotate: 30 },
  { type: 'corn', x: 140, y: 590, s: 0.8, rotate: -40 },
  { type: 'corn', x: 205, y: 563, s: 0.75, rotate: 60 },
  // right cluster
  { type: 'cane', x: 323, y: 478, s: 0.75, rotate: 15 },
  { type: 'skull', x: 270, y: 516, s: 0.95, rotate: -6 },
  { type: 'skull', x: 320, y: 524, s: 0.85, rotate: 8 },
  { type: 'skull', x: 342, y: 519, s: 0.7, rotate: -12 },
  { type: 'wrap', x: 343, y: 535, r: 5, rotate: 20, c1: '#ff8a1a', c2: '#ffd08a' },
  { type: 'wrap', x: 255, y: 532, r: 4.2, rotate: -15, c1: '#9b4dff', c2: '#ffd23a' },
  { type: 'corn', x: 296, y: 528, s: 0.8, rotate: -20 },
  // bottom middle
  { type: 'wrap', x: 214, y: 590, r: 6.5, rotate: -18, c1: '#2f7bff', c2: '#ff8a1a' },
  { type: 'lolli', x: 228, y: 612, r: 6.5, rotate: -30, c1: '#ff4d6d', c2: '#ffffff' },
  { type: 'wrap', x: 200, y: 612, r: 4.5, rotate: 30, c1: '#ff8a1a', c2: '#ffe066' },
  { type: 'corn', x: 245, y: 598, s: 0.85, rotate: 15 },
];
