using UnityEngine;

namespace BigPigeon
{
    // Foley for the director's desk, synthesised once so the menu needs no extra audio files.
    public partial class PigeonSound
    {
        const int Rate = 22050;
        AudioClip paper, page, crt, reels, creak, bell, lampOn, lampOff, hover;

        delegate float Wave(float t, float noise);

        static AudioClip Synth(string name, float seconds, int seed, Wave wave)
        {
            var data = new float[Mathf.CeilToInt(Rate * seconds)];
            var rng = new System.Random(seed);
            float peak = .0001f;
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = wave(i / (float)Rate, (float)rng.NextDouble() * 2 - 1);
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            }
            // Short fade-out so nothing ends on a click, then a common loudness.
            int fade = Mathf.Min(data.Length, Rate / 100);
            for (int i = 0; i < fade; i++) data[data.Length - 1 - i] *= i / (float)fade;
            for (int i = 0; i < data.Length; i++) data[i] *= .9f / peak;
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Bump(float t, float at, float rise, float fall) =>
            t < at ? Mathf.Exp((t - at) / rise * 4) * (t > at - rise ? 1 : 0) : Mathf.Exp(-(t - at) / fall);

        void BuildDesk()
        {
            if (paper != null) return;
            float hiss = 0, low = 0;

            // Dossier cover lifted: three crisp rustles of thick paper.
            paper = Synth("Dossier", .42f, 11, (t, n) =>
            {
                float bright = n - hiss; hiss = n;
                return bright * (Bump(t, .03f, .02f, .05f) + .7f * Bump(t, .14f, .03f, .07f) + .45f * Bump(t, .27f, .03f, .09f));
            });

            // Manual: one page thumbed over, a swish that brightens then snaps flat.
            page = Synth("Page", .3f, 23, (t, n) =>
            {
                low += (n - low) * Mathf.Lerp(.08f, .6f, t / .3f);
                return low * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .22f)) + n * .6f * Bump(t, .23f, .004f, .015f);
            });

            // Monitor: the power switch clunks, the tube thumps and whines, static settles.
            crt = Synth("Monitor", .55f, 37, (t, n) =>
                n * Mathf.Exp(-t * 300) * .8f
                + Mathf.Sin(t * Mathf.PI * 2 * 58) * Mathf.Exp(-t * 9) * .7f
                + Mathf.Sin(t * Mathf.PI * 2 * 6200) * .12f * Mathf.Exp(-t * 3) * Mathf.Clamp01(t * 40)
                + n * .18f * Mathf.Exp(-t * 6) * Mathf.Clamp01((t - .04f) * 30));

            // Recorder: the play key drops and the reels spin up.
            float phase = 0;
            reels = Synth("Recorder", .6f, 41, (t, n) =>
            {
                float speed = Mathf.Lerp(18, 95, Mathf.SmoothStep(0, 1, t / .45f));
                phase += speed / Rate;
                float motor = Mathf.Sin(phase * Mathf.PI * 2) * .25f + Mathf.Sin(phase * Mathf.PI * 4.02f) * .12f;
                return n * Mathf.Exp(-t * 250) + Mathf.Sin(t * Mathf.PI * 2 * 140) * Mathf.Exp(-t * 40) * .6f
                    + (motor + n * .05f) * Mathf.Clamp01((t - .05f) * 8);
            });

            // Door: a hinge that sticks and slips, then the latch.
            float stick = 0, rate = 0;
            creak = Synth("Door", .75f, 53, (t, n) =>
            {
                rate = 260 + 140 * Mathf.Sin(t * 5.5f) + 40 * n;
                stick += rate / Rate;
                float pulse = stick - Mathf.Floor(stick) < .12f ? 1 : 0;
                float body = pulse * Mathf.Clamp01(t * 12) * Mathf.Clamp01((.62f - t) * 10) * .55f;
                return body + n * Mathf.Exp(-Mathf.Max(0, t - .64f) * 260) * (t > .64f ? .9f : 0);
            });

            // Phone: two bursts of a hammer on twin bells.
            bell = Synth("Phone", .9f, 61, (t, n) =>
            {
                float on = t < .38f ? 1 : t > .48f && t < .86f ? 1 : 0;
                float hammer = .55f + .45f * Mathf.Sign(Mathf.Sin(t * Mathf.PI * 2 * 22));
                float tone = Mathf.Sin(t * Mathf.PI * 2 * 1180) + .6f * Mathf.Sin(t * Mathf.PI * 2 * 1470) + .2f * Mathf.Sin(t * Mathf.PI * 2 * 3210);
                return tone * hammer * on * Mathf.Clamp01(t * 200);
            });

            // Lamp: the pull chain, a dry click going down and a lower one coming back.
            lampOn = Synth("Lamp on", .09f, 71, (t, n) => n * Mathf.Exp(-t * 520) + Mathf.Sin(t * Mathf.PI * 2 * 2300) * Mathf.Exp(-t * 160) * .5f
                + n * .5f * Bump(t, .045f, .002f, .006f));
            lampOff = Synth("Lamp off", .09f, 73, (t, n) => n * Mathf.Exp(-t * 520) + Mathf.Sin(t * Mathf.PI * 2 * 1500) * Mathf.Exp(-t * 160) * .5f
                + n * .4f * Bump(t, .05f, .002f, .006f));

            // Pointer reaching an object: a felt-tipped tap, barely there.
            hover = Synth("Desk hover", .05f, 83, (t, n) => Mathf.Sin(t * Mathf.PI * 2 * 900) * Mathf.Exp(-t * 120) + n * .2f * Mathf.Exp(-t * 400));
        }

        void ReleaseDesk()
        {
            foreach (var clip in new[] { paper, page, crt, reels, creak, bell, lampOn, lampOff, hover })
                if (clip != null) Destroy(clip);
        }

        static void Play(System.Func<PigeonSound, AudioClip> pick, float gain)
        {
            if (instance == null || !Audible) return;
            instance.BuildDesk();
            instance.ApplyVolumes();
            instance.ui.PlayOneShot(pick(instance), gain);
        }

        public static void DeskHover() => Play(s => s.hover, .35f);

        public static void Desk(DeskItem item, bool lampLit = true)
        {
            switch (item)
            {
                case DeskItem.Dossier: Play(s => s.paper, 1.3f); break;
                case DeskItem.Manual: Play(s => s.page, 1.3f); break;
                case DeskItem.Monitor: Play(s => s.crt, 1); break;
                case DeskItem.Recorder: Play(s => s.reels, 1); break;
                case DeskItem.Door: Play(s => s.creak, 1); break;
                case DeskItem.Phone: Play(s => s.bell, .8f); break;
                case DeskItem.Lamp: Play(s => lampLit ? s.lampOn : s.lampOff, 1.2f); break;
            }
        }

        // The big pigeon does not like being poked.
        public static void Poke()
        {
            if (instance == null || !Audible) return;
            instance.ApplyVolumes();
            instance.ui.PlayOneShot(instance.Variant(instance.coos, ref instance.lastCoo), 1.6f);
        }
    }
}
