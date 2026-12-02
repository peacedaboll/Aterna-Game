#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using UnityEngine;

namespace Aterna.Audio
{
    // Opt-in QA only. Records the game's listener, never the microphone or desktop audio.
    public sealed class AternaAudioCapture : MonoBehaviour
    {
        readonly object sync = new object();
        float[] samples;
        int count, channels = 2, rate;
        public void Begin(float seconds)
        {
            int sampleRate = AudioSettings.outputSampleRate;
            lock (sync) { rate = sampleRate; samples = new float[Mathf.CeilToInt(seconds * sampleRate) * 2]; count = 0; }
        }
        void OnAudioFilterRead(float[] data, int channelCount)
        {
            lock (sync)
            {
                if (samples == null) return;
                channels = channelCount;
                int copy = Math.Min(data.Length, samples.Length - count);
                if (copy > 0) { Array.Copy(data, 0, samples, count, copy); count += copy; }
            }
        }
        public Vector3 Measure()
        {
            lock (sync)
            {
                double sum = 0; float peak = 0;
                for (int i = 0; i < count; i++) { sum += samples[i] * samples[i]; peak = Mathf.Max(peak, Mathf.Abs(samples[i])); }
                return new Vector3(count > 0 ? (float)Math.Sqrt(sum / count) : 0, peak, count);
            }
        }
        public void Save(string path)
        {
            lock (sync)
            {
                using (var writer = new BinaryWriter(File.Create(path)))
                {
                    writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + count * 2);
                    writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16);
                    writer.Write((short)1); writer.Write((short)channels); writer.Write(rate);
                    writer.Write(rate * channels * 2); writer.Write((short)(channels * 2)); writer.Write((short)16);
                    writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(count * 2);
                    for (int i = 0; i < count; i++) writer.Write((short)(Mathf.Clamp(samples[i], -1, 1) * short.MaxValue));
                }
            }
        }
    }
}
#endif
