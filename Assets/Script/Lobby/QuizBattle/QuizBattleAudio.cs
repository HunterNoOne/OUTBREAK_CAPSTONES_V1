using UnityEngine;

namespace OUTBREAK.Lobby.QuizBattle
{
    public enum QuizBattleSfx
    {
        CardCatch,
        AnswerCorrect,
        AnswerWrong,
        UnitSpawn,
        TurretUpgrade,
        AgeEvolve,
        SpecialBarrage,
        Victory,
        Defeat
    }

    /// <summary>
    /// Modular audio player for Quiz Battle. Assign clips in Inspector on Panel_QuizBattle.
    /// </summary>
    public class QuizBattleAudio : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private QuizBattleController controller;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource bgmSource;

        [Header("Volume")]
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.85f;
        [SerializeField, Range(0f, 1f)] private float bgmVolume = 0.35f;

        [Header("Audio Clips (Assign in Inspector)")]
        [SerializeField] private AudioClip bgmBattle;
        [SerializeField] private AudioClip sfxCardCatch;
        [SerializeField] private AudioClip sfxAnswerCorrect;
        [SerializeField] private AudioClip sfxAnswerWrong;
        [SerializeField] private AudioClip sfxUnitSpawn;
        [SerializeField] private AudioClip sfxTurretUpgrade;
        [SerializeField] private AudioClip sfxAgeEvolve;
        [SerializeField] private AudioClip sfxSpecialBarrage;
        [SerializeField] private AudioClip sfxVictory;
        [SerializeField] private AudioClip sfxDefeat;

        private bool _wasMatchActive;

        private void Awake()
        {
            if (controller == null) controller = GetComponent<QuizBattleController>();
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
            }
            if (bgmSource == null && bgmBattle != null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
                bgmSource.playOnAwake = false;
                bgmSource.loop = true;
            }
        }

        private void OnEnable()
        {
            if (controller != null)
            {
                controller.OnSfxRequested -= PlaySfx;
                controller.OnSfxRequested += PlaySfx;
            }
        }

        private void OnDisable()
        {
            if (controller != null) controller.OnSfxRequested -= PlaySfx;
            StopBgm();
        }

        private void Update()
        {
            bool active = controller != null && controller.IsMatchActive;
            if (active && !_wasMatchActive) StartBgm();
            else if (!active && _wasMatchActive) StopBgm();
            _wasMatchActive = active;
        }

        public void PlaySfx(QuizBattleSfx sfx)
        {
            AudioClip clip = sfx switch
            {
                QuizBattleSfx.CardCatch => sfxCardCatch,
                QuizBattleSfx.AnswerCorrect => sfxAnswerCorrect,
                QuizBattleSfx.AnswerWrong => sfxAnswerWrong,
                QuizBattleSfx.UnitSpawn => sfxUnitSpawn,
                QuizBattleSfx.TurretUpgrade => sfxTurretUpgrade,
                QuizBattleSfx.AgeEvolve => sfxAgeEvolve,
                QuizBattleSfx.SpecialBarrage => sfxSpecialBarrage,
                QuizBattleSfx.Victory => sfxVictory,
                QuizBattleSfx.Defeat => sfxDefeat,
                _ => null
            };

            if (clip != null && sfxSource != null)
                sfxSource.PlayOneShot(clip, sfxVolume);
        }

        private void StartBgm()
        {
            if (bgmBattle == null) return;
            if (bgmSource == null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
                bgmSource.loop = true;
            }
            bgmSource.clip = bgmBattle;
            bgmSource.volume = bgmVolume;
            if (!bgmSource.isPlaying) bgmSource.Play();
        }

        private void StopBgm()
        {
            if (bgmSource != null && bgmSource.isPlaying) bgmSource.Stop();
        }

#if UNITY_EDITOR
        [ContextMenu("Auto-Fill Audio Clips (1-Click)")]
        private void AutoFillAudioInEditor()
        {
            UnityEditor.Undo.RecordObject(this, "Auto-Fill QuizBattle Audio");
            if (controller == null) controller = GetComponent<QuizBattleController>();
            bgmBattle = Resources.Load<AudioClip>("Audio/QuizBattle/bgm_quiz_battle");
            sfxCardCatch = Resources.Load<AudioClip>("Audio/QuizBattle/sfx_card_catch");
            sfxAnswerCorrect = Resources.Load<AudioClip>("Audio/QuizBattle/sfx_answer_correct");
            sfxAnswerWrong = Resources.Load<AudioClip>("Audio/QuizBattle/sfx_answer_wrong");
            sfxUnitSpawn = Resources.Load<AudioClip>("Audio/QuizBattle/sfx_unit_spawn");
            sfxTurretUpgrade = Resources.Load<AudioClip>("Audio/QuizBattle/sfx_turret_upgrade");
            sfxAgeEvolve = Resources.Load<AudioClip>("Audio/QuizBattle/sfx_age_evolve");
            sfxSpecialBarrage = Resources.Load<AudioClip>("Audio/QuizBattle/sfx_special_barrage");
            sfxVictory = Resources.Load<AudioClip>("Audio/QuizBattle/sfx_victory");
            sfxDefeat = Resources.Load<AudioClip>("Audio/QuizBattle/sfx_defeat");
            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log("[QuizBattleAudio] Filled all 10 audio clips into Inspector!");
        }
#endif
    }
}
