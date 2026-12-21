using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Ai;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Tests.Sim
{
    /// <summary>
    /// 초를 틱으로 바꾸는 반올림이 FMA 에 흔들리지 않는 값만 데이터에 있는지 본다 (M2 §3.2).
    /// SimTuning.Ticks 는 seconds·60 + 0.5 를 버린다. 곱이 따로 반올림되지 않으면 (FMA, 넓은 중간값) .5 경계에서 1 틱이 갈린다.
    /// IL2CPP 는 FMA 를 끄지만 (ProjectSetup), 데이터가 경계에 서지 않으면 어느 런타임에서도 같은 틱이 나온다.
    /// </summary>
    public sealed class TicksFenceTests
    {
        [Test]
        public void Ticks_EveryDataValue_IsTheSameStrictFusedOrWide()
        {
            SimConfig config = SimBed.LoadConfig();
            var targets = new List<object> { config.Tuning, config.Items, config.Hazards, config.Ai };
            targets.AddRange(config.Personas);
            targets.AddRange(config.Levels);
            targets.AddRange(config.Mutators);
            var offenders = new List<string>();
            foreach (object target in targets)
            {
                foreach (PropertyInfo p in target.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (p.PropertyType != typeof(float) || !p.CanRead) continue;
                    float seconds = (float)p.GetValue(target);
                    int strict = StrictTicks(seconds);
                    bool same = FusedTicks(seconds) == strict && WideTicks(seconds) == strict && SimTuning.Ticks(seconds) == strict;
                    if (!same) offenders.Add(target.GetType().Name + "." + p.Name + " = " + seconds.ToString("R"));
                }
            }

            CollectionAssert.IsEmpty(offenders, "이 값은 .5 틱 경계에 서 있다. 값을 조금 옮긴다");
        }

        [Test]
        public void DelayTicks_EveryPersonaAndLevel_IsNotOnAnIntegerEdge()
        {
            // React·60 을 버린다. 곱 하나라 FMA 와 상관없지만, 정수 바로 아래면 데이터를 글로 옮길 때의 한 비트에 1 틱이 갈린다
            SimConfig config = SimBed.LoadConfig();
            var offenders = new List<string>();
            foreach (AiPersona persona in config.Personas)
            {
                foreach (AiLevel level in config.Levels)
                {
                    double ticks = new AiProfile(persona, level).React * (double)SimTuning.TicksPerSecond;
                    double below = System.Math.Ceiling(ticks) - ticks;
                    if (below > 0.0 && below < 1e-4) offenders.Add(persona.Name + "/" + level.Name + " " + ticks.ToString("R"));
                }
            }

            CollectionAssert.IsEmpty(offenders);
        }

        // 셋 다 이 런타임의 float 셈에 기대지 않게 double 과 명시적인 float 변환으로 셈한다 (에디터의 Mono 는 중간값이 넓다, FloatProbe).
        // 곱은 double 에서 정확하다 (float 24 비트 × 60).

        // IL2CPP (단정밀도 그대로): 곱을 float 으로, 더한 것을 float 으로 반올림한다
        private static int StrictTicks(float seconds)
        {
            float product = (float)((double)seconds * SimTuning.TicksPerSecond);
            return AtLeastOne((int)(float)(product + (double)0.5f));
        }

        // FMA: 곱과 더하기를 한 번에 float 으로 반올림한다
        private static int FusedTicks(float seconds)
        {
            return AtLeastOne((int)(float)((double)seconds * SimTuning.TicksPerSecond + 0.5));
        }

        // 넓은 중간값: 반올림 없이 버린다
        private static int WideTicks(float seconds)
        {
            return AtLeastOne((int)((double)seconds * SimTuning.TicksPerSecond + 0.5));
        }

        private static int AtLeastOne(int ticks)
        {
            return ticks < 1 ? 1 : ticks;
        }
    }
}
