using System.Collections;
using System.Collections.Generic;
using AMI.Recording;
using AMI.Sessions;
using AMI.UI;
using AMI.Utilities;
using UnityEngine;

namespace AMI.Audio
{
    /// <summary>Plays the game sounds by listening to the existing events. It never changes game data.</summary>
    public class AudioManager : MonoBehaviour
    {
        [SerializeField] private SessionManager session;
        [SerializeField] private ShotRecorder recorder;
        [SerializeField, Range(0f, 1f)] private float masterVolume = 0.7f;
        [SerializeField] private bool muted;
        [Tooltip("Time between the gunshot and the sound of the bullet hitting.")]
        [SerializeField] private float impactDelaySeconds = 0.15f;

        private AudioSource source;
        private AudioClip fireClip;
        private AudioClip missClip;
        private AudioClip clickClip;
        private AudioClip startClip;
        private AudioClip endClip;
        private AudioClip tickClip;
        private readonly Dictionary<int, AudioClip> hitClips = new Dictionary<int, AudioClip>();
        private int lastTickSecond = -1;

        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f; // plain 2D sound

            fireClip = SoundGenerator.Gunshot();
            missClip = SoundGenerator.MissThud();
            clickClip = SoundGenerator.ButtonClick();
            startClip = SoundGenerator.SessionStart();
            endClip = SoundGenerator.SessionEnd();
            tickClip = SoundGenerator.TimeTick();
        }

        private void OnEnable()
        {
            if (recorder != null) recorder.ShotRecorded += OnShotRecorded;
            if (session != null)
            {
                session.SessionStarted += OnSessionStarted;
                session.SessionEnded += OnSessionEnded;
            }
            UiFactory.ButtonClicked += OnButtonClicked;
        }

        private void OnDisable()
        {
            if (recorder != null) recorder.ShotRecorded -= OnShotRecorded;
            if (session != null)
            {
                session.SessionStarted -= OnSessionStarted;
                session.SessionEnded -= OnSessionEnded;
            }
            UiFactory.ButtonClicked -= OnButtonClicked;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.M)) muted = !muted;

            // One tick per second during the last 5 seconds of a running session.
            if (session != null && session.State == SessionState.Running)
            {
                int secondsLeft = Mathf.CeilToInt(session.RemainingSeconds);
                if (secondsLeft >= 1 && secondsLeft <= 5 && secondsLeft != lastTickSecond)
                {
                    lastTickSecond = secondsLeft;
                    Play(tickClip, 0.6f);
                }
            }
        }

        private void OnButtonClicked()
        {
            Play(clickClip, 0.8f);
        }

        private void OnSessionStarted(string sessionId)
        {
            lastTickSecond = -1;
            Play(startClip, 0.7f);
        }

        private void OnSessionEnded(SessionEndReason reason)
        {
            // After the 10th shot, let the shot and impact sounds finish before the chime.
            float delay = reason == SessionEndReason.ShotLimitReached ? impactDelaySeconds + 0.35f : 0f;
            StartCoroutine(PlayDelayed(endClip, delay, 0.8f));
        }

        private void OnShotRecorded(ShotRecord shot)
        {
            Play(fireClip, 1f);
            StartCoroutine(PlayImpact(shot));
        }

        private IEnumerator PlayImpact(ShotRecord shot)
        {
            yield return new WaitForSeconds(impactDelaySeconds);
            Play(shot.IsHit ? GetHitClip(shot.Points) : missClip, 0.8f);
        }

        private IEnumerator PlayDelayed(AudioClip clip, float delay, float volume)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            Play(clip, volume);
        }

        private AudioClip GetHitClip(int points)
        {
            if (!hitClips.TryGetValue(points, out AudioClip clip))
            {
                clip = SoundGenerator.HitPing(points);
                hitClips[points] = clip;
            }
            return clip;
        }

        private void Play(AudioClip clip, float volume)
        {
            if (muted || clip == null || source == null) return;
            source.PlayOneShot(clip, volume * masterVolume);
        }
    }
}