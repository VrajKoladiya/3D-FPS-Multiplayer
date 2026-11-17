namespace TPSBR
{
    using UnityEngine;
    using System.Collections.Generic;

    /// <summary>
    /// Perfectly matches Heretic's menu idle pose to Marine's natural standing posture.
    /// Keeps arms hanging straight down alongside the body and applies a subtle relaxed finger curl.
    /// </summary>
    public class MenuAgentPoseModifier : MonoBehaviour
    {
        [Header("Arm Alignment (Subtle)")]
        [Tooltip("Right arm outward spread (degrees)")]
        [SerializeField] private float _rightSpread = 3.5f;
        [Tooltip("Right arm backward tilt (degrees)")]
        [SerializeField] private float _rightBack = 3.0f;

        [Tooltip("Left arm outward spread (degrees)")]
        [SerializeField] private float _leftSpread = 2.5f;
        [Tooltip("Left arm backward tilt (degrees)")]
        [SerializeField] private float _leftBack = 2.0f;

        [Header("Fingers")]
        [Tooltip("Subtle curl on right fingers to match natural relaxed hand")]
        [SerializeField] private float _fingerCurl = 15.0f;

        private Transform _upperarmR;
        private Transform _upperarmL;
        private readonly List<Transform> _rightFingers = new List<Transform>();

        private void Awake()
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "upperarm_r")
                {
                    _upperarmR = t;
                }
                else if (t.name == "upperarm_l")
                {
                    _upperarmL = t;
                }
                else if (t.name.EndsWith("_r") && (t.name.Contains("index") || t.name.Contains("middle") || t.name.Contains("ring") || t.name.Contains("pinky")))
                {
                    _rightFingers.Add(t);
                }
            }
        }

        private void LateUpdate()
        {
            // Right arm: hangs naturally down, clearing hip bag smoothly
            if (_upperarmR != null)
            {
                _upperarmR.Rotate(transform.forward, _rightSpread, Space.World);
                _upperarmR.Rotate(transform.right, _rightBack, Space.World);
            }

            // Left arm: hangs naturally down, matching Marine's symmetry
            if (_upperarmL != null)
            {
                _upperarmL.Rotate(transform.forward, -_leftSpread, Space.World);
                _upperarmL.Rotate(transform.right, _leftBack, Space.World);
            }

            // Gentle natural finger curl (eliminates stiff flat starfish hand)
            if (_fingerCurl > 0.1f)
            {
                for (int i = 0; i < _rightFingers.Count; i++)
                {
                    if (_rightFingers[i] != null)
                    {
                        _rightFingers[i].Rotate(Vector3.forward, _fingerCurl, Space.Self);
                    }
                }
            }
        }
    }
}
