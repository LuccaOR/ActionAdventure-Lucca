using SlimeHunter.Combat;
using SlimeHunter.Core;
using SlimeHunter.Player;
using UnityEngine;

namespace SlimeHunter.Enemies
{
    /// <summary>
    /// Rei Slime (chefe final), conforme o Notion (Animações):
    ///   1 Vômito: infla o corpo e vomita uma grande quantidade de projéteis (leques em ondas).
    ///   2 Explosão: infla e explode, com dano e empurrão em área (perto dele).
    ///   3 Esmagar: salta e cai em cima do jogador com o próprio corpo.
    ///   • Todo ataque deixa gosma no chão (KingGooPuddle): deixa lento e causa dano.
    ///   • Ao morrer cai e perde a forma (AbsorbableSlime) e o protagonista pode absorvê-lo.
    /// Extras de jogabilidade: fase 2 abaixo de 50% de vida (mais rápido, mais projéteis); a cada 25% de vida
    /// perdida ele solta pedaços de gosma limpa (GooOrb) para o jogador recuperar tamanho; não é atordoado por tiros.
    /// </summary>
    public class KingSlime : SlimeEnemy
    {
        public enum Attack { None, Vomit, Explode, Crush }

        [Header("Rei: escolha do ataque")]
        [SerializeField] float engageRange = 40f;
        [Tooltip("Abaixo disso ele prefere explodir.")]
        [SerializeField] float closeRange = 7f;
        [Tooltip("Acima disso ele prefere vomitar.")]
        [SerializeField] float farRange = 14f;
        [SerializeField] float chaseStopDistance = 6f;

        [Header("1 Vômito")]
        [SerializeField] SlimeProjectile projectilePrefab;
        [SerializeField] float vomitWindup = 1.1f;
        [SerializeField] int vomitWaves = 3;
        [SerializeField] int projectilesPerWave = 7;
        [SerializeField] float vomitSpread = 30f;
        [SerializeField] float waveInterval = 0.35f;
        [SerializeField] float projectileSpeed = 15f;
        [SerializeField] float projectileDamage = 10f;

        [Header("2 Explosão")]
        [SerializeField] float explodeWindup = 1.4f;
        [SerializeField] float explodeRadius = 7.5f;
        [SerializeField] float explodeDamage = 30f;
        [SerializeField] float explodeKnockback = 18f;
        [SerializeField] int explodePuddles = 6;
        [SerializeField] float explodeRecover = 1.8f;

        [Header("3 Esmagar")]
        [SerializeField] float crushWindup = 0.9f;
        [SerializeField] float crushFlightTime = 1.1f;
        [SerializeField] float crushMaxSpeed = 20f;
        [SerializeField] float crushRadius = 3.4f;
        [SerializeField] float crushDamage = 35f;
        [SerializeField] float crushKnockback = 10f;
        [SerializeField] float crushRecover = 1.3f;

        [Header("Gosma no chão")]
        [SerializeField] KingGooPuddle puddlePrefab;

        [Header("Fase 2 e recompensas")]
        [SerializeField, Range(0f, 1f)] float phase2At = 0.5f;
        [SerializeField] float phase2Speed = 0.75f;
        [Tooltip("Gosma limpa que ele solta a cada 25% de vida perdida (o jogador recupera tamanho).")]
        [SerializeField] GameObject gooOrbPrefab;
        [SerializeField] int orbsPerShed = 2;
        [SerializeField] string bossName = "Rei Slime";

        [Header("Tremida de câmera (Cinemachine Impulse)")]
        [SerializeField] float shakeVomit = 0.12f;
        [SerializeField] float shakeExplode = 0.7f;
        [SerializeField] float shakeCrush = 0.8f;

        Attack current = Attack.None, last = Attack.None;
        int wavesFired;
        float nextWave;
        Vector3 crushTarget;
        bool crushLanded;
        int shedsDone;
        bool engaged;
        bool roared;

        protected override void OnSpotted() { } // o Rei tem fala própria ao começar a luta

        public Attack CurrentAttack => current;
        public Attack LastAttack => last;
        public bool IsPhase2 => health != null && health.Normalized <= phase2At;
        public int AttacksDone { get; private set; }

        float Pace => IsPhase2 ? phase2Speed : 1f;

