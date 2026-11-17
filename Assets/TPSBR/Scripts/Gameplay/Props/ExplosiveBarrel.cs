using Fusion;
using UnityEngine;

namespace TPSBR
{
	public class ExplosiveBarrel : NetworkBehaviour, IHitTarget
	{
		// PRIVATE MEMBERS

		[Header("Barrel Settings")]
		[SerializeField]
		private float         _maxHealth = 45f;
		[SerializeField]
		private NetworkObject _explosionPrefab;
		[SerializeField]
		private GameObject    _localExplosionEffect;
		[SerializeField]
		private Transform     _hitPivot;

		[Header("Visual References")]
		[SerializeField]
		private Renderer      _renderer;
		[SerializeField]
		private Collider      _collider;
		[SerializeField]
		private GameObject    _fireWarningEffect;

		[Networked]
		public float       Health { get; set; }
		[Networked]
		public NetworkBool IsExploded { get; set; }

		private MaterialPropertyBlock _propBlock;

		// NetworkBehaviour INTERFACE

		public override void Spawned()
		{
			base.Spawned();

			Health = _maxHealth;
			IsExploded = false;
			_propBlock = new MaterialPropertyBlock();

			if (_renderer != null)
			{
				_renderer.enabled = true;
			}
			if (_collider != null)
			{
				_collider.enabled = true;
			}
			if (_fireWarningEffect != null)
			{
				_fireWarningEffect.SetActive(false);
			}
		}

		public override void Render()
		{
			base.Render();

			if (IsExploded == true)
			{
				if (_renderer != null && _renderer.enabled == true)
				{
					_renderer.enabled = false;
				}
				if (_collider != null && _collider.enabled == true)
				{
					_collider.enabled = false;
				}
				if (_fireWarningEffect != null && _fireWarningEffect.activeSelf == true)
				{
					_fireWarningEffect.SetActive(false);
				}
			}
		}

		// IHitTarget INTERFACE

		Transform IHitTarget.HitPivot => _hitPivot != null ? _hitPivot : transform;

		void IHitTarget.ProcessHit(ref HitData hitData)
		{
			if (IsExploded == true)
			{
				hitData.Amount = 0;
				return;
			}

			float damage = Mathf.Min(hitData.Amount, Health);
			Health -= damage;
			hitData.Amount = damage;

			// Fire warning when barrel is critical (< 50% health)
			if (Health < _maxHealth * 0.5f && _fireWarningEffect != null && _fireWarningEffect.activeSelf == false)
			{
				_fireWarningEffect.SetActive(true);
			}

			if (Health <= 0)
			{
				Health = 0;
				IsExploded = true;
				hitData.IsFatal = true;
				Explode(hitData.InstigatorRef);
			}
		}

		// PRIVATE METHODS

		private void Explode(PlayerRef instigator)
		{
			if (Runner != null && Runner.IsRunning == true)
			{
				if (HasStateAuthority == true && _explosionPrefab != null)
				{
					Runner.Spawn(_explosionPrefab, transform.position + Vector3.up * 0.6f, Quaternion.identity, instigator);
				}
			}
			else
			{
				// Local fallback / Editor preview
				if (_localExplosionEffect != null)
				{
					Instantiate(_localExplosionEffect, transform.position + Vector3.up * 0.6f, Quaternion.identity);
				}
			}

			if (_renderer != null)
			{
				_renderer.enabled = false;
			}
			if (_collider != null)
			{
				_collider.enabled = false;
			}
			if (_fireWarningEffect != null)
			{
				_fireWarningEffect.SetActive(false);
			}
		}
	}
}
