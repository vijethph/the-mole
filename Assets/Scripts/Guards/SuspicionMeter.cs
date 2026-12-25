using UnityEngine;

namespace TheMole.Guards
{
    /// <summary>
    /// Fill/decay suspicion accumulator (D2 detection model).
    /// Value 0..1: fills while the thief is visible, decays when not.
    /// Pure logic — no MonoBehaviour — so it is unit-testable in EditMode.
    /// </summary>
    public class SuspicionMeter
    {
        /// <summary>Fill level at which the guard investigates the last-known position.</summary>
        public const float InvestigateThreshold = 0.5f;

        private readonly float _fillRate;   // fill per second while visible
        private readonly float _decayRate;  // decay per second while hidden
        private bool _wasAboveThreshold;

        public float Value { get; private set; }
        public bool IsFull => Value >= 0.999f; // epsilon guards float accumulation

        /// <summary>Edge-triggered: true exactly once per crossing of <see cref="InvestigateThreshold"/> while filling.</summary>
        public bool CrossedInvestigateThreshold { get; private set; }

        public SuspicionMeter(float fillTimeSeconds, float decayRate)
        {
            _fillRate = fillTimeSeconds > 0f ? 1f / fillTimeSeconds : 1f;
            _decayRate = decayRate;
        }

        public void Tick(float deltaTime, bool thiefVisible)
        {
            CrossedInvestigateThreshold = false;
            Value = thiefVisible
                ? Mathf.Min(1f, Value + _fillRate * deltaTime)
                : Mathf.Max(0f, Value - _decayRate * deltaTime);

            if (Value >= InvestigateThreshold && !_wasAboveThreshold)
            {
                CrossedInvestigateThreshold = true;
                _wasAboveThreshold = true;
            }
            else if (Value < InvestigateThreshold)
            {
                _wasAboveThreshold = false;
            }
        }

        public void Reset()
        {
            Value = 0f;
            _wasAboveThreshold = false;
            CrossedInvestigateThreshold = false;
        }
    }
}
