using AbyssHunter.Combat;
using UnityEngine;

namespace AbyssHunter.Enemy
{
    public sealed partial class RiftCaster
    {
        private AudioSource castAudio, impactAudio;
        private AudioClip chargeCue, releaseCue, impactCue;
        private bool audioPaused;

        private void PrepareCastAudio()
        {
            castAudio = CreateAudioSource("烬火施法声源", .48f);
            impactAudio = CreateAudioSource("烬火落点声源", .4f);
            chargeCue = CombatSfx.CinderCharge;
            releaseCue = CombatSfx.CinderRelease;
            impactCue = CombatSfx.CinderImpact;
        }

        private AudioSource CreateAudioSource(string label, float volume)
        {
            var source = new GameObject(label).AddComponent<AudioSource>();
            source.transform.SetParent(transform, false);
            source.playOnAwake = false;
            source.spatialBlend = .72f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 8f;
            source.maxDistance = 24f;
            source.volume = volume;
            source.dopplerLevel = 0;
            return source;
        }

        private void PlayChargeCue() => PlayCastCue(chargeCue, chargeCue.length / windup);

        private void PlayCastCue(AudioClip clip, float pitch)
        {
            castAudio.clip = clip;
            castAudio.pitch = pitch;
            castAudio.Play();
        }

        private void PlayImpactCue(Vector3 location)
        {
            impactAudio.transform.position = location;
            impactAudio.clip = impactCue;
            impactAudio.Play();
        }

        private void UpdateCastAudioPause()
        {
            bool paused = Time.timeScale <= 0;
            if (paused == audioPaused) return;
            audioPaused = paused;
            if (paused) { castAudio.Pause(); impactAudio.Pause(); }
            else { castAudio.UnPause(); impactAudio.UnPause(); }
        }

        private void StopCastAudio()
        {
            if (castAudio != null) castAudio.Stop();
            if (impactAudio != null) impactAudio.Stop();
            audioPaused = false;
        }
    }
}
