using UnityEngine;

namespace GameHackathon.Core
{
    public static class CircusTiming
    {
        public static float FirstPass(float phase, float zone)
        {
            int leg = Mathf.FloorToInt(phase);
            float target = leg + (leg % 2 == 0 ? zone : 1 - zone);
            if (target <= phase) { leg++; target = leg + (leg % 2 == 0 ? zone : 1 - zone); }
            return target;
        }

        public static Vector2 Next(float phase, float previous, float period, float radius, int seed)
        {
            float cursor = Mathf.PingPong(phase, 1);
            Vector2 best = Vector2.zero;
            float separation = -1;
            float low = radius + .005f, high = 1 - low;
            for (int i = 0; i < 66; i++)
            {
                float zone = i < 2 ? (i == 0 ? low : high) : Mathf.Lerp(low, high, Mathf.Repeat((seed + i) * .618034f, 1));
                float gap = Mathf.Abs(zone - previous);
                if (gap < .1f || Mathf.Abs(zone - cursor) < radius + .055f) { continue; }
                float target = FirstPass(phase, zone);
                float reaction = (target - phase - radius) * period;
                if (reaction >= .45f && gap > separation) { best = new Vector2(zone, target); separation = gap; }
                if (i > 1 && reaction >= .45f && gap >= .27f) { return new Vector2(zone, target); }
            }
            return best;
        }
    }
}
