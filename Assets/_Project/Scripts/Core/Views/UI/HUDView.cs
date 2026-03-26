using UnityEngine;
using UnityEngine.UI;
using BlockParty.Infrastructure.Events;

namespace BlockParty.Core.Views.UI
{
    /// <summary>
    /// HUD总控视图
    /// 管理游戏中的所有UI元素
    /// </summary>
    public class HUDView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ScoreDisplay _scoreDisplay;

        private Text _gameStateText;
        private Text _nextBlockText;
        private Text _timerText;
        private EventDispatcher _events;

        private float _gameStartTime;
        private bool _isActive;
        private int _totalRowsCleared;

        private void Awake()
        {
            _events = EventDispatcher.Instance;
            CreateUI();
        }

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void CreateUI()
        {
            // 确保有ScoreDisplay组件
            if (_scoreDisplay == null)
            {
                var scorePanel = new GameObject("ScorePanel");
                scorePanel.transform.SetParent(transform, false);

                var rect = scorePanel.AddComponent<RectTransform>();
                rect.anchorMin = new Vector2(0, 0.45f);
                rect.anchorMax = new Vector2(0.25f, 0.88f);
                rect.offsetMin = new Vector2(10, 0);
                rect.offsetMax = Vector2.zero;

                _scoreDisplay = scorePanel.AddComponent<ScoreDisplay>();
            }

            // 游戏状态文字
            var stateObj = new GameObject("GameStateText");
            stateObj.transform.SetParent(transform, false);
            var stateRect = stateObj.AddComponent<RectTransform>();
            stateRect.anchorMin = new Vector2(0.3f, 0.9f);
            stateRect.anchorMax = new Vector2(0.7f, 1f);
            stateRect.offsetMin = Vector2.zero;
            stateRect.offsetMax = Vector2.zero;
            _gameStateText = stateObj.AddComponent<Text>();
            _gameStateText.font = FontLoader.Title;
            _gameStateText.fontSize = FontLoader.GetFontSize(FontUsage.Heading);
            _gameStateText.color = Color.white;
            _gameStateText.alignment = TextAnchor.MiddleCenter;
            _gameStateText.text = "";

            // 计时器
            var timerObj = new GameObject("TimerText");
            timerObj.transform.SetParent(transform, false);
            var timerRect = timerObj.AddComponent<RectTransform>();
            timerRect.anchorMin = new Vector2(0.7f, 0.9f);
            timerRect.anchorMax = new Vector2(1f, 1f);
            timerRect.offsetMin = Vector2.zero;
            timerRect.offsetMax = Vector2.zero;
            _timerText = timerObj.AddComponent<Text>();
            _timerText.font = FontLoader.Bold;
            _timerText.fontSize = FontLoader.GetFontSize(FontUsage.Body);
            _timerText.color = Color.white;
            _timerText.alignment = TextAnchor.MiddleCenter;
        }

        private void Update()
        {
            if (_isActive)
            {
                float elapsed = Time.time - _gameStartTime;
                int minutes = (int)(elapsed / 60);
                int seconds = (int)(elapsed % 60);
                _timerText.text = $"{minutes:D2}:{seconds:D2}";
            }
        }

        private void SubscribeEvents()
        {
            _events.Subscribe<ScoreUpdatedEventData>(GameEventType.ScoreUpdated, OnScoreUpdated);
            _events.Subscribe<RowsClearedEventData>(GameEventType.RowsCleared, OnRowsCleared);
            _events.Subscribe<ComboUpdatedEventData>(GameEventType.ComboUpdated, OnComboUpdated);
            _events.Subscribe<HeightUpdatedEventData>(GameEventType.HeightUpdated, OnHeightUpdated);
            _events.Subscribe(GameEventType.ComboBroken, OnComboBroken);
            _events.Subscribe(GameEventType.GameStarted, OnGameStarted);
            _events.Subscribe<GameOverEventData>(GameEventType.GameOver, OnGameOver);
            _events.Subscribe<MilestoneReachedEventData>(GameEventType.MilestoneReached, OnMilestone);
        }

        private void UnsubscribeEvents()
        {
            _events.Unsubscribe<ScoreUpdatedEventData>(GameEventType.ScoreUpdated, OnScoreUpdated);
            _events.Unsubscribe<RowsClearedEventData>(GameEventType.RowsCleared, OnRowsCleared);
            _events.Unsubscribe<ComboUpdatedEventData>(GameEventType.ComboUpdated, OnComboUpdated);
            _events.Unsubscribe<HeightUpdatedEventData>(GameEventType.HeightUpdated, OnHeightUpdated);
            _events.Unsubscribe(GameEventType.ComboBroken, OnComboBroken);
            _events.Unsubscribe(GameEventType.GameStarted, OnGameStarted);
            _events.Unsubscribe<GameOverEventData>(GameEventType.GameOver, OnGameOver);
            _events.Unsubscribe<MilestoneReachedEventData>(GameEventType.MilestoneReached, OnMilestone);
        }

        #region Event Handlers

        private void OnGameStarted()
        {
            _isActive = true;
            _gameStartTime = Time.time;
            _scoreDisplay?.ResetDisplay();
            _gameStateText.text = "Playing";
            _gameStateText.color = Color.green;
        }

        private void OnGameOver(GameOverEventData data)
        {
            _isActive = false;
            _gameStateText.text = $"Game Over\n{data.FailureReason}\nFinal Score: {data.FinalScore}";
            _gameStateText.color = Color.red;
        }

        private void OnScoreUpdated(ScoreUpdatedEventData data)
        {
            _scoreDisplay?.UpdateScore(data.TotalScore);
        }

        private void OnRowsCleared(RowsClearedEventData data)
        {
            _totalRowsCleared += data.RowCount;
            _scoreDisplay?.UpdateRows(_totalRowsCleared);
        }

        private void OnComboUpdated(ComboUpdatedEventData data)
        {
            _scoreDisplay?.UpdateCombo(data.ComboCount, data.Multiplier);
        }

        private void OnHeightUpdated(HeightUpdatedEventData data)
        {
            _scoreDisplay?.UpdateHeight(data.CurrentHeight);
        }

        private void OnComboBroken()
        {
            _scoreDisplay?.ClearCombo();
        }

        private void OnMilestone(MilestoneReachedEventData data)
        {
            _gameStateText.text = $"Milestone: {data.MilestoneName}!";
            _gameStateText.color = Color.yellow;
        }

        #endregion
    }
}
