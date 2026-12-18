using NUnit.Framework;
using Fnaz.Core;

namespace Fnaz.Tests
{
    public class CoreTests
    {
        [Test] public void HazardMatchesFormula() { Assert.AreEqual(1f - (float)System.Math.Exp(-0.5), AiMath.Hazard(0.5f, 1f), 1e-5f); }
        [Test] public void LevelZeroNeverMoves() { Assert.AreEqual(0f, AiMath.Lambda(0.2f, 0, 3)); }
        [Test] public void LaterHoursAreHungrier() { Assert.Greater(AiMath.Lambda(0.2f, 10, 5), AiMath.Lambda(0.2f, 10, 0)); }
        [Test] public void OfficeIsReachableFromEveryStage()
        {
            var m = new DinerMap(); foreach (int s in new[] { DinerMap.StageA, DinerMap.StageB, DinerMap.StageC }) Assert.Greater(m.Path(s, DinerMap.Office).Count, 3);
        }
        [Test] public void FalconVanishesForThreeSeconds()
        {
            var cfg = NightConfig.ForNight(5); cfg.Levels[0] = cfg.Levels[1] = cfg.Levels[2] = 0;
            var d = new Director(cfg, 11); var w = new World(); w.PlayerPos = new V2(0, 7); w.PlayerNode = DinerMap.DiningC; w.Facing = new V2(0, 1);
            for (int i = 0; i < 700; i++) d.Tick(0.05f, w);
            for (int i = 0; i < 200; i++) d.Boot(0.05f);
            w.LookedBehind = true; d.Tick(0.05f, w); w.LookedBehind = false;
            float vanish = 0; bool v = false;
            for (int i = 0; i < 400 && !d.Dead; i++)
            {
                w.EyeContact = d.Falcon.Visible && !v; d.Tick(0.05f, w);
                foreach (var e in d.Events) { if (e.Kind == EventKind.FalconVanish) v = true; if (e.Kind == EventKind.FalconReturn) { Assert.AreEqual(3f, vanish, 0.3f); return; } }
                if (v) vanish += 0.05f;
            }
            Assert.Fail("falcon never returned");
        }
    }
}
