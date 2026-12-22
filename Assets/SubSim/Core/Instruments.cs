using Unity.Mathematics;

namespace SubSim.Core
{
    public struct TargetShipReference
    {
        public float LengthMeters;
        public float MastHeightMeters;
        public float DraftMeters;
    }

    public struct TDCInputState
    {
        public float SubHeadingDeg;
        public float PeriscopeRelBearingDeg;
        public float EstimatedRangeMeters;
        public float EstimatedSpeedMps;
        public float AngleOnBowDeg;
        public bool UseLiveTracking;
    }

    public struct TdcSolution
    {
        public bool HasValidSolution;
        public float GyroAngleDeg;        // Relative to tube heading [-180..180]
        public float InterceptHeadingDeg; // Desired impact heading [0..360)
        public float LeadAngleDeg;        // Law-of-sines lead angle gamma
    }

    /// <summary>Sub-Domain 4 targeting instruments, attack disc and TDC solver (pure C#).</summary>
    public static class Instruments
    {
        public const float Deg2Rad = math.PI / 180.0f;
        public const float Rad2Deg = 180.0f / math.PI;
        public const float TurnRadiusMeters = 70.0f;
        public const float RunoutMeters = 15.0f;

        public static float Normalize360(float deg)
        {
            float d = deg % 360.0f;
            if (d < 0f) d += 360.0f;
            return d;
        }

        public static float Normalize180(float deg)
        {
            float d = Normalize360(deg);
            if (d > 180.0f) d -= 360.0f;
            return d;
        }

        // --- 3.3 Attack Disc ---
        public static float TrueBearing(float subHeadingDeg, float periscopeRelBearingDeg)
        {
            return Normalize360(subHeadingDeg + periscopeRelBearingDeg);
        }

        public static float BearingTargetToSub(float trueBearingToTargetDeg)
        {
            return Normalize360(trueBearingToTargetDeg + 180.0f);
        }

        /// <summary>AOB = Normalize180((TrueBearing + 180) - TargetCourse).</summary>
        public static float AngleOnBow(float trueBearingToTargetDeg, float targetCourseDeg)
        {
            return Normalize180(BearingTargetToSub(trueBearingToTargetDeg) - targetCourseDeg);
        }

        /// <summary>Exact inverse: TargetCourse = Normalize360((TrueBearing + 180) - AOB).</summary>
        public static float TargetCourse(float trueBearingToTargetDeg, float aobDeg)
        {
            return Normalize360(BearingTargetToSub(trueBearingToTargetDeg) - aobDeg);
        }

        // --- 3.1 Stadimeter ---
        public static float StadimeterRange(float mastHeightMeters, float verticalAngleRad)
        {
            return mastHeightMeters / math.tan(math.max(1e-4f, verticalAngleRad));
        }

        // --- 3.2 Chronometer fixed-wire speed ---
        public static float ChronometerTargetSpeed(float lengthMeters, float passTimeSec, float aobDeg, float subPerpVelocity, out bool valid)
        {
            if (passTimeSec <= 0.001f)
            {
                valid = false;
                return 0f;
            }
            float v = lengthMeters / passTimeSec;
            if (math.abs(subPerpVelocity) > 1e-4f)
            {
                float s = math.sin(aobDeg * Deg2Rad);
                if (math.abs(s) > 0.15f)
                {
                    v += subPerpVelocity / s;
                    valid = true;
                }
                else
                {
                    // Near bow/stern aspect: correction is undefined; only the wire value is valid.
                    valid = false;
                }
            }
            else
            {
                valid = true;
            }
            return v;
        }

        // --- 3.4 Optical apparent-length AOB ---
        public static float ApparentLengthAobBase(float range, float horizontalAngleRad, float lengthMeters)
        {
            float s = range * math.tan(horizontalAngleRad) / math.max(1e-3f, lengthMeters);
            return math.asin(math.clamp(s, 0f, 1f)) * Rad2Deg;
        }

