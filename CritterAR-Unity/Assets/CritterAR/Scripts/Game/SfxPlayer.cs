// CritterAR - plays the game's sound effects (all synthesised by tools/make_sfx.py).
//
// Hooks into the character's events once it is deployed; the hover-tug has a looping fan hum
// whose pitch and volume follow its speed.

using CritterAR.Character;
using UnityEngine;

namespace CritterAR.Game
{
    public class SfxPlayer : MonoBehaviour
    {
        public ModeController modes;

        [Header("Clips")]
        public AudioClip click, placed, jump, land, bump, pound, roll, shieldOn, shieldOff;
        public AudioClip rocketLaunch, explosion, craftBoard, craftLand, hoverLoop, canopy, wings;

        [Range(0f, 1f)] public float masterVolume = 0.9f;

        private AudioSource _oneShots;
        private AudioSource _hover;
        private bool _bound;

        private void Awake()
        {
            Feedback.Sfx = this;
            _oneShots = gameObject.AddComponent<AudioSource>();
            _oneShots.playOnAwake = false;
            _oneShots.spatialBlend = 0f;

            _hover = gameObject.AddComponent<AudioSource>();
            _hover.clip = hoverLoop;
            _hover.loop = true;
            _hover.playOnAwake = false;
            _hover.volume = 0f;
        }

        private void OnEnable() => Rocket.Exploded += OnExploded;
        private void OnDisable() => Rocket.Exploded -= OnExploded;

        private void Start()
        {
            if (modes == null) return;
            modes.CharacterReady += Bind;
            modes.Boarded += () => { Play(craftBoard); Feedback.Haptic(HapticStyle.Medium); };
            modes.LandedCraft += () => { Play(craftLand); Feedback.Haptic(HapticStyle.Medium); };
        }

        public void Click() => Play(click, 0.6f);

        private void Bind()
        {
            Play(placed);
            Feedback.Haptic(HapticStyle.Success);
            if (_bound || modes.Robot == null) return;
            _bound = true;

            var m = modes.Robot;
            m.Jumped += () => Play(jump, 0.8f);
            m.Landed += () => { if (modes.Abilities == null || !modes.Abilities.IsPounding) Play(land, 0.7f); };
            m.Climbed += () => Play(jump, 0.5f, 0.8f);

            var a = modes.Abilities;
            if (a != null)
            {
                a.BellyBumped += () => { Play(bump); Feedback.Haptic(HapticStyle.Medium); };
                a.Pounded += () => { Play(pound); Feedback.Haptic(HapticStyle.Heavy); };
                a.Rolled += () => Play(roll);
                a.Fired += () => { Play(rocketLaunch); Feedback.Haptic(HapticStyle.Medium); };
                a.ShieldRaised += () => Play(shieldOn, 0.7f);
                a.ShieldLowered += () => Play(shieldOff, 0.6f);
            }

            var rig = modes.Craft != null ? modes.Craft.rig : null;
            if (rig != null)
            {
                rig.CanopyMoved += open => Play(canopy, open ? 0.9f : 0.75f, open ? 1f : 0.9f);
                rig.WingsMoved += retract => Play(wings, 0.7f, retract ? 1.05f : 0.95f);
            }

            if (modes.Craft != null && hoverLoop != null)
            {
                _hover.clip = hoverLoop;
                _hover.Play();
            }
        }

        private void Update()
        {
            if (modes == null || modes.Craft == null || !_hover.isPlaying) return;
            // Idle murmur while parked; louder and higher as the craft speeds up.
            bool flying = modes.Mode == PlayMode.Flight || modes.Mode == PlayMode.Landing;
            float speed01 = Mathf.Clamp01(modes.Craft.Velocity.magnitude / Mathf.Max(0.1f, modes.Craft.boostSpeed));
            float targetVol = flying ? 0.35f + 0.35f * speed01 : 0.04f;
            float targetPitch = flying ? 0.9f + 0.5f * speed01 : 0.6f;
            _hover.volume = Mathf.Lerp(_hover.volume, targetVol * masterVolume, Time.deltaTime * 4f);
            _hover.pitch = Mathf.Lerp(_hover.pitch, targetPitch, Time.deltaTime * 4f);
        }

        private void OnExploded(Vector3 _)
        {
            Play(explosion);
            Feedback.Haptic(HapticStyle.Heavy);
        }

        private void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null) return;
            _oneShots.pitch = pitch * Random.Range(0.96f, 1.04f); // tiny variation so repeats don't sound robotic
            _oneShots.PlayOneShot(clip, volume * masterVolume);
        }
    }
}