        protected override void Awake()
        {
            base.Awake();
            detectRange = Mathf.Max(detectRange, engageRange);
            loseRange = Mathf.Max(loseRange, engageRange + 10f);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (engaged && !health.IsDead) PlayerHUD.SetBoss(health, bossName);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            PlayerHUD.SetBoss(null, null); // morreu (AbsorbableSlime desliga este componente) ou saiu da cena
            SetPlayerCollision(true);      // se morreu no meio do salto
            if (engaged) Audio.MusicPlayer.SetOverride(Audio.MusicTrack.None); // morreu ou saiu: volta a música da área
            if (health != null && health.IsDead)
            {
                ClearGoo();
                CameraShake.At(transform.position, 0.9f, 15f, 30f, CameraShake.Shape.Rumble); // desaba
            }
        }

        /// <summary>Morreu: a gosma que ele deixou some do chão, e o vômito ainda no ar não deixa gosma nova.</summary>
        void ClearGoo()
        {
            foreach (var p in FindObjectsByType<SlimeProjectile>())
                if (p.Owner == gameObject) Destroy(p.gameObject);
            KingGooSplash.ClearAll();   // gotas ainda no ar não viram poça
            KingGooPuddle.ClearAll();
        }

        // ---------- Perseguir e escolher ----------

        protected override void TickChase()
        {
            if (!engaged)
            {
                engaged = true;
                PlayerHUD.SetBoss(health, bossName);
                Story.SpeechBubble.Say(transform, "BLOOORP!! GLUNB GLUNB GLUNB!", 2.8f, 0.6f);
                Audio.SlimeAudio.Play(Audio.SlimeAudio.Sfx.Roar, transform.position, 1f, 0.9f);
                Audio.MusicPlayer.SetOverride(Audio.MusicTrack.Boss);
            }
            if (IsPhase2 && !roared)
            {
                roared = true;
                Audio.SlimeAudio.Play(Audio.SlimeAudio.Sfx.Roar, transform.position, 1f, 0.75f);
                Story.SpeechBubble.Say(transform, "GRRRLUUUB!!!", 2.2f, 0.5f);
            }
            Vector3 to = FlatToPlayer();
            float dist = to.magnitude;
            Face(to);

            if (grounded && AttackReady && dist <= engageRange)
            {
                BeginAttack(Choose(dist));
                return;
            }
            if (dist > chaseStopDistance) TryHop(to, 1f);
        }

        Attack Choose(float dist)
        {
            Attack pick;
            if (dist < closeRange) pick = Attack.Explode;
            else if (dist > farRange) pick = Random.value < 0.7f ? Attack.Vomit : Attack.Crush;
            else pick = Random.value < 0.5f ? Attack.Crush : Attack.Vomit;
            // Nunca o mesmo ataque duas vezes seguidas: o jogador vê os três.
            if (pick == last)
                pick = dist < closeRange ? Attack.Crush : (pick == Attack.Vomit ? Attack.Crush : Attack.Vomit);
            return pick;
        }

        void BeginAttack(Attack a)
        {
            current = a;
            switch (a)
            {
                case Attack.Vomit:
                    windupTime = vomitWindup * Pace;
                    telegraphScale = new Vector3(1.25f, 1.35f, 1.25f);     // infla
                    telegraphColor = new Color(0.75f, 1f, 0.2f);
                    break;
                case Attack.Explode:
                    windupTime = explodeWindup * Pace;
                    telegraphScale = new Vector3(1.55f, 1.55f, 1.55f);     // infla muito
                    telegraphColor = new Color(1f, 0.25f, 0.1f);
                    break;
                case Attack.Crush:
                    windupTime = crushWindup * Pace;
                    telegraphScale = new Vector3(1.35f, 0.6f, 1.35f);      // agacha para saltar
                    telegraphColor = new Color(1f, 0.6f, 0.1f);
                    break;
            }
            Enter(State.Windup);
        }

        protected override void TickWindup()
        {
            StopHorizontal();
            Face(FlatToPlayer());
            if (StateTime < windupTime) return;

            lastAttackTime = Time.time;
            AttacksDone++;
            switch (current)
            {
                case Attack.Vomit: wavesFired = 0; nextWave = Time.time; break;
                case Attack.Explode: Explode(); break;
                case Attack.Crush: LaunchCrush(); break;
            }
            Enter(State.Attack);
        }

