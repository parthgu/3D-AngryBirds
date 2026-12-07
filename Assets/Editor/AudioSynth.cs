using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Every sound in the game is synthesised here, from sines and filtered noise, and
/// written to Assets/Audio as WAV files. Nothing is recorded or downloaded.
/// Run it from the menu: Tools > Game > Regenerate Audio. The clips are committed,
/// so this only needs running after changing a recipe below.
/// </summary>
public static class AudioSynth
{
    const string OutDir = "Assets/Audio";
    const int Rate = 44100;
    const float Tau = Mathf.PI * 2f;

    static System.Random sRandom;

    [MenuItem("Tools/Game/Regenerate Audio")]
    public static void GenerateAll()
    {
        if (!AssetDatabase.IsValidFolder(OutDir)) AssetDatabase.CreateFolder("Assets", "Audio");
        sRandom = new System.Random(1234);

        Write("ui_click", UiClick(1800f, 1250f), 0.7f);
        Write("ui_back", UiClick(1000f, 620f), 0.7f);
        Write("aim_tick", AimTick(), 0.6f);
        Write("launch", Launch(), 0.9f);
        Write("reload", Reload(), 0.6f);
        Write("impact_wood_1", Wood(0.84f), 0.85f);
        Write("impact_wood_2", Wood(1.0f), 0.85f);
        Write("impact_wood_3", Wood(1.19f), 0.85f);
        Write("impact_ground", Ground(), 0.85f);
        Write("impact_metal", Metal(), 0.8f);
        Write("impact_heavy", Heavy(), 0.9f);
        Write("enemy_pop", EnemyPop(), 0.9f);
        Write("score_tick", ScoreTick(), 0.5f);
        Write("star", Star(), 0.8f);
        Write("win", Win(), 0.85f);
        Write("lose", Lose(), 0.8f);
        Write("wind_loop", WindLoop(2.4f, 500f, 2200f, 0.5f), 0.7f, true);
        Write("ambience_loop", WindLoop(7f, 120f, 520f, 0.8f), 0.45f, true);
        Write("music_loop", Music(out int musicRate), 0.7f, true, musicRate);

        AssetDatabase.Refresh();
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { OutDir }))
            ConfigureImport(AssetDatabase.GUIDToAssetPath(guid));
        AssetDatabase.SaveAssets();
        Debug.Log("AudioSynth: wrote clips to " + OutDir);
    }

    // Loops stay uncompressed so they wrap without the gap a lossy codec adds; one-shots are small either way.
    static void ConfigureImport(string path)
    {
        var importer = (AudioImporter)AssetImporter.GetAtPath(path);
        bool loop = path.Contains("_loop");
        importer.forceToMono = true;
        importer.loadInBackground = false;
        var settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = loop ? AudioCompressionFormat.PCM : AudioCompressionFormat.ADPCM;
        settings.preloadAudioData = true;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
    }

    // ---- Building blocks ---------------------------------------------------------

    static float[] Buffer(float seconds, int rate = Rate) { return new float[Mathf.CeilToInt(seconds * rate)]; }
    static float Noise() { return (float)(sRandom.NextDouble() * 2.0 - 1.0); }
    static float Decay(float t, float seconds) { return Mathf.Exp(-t / seconds); }
    static float Attack(float t, float seconds) { return Mathf.Clamp01(t / seconds); }
    static float Midi(float note) { return 440f * Mathf.Pow(2f, (note - 69f) / 12f); }

    /// <summary>Adds a sine whose pitch glides from f0 to f1, shaped by an envelope of time.</summary>
    static void AddTone(float[] buffer, float start, float seconds, float f0, float f1, float level, Func<float, float> envelope, int rate = Rate, float curve = 1f)
    {
        int first = Mathf.RoundToInt(start * rate);
        int count = Mathf.RoundToInt(seconds * rate);
        double phase = 0;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)rate;
            float k = Mathf.Pow(Mathf.Clamp01(t / seconds), curve);
            phase += Mathf.Lerp(f0, f1, k) / rate;
            int index = (first + i) % buffer.Length;   // wraps, so loop tails land at the start
            if (first + i >= buffer.Length && !sWrap) break;
            buffer[index] += Mathf.Sin((float)(phase * Tau)) * level * envelope(t);
        }
    }

    static bool sWrap;

    /// <summary>Adds noise through a simple band-pass (a one-pole low-pass minus a slower one).</summary>
    static void AddNoise(float[] buffer, float start, float seconds, float lowCut, float highCut, float level, Func<float, float> envelope, int rate = Rate, float highCutEnd = -1f)
    {
        int first = Mathf.RoundToInt(start * rate);
        int count = Mathf.RoundToInt(seconds * rate);
        float lp1 = 0f, lp2 = 0f, hp = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)rate;
            float cut = highCutEnd > 0f ? Mathf.Lerp(highCut, highCutEnd, t / seconds) : highCut;
            float a = 1f - Mathf.Exp(-Tau * cut / rate);
            float b = 1f - Mathf.Exp(-Tau * lowCut / rate);
            float n = Noise();
            // Two low-pass stages for a steeper roll-off, so the top end is air and not hiss.
            lp1 += (n - lp1) * a;
            lp2 += (lp1 - lp2) * a;
            hp += (lp2 - hp) * b;
            int index = first + i;
            if (index >= buffer.Length) { if (!sWrap) break; index %= buffer.Length; }
            buffer[index] += (lp2 - hp) * level * envelope(t);
        }
    }

    static float[] Finish(float[] buffer, float peak, bool loop, int rate = Rate)
    {
        // Remove any DC offset, bring the loudest sample to the target peak, and round off the edges.
        float mean = 0f;
        for (int i = 0; i < buffer.Length; i++) mean += buffer[i];
        mean /= buffer.Length;
        float max = 0.0001f;
        for (int i = 0; i < buffer.Length; i++) { buffer[i] -= mean; max = Mathf.Max(max, Mathf.Abs(buffer[i])); }
        float gain = peak / max;
        // A very short fade-in keeps the attack; a longer fade-out stops the tail clicking.
        int fadeIn = loop ? 0 : Mathf.RoundToInt(0.0005f * rate);
        int fade = loop ? 0 : Mathf.Min(buffer.Length / 2, Mathf.RoundToInt(0.005f * rate));
        for (int i = 0; i < buffer.Length; i++)
        {
            float edge = 1f;
            if (i < fadeIn) edge = i / (float)fadeIn;
            else if (i >= buffer.Length - fade) edge = (buffer.Length - 1 - i) / (float)fade;
            buffer[i] = buffer[i] * gain * edge;
        }
        return buffer;
    }

    static void Write(string name, float[] samples, float peak, bool loop = false, int rate = Rate)
    {
        Finish(samples, peak, loop, rate);
        string path = OutDir + "/" + name + ".wav";
        using (var stream = new FileStream(path, FileMode.Create))
        using (var writer = new BinaryWriter(stream))
        {
            int bytes = samples.Length * 2;
            writer.Write(new[] { 'R', 'I', 'F', 'F' }); writer.Write(36 + bytes); writer.Write(new[] { 'W', 'A', 'V', 'E' });
            writer.Write(new[] { 'f', 'm', 't', ' ' }); writer.Write(16); writer.Write((short)1); writer.Write((short)1);
            writer.Write(rate); writer.Write(rate * 2); writer.Write((short)2); writer.Write((short)16);
            writer.Write(new[] { 'd', 'a', 't', 'a' }); writer.Write(bytes);
            for (int i = 0; i < samples.Length; i++)
                writer.Write((short)Mathf.RoundToInt(Mathf.Clamp(samples[i], -1f, 1f) * 32767f));
        }
    }

    // ---- Recipes --------------------------------------------------------------------

    static float[] UiClick(float f0, float f1)
    {
        var b = Buffer(0.09f);
        AddTone(b, 0f, 0.08f, f0, f1, 0.8f, t => Decay(t, 0.022f));
        AddNoise(b, 0f, 0.02f, 1500f, 7000f, 0.5f, t => Decay(t, 0.005f));
        return b;
    }

    // A ratchet tooth: a tiny woody click.
    static float[] AimTick()
    {
        var b = Buffer(0.05f);
        AddNoise(b, 0f, 0.03f, 1200f, 4500f, 1f, t => Decay(t, 0.006f));
        AddTone(b, 0f, 0.04f, 1300f, 1100f, 0.5f, t => Decay(t, 0.01f));
        return b;
    }

    // Hammer on ball: a thump, a crack, a spring settling, and the air it pushes.
    static float[] Launch()
    {
        var b = Buffer(0.6f);
        AddTone(b, 0f, 0.25f, 170f, 55f, 1f, t => Decay(t, 0.07f), Rate, 0.5f);
        AddNoise(b, 0f, 0.08f, 900f, 6000f, 0.7f, t => Decay(t, 0.015f));
        AddTone(b, 0f, 0.12f, 620f, 480f, 0.35f, t => Decay(t, 0.03f));
        AddNoise(b, 0.02f, 0.5f, 500f, 900f, 0.55f, t => Mathf.Sin(Mathf.Clamp01(t / 0.5f) * Mathf.PI) * Decay(t, 0.22f), Rate, 3200f);
        AddTone(b, 0.03f, 0.5f, 250f, 232f, 0.16f, t => Decay(t, 0.16f) * (0.6f + 0.4f * Mathf.Sin(t * Tau * 22f)));
        return b;
    }

    static float[] Reload()
    {
        var b = Buffer(0.28f);
        AddTone(b, 0f, 0.2f, 520f, 1040f, 0.7f, t => Attack(t, 0.02f) * Decay(t, 0.07f), Rate, 0.7f);
        AddTone(b, 0.06f, 0.2f, 1560f, 1560f, 0.25f, t => Attack(t, 0.01f) * Decay(t, 0.06f));
        AddNoise(b, 0f, 0.12f, 2000f, 8000f, 0.15f, t => Attack(t, 0.03f) * Decay(t, 0.04f));
        return b;
    }

    // A toy block knocked: a few damped partials and a click, like a wooden xylophone bar struck off-centre.
    static float[] Wood(float pitch)
    {
        var b = Buffer(0.22f);
        AddTone(b, 0f, 0.2f, 410f * pitch, 400f * pitch, 1f, t => Decay(t, 0.045f));
        AddTone(b, 0f, 0.15f, 1105f * pitch, 1095f * pitch, 0.5f, t => Decay(t, 0.028f));
        AddTone(b, 0f, 0.1f, 2010f * pitch, 2000f * pitch, 0.28f, t => Decay(t, 0.016f));
        AddNoise(b, 0f, 0.03f, 700f, 5000f, 0.6f, t => Decay(t, 0.006f));
        return b;
    }

    static float[] Ground()
    {
        var b = Buffer(0.35f);
        AddTone(b, 0f, 0.3f, 105f, 48f, 1f, t => Decay(t, 0.08f), Rate, 0.5f);
        AddNoise(b, 0f, 0.15f, 60f, 700f, 0.9f, t => Decay(t, 0.04f));
        AddNoise(b, 0f, 0.04f, 800f, 3000f, 0.25f, t => Decay(t, 0.01f));
        return b;
    }

    // Tin: partials that do not line up harmonically, ringing a little longer.
    static float[] Metal()
    {
        var b = Buffer(0.45f);
        float[] f = { 780f, 1320f, 2190f, 3170f, 4410f };
        float[] l = { 0.8f, 1f, 0.6f, 0.4f, 0.22f };
        float[] d = { 0.11f, 0.09f, 0.07f, 0.05f, 0.035f };
        for (int i = 0; i < f.Length; i++)
        {
            float decay = d[i];
            AddTone(b, 0f, 0.42f, f[i], f[i] * 0.995f, l[i], t => Decay(t, decay));
        }
        AddNoise(b, 0f, 0.02f, 2000f, 9000f, 0.6f, t => Decay(t, 0.004f));
        return b;
    }

    static float[] Heavy()
    {
        var b = Buffer(0.7f);
        AddTone(b, 0f, 0.65f, 82f, 36f, 1f, t => Decay(t, 0.2f), Rate, 0.4f);
        AddTone(b, 0f, 0.3f, 164f, 70f, 0.4f, t => Decay(t, 0.08f), Rate, 0.4f);
        AddNoise(b, 0f, 0.5f, 40f, 420f, 1f, t => Decay(t, 0.12f));
        for (int i = 0; i < b.Length; i++) b[i] = (float)Math.Tanh(b[i] * 1.6f);
        return b;
    }

    // A bot going out: a falling electric chirp, then a springy pop and a few sparkles.
    static float[] EnemyPop()
    {
        var b = Buffer(0.55f);
        int n = Mathf.RoundToInt(0.14f * Rate);
        double phase = 0, mod = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float f = Mathf.Lerp(1500f, 260f, Mathf.Pow(t / 0.14f, 0.6f));
            mod += 95.0 / Rate;
            phase += f / Rate;
            float square = Mathf.Sign(Mathf.Sin((float)(mod * Tau)));
            b[i] += Mathf.Sin((float)(phase * Tau) + square * 0.9f) * 0.7f * Attack(t, 0.004f) * Decay(t, 0.09f);
        }
        AddTone(b, 0.11f, 0.3f, 360f, 760f, 0.9f, t => Attack(t, 0.004f) * Decay(t, 0.06f), Rate, 0.3f);
        AddTone(b, 0.11f, 0.4f, 220f, 205f, 0.3f, t => Decay(t, 0.1f) * (0.5f + 0.5f * Mathf.Sin(t * Tau * 28f)));
        AddNoise(b, 0.11f, 0.06f, 1200f, 8000f, 0.5f, t => Decay(t, 0.012f));
        float[] pings = { 2637f, 3136f, 3951f };
        for (int i = 0; i < pings.Length; i++)
            AddTone(b, 0.15f + 0.05f * i, 0.25f, pings[i], pings[i], 0.22f, t => Decay(t, 0.06f));
        return b;
    }

    static float[] ScoreTick()
    {
        var b = Buffer(0.05f);
        AddTone(b, 0f, 0.045f, 1568f, 1568f, 1f, t => Decay(t, 0.012f));
        AddTone(b, 0f, 0.03f, 3136f, 3136f, 0.3f, t => Decay(t, 0.006f));
        return b;
    }

    // A bell note with a soft shimmer; the game raises its pitch for each star.
    static float[] Star()
    {
        var b = Buffer(0.9f);
        Bell(b, 0f, Midi(84f), 0.8f, 0.3f);
        Bell(b, 0.04f, Midi(96f), 0.25f, 0.2f);
        AddNoise(b, 0f, 0.05f, 4000f, 12000f, 0.15f, t => Decay(t, 0.012f));
        return b;
    }

    static void Bell(float[] b, float start, float f, float level, float decay, int rate = Rate)
    {
        AddTone(b, start, decay * 4.5f, f, f, level, t => Attack(t, 0.003f) * Decay(t, decay), rate);
        AddTone(b, start, decay * 3f, f * 2.01f, f * 2.01f, level * 0.35f, t => Decay(t, decay * 0.6f), rate);
        AddTone(b, start, decay * 2f, f * 3.02f, f * 3.02f, level * 0.14f, t => Decay(t, decay * 0.35f), rate);
        AddTone(b, start, decay * 1.5f, f * 4.2f, f * 4.2f, level * 0.08f, t => Decay(t, decay * 0.2f), rate);
    }

    // A warm plucked voice for melodies: fundamental, soft octave, and a mallet click.
    static void Pluck(float[] b, float start, float f, float level, float decay, int rate = Rate)
    {
        AddTone(b, start, decay * 5f, f, f, level, t => Attack(t, 0.004f) * Decay(t, decay), rate);
        AddTone(b, start, decay * 3f, f * 2f, f * 2f, level * 0.28f, t => Decay(t, decay * 0.5f), rate);
        AddTone(b, start, decay * 1.5f, f * 4f, f * 4f, level * 0.12f, t => Decay(t, decay * 0.18f), rate);
    }

    // Rising arpeggio into a held major chord.
    static float[] Win()
    {
        var b = Buffer(2.4f);
        float[] notes = { 72f, 76f, 79f, 84f };
        for (int i = 0; i < notes.Length; i++)
        {
            Bell(b, i * 0.11f, Midi(notes[i]), 0.55f, 0.22f);
            Pluck(b, i * 0.11f, Midi(notes[i] - 12f), 0.4f, 0.18f);
        }
        float chordAt = 0.46f;
        foreach (float note in new[] { 60f, 67f, 72f, 76f, 79f, 84f, 88f })
        {
            Bell(b, chordAt, Midi(note), 0.36f, 0.42f);
        }
        AddNoise(b, chordAt, 0.5f, 5000f, 12000f, 0.08f, t => Decay(t, 0.12f));
        return b;
    }

    // Three falling notes that sag at the end.
    static float[] Lose()
    {
        var b = Buffer(1.7f);
        float[] notes = { 67f, 63f, 60f };
        float[] starts = { 0f, 0.24f, 0.48f };
        for (int i = 0; i < 3; i++)
        {
            bool last = i == 2;
            float f = Midi(notes[i]);
            float len = last ? 1.1f : 0.3f;
            float decay = last ? 0.38f : 0.12f;
            AddTone(b, starts[i], len, f, last ? f * 0.94f : f, 0.7f, t => Attack(t, 0.01f) * Decay(t, decay) * (1f + 0.12f * Mathf.Sin(t * Tau * 6f)));
            AddTone(b, starts[i], len, f * 2f, last ? f * 1.88f : f * 2f, 0.2f, t => Attack(t, 0.01f) * Decay(t, decay * 0.6f));
            AddTone(b, starts[i], len, f * 0.5f, last ? f * 0.47f : f * 0.5f, 0.35f, t => Attack(t, 0.02f) * Decay(t, decay));
        }
        return b;
    }

    // Air: band-limited noise with a slow swell. The tail is cross-faded into the head so it loops.
    static float[] WindLoop(float seconds, float lowCut, float highCut, float swell)
    {
        float overlap = 0.5f;
        var raw = Buffer(seconds + overlap);
        AddNoise(raw, 0f, seconds + overlap, lowCut, highCut, 1f, t => 1f - swell * 0.5f + swell * 0.5f * Mathf.Sin(t / seconds * Tau));
        AddNoise(raw, 0f, seconds + overlap, lowCut * 0.5f, lowCut * 1.5f, 0.6f, t => 1f);
        int n = Mathf.RoundToInt(seconds * Rate);
        int o = Mathf.RoundToInt(overlap * Rate);
        var b = new float[n];
        for (int i = 0; i < n; i++)
        {
            float v = raw[i];
            if (i < o)
            {
                // Equal-power cross-fade with what ran past the end.
                float k = i / (float)o;
                v = raw[i] * Mathf.Sin(k * Mathf.PI * 0.5f) + raw[n + i] * Mathf.Cos(k * Mathf.PI * 0.5f);
            }
            b[i] = v;
        }
        return b;
    }

    // ---- Music: eight bars of a toy-box tune, written so the end runs into the start ----

    static float[] Music(out int rate)
    {
        rate = 32000;
        const float bpm = 96f;
        float beat = 60f / bpm;
        float bar = beat * 4f;
        int bars = 8;
        var b = Buffer(bar * bars, rate);
        sWrap = true;   // note tails wrap round to the start of the loop

        // Chords as MIDI notes: root for the bass, three tones for the pad, and the scale tones the tune may use.
        float[][] pad = {
            new[] { 60f, 64f, 71f }, new[] { 57f, 64f, 67f }, new[] { 53f, 60f, 64f }, new[] { 55f, 62f, 64f },
            new[] { 60f, 64f, 71f }, new[] { 52f, 59f, 67f }, new[] { 53f, 60f, 69f }, new[] { 55f, 60f, 62f } };
        float[] bass = { 36f, 33f, 29f, 31f, 36f, 28f, 29f, 31f };
        // The tune, in eighth notes per bar. 0 is a rest.
        float[][] tune = {
            new[] { 76f, 0f, 79f, 84f, 0f, 79f, 76f, 0f },
            new[] { 72f, 0f, 76f, 81f, 0f, 76f, 72f, 0f },
            new[] { 69f, 0f, 72f, 77f, 0f, 81f, 79f, 77f },
            new[] { 74f, 0f, 79f, 0f, 74f, 0f, 71f, 0f },
            new[] { 76f, 0f, 79f, 84f, 0f, 88f, 86f, 84f },
            new[] { 83f, 0f, 79f, 76f, 0f, 79f, 83f, 0f },
            new[] { 81f, 0f, 77f, 72f, 0f, 77f, 81f, 84f },
            new[] { 79f, 0f, 74f, 0f, 79f, 83f, 0f, 0f } };

        for (int i = 0; i < bars; i++)
        {
            float at = i * bar;

            // Pad: three soft detuned voices that swell in and out across the bar.
            foreach (float note in pad[i])
            {
                float f = Midi(note);
                AddTone(b, at, bar * 1.15f, f * 1.003f, f * 1.003f, 0.07f, t => Mathf.Sin(Mathf.Clamp01(t / (bar * 1.15f)) * Mathf.PI), rate);
                AddTone(b, at, bar * 1.15f, f * 0.997f, f * 0.997f, 0.07f, t => Mathf.Sin(Mathf.Clamp01(t / (bar * 1.15f)) * Mathf.PI), rate);
                AddTone(b, at, bar * 1.15f, f * 2f, f * 2f, 0.018f, t => Mathf.Sin(Mathf.Clamp01(t / (bar * 1.15f)) * Mathf.PI), rate);
            }

            // Bass: root on one and the "and" of two, fifth on four.
            float root = Midi(bass[i] + 12f);
            Pluck(b, at, root, 0.3f, 0.3f, rate);
            Pluck(b, at + beat * 1.5f, root, 0.22f, 0.22f, rate);
            Pluck(b, at + beat * 3f, root * 1.498f, 0.2f, 0.2f, rate);

            // Tune on the plucked voice, with a quiet bell doubling the first note of each bar.
            for (int e = 0; e < 8; e++)
            {
                float note = tune[i][e];
                if (note <= 0f) continue;
                // A touch of swing: push the off-beat eighths late.
                float when = at + e * beat * 0.5f + (e % 2 == 1 ? beat * 0.06f : 0f);
                float accent = e % 2 == 0 ? 1f : 0.75f;
                Pluck(b, when, Midi(note), 0.24f * accent, 0.2f, rate);
                if (e == 0) Bell(b, when, Midi(note + 12f), 0.05f, 0.3f, rate);
            }

            // Percussion: soft thump on one and three, a wooden tick on two and four, and a shaker on the off-beats.
            for (int q = 0; q < 4; q++)
            {
                float when = at + q * beat;
                if (q % 2 == 0) AddTone(b, when, 0.16f, 92f, 46f, 0.28f, t => Decay(t, 0.05f), rate, 0.5f);
                else
                {
                    AddTone(b, when, 0.08f, 880f, 860f, 0.07f, t => Decay(t, 0.02f), rate);
                    AddNoise(b, when, 0.03f, 1500f, 6000f, 0.06f, t => Decay(t, 0.008f), rate);
                }
                AddNoise(b, when + beat * 0.5f + beat * 0.06f, 0.05f, 4000f, 11000f, 0.05f, t => Attack(t, 0.004f) * Decay(t, 0.014f), rate);
            }
        }
        sWrap = false;
        return b;
    }
}
