using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace SlimeHunter.Story
{
    /// <summary>
    /// Uma fala: quem fala (referência da cena), o texto e o tom da voz. Dura o tamanho do clipe.
    /// (Arquivo próprio: ScriptableObject precisa de arquivo com o mesmo nome, senão some no build.)
    /// </summary>
    [Serializable]
    public class DialogueClip : PlayableAsset, ITimelineClipAsset
    {
        public ExposedReference<Transform> speaker;
        [TextArea] public string line = "Glunb?";
        [Tooltip("1 normal, >1 slime pequeno, <1 Rei.")]
        public float pitch = 1f;

        public ClipCaps clipCaps => ClipCaps.None;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<DialogueBehaviour>.Create(graph);
            var b = playable.GetBehaviour();
            b.speaker = speaker.Resolve(graph.GetResolver());
            b.line = line;
            b.pitch = pitch;
            return playable;
        }
    }
}
