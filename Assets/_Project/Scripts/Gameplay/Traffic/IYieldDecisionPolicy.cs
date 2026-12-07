using System;
using UnityEngine;

namespace HillDrive.Gameplay.Traffic
{
    public enum YieldDecision
    {
        ThisVehicleYields,    // The evaluating AI vehicle backs up / tucks into a bay
        OtherVehicleYields,   // The other vehicle (or player) must back up
        Undecided             // Evaluating or standoff
    }

    public enum YieldRuleType
    {
        AiAlwaysYields = 0,         // Phase 5 default: AI always reverses to let player pass
        DownhillYieldsToUphill = 1, // Traditional mountain code: vehicle descending downhill reverses
        UphillYieldsToDownhill = 2, // Heavy descending vehicle right of way
        SmallerYieldsToLarger = 3,  // Cars/Jeeps yield to Trucks/Buses
        CloserToBayYields = 4       // Whichever vehicle is closer to a bay behind them reverses
    }

    /// <summary>
    /// Pluggable policy interface deciding who yields when two vehicles meet head-on
    /// on a single-lane mountain road.
    /// </summary>
    public interface IYieldDecisionPolicy
    {
        YieldDecision DecideYield(
            SingleLaneTrafficCar thisCar,
            GameObject oncomingObstacle,
            float splineGrade,
            float distToRearBayThis,
            float distToRearBayOther);
    }

    /// <summary>
    /// Default Phase 5 policy: AI always yields, reverses to the nearest passing bay,
    /// and lets the player pass safely.
    /// </summary>
    public class AiAlwaysYieldsPolicy : IYieldDecisionPolicy
    {
        public YieldDecision DecideYield(
            SingleLaneTrafficCar thisCar,
            GameObject oncomingObstacle,
            float splineGrade,
            float distToRearBayThis,
            float distToRearBayOther)
        {
            return YieldDecision.ThisVehicleYields;
        }
    }

    /// <summary>
    /// Himalayan traffic code policy:
    /// Vehicles traveling downhill (negative grade) must yield to vehicles climbing uphill.
    /// If slopes are flat, the vehicle closest to a rear bay yields.
    /// </summary>
    public class MountainRightOfWayPolicy : IYieldDecisionPolicy
    {
        public YieldDecision DecideYield(
            SingleLaneTrafficCar thisCar,
            GameObject oncomingObstacle,
            float splineGrade,
            float distToRearBayThis,
            float distToRearBayOther)
        {
            // If this vehicle is heading downhill (splineGrade < -2.0% in travel direction)
            // it must yield to the climbing vehicle
            float signedSlopeInTravelDir = splineGrade * thisCar.TravelDirection;
            if (signedSlopeInTravelDir < -2.0f)
            {
                return YieldDecision.ThisVehicleYields;
            }
            if (signedSlopeInTravelDir > 2.0f)
            {
                // Climbing vehicle has right of way; other vehicle must yield
                // (Unless other vehicle is the player and player yielding is disabled)
                return YieldDecision.OtherVehicleYields;
            }

            // Standoff on level road: vehicle closer to their rear bay yields
            return (distToRearBayThis <= distToRearBayOther)
                ? YieldDecision.ThisVehicleYields
                : YieldDecision.OtherVehicleYields;
        }
    }

    /// <summary>
    /// Inverted mountain policy: heavy/fast descending vehicles keep right-of-way; climbing vehicle yields.
    /// </summary>
    public class UphillYieldsToDownhillPolicy : IYieldDecisionPolicy
    {
        public YieldDecision DecideYield(
            SingleLaneTrafficCar thisCar,
            GameObject oncomingObstacle,
            float splineGrade,
            float distToRearBayThis,
            float distToRearBayOther)
        {
            float signedSlopeInTravelDir = splineGrade * thisCar.TravelDirection;
            if (signedSlopeInTravelDir > 2.0f) return YieldDecision.ThisVehicleYields;
            if (signedSlopeInTravelDir < -2.0f) return YieldDecision.OtherVehicleYields;
            return (distToRearBayThis <= distToRearBayOther)
                ? YieldDecision.ThisVehicleYields
                : YieldDecision.OtherVehicleYields;
        }
    }

    /// <summary>
    /// Smaller vehicles (cars/jeeps) yield to heavy trucks/buses; equal class falls back to rear-bay distance.
    /// </summary>
    public class SmallerYieldsToLargerPolicy : IYieldDecisionPolicy
    {
        public YieldDecision DecideYield(
            SingleLaneTrafficCar thisCar,
            GameObject oncomingObstacle,
            float splineGrade,
            float distToRearBayThis,
            float distToRearBayOther)
        {
            bool thisHeavy = IsHeavyName(thisCar != null ? thisCar.name : "");
            bool otherHeavy = IsHeavyName(oncomingObstacle != null ? oncomingObstacle.name : "");
            if (!thisHeavy && otherHeavy) return YieldDecision.ThisVehicleYields;
            if (thisHeavy && !otherHeavy) return YieldDecision.OtherVehicleYields;
            return (distToRearBayThis <= distToRearBayOther)
                ? YieldDecision.ThisVehicleYields
                : YieldDecision.OtherVehicleYields;
        }

        private static bool IsHeavyName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string n = name.ToLowerInvariant();
            return n.Contains("truck") || n.Contains("bus") || n.Contains("ashok");
        }
    }

    public static class YieldPolicyFactory
    {
        public static IYieldDecisionPolicy CreatePolicy(YieldRuleType ruleType)
        {
            switch (ruleType)
            {
                case YieldRuleType.DownhillYieldsToUphill:
                case YieldRuleType.CloserToBayYields:
                    return new MountainRightOfWayPolicy();
                case YieldRuleType.UphillYieldsToDownhill:
                    return new UphillYieldsToDownhillPolicy();
                case YieldRuleType.SmallerYieldsToLarger:
                    return new SmallerYieldsToLargerPolicy();
                case YieldRuleType.AiAlwaysYields:
                default:
                    return new AiAlwaysYieldsPolicy();
            }
        }
    }
}
