using UnityEngine;

namespace RescueRangers.Environment
{
    [RequireComponent(typeof(Light))]
    public class EmergencyLightFade : MonoBehaviour
    {
        public float minIntensity = 0f;
        public float maxIntensity = 80f;
        public float speed = 2f;

        private Light targetLight;

        private void Start()
        {
            targetLight = GetComponent<Light>();
        }

        private void Update()
        {
            float t = Mathf.PingPong(Time.time / speed, 1f);

            t = Mathf.SmoothStep(0f, 1f, t);

            targetLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, t);
        }
    }
}
