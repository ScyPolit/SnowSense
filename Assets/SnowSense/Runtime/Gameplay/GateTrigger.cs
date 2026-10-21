using UnityEngine;

namespace SnowSense.Gameplay
{
    [RequireComponent(typeof(Collider))]
    public sealed class GateTrigger : MonoBehaviour
    {
        [SerializeField] private int order = 1;
        private GateRace race;
        public int Order => order;
        public void Configure(int value, GateRace owner) { order = value; race = owner; }
        private void Reset() => GetComponent<Collider>().isTrigger = true;
        private void OnTriggerEnter(Collider other)
        {
            SkiMotor motor = other.GetComponentInParent<SkiMotor>();
            if (motor != null) race?.TryPassGate(order);
        }
    }
}
