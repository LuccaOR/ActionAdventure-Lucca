using UnityEngine;

namespace SlimeHunter.Core
{
    /// <summary>Tabela Fx.Id → prefab de partícula (Resources/FxLibrary.asset).</summary>
    [CreateAssetMenu(menuName = "Slime Hunter/Fx Library")]
    public class FxLibrary : ScriptableObject
    {
        public ParticleSystem[] prefabs = new ParticleSystem[(int)Fx.Id.Count];

        public ParticleSystem Get(Fx.Id id)
        {
            int i = (int)id;
            return prefabs != null && i < prefabs.Length ? prefabs[i] : null;
        }
    }
}
