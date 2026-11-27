using UnityEngine;

namespace OneLastDrive.Game.Audio
{
    /// <summary>
    /// Feeds the synthesized engine into Unity's mixer. Sits on a GameObject with an AudioSource
    /// playing a silent looping clip; Unity calls OnAudioFilterRead on the audio thread and we
    /// overwrite the buffer. No Unity API calls happen inside the callback.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class EngineAudioFilter : MonoBehaviour
    {
        public EngineSynth Synth;

        private void OnAudioFilterRead(float[] data, int channels)
        {
            var s = Synth;
            if (s == null)
            {
                System.Array.Clear(data, 0, data.Length);
                return;
            }
            s.Process(data, channels);
        }
    }
}
