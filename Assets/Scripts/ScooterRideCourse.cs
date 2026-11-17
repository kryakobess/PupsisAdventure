using System.Collections.Generic;

namespace PupsGame
{
    internal static class ScooterRideCourse
    {
        internal enum Hazard { UpperCows, LowerCows, Sheep, Ravine, Ribbon }
        internal const float Duration = 230f;
        internal const float WarningSeconds = .5f;

        private static readonly (float Start, float End, int Intensity)[] Phases =
        {
            (0f, 40f, 1), (40f, 60f, 2), (60f, 80f, 3),
            (80f, 95f, 1), (95f, 110f, 2), (110f, 140f, 4),
            (140f, 150f, 1), (150f, 160f, 2), (160f, 170f, 3),
            (170f, 195f, 4), (195f, Duration, 0)
        };
        private static readonly float[] Intervals = { 0f, 3.8f / 1.5f * .85f, 2.45f / 1.5f * .85f, 1.45f / 1.5f * .85f, .8f / 1.5f };
        private static readonly float[] Breaks = { 80f, 140f };

        private static readonly (float Start, float End)[] RampWindows =
        {
            (18f, 36f), (48f, 70f), (100f, 125f), (152f, 168f), (175f, 186f)
        };

        internal static List<(float Time, Hazard Kind)> Build(int? seed = null)
        {
            var random = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
            var events = new List<(float Time, Hazard Kind)>();
            var slots = new List<float>();
            float lastSpawn = -10f;
            foreach (var phase in Phases)
            {
                if (phase.Intensity == 0)
                    continue;

                float interval = Intervals[phase.Intensity];
                for (float time = phase.Start + (phase.Start == 0f ? 6f : .75f);
                     time < phase.End; time += interval)
                {
                    if (time - lastSpawn < interval * .88f || NearBreak(time))
                        continue;

                    slots.Add(time);
                    lastSpawn = time;
                }
            }

            var ramps = new List<float>();
            foreach (var window in RampWindows)
            {
                List<float> candidates = slots.FindAll(time => time >= window.Start && time < window.End);
                ramps.Add(candidates[random.Next(candidates.Count)]);
            }

            float lastSheep = -10f;
            Hazard previous = Hazard.Ribbon;
            int cowRun = 0, sameSideRun = 0, sheepRun = 0;
            var choices = new List<Hazard>(3);
            foreach (float time in slots)
            {
                if (ramps.Contains(time))
                {
                    events.Add((time, Hazard.Ravine));
                    previous = Hazard.Ravine;
                    cowRun = sameSideRun = sheepRun = 0;
                    continue;
                }

                // Leave room to land and reposition around the long ravines.
                if (ramps.Exists(ramp => System.Math.Abs(time - ramp) < 1.7f))
                    continue;

                choices.Clear();
                if (cowRun < 4)
                {
                    foreach (Hazard side in new[] { Hazard.UpperCows, Hazard.LowerCows })
                    {
                        bool repeatedSide = previous == side;
                        if (!repeatedSide || sameSideRun < 2)
                            choices.Add(side);
                    }
                }
                if (sheepRun < 3 && time - lastSheep >= 1.35f)
                    choices.Add(Hazard.Sheep);

                // Wait for a safe jump or lane change when the repetition limits rule out this slot.
                if (choices.Count == 0)
                    continue;

                Hazard kind = choices[random.Next(choices.Count)];
                if (kind == Hazard.Sheep)
                {
                    lastSheep = time;
                    sheepRun++;
                    cowRun = sameSideRun = 0;
                }
                else
                {
                    cowRun++;
                    sameSideRun = previous == kind ? sameSideRun + 1 : 1;
                    sheepRun = 0;
                }
                previous = kind;
                events.Add((time, kind));
            }

            foreach (float time in Breaks)
                events.Add((time, Hazard.Ribbon));
            events.Sort((a, b) => a.Time.CompareTo(b.Time));
            return events;
        }

        private static bool NearBreak(float time)
        {
            // Let the last obstacles leave the screen before the uninterrupted final stretch.
            if (time >= 189.1f)
                return true;
            foreach (float ribbon in Breaks)
                if (time >= ribbon - 2.4f && time < ribbon + 4.5f)
                    return true;
            return false;
        }
    }
}