        protected override void TickAttack()
        {
            switch (current)
            {
                case Attack.Vomit:
                    if (wavesFired < vomitWaves + (IsPhase2 ? 1 : 0))
                    {
                        if (Time.time >= nextWave) { FireWave(); wavesFired++; nextWave = Time.time + waveInterval * Pace; }
                    }
                    else Finish(1f);
                    break;
                case Attack.Explode:
                    if (StateTime >= 0.25f) Finish(explodeRecover);
                    break;
                case Attack.Crush:
                    if (!crushLanded && grounded && StateTime > 0.25f) LandCrush();
                    if (crushLanded && StateTime > 0.1f) Finish(crushRecover);
                    else if (StateTime > crushFlightTime + 1.5f) { LandCrush(); Finish(crushRecover); } // segurança
                    break;
            }
        }

        void Finish(float recover)
        {
            recoverTime = recover * Pace;
            attackCooldown = (IsPhase2 ? 0.6f : 1f) * 1.2f;
            last = current;
            current = Attack.None;
            Enter(State.Recover);
        }

        // ---------- 1 Vômito ----------

        void FireWave()
        {
            if (projectilePrefab == null || player == null) return;
            Vector3 origin = Center + transform.forward * (2.4f * transform.lossyScale.x) + Vector3.up * 0.6f;
            Vector3 dir = AimDirection(origin);
            int n = projectilesPerWave + (IsPhase2 ? 2 : 0);
            // Ondas alternadas deslocam o leque meio passo: o jogador precisa se mexer, não só ficar parado no vão.
            float offset = (wavesFired % 2 == 0) ? 0f : vomitSpread / (n - 1);
            for (int i = 0; i < n; i++)
            {
                float yaw = Mathf.Lerp(-vomitSpread, vomitSpread, i / (n - 1f)) + offset;
                Vector3 d = Quaternion.AngleAxis(yaw, Vector3.up) * dir;
                var p = Instantiate(projectilePrefab, origin, Quaternion.LookRotation(d));
                p.Launch(d * projectileSpeed, projectileDamage, gameObject);
            }
            rb.AddForce(-transform.forward * 1.5f, ForceMode.VelocityChange); // golfada
            CameraShake.At(origin, shakeVomit, 6f, 25f, CameraShake.Shape.Recoil);
            Audio.SlimeAudio.Play(Audio.SlimeAudio.Sfx.Spit, origin, 1f, 0.6f);
            Fx.Play(Fx.Id.GooSplash, origin, Quaternion.LookRotation(dir), new Color(0.55f, 1f, 0.25f), 2f);
        }

        Vector3 AimDirection(Vector3 origin)
        {
            Vector3 target = PlayerAimPoint;
            float t = Vector3.Distance(origin, target) / projectileSpeed;
            target.y += 0.5f * projectilePrefab.Gravity * t * t;
            return (target - origin).normalized;
        }

        // ---------- 2 Explosão ----------

        void Explode()
        {
            if (player != null && playerSize != null)
            {
                Vector3 away = player.position - transform.position;
                float dist = away.magnitude;
                if (dist <= explodeRadius)
                {
                    away.y = 0f;
                    Vector3 dir = away.sqrMagnitude > 0.01f ? away.normalized : -transform.forward;
                    float before = playerSize.Current;
                    playerSize.TakeDamage(explodeDamage, player.position, dir);
                    if (playerSize.Current < before && playerMotor != null)
                        playerMotor.AddImpulse(dir * explodeKnockback + Vector3.up * 6f);
                }
            }
            // Respingo verde: onda no chão + gotas que voam e viram o anel de gosma em volta dele.
            Vector3 ground = transform.position + Vector3.down * 2.4f;
            if (Physics.Raycast(transform.position, Vector3.down, out RaycastHit hit, 6f, ~LayerMask.GetMask("Enemy", "Player"), QueryTriggerInteraction.Ignore))
                ground = hit.point;
            int n = explodePuddles + (IsPhase2 ? 2 : 0);
            var spots = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = (i * 360f / n + Random.Range(-12f, 12f)) * Mathf.Deg2Rad;
                spots[i] = ground + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(4f, explodeRadius - 0.5f);
            }
            KingGooSplash.Burst(ground, explodeRadius, spots, puddlePrefab, 12);
            CameraShake.At(transform.position, shakeExplode, explodeRadius, 30f, CameraShake.Shape.Explosion);
            Audio.SlimeAudio.Play(Audio.SlimeAudio.Sfx.Explosion, transform.position, 1f, 0.8f);
            Fx.Play(Fx.Id.KingExplosion, ground, Quaternion.identity, new Color(0.55f, 1f, 0.25f), explodeRadius / 5f);
            rb.AddForce(Vector3.up * 4f, ForceMode.VelocityChange);
        }

