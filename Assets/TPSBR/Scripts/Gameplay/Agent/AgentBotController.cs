using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Fusion;
using Fusion.Addons.KCC;

namespace TPSBR
{
	/// <summary>
	/// Server-side AI controller that drives a Bot Agent using the exact same GameplayInput pipeline as human players.
	/// Supports NavMesh pathfinding with automatic SpawnPoint-graph and whisker obstacle-avoidance fallback.
	/// </summary>
	public sealed class AgentBotController : MonoBehaviour
	{
		// PRIVATE CONSTANTS

		private const float SCAN_INTERVAL        = 0.25f;
		private const float STUCK_CHECK_INTERVAL = 0.8f;
		private const float STUCK_MIN_DISTANCE   = 0.55f;
		private const float ENGAGE_MAX_RANGE     = 42f;
		private const float IDEAL_COMBAT_DIST    = 16f;
		private const float TOO_CLOSE_DIST       = 7.0f;
		private const float MAX_TURN_SPEED_FIGHT = 140f;
		private const float MAX_TURN_SPEED_ROAM  = 100f;

		// PRIVATE MEMBERS

		private Agent _agent;
		private Player _targetEnemy;
		private Vector3 _lastKnownEnemyPos;
		private float _lastKnownEnemyTime;
		private Vector3 _patrolPoint;
		private bool _hasPatrolPoint;

		private float _scanTimer;
		private float _stuckTimer;
		private float _strafeTimer;
		private float _strafeSign = 1f;
		private float _burstTimer;
		private float _burstPauseDuration;
		private float _reactionTimer;
		private float _attackPulseTimer;
		private bool _attackToggle;
		private float _jumpCooldown;
		private float _aimJitterTimer;
		private Vector2 _aimJitterOffset;

		private Vector3 _lastStuckCheckPos;
		private float _stuckBackstepTimer;
		private float _stuckSteerSign = 1f;

		private NavMeshPath _navPath;
		private int _navCornerIndex;
		private float _navRecalcTimer;

		// PUBLIC METHODS

		public void Initialize(Agent agent)
		{
			_agent = agent;
			_navPath = new NavMeshPath();

			_strafeSign = UnityEngine.Random.value > 0.5f ? 1f : -1f;
			_stuckSteerSign = UnityEngine.Random.value > 0.5f ? 1f : -1f;
			_lastStuckCheckPos = transform.position;
			_scanTimer = UnityEngine.Random.Range(0.05f, SCAN_INTERVAL);
			_burstTimer = UnityEngine.Random.Range(0.2f, 0.5f);
			_burstPauseDuration = UnityEngine.Random.Range(0.7f, 1.1f);
			_reactionTimer = 0.6f;
			_hasPatrolPoint = false;
			_targetEnemy = null;
		}

		public GameplayInput ComputeInput()
		{
			GameplayInput input = default;
			input.LocalAlpha = 1.0f;

			if (_agent == null || _agent.Health == null || _agent.Health.IsAlive == false)
				return input;

			if (_agent.Context == null || _agent.Context.Runner == null || _agent.Context.GameplayMode == null)
				return input;

			if (_agent.Context.GameplayMode.State != GameplayMode.EState.Active)
				return input;

			float dt = _agent.Context.Runner.DeltaTime;
			TickTimers(dt);

			// 1. Handle Airborne / Jetpack Descent (especially in Battle Royale drop)
			if (HandleAirborneJetpack(ref input) == true)
			{
				UpdateAirborneSteering(ref input, dt);
				return input;
			}

			// 2. Acquire Closest / Visible Enemy
			bool hasVisibleEnemy = UpdateTargetAcquisition(out Vector3 aimWorldPoint, out float enemyDistance);

			// 3. Weapon Reload / Ammo Switching
			HandleWeaponState(ref input);

			// 4. Determine Movement Target & Steering Direction
			Vector3 desiredMoveWorld = ComputeDesiredMovement(hasVisibleEnemy, enemyDistance, ref input, dt);

			// 5. Look / Aim & Firing
			UpdateLookAndCombat(hasVisibleEnemy, aimWorldPoint, enemyDistance, desiredMoveWorld, ref input, dt);

			// 6. Convert World Desired Movement into Local Input Relative to Agent Yaw
			UpdateMoveDirectionInput(desiredMoveWorld, ref input);

			return input;
		}

