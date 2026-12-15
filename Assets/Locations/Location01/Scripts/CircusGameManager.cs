using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace CircusKosmos
{
    public class CircusGameManager : MonoBehaviour
    {
        [Header("Компоненты игры")]
        [SerializeField] private CircusCatcherController catcher;
        [SerializeField] private List<CircusLane> lanes;

        [Header("UI Счёт и Жизни")]
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private GameObject[] missIcons;
        [SerializeField] private GameObject gameOverPanel;

        [Header("Баланс (Электроника ИМ-02)")]
        [SerializeField] private float initialTickInterval = 0.8f;
        [SerializeField] private float minTickInterval = 0.25f;
        [SerializeField] private float speedUpPerPoint = 0.01f;
        [SerializeField] private int spawnEveryNTicks = 2;

        public int Score { get; private set; }
        public int Misses { get; private set; }
        public bool IsPlaying { get; private set; }

        public event Action OnGameStarted;
        public event Action<int> OnGameOver;

        private float currentTickInterval;
        private float tickTimer;
        private int tickCounter;

        private void OnEnable()
        {
            foreach (var lane in lanes)
            {
                if (lane != null)
                    lane.OnPinReachedEnd += HandlePinReachedEnd;
            }
        }

        private void OnDisable()
        {
            foreach (var lane in lanes)
            {
                if (lane != null)
                    lane.OnPinReachedEnd -= HandlePinReachedEnd;
            }
        }

        private void Start()
        {
            StartGame();
        }

        public void StartGame()
        {
            Score = 0;
            Misses = 0;
            currentTickInterval = initialTickInterval;
            tickTimer = 0f;
            tickCounter = 0;
            IsPlaying = true;

            if (gameOverPanel != null) gameOverPanel.SetActive(false);

            foreach (var lane in lanes)
            {
                if (lane != null) lane.ClearLane();
            }

            UpdateUI();
            SpawnRandomPin();
            OnGameStarted?.Invoke();
        }

        private void Update()
        {
            if (!IsPlaying) return;

            tickTimer += Time.deltaTime;
            if (tickTimer >= currentTickInterval)
            {
                tickTimer -= currentTickInterval;
                ProcessTick();
            }
        }

        private void ProcessTick()
        {
            foreach (var lane in lanes)
            {
                if (lane != null) lane.AdvanceStep();
            }

            if (!IsPlaying) return;

            tickCounter++;
            if (tickCounter >= spawnEveryNTicks)
            {
                tickCounter = 0;
                SpawnRandomPin();
            }
        }

        private void SpawnRandomPin()
        {
            if (lanes == null || lanes.Count == 0) return;
            int randomIndex = UnityEngine.Random.Range(0, lanes.Count);
            lanes[randomIndex]?.SpawnPin();
        }

        private void HandlePinReachedEnd(CircusPosition pinPosition)
        {
            if (!IsPlaying) return;

            if (catcher != null && catcher.CurrentPosition == pinPosition)
            {
                Score++;
                currentTickInterval = Mathf.Max(minTickInterval, initialTickInterval - Score * speedUpPerPoint);
                UpdateUI();
            }
            else
            {
                Misses++;
                UpdateUI();

                if (Misses >= 3)
                {
                    EndGame();
                }
            }
        }

        private void EndGame()
        {
            IsPlaying = false;
            if (gameOverPanel != null) gameOverPanel.SetActive(true);
            OnGameOver?.Invoke(Score);
        }

        private void UpdateUI()
        {
            if (scoreText != null)
                scoreText.text = Score.ToString("D3");

            if (missIcons != null)
            {
                for (int i = 0; i < missIcons.Length; i++)
                {
                    if (missIcons[i] != null)
                        missIcons[i].SetActive(i < Misses);
                }
            }
        }

        public void CloseMinigame()
        {
            IsPlaying = false;
            gameObject.SetActive(false);
        }
    }
}