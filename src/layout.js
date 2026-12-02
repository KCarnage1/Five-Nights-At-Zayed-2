/* The building's floor plan, shared by the 3D map and by the rules that let a player walk an animatronic around.
 * Rooms are boxes [x0, z0, x1, z1]; +z is toward the guard's office and -z runs away down the hallway. */
export const ROOMS = {
  office:  { b: [-3, -2.5, 3, 2.5], h: 3.1, floor: 0x2a2530, wall: 0x4a3f48, name: 'Office' },
  hall:    { b: [-1.2, -12, 1.2, -2.5], h: 3.1, floor: 0x2a2630, wall: 0x3c3640, name: 'Hallway' },
  main:    { b: [-9, -22, 9, -12], h: 4.2, floor: 0x3a3440, wall: 0x5a4a66, name: 'Main Hall' },
  partyL:  { b: [-15, -14, -9, 0], h: 3.4, floor: 0x40303a, wall: 0x6a4a5a, name: 'Party Room 1' },
  partyR:  { b: [9, -14, 15, 0], h: 3.4, floor: 0x40303a, wall: 0x4a5a6a, name: 'Party Room 2' },
  prize:   { b: [-15, -22, -9, -14.2], h: 3.4, floor: 0x35303c, wall: 0x5a3f66, name: 'Prize Corner' },
  game:    { b: [9, -22, 15, -14.2], h: 3.4, floor: 0x303a3c, wall: 0x3f5a66, name: 'Game Area' },
  parts:   { b: [-4, -30, 4, -22], h: 3.2, floor: 0x252228, wall: 0x38343a, name: 'Parts & Service' },
  kids:    { b: [-10, -29, -5, -22], h: 3.2, floor: 0x3a3030, wall: 0x6a4040, name: "Kid's Cove" },
  ventL:   { b: [-9, -0.9, -3, 0.1], h: 1.1, floor: 0x1c1c20, wall: 0x2a2c32, name: 'Left Vent' },
  ventR:   { b: [3, -0.9, 9, 0.1], h: 1.1, floor: 0x1c1c20, wall: 0x2a2c32, name: 'Right Vent' }
};
/* Doorways: [axis, fixed coordinate, from, to] — a gap cut in the wall shared by two rooms. */
export const GAPS = [
  ['z', -2.5, -1.2, 1.2], ['z', -12, -1.2, 1.2],
  ['x', -9, -13.6, -12.4], ['x', 9, -13.6, -12.4], ['x', -9, -19, -17], ['x', 9, -19, -17],
  ['z', -14.1, -13, -11], ['z', -14.1, 11, 13],
  ['z', -22, -8, -6.5], ['z', -22, -1, 1],
  ['x', -9, -0.9, 0.1], ['x', 9, -0.9, 0.1], ['x', -3, -0.9, 0.1], ['x', 3, -0.9, 0.1]
];
export const T = 0.18;
