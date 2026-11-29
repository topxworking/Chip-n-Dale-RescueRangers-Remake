using UnityEngine;
using System.Collections;

namespace RescueRangers.Core
{
    public class GameFeelManager : MonoBehaviour
    {
        public static GameFeelManager Instance { get; private set; }

        private bool _isHitStopping = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void HitStop(float duration = 0.05f)
        {
            if (_isHitStopping) return;
            StartCoroutine(HitStopRoutine(duration));
        }

        private IEnumerator HitStopRoutine(float duration)
        {
            _isHitStopping = true;

            Time.timeScale = 0f;

            yield return new WaitForSecondsRealtime(duration);

            Time.timeScale = 1f;
            _isHitStopping = false;
        }
    }
}