        // --- 4. TDC intercept + gyro lead angle ---
        public static TdcSolution SolveTdc(float subHeadingDeg, float trueBearingDeg, float aobDeg, float targetSpeedMps, float rangeMeters,
            float torpedoSpeedMps, bool sternTube)
        {
            TdcSolution sol = default;
            if (torpedoSpeedMps <= 0.01f) return sol;
            float k = targetSpeedMps / torpedoSpeedMps * math.sin(aobDeg * Deg2Rad);
            if (math.abs(k) >= 0.999f) return sol;

            float gammaDeg = math.asin(k) * Rad2Deg;
            float interceptHeading = Normalize360(trueBearingDeg + gammaDeg);
            float tubeHeading = Normalize360(subHeadingDeg + (sternTube ? 180.0f : 0.0f));
            float phi = Normalize180(interceptHeading - tubeHeading);

            // 2-iteration curved gyro-turn parallax compensation.
            // The straight runout (15 m) plus the curved turn (R = 70 m) leave the torpedo on a track
            // parallel to, but laterally shifted from, the launch line: deltaX = runout*sin(phi) + R*(1-cos(phi))*sign(phi).
            // The gyro must be offset by atan2(deltaX, range) so the shifted track passes through the intercept point.
            for (int iter = 0; iter < 2; iter++)
            {
                float phiRad = phi * Deg2Rad;
                float deltaX = RunoutMeters * math.sin(phiRad) + TurnRadiusMeters * (1.0f - math.cos(phiRad)) * math.sign(phi);
                float corr = math.atan2(deltaX, math.max(100.0f, rangeMeters)) * Rad2Deg;
                phi = Normalize180(interceptHeading - tubeHeading + corr);
            }

            sol.HasValidSolution = true;
            sol.LeadAngleDeg = gammaDeg;
            sol.InterceptHeadingDeg = interceptHeading;
            sol.GyroAngleDeg = phi;
            return sol;
        }

        /// <summary>Salvo fan spread: gyro offset for torpedo j of N.</summary>
        public static float SalvoOffset(float gyroAngleDeg, int j, int n, float fanSpreadDeg)
        {
            return Normalize180(gyroAngleDeg + (j - (n - 1) * 0.5f) * fanSpreadDeg);
        }
    }

    /// <summary>3.5 Live mechanical TDC tracking (C/37 / S3 differential follow).</summary>
    public sealed class TdcTracker
    {
        public bool Locked;
        public float3 SubVelocity;
        public float3 RelativeTargetPosition; // target - submarine, world XZ
        public float TargetCourseDeg;
        public float TargetSpeedMps;

        public float RangeMeters => math.length(RelativeTargetPosition);
        public float TrueBearingDeg => Instruments.Normalize360(math.atan2(RelativeTargetPosition.x, RelativeTargetPosition.z) * Instruments.Rad2Deg);
        public float AngleOnBowDeg => Instruments.AngleOnBow(TrueBearingDeg, TargetCourseDeg);

        public void Lock(float3 subPos, float3 subVel, float trueBearingDeg, float rangeMeters, float targetSpeedMps, float aobDeg)
        {
            SubVelocity = subVel;
            TargetCourseDeg = Instruments.TargetCourse(trueBearingDeg, aobDeg);
            TargetSpeedMps = targetSpeedMps;
            float b = trueBearingDeg * Instruments.Deg2Rad;
            RelativeTargetPosition = new float3(math.sin(b) * rangeMeters, 0f, math.cos(b) * rangeMeters);
            Locked = true;
        }

        public void Update(float dt, float3 subPos, float3 subVel)
        {
            if (!Locked) return;
            SubVelocity = subVel;
            float c = TargetCourseDeg * Instruments.Deg2Rad;
            float3 vt = new float3(math.sin(c), 0f, math.cos(c)) * TargetSpeedMps;
            RelativeTargetPosition += (vt - subVel) * dt;
        }
    }
}