		// PRIVATE METHODS

		private void TickTimers(float dt)
		{
			_reactionTimer -= dt;
			_scanTimer -= dt;
			_stuckTimer -= dt;
			_strafeTimer -= dt;
			_burstTimer -= dt;
			_attackPulseTimer -= dt;
			_jumpCooldown -= dt;
			_aimJitterTimer -= dt;
			_stuckBackstepTimer -= dt;
			_navRecalcTimer -= dt;

			if (_strafeTimer <= 0f)
			{
				_strafeTimer = UnityEngine.Random.Range(1.5f, 2.8f);
				_strafeSign = -_strafeSign;
			}

			if (_aimJitterTimer <= 0f)
			{
				_aimJitterTimer = UnityEngine.Random.Range(0.20f, 0.45f);
				_aimJitterOffset = new Vector2(UnityEngine.Random.Range(-0.65f, 0.65f), UnityEngine.Random.Range(-0.45f, 0.45f));
			}
		}

		private bool HandleAirborneJetpack(ref GameplayInput input)
		{
			KCCData kccData = _agent.Character.CharacterController.FixedData;
			if (kccData.IsGrounded == true)
			{
				if (_agent.Jetpack != null && _agent.Jetpack.IsActive == true)
				{
					input.ToggleJetpack = true;
				}

				return false;
			}

			Vector3 pos = transform.position;
			bool highAboveGround = Physics.Raycast(pos + Vector3.up * 0.5f, Vector3.down, 12f, ObjectLayerMask.Default, QueryTriggerInteraction.Ignore) == false;

			if (highAboveGround == true)
			{
				if (_agent.Jetpack != null && _agent.Jetpack.IsActive == false)
				{
					input.ToggleJetpack = true;
				}
				else if (kccData.RealVelocity.y < -5.5f)
				{
					input.Thrust = true;
				}

				return true;
			}

			// Close to ground while descending quickly: pulse thrust briefly to avoid fall damage
			if (kccData.RealVelocity.y < -14f && _agent.Jetpack != null && _agent.Jetpack.IsActive == true)
			{
				input.Thrust = true;
				return true;
			}

			return false;
		}

		private void UpdateAirborneSteering(ref GameplayInput input, float dt)
		{
			Vector3 targetCenter = Vector3.zero;
			var mode = _agent.Context.GameplayMode;
			if (mode.ShrinkingArea != null)
			{
				targetCenter = mode.ShrinkingArea.Center;
			}
			else if (mode.SpawnPoints != null && mode.SpawnPoints.Count > 0)
			{
				targetCenter = mode.SpawnPoints[0].transform.position;
			}

			Vector3 toZone = (targetCenter - transform.position).OnlyXZ();
			if (toZone.sqrMagnitude > 1f)
			{
				SteerLookToward(targetCenter, MAX_TURN_SPEED_ROAM, dt, ref input);
				input.MoveDirection = new Vector2(0f, 1f);
			}
		}

		private bool UpdateTargetAcquisition(out Vector3 aimPoint, out float enemyDistance)
		{
			aimPoint = Vector3.zero;
			enemyDistance = float.MaxValue;

			Vector3 eyePos = transform.position + Vector3.up * 1.55f;

			if (_scanTimer <= 0f)
			{
				_scanTimer = SCAN_INTERVAL;
				ScanForBestEnemy(eyePos);
			}

			if (_targetEnemy == null || _targetEnemy.ActiveAgent == null || _targetEnemy.ActiveAgent.Health == null || _targetEnemy.ActiveAgent.Health.IsAlive == false)
			{
				_targetEnemy = null;
				return false;
			}

			Vector3 enemyPos = _targetEnemy.ActiveAgent.transform.position;
			float distFactor = Mathf.Clamp(enemyDistance / 20f, 0.7f, 1.6f);
			Vector3 enemyChest = enemyPos + Vector3.up * (1.20f + _aimJitterOffset.y * distFactor) + _targetEnemy.ActiveAgent.transform.right * (_aimJitterOffset.x * distFactor);

			Vector3 delta = enemyChest - eyePos;
			enemyDistance = delta.magnitude;

			if (enemyDistance > ENGAGE_MAX_RANGE)
				return false;

			bool los = HasLineOfSight(eyePos, enemyChest);
			if (los == true)
			{
				_lastKnownEnemyPos = enemyPos;
				_lastKnownEnemyTime = UnityEngine.Time.time;
				aimPoint = enemyChest;
				return true;
			}

			return false;
		}

