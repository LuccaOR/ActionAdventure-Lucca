using Unity.Cinemachine;
using UnityEngine;

namespace SlimeHunter.Core
{
    /// <summary>
    /// Tremida de câmera via Cinemachine Impulse. A câmera do jogador tem um CinemachineImpulseListener
    /// (canal 1); qualquer script chama CameraShake.* sem precisar de componente na cena.
    /// </summary>
    public static class CameraShake
    {
        public enum Shape { Bump, Recoil, Explosion, Rumble }

        const int Channel = 1;

        static CinemachineImpulseDefinition Make(CinemachineImpulseDefinition.ImpulseShapes shape, float duration,
                                                 CinemachineImpulseDefinition.ImpulseTypes type)
        {
            return new CinemachineImpulseDefinition
            {
                ImpulseChannel = Channel,
                ImpulseShape = shape,
                ImpulseDuration = duration,
                ImpulseType = type,
                DissipationRate = 0.25f,
                DissipationDistance = 30f,
            };
        }

        // Uma definição por formato: o formato é lido durante toda a vida do impulso, então não pode ser trocado por chamada.
        static readonly CinemachineImpulseDefinition[] uniform =
        {
            Make(CinemachineImpulseDefinition.ImpulseShapes.Bump, 0.2f, CinemachineImpulseDefinition.ImpulseTypes.Uniform),
            Make(CinemachineImpulseDefinition.ImpulseShapes.Recoil, 0.15f, CinemachineImpulseDefinition.ImpulseTypes.Uniform),
            Make(CinemachineImpulseDefinition.ImpulseShapes.Explosion, 0.4f, CinemachineImpulseDefinition.ImpulseTypes.Uniform),
            Make(CinemachineImpulseDefinition.ImpulseShapes.Rumble, 0.9f, CinemachineImpulseDefinition.ImpulseTypes.Uniform),
        };

        static readonly CinemachineImpulseDefinition[] dissipating =
        {
            Make(CinemachineImpulseDefinition.ImpulseShapes.Bump, 0.25f, CinemachineImpulseDefinition.ImpulseTypes.Dissipating),
            Make(CinemachineImpulseDefinition.ImpulseShapes.Recoil, 0.15f, CinemachineImpulseDefinition.ImpulseTypes.Dissipating),
            Make(CinemachineImpulseDefinition.ImpulseShapes.Explosion, 0.5f, CinemachineImpulseDefinition.ImpulseTypes.Dissipating),
            Make(CinemachineImpulseDefinition.ImpulseShapes.Rumble, 1.2f, CinemachineImpulseDefinition.ImpulseTypes.Dissipating),
        };

        /// <summary>Último impulso gerado (para testes).</summary>
        public static float LastForce { get; private set; }
        public static int Count { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { LastForce = 0f; Count = 0; }

        /// <summary>Sentido igual em qualquer lugar (eventos do próprio jogador).</summary>
        /// <param name="velocity">Direção = para onde a câmera é empurrada; tamanho = força (~0.1 leve, ~1 forte).</param>
        public static void Self(Vector3 velocity, Shape shape = Shape.Bump)
        {
            if (velocity.sqrMagnitude < 1e-6f) return;
            Emit(uniform[(int)shape], Vector3.zero, velocity);
        }

        /// <summary>Tremida que nasce num ponto do mundo e enfraquece com a distância.</summary>
        /// <param name="fullRadius">Até essa distância a força é total.</param>
        /// <param name="fadeDistance">Distância extra até sumir.</param>
        public static void At(Vector3 position, float force, float fullRadius, float fadeDistance, Shape shape = Shape.Explosion)
        {
            if (force <= 0f) return;
            var def = dissipating[(int)shape];
            def.DissipationDistance = Mathf.Max(0.1f, fadeDistance);
            var e = def.CreateAndReturnEvent(position, Vector3.down * force);
            if (e != null) e.Radius = fullRadius;
            LastForce = force; Count++;
        }

        static void Emit(CinemachineImpulseDefinition def, Vector3 position, Vector3 velocity)
        {
            def.CreateEvent(position, velocity);
            LastForce = velocity.magnitude; Count++;
        }
    }
}
