using System;
using SnowSense.Core;
using SnowSense.Haptics;
using UnityEngine;

namespace SnowSense.Gameplay
{
    public sealed class GateRace : MonoBehaviour
    {
        [SerializeField] private int totalGates = 12;
        [SerializeField] private float missedGatePenaltySeconds = 5f;
        private int nextOrder = 1;
        private int passedCount;
        private float startedAt;
        private float stoppedElapsed;
        private float pausedAt;
        private float accumulatedPauseSeconds;
        private bool paused;
        private bool running;
        private bool practice;
        private IHapticPolicy haptics;
        public event Action<int, int> ProgressChanged;
        public event Action<SessionResult> RaceFinished;
        public int GatesPassed => passedCount;
        public int NextGateOrder => nextOrder;
        public int TotalGates => totalGates;
        public float ElapsedSeconds
        {
            get
            {
                if (!running) return stoppedElapsed;
                float end = paused ? pausedAt : Time.unscaledTime;
                return Mathf.Max(0f, end - startedAt - accumulatedPauseSeconds);
            }
        }

        public void Configure(int count, IHapticPolicy policy) { totalGates = Mathf.Max(0, count); haptics = policy; }
        public void Begin(bool isPractice) { nextOrder = 1; passedCount = 0; practice = isPractice; stoppedElapsed = 0f; accumulatedPauseSeconds = 0f; paused = false; startedAt = Time.unscaledTime; running = true; ProgressChanged?.Invoke(0, totalGates); }
        public void Cancel() { running = false; paused = false; }
        public void MarkPractice() => practice = true;
        public void Pause() { if (!running || paused) return; pausedAt = Time.unscaledTime; paused = true; }
        public void Resume() { if (!running || !paused) return; accumulatedPauseSeconds += Time.unscaledTime - pausedAt; paused = false; }
        public bool TryPassGate(int order)
        {
            if (!running || paused || order < nextOrder || order > totalGates) return false;
            passedCount++; nextOrder = order + 1; ProgressChanged?.Invoke(GatesPassed, totalGates); haptics?.Submit(HapticCue.GatePass, HapticHand.Both); return true;
        }
        public void Finish()
        {
            if (!running) return;
            stoppedElapsed = ElapsedSeconds; running = false;
            int missed = Mathf.Max(0, totalGates - GatesPassed);
            RaceFinished?.Invoke(new SessionResult { completed = true, elapsedSeconds = stoppedElapsed, penaltySeconds = missed * missedGatePenaltySeconds, gatesPassed = GatesPassed, gatesTotal = totalGates, isPractice = practice, rank = 0 });
        }
    }
}