		private void ScanForBestEnemy(Vector3 eyePos)
		{
			var activePlayers = _agent.Context.NetworkGame.ActivePlayers;
			byte myTeam = _agent.TeamID;

			Player bestVisible = null;
			float bestVisibleDistSqr = float.MaxValue;

			Player bestHidden = null;
			float bestHiddenDistSqr = float.MaxValue;

			for (int i = 0; i < activePlayers.Count; i++)
			{
				var candidate = activePlayers[i];
				if (candidate == null || candidate.ActiveAgent == null)
					continue;

				if (myTeam != GameplayMode.TEAM_NONE && candidate.TeamID == myTeam)
					continue;

				if (candidate.ActiveAgent == _agent || candidate.ActiveAgent.Health == null || candidate.ActiveAgent.Health.IsAlive == false)
					continue;

				Vector3 enemyPos = candidate.ActiveAgent.transform.position;
				Vector3 enemyChest = enemyPos + Vector3.up * 1.3f;
				Vector3 toEnemy = (enemyPos - transform.position).OnlyXZ();
				float distSqr = toEnemy.sqrMagnitude;

				if (distSqr > ENGAGE_MAX_RANGE * ENGAGE_MAX_RANGE)
					continue;

				// Forward vision cone: beyond close range (7m), bot only spots enemies in front (~140 deg cone)
				if (distSqr > 49f)
				{
					Vector3 forwardXZ = transform.forward.OnlyXZ().normalized;
					if (Vector3.Dot(forwardXZ, toEnemy.normalized) < -0.15f)
					{
						// Behind the bot! Player is flanking or sneaking up
						continue;
					}
				}

				if (HasLineOfSight(eyePos, enemyChest) == true)
				{
					if (distSqr < bestVisibleDistSqr)
					{
						bestVisibleDistSqr = distSqr;
						bestVisible = candidate;
					}
				}
				else if (distSqr < bestHiddenDistSqr)
				{
					bestHiddenDistSqr = distSqr;
					bestHidden = candidate;
				}
			}

			Player prevEnemy = _targetEnemy;
			_targetEnemy = bestVisible != null ? bestVisible : bestHidden;
			if (_targetEnemy != null && _targetEnemy.ActiveAgent != null)
			{
				if (_targetEnemy != prevEnemy)
				{
					// Human-like reaction delay before bot pulls trigger on a new target
					_reactionTimer = UnityEngine.Random.Range(0.45f, 0.75f);
				}
				_lastKnownEnemyPos = _targetEnemy.ActiveAgent.transform.position;
				_lastKnownEnemyTime = UnityEngine.Time.time;
			}
		}

		private bool HasLineOfSight(Vector3 from, Vector3 to)
		{
			Vector3 dir = to - from;
			float dist = dir.magnitude;
			if (dist <= 0.1f)
				return true;

			return Physics.Raycast(from, dir / dist, dist, ObjectLayerMask.Default, QueryTriggerInteraction.Ignore) == false;
		}

		private void HandleWeaponState(ref GameplayInput input)
		{
			Weapons weapons = _agent.Weapons;
			if (weapons == null)
				return;

			Weapon current = weapons.CurrentWeapon;
			if (current == null || (current.ValidOnlyWithAmmo == true && current.HasAmmo() == false))
			{
				int nextSlot = weapons.GetNextWeaponSlot(weapons.CurrentWeaponSlot, 1, true);
				if (nextSlot > 0 && nextSlot != weapons.CurrentWeaponSlot)
				{
					input.Weapon = (byte)(nextSlot + 1);
				}
				return;
			}

			if (current is FirearmWeapon firearm)
			{
				if (firearm.MagazineAmmo <= 0 && firearm.WeaponAmmo > 0 && firearm.IsReloading == false)
				{
					input.Reload = true;
				}
			}
		}

