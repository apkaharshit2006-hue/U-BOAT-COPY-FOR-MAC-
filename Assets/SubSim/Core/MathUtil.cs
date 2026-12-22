using Unity.Mathematics;

namespace SubSim.Core
{
    public static class MathUtil
    {
        public static float MoveTowards(float current, float target, float maxDelta)
        {
            if (math.abs(target - current) <= maxDelta) return target;
            return current + math.sign(target - current) * maxDelta;
        }
    }
}