        // ---------- 3 Esmagar ----------

        void LaunchCrush()
        {
            crushLanded = false;
            crushTarget = player != null ? player.position : transform.position + transform.forward * 5f;
            Vector3 to = crushTarget - transform.position; to.y = 0f;
            float g = Mathf.Abs(Physics.gravity.y) * (1f + extraGravity);
            float t = crushFlightTime;
            float speed = Mathf.Min(to.magnitude / t, crushMaxSpeed);
            rb.linearVelocity = (to.sqrMagnitude > 0.01f ? to.normalized : transform.forward) * speed + Vector3.up * (g * t * 0.5f);
            // No ar o corpo atravessa o jogador (senão bate nele e cai antes do alvo); o dano é decidido no pouso.
            SetPlayerCollision(false);
        }

        Collider playerCollider;

        void SetPlayerCollision(bool on)
        {
            if (player == null || ownCollider == null) return;
            if (playerCollider == null) playerCollider = player.GetComponent<Collider>();
            if (playerCollider != null) Physics.IgnoreCollision(ownCollider, playerCollider, !on);
        }

        void LandCrush()
        {
            if (crushLanded) return;
            crushLanded = true;
            StopHorizontal();
            if (player != null && playerSize != null)
            {
                Vector3 to = player.position - transform.position;
                float h = to.y; to.y = 0f;
                if (to.magnitude <= crushRadius * transform.lossyScale.x && h < 3.5f)
                {
                    Vector3 dir = to.sqrMagnitude > 0.01f ? to.normalized : transform.forward;
                    float before = playerSize.Current;
                    playerSize.TakeDamage(crushDamage, player.position, dir);
                    if (playerSize.Current < before && playerMotor != null)
                        playerMotor.AddImpulse(dir * crushKnockback + Vector3.up * 5f);
                }
            }
            KingGooPuddle.SpawnAt(puddlePrefab, transform.position + Vector3.up, 1.8f);
            CameraShake.At(transform.position, shakeCrush, crushRadius * transform.lossyScale.x + 3f, 30f, CameraShake.Shape.Bump);
            Audio.SlimeAudio.Play(Audio.SlimeAudio.Sfx.Slam, transform.position, 1f, 0.6f);
            Fx.Play(Fx.Id.SlamRing, transform.position + Vector3.down * 2.2f, Quaternion.identity, new Color(0.55f, 1f, 0.25f), 3f);
            SetPlayerCollision(true); // de volta ao normal: a física desencosta os dois se ele caiu em cima
            LastCrushLanding = transform.position;
        }

        /// <summary>Onde o último "esmagar" pousou (para testes e efeitos).</summary>
        public Vector3 LastCrushLanding { get; private set; }

        // ---------- Reações ----------

        protected override void OnDamaged(float amount, Vector3 dir)
        {
            if (health.IsDead) return;
            if (state == State.Idle) Enter(State.Chase); // chefe não é atordoado por tiros
            ShedOrbs();
        }

        /// <summary>Empurrões (Impacto do jogador) quase não o movem e não interrompem o ataque.</summary>
        public override void ApplyKnockback(Vector3 velocityChange)
        {
            if (health.IsDead) return;
            rb.AddForce(velocityChange * 0.15f, ForceMode.VelocityChange);
        }

        void ShedOrbs()
        {
            if (gooOrbPrefab == null) return;
            int due = Mathf.FloorToInt((1f - health.Normalized) / 0.25f); // 25% → 1, 50% → 2, 75% → 3
            while (shedsDone < Mathf.Min(due, 3))
            {
                shedsDone++;
                for (int i = 0; i < orbsPerShed; i++)
                {
                    float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                    Vector3 pos = transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(5f, 8f);
                    pos.y = transform.position.y - 1.6f; // perto do chão (pivô no centro do corpo)
                    Instantiate(gooOrbPrefab, pos, Quaternion.identity);
                }
                if (shedsDone == 2) PlayerHUD.ShowHint("O Rei Slime está furioso! Ele ficou mais rápido.", 2.5f);
            }
        }

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();
            Gizmos.color = new Color(1f, 0.3f, 0.1f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, explodeRadius);
        }
    }
}
