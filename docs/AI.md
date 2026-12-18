# How the animatronics think

**Move chance.** Every roaming decision is a Poisson process: per second the chance to act is `1 - e^(-lambda*dt)`,
with `lambda = base * level/20 * (1 + 0.12 * hour)`. Level 0 never acts; later hours are 12% hungrier per hour.

| Who | Rule |
|---|---|
| **Zayed the Camel** | Weeping angel. Hops toward you, but never moves while you are looking at him. Sprints at 4.8 m/s when he has a clear line of sight and you look away. |
| **Bubbles the Cat** | Hears you. Rate is multiplied by `1 + 3*noise + 1.5*flashlight`; noise is 1 sprinting, 0.3 walking, 0 still. Camping 30 s in one spot lures her to your door. |
| **Taffy the Goat** | Searches. She remembers every locker you use: a reused locker is searched with chance `1-(1-p0)^(1+uses)`. If she saw you hide, she finds you. |
| **Sherbet the Falcon** | Night 5 only. After the generator boots (lights out) he spawns behind you and sprints. Eye contact for 0.3 s makes him vanish for 3 s, then he returns right behind you. A shut office door or a locker stops the lunge. |

**Curtains.** A closed curtain gains pressure at `(0.0025 + 0.0055*level/20) * (1 + 0.12*hour)` per second;
at 0.5 and 0.8 you hear knocks; at 1.0 it flies open and the animatronic is released. Pull it tight (E) to reset.
An open curtain releases its animatronic with chance `1 - e^(-lambda*dt)`. The first 25 s of a night are a grace period.

**Power.** Door +0.30 %/s, monitor +0.12 %/s, base 0.05 %/s. At 0 the door opens and all stage animatronics are released.
Night 5: after the boot, a power fault hits every hour. Hold E at the monitor (3 s), wait 21 s, then throw the breaker beside Stage C.
Sanity drains while you stay still in the dark and recovers when you move or fix the power.
