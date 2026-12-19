using System;
using System.Collections.Generic;
using Fnaz.Core;

// Console checks + bot simulations for the pure AI core. Exit code != 0 on failure.
static class Program
{
    static int fails;
    static void Check(bool ok, string what) { if (!ok) { fails++; Console.WriteLine("FAIL: " + what); } else Console.WriteLine("ok:   " + what); }

    static void PowerUp(Director d) { for (int i = 0; i < 200 && !d.Armed; i++) d.Boot(0.05f); }

    static World NewWorld(DinerMap m)
    {
        var w = new World(); w.PlayerPos = m.Pos[DinerMap.Office]; w.PlayerNode = DinerMap.Office; w.InOffice = true; return w;
    }

    // Bot that camps in the office with the door open and never closes curtains: must die on any real night.
    // Bot that closes curtains, keeps the door shut: must survive easy nights.
    static (bool won, float t, Who by) Sim(int night, uint seed, bool smart)
    {
        var d = new Director(NightConfig.ForNight(night), seed);
        var w = NewWorld(d.Map);
        for (int i = 0; i < 200 && !d.Armed; i++) d.Boot(0.05f);      // power first
        if (smart) for (int i = 0; i < 3; i++) d.SetCurtain(i, true);
        float dt = 0.05f;
        while (!d.Dead && !d.Won && d.Elapsed < 600)
        {
            if (smart)
            {
                bool atDoor = ((int)(d.Elapsed / 12f)) % 2 == 1;   // shuffle every 12 s, like a player doing chores
                w.PlayerNode = atDoor ? DinerMap.Entry : DinerMap.Office; w.PlayerPos = d.Map.Pos[w.PlayerNode]; w.InOffice = !atDoor; w.Moving = atDoor;
            }
            // smart bot: tighten any curtain nearing break, close the door when a chaser is near, stay put
            if (smart)
            {
                for (int i = 0; i < 3; i++) if (d.Curtains[i].Pressure > 0.6f) d.Tighten(i);
                for (int i = 0; i < 3; i++) if (!d.Curtains[i].Closed) d.SetCurtain(i, true);
                bool near = false;
                foreach (var b in d.Brains) if (b.Active && V2.Distance(b.Pos, d.Map.Pos[DinerMap.Entry]) < 12f) near = true;
                d.SetDoor(near);
            }
            for (int i = 0; i < 4; i++) { w.Seen[i] = false; w.Sees[i] = false; }
            d.Tick(dt, w);
        }
        return (d.Won, d.Elapsed, d.KilledBy);
    }

