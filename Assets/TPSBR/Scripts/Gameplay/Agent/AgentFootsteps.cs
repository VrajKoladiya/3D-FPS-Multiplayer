using UnityEngine;

namespace TPSBR
{
	[DefaultExecutionOrder(10000)]
	public sealed class AgentFootsteps : MonoBehaviour
	{
		// PRIVATE MEMBERS

		[SerializeField]
		private AudioEffect _leftFootEffect;
		[SerializeField]
		private AudioEffect _rightFootEffect;
		[SerializeField]
		private FootstepSetup _footstepSetup;
		[SerializeField]
		private float _defaultDelay = 0.03f;
		[SerializeField]
		private float _minFootstepTime = 0.2f;
		[SerializeField]
		private float _checkDistanceUp = 0.1f;
		[SerializeField]
		private float _checkDistanceDown = 0.05f;
		[SerializeField]
		private float _maxStepCorrectionTime = 0.7f;
		[SerializeField]
		private float _minSpeed = 0.1f;
		[SerializeField]
		private float _runSpeedTreshold = 2f;
		[SerializeField]
		private LayerMask _hitMask;

		private FootData _leftFootData = new FootData();
		private FootData _rightFootData = new FootData();

		private float _lastStepTime;

		private Agent     _agent;
		private Character _character;

		// PUBLIC METHODS

		public void OnAgentRender()
		{
			PlayFootsteps();
		}

		// MonoBehaviour INTERFACE

		private void Awake()
		{
			_agent     = GetComponent<Agent>();
			_character = GetComponent<Character>();

			_leftFootData.Transform = _character.ThirdPersonView.LeftFoot;
			_rightFootData.Transform = _character.ThirdPersonView.RightFoot;

			_leftFootData.Effect = _leftFootEffect;
			_rightFootData.Effect = _rightFootEffect;
		}

		// PRIVATE METHODS

		private void PlayFootsteps()
		{
			_leftFootData.Cooldown -= Time.deltaTime;
			_rightFootData.Cooldown -= Time.deltaTime;

			if (_character.CharacterController.FixedData.IsGrounded == false)
			{
				_leftFootData.IsUp = true;
				_rightFootData.IsUp = true;
				return;
			}

			if (_character.CharacterController.FixedData.RealSpeed < _minSpeed)
				return;

			float timeFromLastStep = Time.time - _lastStepTime;

			CheckFoot(_leftFootData, timeFromLastStep);
			CheckFoot(_rightFootData, timeFromLastStep);
		}

		private void CheckFoot(FootData foot, float timeFromAnyLastStep)
		{
			if (foot.IsUp == true && foot.Cooldown > 0f)
				return;

			float distanceFromBottom = (foot.Transform.position - transform.position).y;

			if (foot.IsUp == false && distanceFromBottom > _checkDistanceUp)
			{
				foot.IsUp = true;
			}
			else if (foot.IsUp == true && distanceFromBottom < _checkDistanceDown)
			{
				var newSetupSource = _footstepSetup.GetSound(GetSurfaceTagHash(foot.Transform), _character.CharacterController.FixedData.RealSpeed > _runSpeedTreshold);

				if (foot.SetupSource != newSetupSource)
				{
					foot.Setup.CopyFrom(newSetupSource);
					foot.SetupSource = newSetupSource;
				}

				float timeFromThisLastStep = -foot.Cooldown + _minFootstepTime;

				if (timeFromAnyLastStep < _maxStepCorrectionTime && timeFromThisLastStep * 0.5f < _maxStepCorrectionTime)
				{
					// Pace correction
					foot.Setup.Delay = (timeFromThisLastStep * 0.5f - timeFromAnyLastStep) * 0.75f;
				}
				else
				{
					foot.Setup.Delay = _defaultDelay;
				}

				foot.Effect.Play(foot.Setup, EForceBehaviour.ForceAny);

				// Make sure same sound is not played twice in a row
				_leftFootData.Effect.LastPlayedClipIndex = foot.Effect.LastPlayedClipIndex;
				_rightFootData.Effect.LastPlayedClipIndex = foot.Effect.LastPlayedClipIndex;

				_lastStepTime = Time.time + foot.Setup.Delay;

				foot.IsUp = false;
				foot.Cooldown = _minFootstepTime;
			}
		}

		private static readonly int _tagWoodHash     = "Wood".GetHashCode();
		private static readonly int _tagMetalHash    = "Metal".GetHashCode();
		private static readonly int _tagDirtHash     = "Dirt".GetHashCode();
		private static readonly int _tagConcreteHash = "Concrete".GetHashCode();
		private static readonly int _tagWaterHash    = "Water".GetHashCode();
		private static readonly int _tagUntaggedHash = "Untagged".GetHashCode();

