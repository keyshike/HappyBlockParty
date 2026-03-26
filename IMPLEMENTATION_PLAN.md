# 《块乐派对》分阶段实现计划

> **创建日期**: 2026-02-26  
> **对应技术设计版本**: v1.0

---

## 实现阶段总览

| 阶段 | 名称 | 目标 | 可调试内容 |
|------|------|------|------------|
| **Phase 1** | 基础框架 | 项目骨架 + 基础设施 | 事件系统、配置加载 |
| **Phase 2** | 网格与方块 | 网格系统 + 方块生成/显示 | 单方块显示、移动、旋转 |
| **Phase 3** | 核心玩法 | 下落 + 碰撞 + 消除 + 得分 | 完整单方块游戏循环 |
| **Phase 4** | 焦点系统 | 多方块 + 焦点切换 | 多方块同屏、Tab切换 |
| **Phase 5** | 互动系统 | SDK封装 + 礼物效果 | 模拟互动事件 |
| **Phase 6** | 完善优化 | UI/音效/特效/性能 | 完整游戏体验 |

---

## Phase 1: 基础框架搭建

### 目标
- 创建完整目录结构
- 实现基础设施层（事件系统、单例、工具类）
- 实现配置系统
- 创建场景搭建工具

### 交付物
```
Assets/_Project/
├── Scripts/
│   ├── Infrastructure/
│   │   ├── Events/
│   │   │   ├── EventDispatcher.cs      ✓ 事件分发器
│   │   │   ├── GameEvents.cs           ✓ 游戏事件定义
│   │   │   └── EventTypes.cs           ✓ 事件类型枚举
│   │   ├── Utils/
│   │   │   ├── Singleton.cs            ✓ 单例基类
│   │   │   └── MathUtils.cs            ✓ 数学工具
│   │   └── StateMachine/
│   │       ├── IState.cs               ✓ 状态接口
│   │       └── StateMachine.cs         ✓ 状态机
│   ├── Configuration/
│   │   ├── GameConfig.cs               ✓ 游戏配置
│   │   ├── BlockConfig.cs              ✓ 方块配置
│   │   └── ScoreConfig.cs              ✓ 得分配置
│   └── Editor/
│       └── SceneSetupEditor.cs         ✓ 场景搭建工具
├── Resources/
│   └── Configs/
│       └── GameConfig.json             ✓ 配置文件
```

### 验收标准
- [ ] Unity编译无错误
- [ ] 运行Editor菜单可创建基础场景结构
- [ ] EventDispatcher单元测试通过

---

## Phase 2: 网格与方块系统

### 目标
- 实现网格数据模型
- 实现7种方块形状定义
- 实现方块生成工厂（7-Bag算法）
- 实现方块视觉显示

### 交付物
```
Scripts/Core/
├── Models/
│   ├── Grid/
│   │   ├── GridModel.cs                ✓ 网格数据
│   │   ├── CellState.cs                ✓ 单元格状态
│   │   └── GridCoordinate.cs           ✓ 坐标结构
│   └── Block/
│       ├── BlockData.cs                ✓ 方块数据定义
│       ├── BlockShape.cs               ✓ 7种形状
│       ├── BlockInstance.cs            ✓ 运行时实例
│       ├── IBlockShape.cs              ✓ 扩展接口
│       └── BlockFactory.cs             ✓ 7-Bag工厂
├── Views/
│   └── Game/
│       ├── GridView.cs                 ✓ 网格渲染
│       └── BlockView.cs                ✓ 方块渲染
```

### 验收标准
- [ ] 可在场景中看到10列网格
- [ ] 按空格生成随机方块并显示
- [ ] 方块颜色与形状正确

---

## Phase 3: 核心玩法

### 目标
- 实现方块移动、旋转控制
- 实现碰撞检测 + 墙踢
- 实现方块下落 + 锁定
- 实现行消除 + 得分

### 交付物
```
Scripts/Core/
├── Systems/
│   ├── Input/
│   │   ├── InputManager.cs             ✓ 输入管理
│   │   └── InputConfig.cs              ✓ 输入配置
│   ├── Collision/
│   │   ├── CollisionDetector.cs        ✓ 碰撞检测
│   │   └── WallKickSystem.cs           ✓ 墙踢系统
│   └── Spawn/
│       ├── BlockSpawner.cs             ✓ 方块生成器
│       └── SpawnScheduler.cs           ✓ 生成调度
├── Presenters/
│   ├── GamePresenter.cs                ✓ 游戏主控
│   ├── BlockPresenter.cs               ✓ 方块控制
│   ├── ClearPresenter.cs               ✓ 消除逻辑
│   └── ScorePresenter.cs               ✓ 得分计算
├── Models/
│   └── Score/
│       ├── ScoreModel.cs               ✓ 得分数据
│       └── ComboData.cs                ✓ 连击数据
├── Views/
│   ├── Game/
│   │   └── GhostView.cs                ✓ 幽灵方块
│   └── UI/
│       ├── HUDView.cs                  ✓ HUD总控
│       └── ScoreDisplay.cs             ✓ 得分显示
```

