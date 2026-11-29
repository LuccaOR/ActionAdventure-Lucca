using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace SlimeHunter.Story
{
    /// <summary>Faixa do Timeline com as falas da cutscene (cada clipe = um balão de fala).</summary>
    [TrackColor(0.35f, 0.9f, 0.45f)]
    [TrackClipType(typeof(DialogueClip))]
    public class DialogueTrack : TrackAsset { }

    /// <summary>Uma fala: quem fala (referência da cena), o texto e o tom da voz. Dura o tamanho do clipe.</summary>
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

    public class DialogueBehaviour : PlayableBehaviour
    {
        public Transform speaker;
        public string line;
        public float pitch = 1f;
        bool said;

        public override void OnBehaviourPlay(Playable playable, FrameData info)
        {
            if (said || !Application.isPlaying) return;
            said = true;
            float seconds = (float)(playable.GetDuration() - playable.GetTime());
            SpeechBubble.Say(speaker, line, seconds, pitch);
        }

        public override void OnBehaviourPause(Playable playable, FrameData info)
        {
            // Fim do clipe (ou cutscene pulada): esconde o balão.
            if (said && Application.isPlaying) SpeechBubble.Hide(speaker);
            said = false;
        }
    }
}
