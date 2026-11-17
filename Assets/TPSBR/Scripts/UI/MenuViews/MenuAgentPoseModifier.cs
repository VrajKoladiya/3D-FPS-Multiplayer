namespace TPSBR
{
    using UnityEngine;
    using System.Collections.Generic;

    /// <summary>
    /// Perfectly matches Heretic's menu idle pose to Marine's natural standing posture.
    /// Eliminates unnatural starfish hands, straightens/aligns arms alongside the body,
    /// clears hip holster pouch, and applies relaxed progressive finger curls to both hands.
    /// </summary>
    [ExecuteAlways]
    public class MenuAgentPoseModifier : MonoBehaviour
    {
        [Header("Right Arm Alignment")]
        [Tooltip("Right arm outward spread (degrees) to clear hip pouch")]
        [SerializeField] private float _rightSpread = 4.8f;
        [Tooltip("Right arm backward tilt (degrees)")]
        [SerializeField] private float _rightBack = 4.0f;
        [Tooltip("Right elbow flexion bend")]
        [SerializeField] private float _rightElbow = 6.0f;
        [Tooltip("Right wrist turn inward")]
        [SerializeField] private float _rightWristUp = -14.0f;
        [Tooltip("Right wrist forward tilt")]
        [SerializeField] private float _rightWristForward = 8.0f;

        [Header("Left Arm Alignment (Gauntlet)")]
        [Tooltip("Left arm outward spread (degrees)")]
        [SerializeField] private float _leftSpread = -2.8f;
        [Tooltip("Left arm backward tilt (degrees)")]
        [SerializeField] private float _leftBack = 2.5f;
        [Tooltip("Left elbow flexion bend")]
        [SerializeField] private float _leftElbow = -4.0f;
        [Tooltip("Left wrist turn inward")]
        [SerializeField] private float _leftWristUp = 12.0f;
        [Tooltip("Left wrist forward tilt")]
        [SerializeField] private float _leftWristForward = -6.0f;

        [Header("Finger Curls (Natural Relaxed Posture)")]
        [Tooltip("Curl strength multiplier for right hand")]
        [SerializeField] private float _rightCurlMultiplier = 1.0f;
        [Tooltip("Curl strength multiplier for left cyber gauntlet")]
        [SerializeField] private float _leftCurlMultiplier = 1.0f;

        private Transform _upperarmR;
        private Transform _upperarmL;
        private Transform _lowerarmR;
        private Transform _lowerarmL;
        private Transform _handR;
        private Transform _handL;

        private readonly List<FingerJointConfig> _rightJoints = new List<FingerJointConfig>();
        private readonly List<FingerJointConfig> _leftJoints = new List<FingerJointConfig>();

        private struct FingerJointConfig
        {
            public Transform Transform;
            public float CurlAngle;
        }

        private void Awake()
        {
            InitializeBones();
        }

        private void OnEnable()
        {
            InitializeBones();
        }

        public void InitializeBones()
        {
            _rightJoints.Clear();
            _leftJoints.Clear();

            var allChildren = GetComponentsInChildren<Transform>(true);
            var boneMap = new Dictionary<string, Transform>(System.StringComparer.OrdinalIgnoreCase);
            foreach (var t in allChildren)
            {
                boneMap[t.name] = t;
            }

            boneMap.TryGetValue("upperarm_r", out _upperarmR);
            boneMap.TryGetValue("upperarm_l", out _upperarmL);
            boneMap.TryGetValue("lowerarm_r", out _lowerarmR);
            boneMap.TryGetValue("lowerarm_l", out _lowerarmL);
            boneMap.TryGetValue("hand_r", out _handR);
            boneMap.TryGetValue("hand_l", out _handL);

            // Register right hand fingers
            RegisterFinger(boneMap, "index", "_r", 15f, 18f, 12f, _rightJoints);
            RegisterFinger(boneMap, "middle", "_r", 16f, 20f, 14f, _rightJoints);
            RegisterFinger(boneMap, "ring", "_r", 17f, 22f, 15f, _rightJoints);
            RegisterFinger(boneMap, "pinky", "_r", 19f, 24f, 16f, _rightJoints);
            RegisterFinger(boneMap, "thumb", "_r", 10f, 14f, 10f, _rightJoints);

            // Register left hand cyber gauntlet fingers
            RegisterFinger(boneMap, "index", "_l", -14f, -18f, -12f, _leftJoints);
            RegisterFinger(boneMap, "middle", "_l", -15f, -20f, -14f, _leftJoints);
            RegisterFinger(boneMap, "ring", "_l", -16f, -22f, -15f, _leftJoints);
            RegisterFinger(boneMap, "pinky", "_l", -18f, -24f, -16f, _leftJoints);
            RegisterFinger(boneMap, "thumb", "_l", -10f, -14f, -10f, _leftJoints);
        }

        private void RegisterFinger(Dictionary<string, Transform> map, string finger, string side, float c1, float c2, float c3, List<FingerJointConfig> list)
        {
            if (map.TryGetValue($"{finger}_01{side}", out var j1) && j1 != null)
                list.Add(new FingerJointConfig { Transform = j1, CurlAngle = c1 });

            if (map.TryGetValue($"{finger}_02{side}", out var j2) && j2 != null)
                list.Add(new FingerJointConfig { Transform = j2, CurlAngle = c2 });

            if (map.TryGetValue($"{finger}_03{side}", out var j3) && j3 != null)
                list.Add(new FingerJointConfig { Transform = j3, CurlAngle = c3 });
        }

        private void LateUpdate()
        {
            ApplyPose();
        }

        public void ApplyPose()
        {
            // Right arm alignment & holster pouch clearance
            if (_upperarmR != null)
            {
                _upperarmR.Rotate(transform.forward, _rightSpread, Space.World);
                _upperarmR.Rotate(transform.right, _rightBack, Space.World);
            }

            if (_lowerarmR != null)
            {
                _lowerarmR.Rotate(Vector3.forward, _rightElbow, Space.Self);
            }

            if (_handR != null)
            {
                _handR.Rotate(Vector3.up, _rightWristUp, Space.Self);
                _handR.Rotate(Vector3.forward, _rightWristForward, Space.Self);
            }

            // Left arm alignment (cyber gauntlet symmetry)
            if (_upperarmL != null)
            {
                _upperarmL.Rotate(transform.forward, _leftSpread, Space.World);
                _upperarmL.Rotate(transform.right, _leftBack, Space.World);
            }

            if (_lowerarmL != null)
            {
                _lowerarmL.Rotate(Vector3.forward, _leftElbow, Space.Self);
            }

            if (_handL != null)
            {
                _handL.Rotate(Vector3.up, _leftWristUp, Space.Self);
                _handL.Rotate(Vector3.forward, _leftWristForward, Space.Self);
            }

            // Right finger curls
            if (_rightCurlMultiplier > 0.001f)
            {
                for (int i = 0; i < _rightJoints.Count; i++)
                {
                    if (_rightJoints[i].Transform != null)
                    {
                        _rightJoints[i].Transform.Rotate(Vector3.forward, _rightJoints[i].CurlAngle * _rightCurlMultiplier, Space.Self);
                    }
                }
            }

            // Left finger curls (Gauntlet)
            if (_leftCurlMultiplier > 0.001f)
            {
                for (int i = 0; i < _leftJoints.Count; i++)
                {
                    if (_leftJoints[i].Transform != null)
                    {
                        _leftJoints[i].Transform.Rotate(Vector3.forward, _leftJoints[i].CurlAngle * _leftCurlMultiplier, Space.Self);
                    }
                }
            }
        }
    }
}
