using UnityEngine;

namespace AbyssHunter.Combat
{
    public static class CombatSfx
    {
        private static AudioClip swingClip;
        private static AudioClip bowClip;
        public static void PlayBowstring(AudioSource source) => Play(source, ref bowClip, CreateBowstring);

        private static AudioClip CreateBowstring() => CreateClip("Sfx_Bowstring", .17f, (time, duration) =>
        {
            float twang = Mathf.Sin(2 * Mathf.PI * time * (560 - 1300 * time));
            return .56f * twang * Mathf.Exp(-28 * time) + .25f * Mathf.Sin(8900 * time) * Mathf.Exp(-135 * time);
        });
        private static AudioClip hitClip;
        private static AudioClip counterClip;
        private static AudioClip killClip;
        private static AudioClip hurtClip;
        private static AudioClip cinderCharge, cinderRelease, cinderImpact;
        private static AudioClip shieldBlock;
        private static AudioClip perfectDodgeClip;

        internal static void PlayPerfectDodge(AudioSource source) => Play(source, ref perfectDodgeClip, CreatePerfectDodge);

        private static AudioClip CreatePerfectDodge() => CreateClip("Sfx_PerfectDodge", .23f, (time, duration) =>
        {
            float phase = 2f * Mathf.PI * (690f * time + 960f * time * time);
            float envelope = Mathf.Min(1f, time / .012f) * (1f - time / duration);
            return envelope * (.34f * Mathf.Sin(phase) + .11f * Mathf.Sin(phase * 1.5f)) * Mathf.Exp(-7f * time);
        });

        public static void PlayShieldBlock(AudioSource source) => Play(source, ref shieldBlock, CreateShieldBlock);

        private static AudioClip CreateShieldBlock() => CreateClip("Sfx_StoneWard", .24f, (time, duration) =>
        {
            float impact = Mathf.Sin(2f * Mathf.PI * 238f * time) * Mathf.Exp(-44f * time);
            float chime = Mathf.Sin(2f * Mathf.PI * 780f * time) + .37f * Mathf.Sin(2f * Mathf.PI * 1223f * time);
            return .35f * impact + .31f * chime * Mathf.Exp(-16f * time);
        });
        internal static AudioClip CinderCharge => cinderCharge != null ? cinderCharge : cinderCharge =
            CreateClip("Sfx_CinderCharge", .9f, (time, duration) =>
            {
                float progress = time / duration;
                float phase = 2f * Mathf.PI * (370f * time + 260f * time * time);
                float envelope = Mathf.Min(1f, time / .07f) * Mathf.Min(1f, (duration - time) / .045f);
                float pulse = .78f + .22f * Mathf.Sin(2f * Mathf.PI * (4f * time + 4.5f * time * time));
                return (.28f * Mathf.Sin(phase) + .11f * Mathf.Sin(phase * 1.51f)) * envelope * pulse * Mathf.Lerp(.38f,1f,progress);
            });
        internal static AudioClip CinderRelease => cinderRelease != null ? cinderRelease : cinderRelease =
            CreateClip("Sfx_CinderRelease", .18f, (time, duration) =>
            {
                float phase = 2f * Mathf.PI * (1020f * time - 1400f * time * time);
                float envelope = Mathf.Min(1f, time / .004f) * Mathf.Exp(-28f * time);
                return (.44f * Mathf.Sin(phase) + .23f * Mathf.Sin(phase * 1.47f)) * envelope;
            });
        internal static AudioClip CinderImpact => cinderImpact != null ? cinderImpact : cinderImpact =
            CreateClip("Sfx_CinderImpact", .22f, (time, duration) =>
            {
                float body = Mathf.Sin(2f * Mathf.PI * (155f * time - 115f * time * time));
                float ember = Mathf.Sin(2f * Mathf.PI * 816f * time) * Mathf.Cos(2f * Mathf.PI * 383f * time);
                return (.54f * body + .21f * ember * Mathf.Exp(-24f * time)) * Mathf.Exp(-22f * time);
            });