		private Vector3 ComputeDesiredMovement(bool hasVisibleEnemy, float enemyDistance, ref GameplayInput input, float dt)
		{
			Vector3 pos = transform.position;
			var mode = _agent.Context.GameplayMode;

			// Stuck detection
			if (_stuckTimer <= 0f)
			{
				_stuckTimer = STUCK_CHECK_INTERVAL;
				float movedDist = (pos - _lastStuckCheckPos).OnlyXZ().magnitude;
				if (movedDist < STUCK_MIN_DISTANCE)
				{
					_stuckBackstepTimer = 0.45f;
					_stuckSteerSign = -_stuckSteerSign;
					_hasPatrolPoint = false;
					if (_jumpCooldown <= 0f)
					{
						input.Jump = true;
						_jumpCooldown = 1.0f;
					}
				}
				_lastStuckCheckPos = pos;
			}

			// Shrinking zone priority in Battle Royale
			if (mode.ShrinkingArea != null && mode.ShrinkingArea.IsActive == true && mode.ShrinkingArea.IsPaused == false)
			{
				float distFromCenter = (pos - mode.ShrinkingArea.Center).OnlyXZ().magnitude;
				if (distFromCenter > mode.ShrinkingArea.Radius * 0.85f)
				{
					Vector3 safeMove = ComputePathSteeredDirection(pos, mode.ShrinkingArea.Center, ref input);
					input.Sprint = true;
					return safeMove;
				}
			}

			// Close-quarters melee or visible gunfight strafing
			if (hasVisibleEnemy == true)
			{
				Vector3 toEnemy = (_lastKnownEnemyPos - pos).OnlyXZ();
				Vector3 forward = toEnemy.sqrMagnitude > 0.01f ? toEnemy.normalized : transform.forward.OnlyXZ().normalized;
				Vector3 right = Vector3.Cross(Vector3.up, forward);

				bool isMelee = _agent.Weapons.CurrentWeapon is MeleeWeapon;
				if (isMelee == true)
				{
					input.Sprint = enemyDistance > 4f;
					return ApplyObstacleAvoidance(pos, forward, ref input);
				}

				Vector3 combatMove = right * (_strafeSign * 0.85f);
				if (enemyDistance > IDEAL_COMBAT_DIST)
				{
					combatMove += forward * 0.7f;
				}
				else if (enemyDistance < TOO_CLOSE_DIST)
				{
					combatMove -= forward * 0.7f;
				}

				return ApplyObstacleAvoidance(pos, combatMove.normalized, ref input);
			}

			// Hunting known enemy or patrolling spawn points
			Vector3 targetPoint;
			if (_targetEnemy != null && _targetEnemy.ActiveAgent != null)
			{
				targetPoint = _targetEnemy.ActiveAgent.transform.position;
				input.Sprint = true;
			}
			else if (UnityEngine.Time.time - _lastKnownEnemyTime < 5f && _lastKnownEnemyPos != Vector3.zero)
			{
				targetPoint = _lastKnownEnemyPos;
				input.Sprint = true;
			}
			else
			{
				if (_hasPatrolPoint == false || (pos - _patrolPoint).OnlyXZ().sqrMagnitude < 16f)
				{
					_patrolPoint = PickNextPatrolPoint(pos);
					_hasPatrolPoint = true;
				}
				targetPoint = _patrolPoint;
				input.Sprint = true;
			}

			return ComputePathSteeredDirection(pos, targetPoint, ref input);
		}

