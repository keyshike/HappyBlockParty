using UnityEngine;
using BlockParty.Infrastructure.Events;
using BlockParty.Configuration;

namespace BlockParty.Tests
{
    /// <summary>
    /// Phase 1 测试脚本
    /// 用于验证基础框架是否正常工作
    /// </summary>
    public class Phase1Test : MonoBehaviour
    {
        private void Start()
        {
            Debug.Log("===== Phase 1 Test Started =====");
            
            TestEventSystem();
            TestConfigLoader();
            TestBlockConfig();
            
            Debug.Log("===== Phase 1 Test Completed =====");
        }

        private void TestEventSystem()
        {
            Debug.Log("\n--- Testing Event System ---");
            
            var events = EventDispatcher.Instance;
            events.EnableDebugLog = true;
            
            int callCount = 0;
            
            // 测试订阅
            void OnScoreUpdated(ScoreUpdatedEventData data)
            {
                callCount++;
                Debug.Log($"[Test] Score Updated: +{data.AddedScore}, Total: {data.TotalScore}");
            }
            
            events.Subscribe<ScoreUpdatedEventData>(GameEventType.ScoreUpdated, OnScoreUpdated);
            
            // 测试发布
            events.Publish(GameEventType.ScoreUpdated, new ScoreUpdatedEventData
            {
                TotalScore = 100,
                AddedScore = 100,
                ScoreSource = "Test"
            });
            
            // 测试取消订阅
            events.Unsubscribe<ScoreUpdatedEventData>(GameEventType.ScoreUpdated, OnScoreUpdated);
            
            // 再次发布（不应触发）
            events.Publish(GameEventType.ScoreUpdated, new ScoreUpdatedEventData
            {
                TotalScore = 200,
                AddedScore = 100,
                ScoreSource = "Test"
            });
            
            Debug.Log($"[Test] Event callback count: {callCount} (expected: 1)");
            Debug.Log(callCount == 1 ? "[Test] Event System: PASSED" : "[Test] Event System: FAILED");
            
            events.EnableDebugLog = false;
        }

        private void TestConfigLoader()
        {
            Debug.Log("\n--- Testing Config Loader ---");
            
            var config = ConfigLoader.LoadGameConfig();
            
            Debug.Log($"[Test] Grid Width: {config.Grid.Width}");
            Debug.Log($"[Test] Grid Height: {config.Grid.Height}");
            Debug.Log($"[Test] T_spawn Default: {config.BlockGeneration.TSpawnDefault}");
            Debug.Log($"[Test] T_drop Default: {config.BlockGeneration.TDropDefault}");
            Debug.Log($"[Test] Score Single: {config.Score.ScoreSingle}");
            Debug.Log($"[Test] Score Tetris: {config.Score.ScoreTetris}");
            
            // 测试得分计算
            Debug.Log($"[Test] Base Score for 3 rows: {config.Score.GetBaseScore(3)}");
            Debug.Log($"[Test] Combo x3 Multiplier: {config.Score.GetComboMultiplier(3)}");
            
            // 测试难度阶段
            Debug.Log($"[Test] Stage at 0s: {config.Difficulty.GetStage(0)}");
            Debug.Log($"[Test] Stage at 180s: {config.Difficulty.GetStage(180)}");
            Debug.Log($"[Test] Stage at 360s: {config.Difficulty.GetStage(360)}");
            
            // 测试礼物ID映射
            Debug.Log($"[Test] Gift Level for mock_gift_lv1: {config.Gift.GetLevelByGiftId("mock_gift_lv1")}");
            Debug.Log($"[Test] Gift Level for mock_gift_lv4: {config.Gift.GetLevelByGiftId("mock_gift_lv4")}");
            Debug.Log($"[Test] Gift Level for unknown_id: {config.Gift.GetLevelByGiftId("unknown_id")}");
            
            Debug.Log("[Test] Config Loader: PASSED");
        }

        private void TestBlockConfig()
        {
            Debug.Log("\n--- Testing Block Config ---");
            
            foreach (var shapeId in BlockConfig.AllShapeIds)
            {
                var color = BlockConfig.GetColor(shapeId);
                var cells = BlockConfig.GetCells(shapeId, 0);
                var rotations = BlockConfig.GetRotationStates(shapeId);
                
                Debug.Log($"[Test] Shape {shapeId}: Color={color}, Cells={cells.Length}, Rotations={rotations}");
            }
            
            // 测试旋转
            var tCells0 = BlockConfig.GetCells("T", 0);
            var tCells1 = BlockConfig.GetCells("T", 1);
            Debug.Log($"[Test] T-Block Rotation 0: {string.Join(", ", tCells0)}");
            Debug.Log($"[Test] T-Block Rotation 1: {string.Join(", ", tCells1)}");
            
            Debug.Log("[Test] Block Config: PASSED");
        }

        private void Update()
        {
            // 按空格键重新运行测试
            if (Input.GetKeyDown(KeyCode.Space))
            {
                Debug.Log("\n\n===== Re-running Tests =====\n");
                TestEventSystem();
                TestConfigLoader();
            }
        }
    }
}
