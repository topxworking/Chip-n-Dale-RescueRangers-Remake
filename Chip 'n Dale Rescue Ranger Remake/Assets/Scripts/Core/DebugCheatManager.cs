using UnityEngine;
using System;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using RescueRangers.Player;
using RescueRangers.CameraSystem;

namespace RescueRangers.Core
{
    [Serializable]
    public class WarpPoint
    {
        public string pointName = "Point 1";
        public Transform targetTransform;
    }

    public class DebugCheatManager : MonoBehaviour
    {
        [Header("Toggle Key")]
        [SerializeField] private Key toggleMenuKey = Key.F1;
        [SerializeField] private bool startMenuOpen = false;

        [Header("Speed Cheat Settings")]
        [SerializeField] private float speedMultiplier = 2f;
        [SerializeField] private float speedStep = 0.5f;

        [Header("Scene Warp Points")]
        [SerializeField] private WarpPoint[] sceneWarpPoints;

        [Header("Warp to Other Scenes")]
        [SerializeField] private string[] targetScenes = { "MainMenu", "ZoneClear0", "Zone0", "ZoneA", "Cutscene_01", "Cutscene_02" };

        private bool _isMenuOpen;
        private bool _isGodModeOn;
        private bool _isSpeedBoostOn;

        private PlayerController _playerController;
        private PlayerHealth _playerHealth;
        private GameCameraController _cameraController;
        private Vector2 _scrollPos;

        private void Awake()
        {
            _isMenuOpen = startMenuOpen;
        }

        private void Start()
        {
            CacheReferences();
        }

        private void CacheReferences()
        {
            if (_playerController == null) _playerController = FindFirstObjectByType<PlayerController>();
            if (_playerHealth == null) _playerHealth = FindFirstObjectByType<PlayerHealth>();
            if (_cameraController == null && Camera.main != null)
                _cameraController = Camera.main.GetComponent<GameCameraController>();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current[toggleMenuKey].wasPressedThisFrame)
            {
                _isMenuOpen = !_isMenuOpen;
            }
        }

        public void ToggleGodMode()
        {
            CacheReferences();
            _isGodModeOn = !_isGodModeOn;

            if (_playerHealth != null)
                _playerHealth.IsCheatInvincible = _isGodModeOn;
        }

        public void ToggleSpeedBoost()
        {
            CacheReferences();
            _isSpeedBoostOn = !_isSpeedBoostOn;
            ApplySpeedMultiplier();
        }

        public void SetSpeedMultiplier(float newMultiplier)
        {
            speedMultiplier = Mathf.Max(0.5f, newMultiplier);
            if (_isSpeedBoostOn)
                ApplySpeedMultiplier();
        }

        private void ApplySpeedMultiplier()
        {
            CacheReferences();
            if (_playerController != null)
                _playerController.SpeedMultiplier = _isSpeedBoostOn ? speedMultiplier : 1f;
        }

        public void WarpToTransform(Transform target)
        {
            if (target == null) return;
            CacheReferences();

            if (_playerController != null)
            {
                _playerController.TeleportToPosition(target.position);
            }

            if (_cameraController != null)
            {
                _cameraController.SnapToWarpTarget();
            }

            Physics.SyncTransforms();
        }

        public void LoadTargetScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return;

            Time.timeScale = 1f;
            PlayerHealth.HasCheckpoint = false;
            SceneManager.LoadScene(sceneName);
        }

        private void OnGUI()
        {
            if (!_isMenuOpen) return;

            float scaleX = Screen.width / 1280f;
            float scaleY = Screen.height / 720f;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scaleX, scaleY, 1f));

            GUIStyle boxStyle = new GUIStyle(GUI.skin.box) { fontSize = 16, fontStyle = FontStyle.Bold };
            GUIStyle labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };
            GUIStyle buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 14 };

            GUILayout.BeginArea(new Rect(20, 20, 320, 660), $"DEBUG / CHEAT MENU ({toggleMenuKey})", boxStyle);
            GUILayout.Space(28);

            _scrollPos = GUILayout.BeginScrollView(_scrollPos);

            // 1. สูตรอมตะ (God Mode)
            GUILayout.Label("--- สถานะตัวละคร ---", labelStyle);
            GUI.backgroundColor = _isGodModeOn ? Color.green : Color.white;
            if (GUILayout.Button(_isGodModeOn ? "อมตะ (God Mode): เปิด [ON]" : "อมตะ (God Mode): ปิด [OFF]", buttonStyle, GUILayout.Height(34)))
            {
                ToggleGodMode();
            }
            GUI.backgroundColor = Color.white;

            GUILayout.Space(8);

            // 2. สูตรวิ่งเร็ว + ปรับตัวเลขได้
            GUI.backgroundColor = _isSpeedBoostOn ? Color.cyan : Color.white;
            if (GUILayout.Button(_isSpeedBoostOn ? $"วิ่งเร็ว (x{speedMultiplier:F1}): เปิด [ON]" : $"วิ่งเร็ว (x{speedMultiplier:F1}): ปิด [OFF]", buttonStyle, GUILayout.Height(34)))
            {
                ToggleSpeedBoost();
            }
            GUI.backgroundColor = Color.white;

            GUILayout.BeginHorizontal();
            if (GUILayout.Button($"- {speedStep:F1}", buttonStyle, GUILayout.Height(28)))
            {
                SetSpeedMultiplier(speedMultiplier - speedStep);
            }
            GUILayout.Label($"ความเร็ว: x{speedMultiplier:F1}", labelStyle, GUILayout.Width(110));
            if (GUILayout.Button($"+ {speedStep:F1}", buttonStyle, GUILayout.Height(28)))
            {
                SetSpeedMultiplier(speedMultiplier + speedStep);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(12);

            // 3. วาร์ปไปแต่ละจุดใน Scene
            GUILayout.Label("--- วาร์ปในด่านปัจจุบัน ---", labelStyle);
            if (sceneWarpPoints != null && sceneWarpPoints.Length > 0)
            {
                foreach (var wp in sceneWarpPoints)
                {
                    if (wp == null || wp.targetTransform == null) continue;
                    if (GUILayout.Button($"วาร์ป: {wp.pointName}", buttonStyle, GUILayout.Height(30)))
                    {
                        WarpToTransform(wp.targetTransform);
                    }
                }
            }
            else
            {
                GUILayout.Label("(ยังไม่ได้ตั้งจุดวาร์ปใน Inspector)", GUI.skin.label);
            }

            GUILayout.Space(12);

            // 4. วาร์ปไป Scene อื่น
            GUILayout.Label("--- วาร์ปข้าม Scene ---", labelStyle);
            if (targetScenes != null && targetScenes.Length > 0)
            {
                foreach (var scene in targetScenes)
                {
                    if (string.IsNullOrEmpty(scene)) continue;
                    if (GUILayout.Button($"ไปด่าน: {scene}", buttonStyle, GUILayout.Height(30)))
                    {
                        LoadTargetScene(scene);
                    }
                }
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
