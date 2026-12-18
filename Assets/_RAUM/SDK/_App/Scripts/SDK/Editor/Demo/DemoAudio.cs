using UnityEditor;
using UnityEngine;

namespace RaumSdkTest.Demo
{
    /// <summary>Generated sounds for stations (plain Unity Audio Sources, PR-2): no audio files to ship or license.</summary>
    public static class DemoAudio
    {
        /// <summary>
        /// A tone (<paramref name="frequency"/> Hz with a soft octave, faded in and out) written once as
        /// Generated/SdkDemo/Audio/tone_&lt;hz&gt;[_&lt;ms&gt;].wav; later calls load it.
        /// </summary>
        public static AudioClip Tone(int frequency = 440, float seconds = 1f)
        {
            var ms = Mathf.RoundToInt(seconds * 1000f);
            var path = $"{DemoKit.AudioDir}/tone_{frequency}{(ms == 1000 ? "" : "_" + ms)}.wav";
            var existing = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (existing != null) return existing;

            System.IO.Directory.CreateDirectory(DemoKit.AudioDir);
            const int rate = 22050;
            var samples = new short[Mathf.Max(1, Mathf.RoundToInt(rate * seconds))];
            var fade = Mathf.Min(samples.Length / 4, rate / 50); // 20 ms: no click at start and end
            for (var i = 0; i < samples.Length; i++)
            {
                var t = (double)i / rate;
                var s = 0.7 * System.Math.Sin(2 * System.Math.PI * frequency * t) + 0.3 * System.Math.Sin(2 * System.Math.PI * frequency * 2 * t);
                var envelope = Mathf.Min(1f, Mathf.Min(i, samples.Length - 1 - i) / (float)Mathf.Max(1, fade));
                samples[i] = (short)(s * 0.6 * envelope * short.MaxValue);
            }

            using (var writer = new System.IO.BinaryWriter(System.IO.File.Create(path)))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + samples.Length * 2);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(rate);
                writer.Write(rate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                writer.Write(samples.Length * 2);
                foreach (var sample in samples) writer.Write(sample);
            }

            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}