    static void Main()
    {
        // --- maths ---
        Check(Math.Abs(AiMath.Hazard(0.5f, 1f) - (1 - Math.Exp(-0.5))) < 1e-5, "Hazard matches 1-e^(-lambda*dt)");
        Check(AiMath.Lambda(0.2f, 0, 3) == 0f, "level 0 never moves");
        Check(AiMath.Lambda(0.2f, 20, 5) > AiMath.Lambda(0.2f, 20, 0), "later hours are hungrier");
        Check(AiMath.RepeatCheck(0.2f, 3) > AiMath.RepeatCheck(0.2f, 0), "reused hiding spots are checked more often");
        var rng = new XorShift(1); int hits = 0; for (int i = 0; i < 100000; i++) if (rng.Value() < 0.1f) hits++;
        Check(hits > 9500 && hits < 10500, "xorshift is uniform (~10%)");

        // --- graph ---
        var m = new DinerMap();
        var p = m.Path(DinerMap.StageA, DinerMap.Office);
        Check(p.Count >= 4 && p[0] == DinerMap.StageA && p[p.Count - 1] == DinerMap.Office, "path stage A -> office exists");
        Check(m.Path(DinerMap.Generator, DinerMap.Kitchen).Count > 0, "generator room is connected");
        Check(m.NodeBehind(new V2(0, 7), new V2(0, 1), 5f, 14f) != DinerMap.StageB, "node behind player is not in front");

        // --- stage curtains / grace ---
        var d0 = new Director(NightConfig.ForNight(3), 7); var w0 = NewWorld(d0.Map); Check(!d0.Armed && d0.Phase == Mission.GoToGenerator, "every night starts with the power down"); for (int i = 0; i < 100; i++) d0.Tick(0.05f, w0); Check(d0.Elapsed == 0f, "the clock waits for the generator"); PowerUp(d0);
        for (int i = 0; i < 400; i++) d0.Tick(0.05f, w0);
        Check(d0.Elapsed >= 19.9f, "clock advances");
        // closed curtain breaks after enough time without tightening
        var d1 = new Director(NightConfig.ForNight(2), 9); var w1 = NewWorld(d1.Map); PowerUp(d1);
        d1.SetCurtain(0, true); bool broke = false; float t1 = 0;
        while (t1 < 600 && !broke) { d1.Tick(0.1f, w1); t1 += 0.1f; foreach (var e in d1.Events) if (e.Kind == EventKind.CurtainBreak && e.A == 0) broke = true; d1.SetCurtain(1, true); d1.SetCurtain(2, true); d1.SetDoor(true); if (d1.Dead) break; }
        Check(broke || d1.Dead, "untended closed curtain eventually breaks");

        // --- tightening resets pressure ---
        var d2 = new Director(NightConfig.ForNight(5), 3); d2.Curtains[0].Pressure = 0.9f; d2.Tighten(0);
        Check(d2.Curtains[0].Pressure == 0f, "tighten resets pressure");

        // --- camel freezes when seen ---
        var d3 = new Director(NightConfig.ForNight(1), 5); PowerUp(d3); var w3 = new World(); w3.PlayerPos = new V2(0, 6); w3.PlayerNode = DinerMap.DiningC; w3.Facing = new V2(-1, 0);
        d3.Brains[0].Release(d3.Events); var camel = d3.Brains[0]; V2 start = camel.Pos;
        for (int i = 0; i < 2000; i++) { w3.Seen[0] = true; d3.Tick(0.05f, w3); if (d3.Dead) break; }
        Check(V2.Distance(start, camel.Pos) < 0.01f, "camel never moves while watched");
        for (int i = 0; i < 4000; i++) { w3.Seen[0] = false; d3.Tick(0.05f, w3); if (d3.Dead) break; }
        Check(V2.Distance(start, camel.Pos) > 1f || d3.Dead, "camel moves once you look away");

        // --- falcon gaze: eye contact -> vanish ~3s -> return ---
        var cfg = NightConfig.ForNight(5); cfg.Levels[0] = cfg.Levels[1] = cfg.Levels[2] = 0; var d4 = new Director(cfg, 11); var w4 = new World();
        w4.PlayerPos = new V2(0, 7); w4.PlayerNode = DinerMap.DiningC; w4.Facing = new V2(0, 1);
        Check(d4.Phase == Mission.GoToGenerator, "night 5 starts with the generator mission");
        bool boot = false; for (int i = 0; i < 200 && !boot; i++) boot = d4.Boot(0.05f);
        Check(boot && d4.PowerBooted && !d4.Dark, "booting restores the power first");
        for (int i = 0; i < 100; i++) d4.Tick(0.05f, w4);
        Check(d4.Dark, "then the surge blacks everything out");
        w4.LookedBehind = true; d4.Tick(0.05f, w4); w4.LookedBehind = false;
        var fal = d4.Falcon; Check(fal.State == BState.Chasing, "falcon spawns behind you");
        float vanish = 0; bool vanished = false, returned = false;
        for (int i = 0; i < 400 && !d4.Dead; i++)
        {
            w4.EyeContact = fal.Visible && !vanished; d4.Tick(0.05f, w4);
            foreach (var e in d4.Events) { if (e.Kind == EventKind.FalconVanish) { vanished = true; } if (e.Kind == EventKind.FalconReturn) returned = true; }
            if (vanished && !returned) vanish += 0.05f; if (returned) break;
        }
        Check(vanished && returned && Math.Abs(vanish - 3.0f) < 0.3f, "falcon vanishes ~3 s after eye contact (" + vanish.ToString("0.00") + "s)");
        Check(d4.Dead || fal.State == BState.Lunging || fal.State == BState.AtDoor, "falcon then lunges or is blocked");

        // --- falcon blocked by closed door ---
        var d5 = new Director(cfg, 13); var w5 = NewWorld(d5.Map); w5.DoorClosed = true;
        PowerUp(d5); for (int i = 0; i < 100; i++) d5.Tick(0.05f, w5);
        d5.SetDoor(true); w5.LookedBehind = true;
        float surv = 0; while (!d5.Dead && surv < 60) { d5.Tick(0.05f, w5); surv += 0.05f; d5.SetDoor(true); w5.EyeContact = false; w5.Hiding = -1; }
        Check(!d5.Dead, "a shut office door holds the falcon back for a minute");

        // --- night 5 power fault loop ---
        var cf = NightConfig.ForNight(5); cf.Levels[0] = cf.Levels[1] = cf.Levels[2] = 0;
        var d6 = new Director(cf, 5); var w6 = NewWorld(d6.Map);
        d6.Brains[3].Level = 0;
        PowerUp(d6);
        for (int i = 0; i < 1500; i++) d6.Tick(0.05f, w6);   // surge, then into hour 1+
        Check(d6.PowerFault == Fault.NeedReset, "a power fault strikes after the boot");
        d6.SetDoor(true); Check(!d6.DoorClosed, "the door cannot be shut during a fault");
        for (int i = 0; i < 100; i++) d6.EngageReset(0.05f);
        Check(d6.PowerFault == Fault.NeedBreaker, "holding the monitor engages the reset");
        Check(!d6.ThrowBreaker(), "the breaker does nothing before the reset timer ends");
        for (int i = 0; i < 500; i++) d6.Tick(0.05f, w6);
        Check(d6.ThrowBreaker() && d6.PowerFault == Fault.None, "after the timer the breaker clears the fault");

        // --- goat memory ---
        var g = new Director(NightConfig.ForNight(4), 21); PowerUp(g); var gw = new World(); gw.PlayerPos = new V2(-19, 7);
        for (int k = 0; k < 3; k++) { gw.Hiding = 0; g.Tick(0.05f, gw); gw.Hiding = -1; g.Tick(0.05f, gw); }
        Check(g.Goat.Uses[0] == 3, "goat counts how often you reuse a locker");

        // --- difficulty ladder: bots ---
        int Wins(int night, bool smart) { int w = 0; for (uint s = 1; s <= 40; s++) if (Sim(night, s * 7919u, smart).won) w++; return w; }
        for (int n = 1; n <= 5; n++) Console.WriteLine("night " + n + ": smart-bot wins " + Wins(n, true) + "/40, idle-bot wins " + Wins(n, false) + "/40");
        Check(Wins(1, true) >= 36, "night 1 is nearly always survivable by a sensible bot");
        Check(Wins(5, false) <= 4, "doing nothing on night 5 almost never wins");

        Console.WriteLine(fails == 0 ? "ALL PASSED" : fails + " FAILED");
        Environment.Exit(fails == 0 ? 0 : 1);
    }
}
