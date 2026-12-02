using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using Agenerela.Providers;

namespace Agenerela.Unity
{
    /// <summary>Caches speech audio to disk keyed by a hash of text and voice.</summary>
    public static class SpeechFileCache
    {
        public static string GetPath(string text, AgentVoice voice, string folder = null)
        {
            folder ??= Path.Combine(Application.persistentDataPath, "SpeechCache");
            Directory.CreateDirectory(folder);

            var key = (text ?? "") + "|" + (voice != null ? voice.Id : "") + "|" + (voice != null ? voice.Rate : 1f) + "|" + (voice != null ? voice.Pitch : 1f);
            using (var sha = SHA256.Create())
            {
                var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(key));
                var name = System.BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant() + ".wav";
                return Path.Combine(folder, name);
            }
        }

        public static bool TryLoad(string path, out SpeechResult result)
        {
            result = null;
            if (!File.Exists(path))
            {
                return false;
            }

            // Minimal: we store raw samples as a simple binary for now.
            // A real WAV writer can replace this later.
            var bytes = File.ReadAllBytes(path);
            if (bytes.Length < 12)
            {
                return false;
            }

            var sampleRate = System.BitConverter.ToInt32(bytes, 0);
            var channels = System.BitConverter.ToInt32(bytes, 4);
            var sampleCount = System.BitConverter.ToInt32(bytes, 8);
            var samples = new float[sampleCount];
            System.Buffer.BlockCopy(bytes, 12, samples, 0, sampleCount * 4);
            result = new SpeechResult(samples, sampleRate, channels);
            return true;
        }

        public static void Save(string path, SpeechResult result)
        {
            if (result == null || result.Samples == null)
            {
                return;
            }

            using var stream = new FileStream(path, FileMode.Create);
            using var writer = new BinaryWriter(stream);
            writer.Write(result.SampleRate);
            writer.Write(result.Channels);
            writer.Write(result.Samples.Length);
            var bytes = new byte[result.Samples.Length * 4];
            System.Buffer.BlockCopy(result.Samples, 0, bytes, 0, bytes.Length);
            writer.Write(bytes);
        }
    }
}