		private Vector3 ComputePathSteeredDirection(Vector3 from, Vector3 destination, ref GameplayInput input)
		{
			Vector3 directTarget = destination;

			if (_navRecalcTimer <= 0f)
			{
				_navRecalcTimer = 0.6f;
				if (NavMesh.SamplePosition(from, out NavMeshHit hitStart, 3.0f, NavMesh.AllAreas) == true &&
					NavMesh.SamplePosition(destination, out NavMeshHit hitEnd, 4.0f, NavMesh.AllAreas) == true)
				{
					if (NavMesh.CalculatePath(hitStart.position, hitEnd.position, NavMesh.AllAreas, _navPath) == true && _navPath.corners.Length > 1)
					{
						_navCornerIndex = 1;
					}
					else
					{
						_navPath.ClearCorners();
					}
				}
				else
				{
					_navPath.ClearCorners();
				}
			}

			if (_navPath != null && _navPath.corners != null && _navCornerIndex < _navPath.corners.Length)
			{
				Vector3 corner = _navPath.corners[_navCornerIndex];
				if ((corner - from).OnlyXZ().sqrMagnitude < 2.25f && _navCornerIndex + 1 < _navPath.corners.Length)
				{
					_navCornerIndex++;
					corner = _navPath.corners[_navCornerIndex];
				}
				directTarget = corner;
			}

			Vector3 dir = (directTarget - from).OnlyXZ();
			if (dir.sqrMagnitude < 0.01f)
				return Vector3.zero;

			return ApplyObstacleAvoidance(from, dir.normalized, ref input);
		}

		private Vector3 ApplyObstacleAvoidance(Vector3 pos, Vector3 desiredDir, ref GameplayInput input)
		{
			if (desiredDir.sqrMagnitude < 0.001f)
				return Vector3.zero;

			if (_stuckBackstepTimer > 0f)
			{
				Vector3 side = Vector3.Cross(Vector3.up, desiredDir) * _stuckSteerSign;
				return (side * 0.8f - desiredDir * 0.4f).normalized;
			}

			Vector3 waist = pos + Vector3.up * 0.9f;
			Vector3 knee  = pos + Vector3.up * 0.45f;
			Vector3 head  = pos + Vector3.up * 1.65f;

			const float checkDist = 2.4f;
			bool centerBlocked = Physics.Raycast(waist, desiredDir, out RaycastHit hitCenter, checkDist, ObjectLayerMask.Default, QueryTriggerInteraction.Ignore);

			if (centerBlocked == false)
				return desiredDir;

			// Low curb/crate check: jump cleanly over obstacle if upper space is open
			bool kneeBlocked = Physics.Raycast(knee, desiredDir, 1.6f, ObjectLayerMask.Default, QueryTriggerInteraction.Ignore);
			bool headClear   = Physics.Raycast(head, desiredDir, 2.2f, ObjectLayerMask.Default, QueryTriggerInteraction.Ignore) == false;

			if (kneeBlocked == true && headClear == true && _jumpCooldown <= 0f)
			{
				input.Jump = true;
				_jumpCooldown = 1.1f;
				return desiredDir;
			}

			// Steer around obstacle using angled whiskers
			float[] angles = new float[] { 40f * _stuckSteerSign, -40f * _stuckSteerSign, 75f * _stuckSteerSign, -75f * _stuckSteerSign };
			for (int i = 0; i < angles.Length; i++)
			{
				Vector3 candidate = Quaternion.Euler(0f, angles[i], 0f) * desiredDir;
				if (Physics.Raycast(waist, candidate, checkDist, ObjectLayerMask.Default, QueryTriggerInteraction.Ignore) == false)
				{
					return candidate;
				}
			}

			return Vector3.Cross(Vector3.up, desiredDir) * _stuckSteerSign;
		}

		private Vector3 PickNextPatrolPoint(Vector3 pos)
		{
			var spawnPoints = _agent.Context.GameplayMode.SpawnPoints;
			if (spawnPoints != null && spawnPoints.Count > 0)
			{
				Vector3 eye = pos + Vector3.up * 1.5f;
				for (int attempt = 0; attempt < 6; attempt++)
				{
					var sp = spawnPoints[UnityEngine.Random.Range(0, spawnPoints.Count)];
					if (sp == null || sp.SpawnEnabled == false)
						continue;

					Vector3 spPos = sp.transform.position;
					if ((spPos - pos).OnlyXZ().sqrMagnitude < 25f)
						continue;

					if (HasLineOfSight(eye, spPos + Vector3.up * 1.2f) == true || attempt >= 4)
						return spPos;
				}

				return spawnPoints[UnityEngine.Random.Range(0, spawnPoints.Count)].transform.position;
			}

			Vector2 offset = UnityEngine.Random.insideUnitCircle.normalized * 18f;
			return pos + new Vector3(offset.x, 0f, offset.y);
		}