### 验收标准
- [ ] WASD/方向键控制方块移动
- [ ] 方块自动下落并锁定
- [ ] 满行自动消除
- [ ] 得分正确累计显示

---

## Phase 4: 焦点系统

### 目标
- 实现多方块同时下落
- 实现焦点自动切换
- 实现Tab手动切换焦点
- 实现焦点视觉反馈

### 交付物
```
Scripts/Core/
├── Systems/
│   └── Focus/
│       ├── FocusManager.cs             ✓ 焦点管理
│       └── FocusQueue.cs               ✓ 焦点队列
├── Presenters/
│   └── FocusPresenter.cs               ✓ 焦点控制
├── Views/
│   └── UI/
│       └── FocusQueueUI.cs             ✓ 焦点队列UI
```

### 验收标准
- [ ] 同屏最多5个方块同时下落
- [ ] 只能操作焦点方块（金色边框）
- [ ] Tab键切换焦点
- [ ] 非焦点方块垂直下落，透明度降低

---

## Phase 5: 互动系统

### 目标
- 实现SDK接口封装层
- 实现派别系统
- 实现7级礼物效果
- 实现弹幕关键词触发

### 交付物
```
Scripts/Interaction/
├── SDK/
│   ├── IDouyinSDK.cs                   ✓ SDK接口
│   ├── DouyinSDKWrapper.cs             ✓ SDK封装
│   ├── MockDouyinSDK.cs                ✓ 模拟SDK（调试用）
│   └── DouyinEventData.cs              ✓ 事件数据
├── Handlers/
│   ├── GiftHandler.cs                  ✓ 礼物处理
│   ├── CommentHandler.cs               ✓ 评论处理
│   ├── LikeHandler.cs                  ✓ 点赞处理
│   └── KeywordDetector.cs              ✓ 关键词检测
├── Effects/
│   ├── IGiftEffect.cs                  ✓ 效果接口
│   ├── EffectManager.cs                ✓ 效果管理
│   ├── ParameterModifier.cs            ✓ 参数修改
│   ├── ReverseControlEffect.cs         ✓ 左右颠倒
│   ├── FogEffect.cs                    ✓ 迷雾效果
│   ├── ClearColumnsEffect.cs           ✓ 清除列
│   ├── BombEffect.cs                   ✓ 炸弹效果
│   └── GunEffect.cs                    ✓ 机枪效果
├── Faction/
│   ├── FactionManager.cs               ✓ 派别管理
│   ├── FactionType.cs                  ✓ 派别枚举
│   └── UserFactionTracker.cs           ✓ 用户追踪
├── Views/
│   └── UI/
│       ├── FactionDisplay.cs           ✓ 派别显示
│       └── InteractionFeedback.cs      ✓ 互动消息
```

### 验收标准
- [ ] 模拟礼物事件触发对应效果
- [ ] 左右颠倒效果正常工作
- [ ] 迷雾效果正常显示/消失
- [ ] 派别人数正确统计

---

## Phase 6: 完善优化

### 目标
- 完整UI界面（主菜单、结算、暂停）
- 音效与BGM
- 视觉特效
- 性能优化
- 难度递增系统

### 交付物
```
Scripts/
├── Core/
│   ├── Presenters/
│   │   ├── DifficultyPresenter.cs      ✓ 难度控制
│   │   └── CameraPresenter.cs          ✓ 摄像机
│   └── Views/
│       ├── UI/
│       │   ├── MainMenuView.cs         ✓ 主菜单
│       │   ├── ResultView.cs           ✓ 结算界面
│       │   └── PauseMenuView.cs        ✓ 暂停菜单
│       └── Effects/
│           ├── ClearEffectView.cs      ✓ 消除特效
│           └── ParticleController.cs   ✓ 粒子控制
├── Infrastructure/
│   ├── Audio/
│   │   ├── AudioManager.cs             ✓ 音频管理
│   │   └── SFXController.cs            ✓ 音效控制
│   ├── Pool/
│   │   ├── ObjectPool.cs               ✓ 对象池
│   │   └── BlockPool.cs                ✓ 方块池
│   └── StateMachine/
│       ├── MainMenuState.cs            ✓ 主菜单状态
│       ├── PlayingState.cs             ✓ 游戏状态
│       └── GameOverState.cs            ✓ 结束状态
```

### 验收标准
- [ ] 完整游戏流程可玩
- [ ] 音效正常播放
- [ ] 特效流畅
- [ ] 60FPS稳定

---

## 当前进度

| 阶段 | 状态 | 完成度 |
|------|------|--------|
| Phase 1 | 待开始 | 0% |
| Phase 2 | - | 0% |
| Phase 3 | - | 0% |
| Phase 4 | - | 0% |
| Phase 5 | - | 0% |
| Phase 6 | - | 0% |

---

## 下一步行动

**Phase 1 任务清单:**
1. 创建项目目录结构
2. 实现 EventDispatcher.cs
3. 实现 Singleton.cs
4. 实现 GameConfig.cs + JSON配置
5. 实现 SceneSetupEditor.cs
6. 测试验证
