using System.Collections.Generic;
using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 波次导演：战前补给 → 战斗 → 结算 → 下一波。
    /// 评级不给玩家看数字，只决定下一波补给卡的品质档位。
    /// 三波打完即结算结束；加波次只在 WaveTable 资产里加一行。
    /// 结束条件：配额出完且场上清空（延迟 emptyGrace）优先，duration 到时兜底。
    /// </summary>
    public class WaveDirector : MonoBehaviour
    {
        enum State { Idle, CardSelect, Combat, Finished }

        [Header("数据")]
        [SerializeField] WaveTable waveTable;
        [SerializeField] CardPool cardPool;

        [Header("场景引用")]
        [SerializeField] PlayerController player;
        [SerializeField] AutoWeapon weapon;
        [SerializeField] EnemySpawner spawner;

        [Header("评级阈值")]
        [SerializeField] float sThreshold = 0.85f;
        [SerializeField] float aThreshold = 0.70f;
        [SerializeField] float bThreshold = 0.55f;

        State _state = State.Idle;
        int _waveIndex;          // 0 基
        float _timer;
        float _emptyTime;
        int _killsAtWaveStart;
        CardRarity _nextRarity = CardRarity.B;   // 第一波用基准品质

        readonly List<CardConfig> _offers = new List<CardConfig>(3);

        string _eventText = "";
        float _eventLeft;

        public CardRarity LastRating { get; private set; }
        public int WaveNumber { get { return _waveIndex + 1; } }
        public float WaveTimeLeft { get { return Mathf.Max(0f, CurrentWaveDuration - _timer); } }
        public bool IsCardSelect { get { return _state == State.CardSelect; } }
        public bool IsFinished { get { return _state == State.Finished; } }
        public int OfferCount { get { return _offers.Count; } }
        public string EventText { get { return _eventText; } }
        public float EventAlpha { get { return Mathf.Clamp01(_eventLeft / 0.6f); } }

        float CurrentWaveDuration
        {
            get
            {
                var w = waveTable != null ? waveTable.Get(_waveIndex) : null;
                return w != null ? w.duration : 30f;
            }
        }

        void Awake()
        {
            if (player == null) player = FindObjectOfType<PlayerController>();
            if (weapon == null) weapon = FindObjectOfType<AutoWeapon>();
            if (spawner == null) spawner = FindObjectOfType<EnemySpawner>();
        }

        void Start()
        {
            ResetRun();
        }

        void Update()
        {
            if (GameManager.I != null && GameManager.I.IsOver) return;

            if (_eventLeft > 0f) _eventLeft -= Time.unscaledDeltaTime;

            if (_state != State.Combat) return;

            _timer += Time.deltaTime;
            if (_timer >= CurrentWaveDuration)
            {
                EndWave();
                return;
            }

            var wave = waveTable != null ? waveTable.Get(_waveIndex) : null;
            if (wave != null && wave.endWhenArenaEmpty && spawner != null
                && spawner.IsQuotaDrained && Enemy.Alive == 0)
            {
                _emptyTime += Time.deltaTime;
                if (_emptyTime >= Mathf.Max(0f, wave.emptyGrace)) EndWave();
            }
            else
            {
                _emptyTime = 0f;
            }
        }

        void ShowEvent(string text)
        {
            _eventText = text;
            _eventLeft = 2.5f;
        }

        void ClearArena()
        {
            if (spawner != null) spawner.ReleaseAll();
            if (weapon != null) weapon.ReleaseAll();
        }

        void BeginWave()
        {
            var wave = waveTable != null ? waveTable.Get(_waveIndex) : null;
            if (wave == null)
            {
                Finish();
                return;
            }

            ClearArena();

            // 难度倍率
            Enemy.RuntimeHpMul = wave.enemyHpMul;
            Enemy.RuntimeSpeedMul = wave.enemySpeedMul;

            if (spawner != null)
            {
                spawner.ApplyWave(wave);
                spawner.StopSpawning();
            }

            _killsAtWaveStart = GameManager.I != null ? GameManager.I.Kills : 0;
            _emptyTime = 0f;
            ShowEvent("第 " + WaveNumber + " 波");
            OpenCardSelection();
        }

        /// <summary>从第一波重新开始，清空上一局状态与补给卡加成。</summary>
        public void ResetRun()
        {
            _state = State.Idle;
            _waveIndex = 0;
            _timer = 0f;
            _emptyTime = 0f;
            _killsAtWaveStart = 0;
            _nextRarity = CardRarity.B;
            LastRating = CardRarity.B;
            _offers.Clear();
            _eventLeft = 0f;
            Time.timeScale = 1f;
            BeginWave();
        }

        void OpenCardSelection()
        {
            if (cardPool != null) cardPool.Draw(_nextRarity, 3, _offers);
            else _offers.Clear();

            // 卡池缺档时不能把玩家困在无法选择的界面。
            if (_offers.Count == 0)
            {
                Debug.LogWarning("[Overrun] 当前品质没有可用补给卡，本波直接开始");
                StartCombat();
                return;
            }

            _state = State.CardSelect;
            Time.timeScale = 0f;
        }

        void StartCombat()
        {
            Time.timeScale = 1f;
            _state = State.Combat;
            _timer = 0f;
            _emptyTime = 0f;
            if (SfxSystem.I != null) SfxSystem.I.PlayWaveStart();
            if (spawner != null) spawner.RestartSpawn();
        }

        public CardConfig GetOffer(int index)
        {
            return index >= 0 && index < _offers.Count ? _offers[index] : null;
        }

        public void PickCard(int index)
        {
            if (_state != State.CardSelect) return;
            if (index < 0 || index >= _offers.Count) return;

            Apply(_offers[index]);
            _offers.Clear();
            if (SfxSystem.I != null) SfxSystem.I.PlayCardPick();
            StartCombat();
        }

        void Apply(CardConfig card)
        {
            if (card == null) return;

            if (weapon != null)
            {
                weapon.MultiplyDamage(card.damageMul);
                weapon.MultiplyFireRate(card.fireRateMul);
                weapon.MultiplyRange(card.rangeMul);
            }
            if (player != null)
            {
                player.MultiplyMoveSpeed(card.moveSpeedMul);
                if (card.healPercent > 0f) player.Heal(card.healPercent);
            }

            Debug.Log("[Overrun] 战前补给：" + card.title + "（" + card.rarity + "）");
        }

        void EndWave()
        {
            var wave = waveTable.Get(_waveIndex);
            int kills = (GameManager.I != null ? GameManager.I.Kills : 0) - _killsAtWaveStart;
            int quota = wave != null ? wave.TotalQuota : 0;

            float killScore = quota > 0 ? Mathf.Clamp01(kills / (float)quota) : 1f;
            float hpScore = player != null && player.MaxHp > 0f ? Mathf.Clamp01(player.Hp / player.MaxHp) : 0f;
            float score = killScore * 0.5f + hpScore * 0.5f;

            LastRating = ToRarity(score);
            _nextRarity = LastRating;
            ShowEvent("第 " + WaveNumber + " 波结束");

            Debug.Log("[Overrun] 第 " + WaveNumber + " 波结束 击杀 " + kills + "/" + quota
                      + " 评分 " + score.ToString("0.00") + " 档位 " + LastRating);

            _waveIndex++;
            if (waveTable.Get(_waveIndex) == null) Finish();
            else
            {
                // 最后一波由通关音收束，不叠波次结束音
                if (SfxSystem.I != null) SfxSystem.I.PlayWaveClear();
                BeginWave();
            }
        }

        CardRarity ToRarity(float score)
        {
            if (score >= sThreshold) return CardRarity.S;
            if (score >= aThreshold) return CardRarity.A;
            if (score >= bThreshold) return CardRarity.B;
            return CardRarity.C;
        }

        void Finish()
        {
            _state = State.Finished;
            _offers.Clear();
            if (spawner != null) spawner.StopSpawning();

            if (GameManager.I != null)
                GameManager.I.CompleteRun();
            else
                Time.timeScale = 1f;
        }

        public static Color RarityColor(CardRarity rarity)
        {
            switch (rarity)
            {
                case CardRarity.S: return new Color(1f, 0.78f, 0.28f);   // 金
                case CardRarity.A: return new Color(0.72f, 0.45f, 1f);   // 紫
                case CardRarity.B: return new Color(0.38f, 0.68f, 1f);   // 蓝
                default: return new Color(0.62f, 0.62f, 0.62f);          // 灰
            }
        }
    }
}
