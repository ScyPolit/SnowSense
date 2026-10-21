using UnityEngine;
namespace SnowSense.Gameplay
{
    [RequireComponent(typeof(Collider))]
    public sealed class FinishTrigger : MonoBehaviour
    {
        private GateRace race;
        public void Configure(GateRace owner) => race = owner;
        private void Reset() => GetComponent<Collider>().isTrigger = true;
        private void OnTriggerEnter(Collider other) { if (other.GetComponentInParent<SkiMotor>() != null) race?.Finish(); }
    }
}
