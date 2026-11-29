using SlimeHunter.Combat;
using SlimeHunter.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SlimeHunter.Story
{
    /// <summary>
    /// Ações da história chamadas pelos sinais/eventos das cutscenes:
    /// o Blorp cuspindo no protagonista (abertura) e a volta para a Clareira do Título depois dos créditos.
    /// </summary>
    public class StoryActions : MonoBehaviour
    {
        [Header("Abertura: o Blorp cospe")]
        [SerializeField] SlimeProjectile projectilePrefab;
        [SerializeField] Transform spitFrom;
        [SerializeField] float spitSpeed = 9f;
        [SerializeField] float spitDamage = 10f;

        /// <summary>Quantas vezes o cuspe da abertura saiu (testes).</summary>
        public int Spits { get; private set; }

        public void SpitAtPlayer()
        {
            var player = FindAnyObjectByType<PlayerController>();
            if (player == null || projectilePrefab == null || spitFrom == null) return;
            Vector3 target = player.transform.position + Vector3.up * 0.4f * player.transform.lossyScale.y;
            Vector3 from = spitFrom.position;
            float t = Vector3.Distance(from, target) / spitSpeed;
            target.y += 0.5f * projectilePrefab.Gravity * t * t; // compensa a queda
            Vector3 dir = (target - from).normalized;
            var p = Instantiate(projectilePrefab, from, Quaternion.LookRotation(dir));
            p.Launch(dir * spitSpeed, spitDamage, gameObject);
            Spits++;
        }

        /// <summary>Depois dos créditos: recarrega a cena (volta à Clareira do Título).</summary>
        public void ReturnToTitle()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else SceneManager.LoadScene(scene.name);
        }
    }
}