        public static void PlaySwing(AudioSource source)
        {
            Play(source, ref swingClip, CreateSwing);
        }

        public static void PlayHit(AudioSource source)
        {
            Play(source, ref hitClip, CreateHit);
        }

        public static void PlayKill(AudioSource source)
        {
            Play(source, ref killClip, CreateKill);
        }

        public static void PlayCounter(AudioSource source)
        {
            Play(source, ref counterClip, CreateCounter);
        }

        public static void PlayHurt(AudioSource source)
        {
            Play(source, ref hurtClip, CreateHurt);
        }

        private static void Play(
            AudioSource source,
            ref AudioClip clip,
            System.Func<AudioClip> factory)
        {
            if (source == null)
            {
                return;
            }

            if (clip == null)
            {
                clip = factory();
            }

            source.PlayOneShot(clip);
        }

        private static AudioClip CreateSwing()
        {
            return CreateClip("Sfx_Swing", 0.12f, (time, duration) =>
            {
                float envelope = (1f - time / duration) * 0.35f;
                float noise = Random.value * 2f - 1f;
                float whoosh = Mathf.Sin(time * 900f * (1.6f - time / duration));
                return (noise * 0.45f + whoosh * 0.2f) * envelope;
            });
        }

        private static AudioClip CreateHit()
        {
            return CreateClip("Sfx_Hit", 0.14f, (time, duration) =>
            {
                float envelope = Mathf.Exp(-time * 18f);
                float punch = Mathf.Sin(2f * Mathf.PI * 180f * time);
                float click = Mathf.Sin(2f * Mathf.PI * 720f * time) * Mathf.Exp(-time * 40f);
                float noise = (Random.value * 2f - 1f) * 0.35f;
                return (punch * 0.7f + click * 0.4f + noise) * envelope * 0.7f;
            });
        }

        private static AudioClip CreateCounter()
        {
            return CreateClip("Sfx_Counter", .20f, (time, duration) =>
            {
                float body = .49f * Mathf.Sin(2f * Mathf.PI * 154f * time) * Mathf.Exp(-32f * time);
                float ring = .26f * Mathf.Sin(2f * Mathf.PI * 913f * time)
                    + .13f * Mathf.Sin(2f * Mathf.PI * 1477f * time);
                return (body + ring * Mathf.Exp(-23f * time)) * (1f - time / duration);
            });
        }

        private static AudioClip CreateKill()
        {
            return CreateClip("Sfx_Kill", 0.22f, (time, duration) =>
            {
                float envelope = Mathf.Exp(-time * 10f);
                float punch = Mathf.Sin(2f * Mathf.PI * 90f * time);
                float body = Mathf.Sin(2f * Mathf.PI * 140f * time) * 0.5f;
                float noise = (Random.value * 2f - 1f) * 0.4f;
                return (punch + body + noise) * envelope * 0.8f;
            });
        }

        private static AudioClip CreateHurt()
        {
            return CreateClip("Sfx_Hurt", 0.16f, (time, duration) =>
            {
                float envelope = Mathf.Exp(-time * 14f);
                float thud = Mathf.Sin(2f * Mathf.PI * 240f * time);
                float noise = (Random.value * 2f - 1f) * 0.5f;
                return (thud * 0.6f + noise) * envelope * 0.65f;
            });
        }

        private static AudioClip CreateClip(
            string clipName,
            float duration,
            System.Func<float, float, float> sample)
        {
            const int Frequency = 22050;
            int length = Mathf.CeilToInt(Frequency * duration);
            float[] data = new float[length];

            for (int i = 0; i < length; i++)
            {
                float time = i / (float)Frequency;
                data[i] = Mathf.Clamp(sample(time, duration), -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(clipName, length, 1, Frequency, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
