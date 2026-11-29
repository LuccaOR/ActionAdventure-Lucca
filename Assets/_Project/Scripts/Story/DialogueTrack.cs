using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace SlimeHunter.Story
{
    /// <summary>Faixa do Timeline com as falas da cutscene (cada clipe = um balão de fala).</summary>
    [TrackColor(0.35f, 0.9f, 0.45f)]
    [TrackClipType(typeof(DialogueClip))]
    public class DialogueTrack : TrackAsset { }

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
