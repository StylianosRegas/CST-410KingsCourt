using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KingsCourt.UnityLayer.FeelLab
{
    public enum FeelPhase { Before = 0, Anticipation = 1, Impact = 2, Settle = 3 }

    /// <summary>
    /// One Feel Lab moment: four phases played in order from a coroutine, each with its own duration
    /// that can be changed in the Inspector while the game is running. Sound plays on Impact.
    /// Durations use scaled time, so Time.timeScale = 0.1 slows the whole moment for frame capture.
    /// </summary>
    public abstract class FeelMoment : MonoBehaviour
    {
        [Header("Phase durations (seconds)")]
        [SerializeField] protected float beforeSeconds = .1f;
        [SerializeField] protected float anticipationSeconds = .25f;
        [SerializeField] protected float impactSeconds = .2f;
        [SerializeField] protected float settleSeconds = .15f;

        [Header("Wiring")]
        [SerializeField] protected Key triggerKey = Key.Digit1;
        [SerializeField] protected AudioSource impactSound;
        [SerializeField] protected RectTransform stage;

        public FeelPhase Phase { get; private set; }
        public float Progress { get; private set; }
        public bool Playing { get; private set; }
        public RectTransform Stage { get { return stage; } }

        private bool built;

        public float DurationOf(FeelPhase p)
        {
            switch (p)
            {
                case FeelPhase.Before: return beforeSeconds;
                case FeelPhase.Anticipation: return anticipationSeconds;
                case FeelPhase.Impact: return impactSeconds;
                default: return settleSeconds;
            }
        }

        public float TotalSeconds { get { return beforeSeconds + anticipationSeconds + impactSeconds + settleSeconds; } }

        protected virtual void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb[triggerKey].wasPressedThisFrame) Play();
        }

        public void Play() { Begin(false); }

        protected void Begin(bool variant)
        {
            // Only one moment is on screen at a time.
            foreach (var other in FindObjectsByType<FeelMoment>(FindObjectsInactive.Include))
            {
                other.StopAllCoroutines();
                other.Playing = false;
                if (other.stage != null) other.stage.gameObject.SetActive(other == this);
            }
            EnsureBuilt();
            ResetStage();
            StartCoroutine(Run(variant));
        }

        private void EnsureBuilt()
        {
            if (built) return;
            Build();
            built = true;
        }

        private IEnumerator Run(bool variant)
        {
            Playing = true;
            for (int i = 0; i < 4; i++)
            {
                Phase = (FeelPhase)i;
                float length = DurationOf(Phase);
                if (Phase == FeelPhase.Impact && impactSound != null) impactSound.Play();
                float t = 0f;
                while (t < length)
                {
                    Progress = t / length;
                    Animate(Phase, Progress, variant);
                    yield return null;
                    t += Time.deltaTime;
                }
                Progress = 1f;
                Animate(Phase, 1f, variant);
            }
            Playing = false;
        }

        /// <summary>Create the on-screen pieces under the stage (once, in Play mode).</summary>
        protected abstract void Build();

        /// <summary>Put every piece back where it is before the player commits.</summary>
        protected abstract void ResetStage();

        /// <summary>Draw one phase at progress k (0 to 1).</summary>
        protected abstract void Animate(FeelPhase phase, float k, bool variant);

        protected static float EaseOut(float k) { return 1f - (1f - k) * (1f - k) * (1f - k); }
    }
}
