using SlimeHunter.Audio;
using SlimeHunter.Core;
using UnityEngine;

namespace SlimeHunter.Player
{
    /// <summary>Sons do protagonista: saltinhos, pulos, pouso, dash, impacto, tiros, dano, absorção e vida perdida.</summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class PlayerAudio : MonoBehaviour
    {
        [SerializeField] float hopVolume = 0.35f;
        [SerializeField] float minLandSpeed = 7f;

        PlayerMotor motor;
        PlayerShooter shooter;
        PlayerSize size;
        PlayerAbsorb absorb;
        PlayerController controller;

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            shooter = GetComponent<PlayerShooter>();
            size = GetComponent<PlayerSize>();
            absorb = GetComponent<PlayerAbsorb>();
            controller = GetComponent<PlayerController>();
        }

        void OnEnable()
        {
            motor.Hopped += OnHop;
            motor.Jumped += OnJump;
            motor.Landed += OnLand;
            motor.Dashed += OnDash;
            motor.SlamImpact += OnSlam;
            if (shooter != null) shooter.Fired += OnFire;
            if (size != null) size.Damaged += OnHurt;
            if (absorb != null) { absorb.AbsorbStarted += OnAbsorbStart; absorb.Absorbed += OnAbsorbed; }
            if (controller != null) controller.LifeLost += OnLifeLost;
        }

        void OnDisable()
        {
            motor.Hopped -= OnHop;
            motor.Jumped -= OnJump;
            motor.Landed -= OnLand;
            motor.Dashed -= OnDash;
            motor.SlamImpact -= OnSlam;
            if (shooter != null) shooter.Fired -= OnFire;
            if (size != null) size.Damaged -= OnHurt;
            if (absorb != null) { absorb.AbsorbStarted -= OnAbsorbStart; absorb.Absorbed -= OnAbsorbed; }
            if (controller != null) controller.LifeLost -= OnLifeLost;
        }

        // Tom mais grave quando o slime está grande, mais agudo quando pequeno.
        float Pitch => size != null ? Mathf.Clamp(1.25f - (size.TargetScale - 1f) * 0.35f, 0.75f, 1.4f) : 1f;

        void OnHop() => SlimeAudio.Play(SlimeAudio.Sfx.Hop, null, hopVolume, Pitch);
        void OnJump(bool air) => SlimeAudio.Play(air ? SlimeAudio.Sfx.DoubleJump : SlimeAudio.Sfx.Jump, null, 0.8f, Pitch);
        void OnLand(float speed) { if (speed >= minLandSpeed && !motor.IsSlamming) SlimeAudio.Play(SlimeAudio.Sfx.Land, null, Mathf.Clamp01(speed / 18f), Pitch); }
        void OnDash() => SlimeAudio.Play(SlimeAudio.Sfx.Dash, null, 0.8f, Pitch);
        void OnSlam(Vector3 c, float dmg) => SlimeAudio.Play(SlimeAudio.Sfx.Slam, null, 1f, Pitch * 0.9f);
        void OnFire(bool charged) => SlimeAudio.Play(charged ? SlimeAudio.Sfx.ShootCharged : SlimeAudio.Sfx.Shoot, null, charged ? 1f : 0.55f, Pitch);
        void OnHurt(float bars, Vector3 dir) => SlimeAudio.Play(SlimeAudio.Sfx.Hurt, null, 0.9f, Pitch);
        void OnAbsorbStart(IAbsorbable a) => SlimeAudio.Play(SlimeAudio.Sfx.Absorb, null, 0.8f, 0.9f);
        void OnAbsorbed(AbsorbReward r, int total) => SlimeAudio.Play(SlimeAudio.Sfx.Pickup, null, 0.7f, 0.8f);
        void OnLifeLost(int lives) => SlimeAudio.Play(SlimeAudio.Sfx.LifeLost, null, 1f);
    }
}