		private void UpdateLookAndCombat(bool hasVisibleEnemy, Vector3 aimPoint, float enemyDistance, Vector3 desiredMoveDir, ref GameplayInput input, float dt)
		{
			if (hasVisibleEnemy == true)
			{
				float angularError = SteerLookToward(aimPoint, MAX_TURN_SPEED_FIGHT, dt, ref input);

				var currentWeapon = _agent.Weapons.CurrentWeapon;
				bool isMelee = currentWeapon is MeleeWeapon;

				if (isMelee == true)
				{
					if (enemyDistance <= 3.0f && angularError < 35f && _reactionTimer <= 0f && _attackPulseTimer <= 0f)
					{
						_attackToggle = !_attackToggle;
						_attackPulseTimer = 0.35f;
					}
					input.Attack = enemyDistance <= 3.0f && _reactionTimer <= 0f && _attackToggle;
					return;
				}

				// Only shoot if roughly aimed and human-like reaction delay has passed
				if (angularError < 16f && _reactionTimer <= 0f)
				{
					// If previous burst and pause have finished, start a new burst with generous pause
					if (_burstTimer <= -_burstPauseDuration)
					{
						_burstTimer = UnityEngine.Random.Range(0.30f, 0.50f); // Short burst
						_burstPauseDuration = UnityEngine.Random.Range(0.70f, 1.20f); // Breathing room pause for player
					}

					if (_burstTimer > 0f)
					{
						// Fire pulse with slight cadence
						if (_attackPulseTimer <= 0f)
						{
							_attackToggle = !_attackToggle;
							_attackPulseTimer = 0.16f;
						}

						input.Attack = _attackToggle;
					}
				}
			}
			else if (desiredMoveDir.sqrMagnitude > 0.01f)
			{
				Vector3 lookAhead = transform.position + Vector3.up * 1.45f + desiredMoveDir * 10f;
				SteerLookToward(lookAhead, MAX_TURN_SPEED_ROAM, dt, ref input);
			}
		}

		private float SteerLookToward(Vector3 worldTarget, float maxTurnDegPerSec, float dt, ref GameplayInput input)
		{
			Vector3 eyePos = transform.position + Vector3.up * 1.55f;
			Vector3 toTarget = worldTarget - eyePos;
			if (toTarget.sqrMagnitude < 0.001f)
				return 0f;

			Quaternion targetRot = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
			Vector3 targetEuler = targetRot.eulerAngles;
			float targetPitch = targetEuler.x > 180f ? targetEuler.x - 360f : targetEuler.x;
			float targetYaw   = targetEuler.y;

			Vector2 currentLook = _agent.Character.CharacterController.FixedData.GetLookRotation(true, true);
			float deltaPitch = Mathf.DeltaAngle(currentLook.x, targetPitch);
			float deltaYaw   = Mathf.DeltaAngle(currentLook.y, targetYaw);

			float maxStep = maxTurnDegPerSec * dt;
			float stepPitch = Mathf.Clamp(deltaPitch, -maxStep, maxStep);
			float stepYaw   = Mathf.Clamp(deltaYaw, -maxStep, maxStep);

			input.LookRotationDelta = new Vector2(stepPitch, stepYaw);

			return Mathf.Abs(deltaYaw) + Mathf.Abs(deltaPitch);
		}

		private void UpdateMoveDirectionInput(Vector3 worldMoveDir, ref GameplayInput input)
		{
			if (worldMoveDir.sqrMagnitude < 0.001f)
			{
				input.MoveDirection = Vector2.zero;
				return;
			}

			Quaternion yawOnly = Quaternion.Euler(0f, _agent.Character.CharacterController.FixedData.TransformRotation.eulerAngles.y, 0f);
			Vector3 localDir = Quaternion.Inverse(yawOnly) * worldMoveDir.normalized;
			Vector2 move2D = new Vector2(localDir.x, localDir.z);
			if (move2D.sqrMagnitude > 1f)
			{
				move2D.Normalize();
			}

			input.MoveDirection = move2D;
		}
	}
}
