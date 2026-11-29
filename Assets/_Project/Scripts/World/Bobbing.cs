using UnityEngine;

namespace SlimeHunter.World
{
    /// <summary>Flutua e balança devagar (letreiros e enfeites do mundo, ex.: o título "Slime Slime Hunter").</summary>
    public class Bobbing : MonoBehaviour
    {
        [SerializeField] float height = 0.25f;
        [SerializeField] float speed = 1.2f;
        [SerializeField] float swayDegrees = 3f;
        [SerializeField] float squash = 0.03f;

        Vector3 basePos, baseScale;
        Quaternion baseRot;
        float phase;

        void Awake()
        {
            basePos = transform.localPosition;
            baseRot = transform.localRotation;
            baseScale = transform.localScale;
            phase = Random.value * 6f;
        }

        void Update()
        {
            float t = Time.time * speed + phase;
            transform.localPosition = basePos + Vector3.up * (Mathf.Sin(t) * height);
            transform.localRotation = baseRot * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.7f) * swayDegrees);
            float s = Mathf.Sin(t * 2f) * squash;
            transform.localScale = new Vector3(baseScale.x * (1f + s), baseScale.y * (1f - s), baseScale.z);
        }
    }
}