		private int GetSurfaceTagHash(Transform foot)
		{
			var physicsScene = _agent.Runner.SimulationUnityScene.GetPhysicsScene();
			if (physicsScene.Raycast(foot.position + Vector3.up, Vector3.down, out RaycastHit hit, 1.5f, _hitMask, QueryTriggerInteraction.Collide) == true)
			{
				var collider = hit.collider;
				if (collider != null)
				{
					string tag = collider.tag;
					if (string.IsNullOrEmpty(tag) == false && tag != "Untagged")
					{
						return tag.GetHashCode();
					}

					return DetectSurfaceFromCollider(hit, collider);
				}
			}

			return 0;
		}

		private int DetectSurfaceFromCollider(RaycastHit hit, Collider collider)
		{
			// 1. Check PhysicMaterial
			if (collider.sharedMaterial != null)
			{
				string pmatName = collider.sharedMaterial.name.ToLowerInvariant();
				if (pmatName.Contains("wood")) return _tagWoodHash;
				if (pmatName.Contains("metal") || pmatName.Contains("steel") || pmatName.Contains("iron")) return _tagMetalHash;
				if (pmatName.Contains("dirt") || pmatName.Contains("grass") || pmatName.Contains("mud") || pmatName.Contains("sand") || pmatName.Contains("gravel")) return _tagDirtHash;
				if (pmatName.Contains("water")) return _tagWaterHash;
				if (pmatName.Contains("concrete") || pmatName.Contains("stone") || pmatName.Contains("rock")) return _tagConcreteHash;
			}

			// 2. Check Terrain
			if (collider is TerrainCollider)
			{
				return _tagDirtHash;
			}

			// 3. Check GameObject & Parent Names (covers Viking Village and Factory un-tagged structures)
			string goName = collider.gameObject.name.ToLowerInvariant();
			if (collider.transform.parent != null)
			{
				goName += " " + collider.transform.parent.name.ToLowerInvariant();
			}

			if (goName.Contains("wood") || goName.Contains("plank") || goName.Contains("timber") || goName.Contains("pier") || goName.Contains("dock") || goName.Contains("bridge") || goName.Contains("board") || goName.Contains("barrel_wood") || goName.Contains("crate_wood"))
				return _tagWoodHash;
			if (goName.Contains("metal") || goName.Contains("steel") || goName.Contains("iron") || goName.Contains("grate") || goName.Contains("catwalk") || goName.Contains("beam") || goName.Contains("pipe") || goName.Contains("container") || goName.Contains("ladder") || goName.Contains("roof_metal") || goName.Contains("corrugated"))
				return _tagMetalHash;
			if (goName.Contains("dirt") || goName.Contains("grass") || goName.Contains("mud") || goName.Contains("sand") || goName.Contains("gravel") || goName.Contains("terrain") || goName.Contains("ground") || goName.Contains("soil") || goName.Contains("earth"))
				return _tagDirtHash;
			if (goName.Contains("water") || goName.Contains("river") || goName.Contains("sea") || goName.Contains("lake") || goName.Contains("puddle") || goName.Contains("pond"))
				return _tagWaterHash;
			if (goName.Contains("stone") || goName.Contains("concrete") || goName.Contains("rock") || goName.Contains("road") || goName.Contains("pavement") || goName.Contains("brick") || goName.Contains("tile") || goName.Contains("asphalt") || goName.Contains("wall_stone"))
				return _tagConcreteHash;

			// 4. Check Renderer Shared Material
			var rend = collider.GetComponent<Renderer>();
			if (rend != null && rend.sharedMaterial != null)
			{
				string rmatName = rend.sharedMaterial.name.ToLowerInvariant();
				if (rmatName.Contains("wood") || rmatName.Contains("plank")) return _tagWoodHash;
				if (rmatName.Contains("metal") || rmatName.Contains("steel") || rmatName.Contains("iron")) return _tagMetalHash;
				if (rmatName.Contains("dirt") || rmatName.Contains("grass") || rmatName.Contains("mud") || rmatName.Contains("sand") || rmatName.Contains("terrain")) return _tagDirtHash;
				if (rmatName.Contains("stone") || rmatName.Contains("concrete") || rmatName.Contains("rock")) return _tagConcreteHash;
			}

			return 0; // Falls back to default fallback walk/run sound
		}

		// HELPERS

		private class FootData
		{
			public bool        IsUp;
			public float       Cooldown;
			public Transform   Transform;
			public AudioEffect Effect;
			public AudioSetup  Setup = new AudioSetup();
			public AudioSetup  SetupSource;
		}
	}
}
