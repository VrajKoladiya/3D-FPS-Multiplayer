using Fusion;
using UnityEngine;

namespace TPSBR
{
	public enum EHitAction
	{
		None,
		Damage,
		Heal,
		Shield,
	}

	public struct HitData
	{
		public EHitAction     Action;
		public float          Amount;
		public bool           IsCritical;
		public bool           IsFatal;
		public bool           IsShield;
		public bool           IsShieldBreak;
		public Vector3        Position;
		public Vector3        Normal;
		public Vector3        Direction;
		public PlayerRef      InstigatorRef;
		public byte           InstigatorBotID;
		public byte           InstigatorTeamID;
		public NetworkObject  InstigatorAgent;
		public IHitInstigator Instigator;
		public IHitTarget     Target;
		public EHitType       HitType;
	}

	public enum EHitType
	{
		None,
		Pistol,
		Rifle,
		Grenade,
		Suicide,
		Heal,
		SMG,
		Shotgun,
		Sniper,
		ShrinkingArea,
		Melee,
	}

	public interface IHitTarget
	{
		Transform HitPivot { get; }
		void ProcessHit(ref HitData hit);
	}

	public interface IHitInstigator
	{
		void HitPerformed(HitData hit);
	}

	public static class HitUtility
	{
		// PUBLIC METHODS

		public static bool ProcessHit(PlayerRef instigatorRef, Vector3 direction, LagCompensatedHit hit, float baseDamage, EHitType hitType, out HitData processedHit)
		{
			processedHit = default;

			IHitTarget target = hit.Hitbox != null ? hit.Hitbox.Root.GetComponent<IHitTarget>() : null;
			if (target == null)
				return false;

			processedHit.Action        = EHitAction.Damage;
			processedHit.Amount        = baseDamage;
			processedHit.Position      = hit.Point;
			processedHit.Normal        = hit.Normal;
			processedHit.Direction     = direction;
			processedHit.Target        = target;
			processedHit.InstigatorRef = instigatorRef;
			processedHit.HitType       = hitType;

			if (hit.Hitbox is BodyPart bodyPart)
			{
				processedHit.Amount = baseDamage * bodyPart.DamageMultiplier;
				processedHit.IsCritical = bodyPart.IsCritical;
			}

			return ProcessHit(ref processedHit);
		}

		public static bool ProcessHit(NetworkObject instigator, Vector3 direction, LagCompensatedHit hit, float baseDamage, EHitType hitType, out HitData processedHit)
		{
			processedHit = default;

			if (instigator == null)
				return false;

			IHitTarget target = hit.Hitbox != null ? hit.Hitbox.Root.GetComponent<IHitTarget>() : null;
			if (target == null)
				return false;

			if (hit.Hitbox.Root.gameObject == instigator.gameObject)
				return false;

			var instigatorAgent = instigator.GetComponent<Agent>();

			processedHit.Action           = EHitAction.Damage;
			processedHit.Amount           = baseDamage;
			processedHit.Position         = hit.Point;
			processedHit.Normal           = hit.Normal;
			processedHit.Direction        = direction;
			processedHit.Target           = target;
			processedHit.InstigatorRef    = instigator.InputAuthority;
			processedHit.InstigatorBotID  = instigatorAgent != null ? instigatorAgent.BotID : (byte)0;
			processedHit.InstigatorTeamID = instigatorAgent != null ? instigatorAgent.TeamID : (byte)0;
			processedHit.InstigatorAgent  = instigator;
			processedHit.Instigator       = instigator.GetComponent<IHitInstigator>();
			processedHit.HitType          = hitType;

			if (hit.Hitbox is BodyPart bodyPart)
			{
				processedHit.Amount = baseDamage * bodyPart.DamageMultiplier;
				processedHit.IsCritical = bodyPart.IsCritical;
			}

			return ProcessHit(ref processedHit);
		}

		public static bool ProcessHit(NetworkBehaviour instigator, Collider collider, float damage, EHitType hitType, out HitData processedHit)
		{
			processedHit = new HitData();

			var target = collider.GetComponentInParent<IHitTarget>();
			if (target == null)
				return false;

			NetworkObject ownerObj = instigator is Weapon weapon && weapon.Owner != null ? weapon.Owner : instigator.Object;
			Agent ownerAgent = ownerObj != null ? ownerObj.GetComponent<Agent>() : null;

			processedHit.Action           = EHitAction.Damage;
			processedHit.Amount           = damage;
			processedHit.InstigatorRef    = ownerObj != null ? ownerObj.InputAuthority : PlayerRef.None;
			processedHit.InstigatorBotID  = ownerAgent != null ? ownerAgent.BotID : (byte)0;
			processedHit.InstigatorTeamID = ownerAgent != null ? ownerAgent.TeamID : (byte)0;
			processedHit.InstigatorAgent  = ownerObj;
			processedHit.Instigator       = ownerObj != null ? ownerObj.GetComponent<IHitInstigator>() : instigator.GetComponent<IHitInstigator>();
			processedHit.Position         = collider.transform.position;
			processedHit.Normal           = (instigator.transform.position - collider.transform.position).normalized;
			processedHit.Direction        = -processedHit.Normal;
			processedHit.Target           = target;
			processedHit.HitType          = hitType;

			return ProcessHit(ref processedHit);
		}

		public static bool ProcessHit(ref HitData hitData)
		{
			hitData.Target.ProcessHit(ref hitData);

			// For local debug targets we show hit feedback immediately
			if (hitData.Instigator != null && hitData.Target is Health == false)
			{
				hitData.Instigator.HitPerformed(hitData);
			}

			return true;
		}
	}
}
