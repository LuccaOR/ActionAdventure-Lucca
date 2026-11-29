using SlimeHunter.Core;
using UnityEngine;

namespace SlimeHunter.Player
{
    /// <summary>
    /// Tremidas de câmera (Cinemachine Impulse) dos eventos do próprio jogador:
    /// impacto no chão, pousos fortes, dash, dano e perda de vida.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class PlayerCameraFx : MonoBehaviour
    {
        [Header("Impacto (ground slam)")]
        [SerializeField] float slamForce = 0.4f;
        [SerializeField] float slamForcePerDamage = 0.01f;

        [Header("Pouso")]
        [Tooltip("Pousos mais lentos que isso não tremem (os saltinhos normais).")]
        [SerializeField] float minLandSpeed = 10f;
        [SerializeField] float landForcePerSpeed = 0.02f;
        [SerializeField] float maxLandForce = 0.3f;

        [Header("Dash")]
        [SerializeField] float dashForce = 0.12f;

        [Header("Dano")]
        [SerializeField] float damageForcePerBar = 0.45f;
        [SerializeField] float minDamageForce = 0.2f;
        [SerializeField] float maxDamageForce = 0.8f;
        [SerializeField] float lifeLostForce = 1f;

        PlayerMotor motor;
        PlayerSize size;
        PlayerController controller;

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            size = GetComponent<PlayerSize>();
            controller = GetComponent<PlayerController>();
        }

        void OnEnable()
        {
            motor.Landed += OnLanded;
            motor.Dashed += OnDashed;
            motor.SlamImpact += OnSlam;
            if (size != null) size.Damaged += OnDamaged;
            if (controller != null) controller.LifeLost += OnLifeLost;
        }

        void OnDisable()
        {
            motor.Landed -= OnLanded;
            motor.Dashed -= OnDashed;
            motor.SlamImpact -= OnSlam;
            if (size != null) size.Damaged -= OnDamaged;
            if (controller != null) controller.LifeLost -= OnLifeLost;
        }

        void OnLanded(float speed)
        {
            if (motor.IsSlamming || speed < minLandSpeed) return; // o slam tem tremida própria
            CameraShake.Self(Vector3.down * Mathf.Min(maxLandForce, speed * landForcePerSpeed), CameraShake.Shape.Bump);
            Fx.Play(Fx.Id.LandPuff, transform.position, Quaternion.identity, null, transform.lossyScale.y);
        }

        void OnDashed()
        {
            CameraShake.Self(-transform.forward * dashForce, CameraShake.Shape.Recoil);
            Fx.Play(Fx.Id.DashPuff, transform.position + Vector3.up * 0.3f * transform.lossyScale.y, transform.rotation, null, transform.lossyScale.y);
        }

        void OnSlam(Vector3 center, float damage)
        {
            CameraShake.Self(Vector3.down * (slamForce + damage * slamForcePerDamage), CameraShake.Shape.Explosion);
            Fx.Play(Fx.Id.SlamRing, transform.position, Quaternion.identity, null, Mathf.Max(0.6f, transform.lossyScale.y));
        }

        void OnDamaged(float bars, Vector3 dir)
        {
            float f = Mathf.Clamp(bars * damageForcePerBar, minDamageForce, maxDamageForce);
            Vector3 v = (dir.sqrMagnitude > 0.01f ? dir.normalized : -transform.forward) + Vector3.down * 0.5f;
            CameraShake.Self(v.normalized * f, CameraShake.Shape.Bump);
        }

        void OnLifeLost(int lives) => CameraShake.Self(Vector3.down * lifeLostForce, CameraShake.Shape.Rumble);
    }
}
