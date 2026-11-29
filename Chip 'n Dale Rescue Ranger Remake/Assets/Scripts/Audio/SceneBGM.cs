using UnityEngine;

namespace RescueRangers.Audio
{
    public class SceneBGM : MonoBehaviour
    {
        [Header("Scene Music Settings")]
        [Tooltip("ลากไฟล์เพลง BGM ของฉากนี้มาใส่")]
        [SerializeField] private AudioClip bgmClip;

        [Range(0f, 1f)]
        [SerializeField] private float volume = 0.5f;

        [Tooltip("ติ๊กถูก = เล่นวนซ้ำ (Loop) | เอาติ๊กถูกออก = เล่นรอบเดียวจบ")]
        [SerializeField] private bool loop = true;

        private void Start()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetSceneBGM(bgmClip, volume, loop);
            }
        }
    }
}
