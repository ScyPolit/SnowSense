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
            public string headTracking,leftTracking,rightTracking;
            public bool isPreview; public SnowSense.Presentation.SettingsState settings; public Result result;
            public bool calibrationReady, directionReady, heightReady, leftPoleContact, rightPoleContact;
            public float leftPoleLength, rightPoleLength, measuredEyeHeight, bodyRoll, bodyPitch;
            public float polePower,poleBrake;
            public float poleLateral, poleLongitudinal;
            public string calibrationMessage;
        }
        [Serializable] private sealed class Result { public bool completed; public float elapsedSeconds; public float penaltySeconds; public int gatesPassed; public int gatesTotal; public bool isPractice; public int rank; public string coachSummary; }

        public static string Serialize(AppState state)
        {
            var dto = new ContractState
            {
                screen = ContractNames.Screen(state.screen), mode = ContractNames.Mode(state.mode), trackId = state.trackId,
                speedKmh = state.speedKmh, elapsedSeconds = state.elapsedSeconds, gatesPassed = state.gatesPassed, gatesTotal = state.gatesTotal, nextGateOrder = state.nextGateOrder,
                coachState = state.coachState, subtitle = state.subtitle, hint = state.hint, microphoneStatus = state.microphoneStatus, isPreview = state.isPreview,
                headTracking=state.headTracking,leftTracking=state.leftTracking,rightTracking=state.rightTracking,
                calibrationReady = state.calibrationReady, directionReady = state.directionReady, heightReady = state.heightReady,
                leftPoleLength = state.leftPoleLength, rightPoleLength = state.rightPoleLength, measuredEyeHeight = state.measuredEyeHeight,
                bodyRoll = state.bodyRoll, bodyPitch = state.bodyPitch, calibrationMessage = state.calibrationMessage,
                leftPoleContact = state.leftPoleContact, rightPoleContact = state.rightPoleContact,
                polePower=state.polePower,poleBrake=state.poleBrake,
                poleLateral=state.poleLateral,poleLongitudinal=state.poleLongitudinal,
                settings = ToViewSettings(state.settings),
                result = state.result == null ? null : new Result { completed = state.result.completed, elapsedSeconds = state.result.elapsedSeconds, penaltySeconds = state.result.penaltySeconds, gatesPassed = state.result.gatesPassed, gatesTotal = state.result.gatesTotal, isPractice = state.result.isPractice, rank = state.result.rank, coachSummary = state.result.coachSummary }
            };
            return JsonUtility.ToJson(dto);
        }
        private static SnowSense.Presentation.SettingsState ToViewSettings(AppSettings settings)
        {
            var common=JsonUtility.FromJson<SnowSense.Presentation.PreferenceValues>(JsonUtility.ToJson(settings));
            var view=new SnowSense.Presentation.SettingsState();JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(common),view);
            view.posture=settings.posture==Posture.Seated?"seated":"standing";view.bodyControl=settings.bodyControl.ToString().ToLowerInvariant();return view;
        }
    }
}
