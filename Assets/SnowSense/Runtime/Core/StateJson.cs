using System;
using UnityEngine;

namespace SnowSense.Core
{
    internal static class StateJson
    {
        [Serializable]
        private sealed class ContractState
        {
            public string screen; public string mode; public string trackId;
            public float speedKmh; public float elapsedSeconds;
            public int gatesPassed; public int gatesTotal; public int nextGateOrder;
            public string coachState; public string subtitle; public string hint; public string microphoneStatus;
            public bool isPreview; public Settings settings; public Result result;
        }
        [Serializable] private sealed class Settings { public int comfortLevel; public float steerSensitivity; public float hapticIntensity; public float masterVolume; public bool voiceEnabled; public string posture; }
        [Serializable] private sealed class Result { public bool completed; public float elapsedSeconds; public float penaltySeconds; public int gatesPassed; public int gatesTotal; public bool isPractice; public int rank; public string coachSummary; }

        public static string Serialize(AppState state)
        {
            var dto = new ContractState
            {
                screen = ContractNames.Screen(state.screen), mode = ContractNames.Mode(state.mode), trackId = state.trackId,
                speedKmh = state.speedKmh, elapsedSeconds = state.elapsedSeconds, gatesPassed = state.gatesPassed, gatesTotal = state.gatesTotal, nextGateOrder = state.nextGateOrder,
                coachState = state.coachState, subtitle = state.subtitle, hint = state.hint, microphoneStatus = state.microphoneStatus, isPreview = state.isPreview,
                settings = new Settings { comfortLevel = state.settings.comfortLevel, steerSensitivity = state.settings.steerSensitivity, hapticIntensity = state.settings.hapticIntensity, masterVolume = state.settings.masterVolume, voiceEnabled = state.settings.voiceEnabled, posture = state.settings.posture == Posture.Seated ? "seated" : "standing" },
                result = state.result == null ? null : new Result { completed = state.result.completed, elapsedSeconds = state.result.elapsedSeconds, penaltySeconds = state.result.penaltySeconds, gatesPassed = state.result.gatesPassed, gatesTotal = state.result.gatesTotal, isPractice = state.result.isPractice, rank = state.result.rank, coachSummary = state.result.coachSummary }
            };
            return JsonUtility.ToJson(dto);
        }
    }
}
