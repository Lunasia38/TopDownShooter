# AI 生产用技术文档 — 第二期：UI 系统 + 拖拽交互 + 快捷栏使用逻辑

本文档面向 AI 编程助手，提供实现"背包UI、拖拽交互、快捷栏使用逻辑、道具读条、世界物品丢弃"所需的完整技术规格。基于第一期已实现的数据层，本期聚焦 UI 表现层与交互逻辑。

---

## 一、概述与边界定义

### 1.1 第二期目标

在第一期数据层基础上，实现完整的背包UI交互系统、快捷栏使用逻辑、道具读条机制和世界物品丢弃。

### 1.2 第二期交付物

| 交付物 | 说明 |
|--------|------|
| 背包UI面板 | 装备栏(2格) + 常规储存箱(15格) + 安全箱(4格)，支持拖拽整理 |
| 仓库UI面板 | 100格可滚动，与背包左右分栏显示（藏身处） |
| 快捷栏UI | 4格HUD，显示绑定道具图标+数量，失效置灰 |
| 拖拽交互系统 | 格子间拖拽移动/交换，跨容器拖拽，拖拽幽灵图标 |
| 快捷栏绑定 | 拖拽可使用道具到快捷栏槽位完成绑定，拖出/右键清空解绑 |
| 道具读条 | deltaTime驱动，允许移动/受伤，切换武器打断，背包打开暂停 |
| 道具效果执行 | 读条完成后触发效果（Heal/ThrowDamage/BuffSpeed） |
| 世界物品丢弃 | 右键菜单丢弃，堆叠弹出数量选择，生成WorldItem |
| 暂停管理 | 关卡内打开背包暂停游戏(timeScale=0)，关闭恢复 |
| 溢出暂存区UI | 溢出格特殊边框/颜色标识 |
| 满容提示 | 拾取失败时屏幕中央红色提示文本 |

### 1.3 第二期不做

| 不做 | 归属 |
|------|------|
| 交易界面 | 第三期 |
| 升级界面 | 第三期 |
| 关卡选择界面 | 第三期 |
| 撤离点UI/撤离读条 | 第四期 |
| 出生点/关卡流程 | 第四期 |
| 交易锁定状态 | 第三期 |

### 1.4 需求决策记录（延续第一期）

| 决策项 | 结论 |
|--------|------|
| 货币设计 | 背包物品，进格子 |
| 条件撤离点提交物品 | 不退还 |
| 交易期间背包操作 | 允许自由整理 |
| 道具读条计时器 | `Time.deltaTime`（游戏时间），背包打开自动暂停 |
| 撤离读条计时器 | `Time.unscaledDeltaTime`（真实时间），背包打开不影响（第四期实现） |
| Canvas模式 | Screen Space - Overlay |
| UI框架 | UGUI（非UI Toolkit） |
| 拖拽方案 | IBeginDragHandler/IDragHandler/IEndDragHandler/IDropHandler四接口 |

---

## 二、命名规范（延续第一期）

| 类别 | 规范 | 示例 |
|------|------|------|
| UI组件类 | PascalCase + UI后缀 | `InventorySlotUI`, `QuickBarSlotUI` |
| UI面板类 | PascalCase + PanelUI后缀 | `BackpackPanelUI`, `WarehousePanelUI` |
| UI管理器 | PascalCase + UIManager后缀 | `BackpackUIManager` |
| 预制体名 | PascalCase | `InventorySlotUI.prefab` |
| Canvas对象名 | PascalCase | `BackpackCanvas`, `HUDCanvas` |
| 私有UI引用 | 下划线前缀 + camelCase | `_iconImage`, `_countText` |
| 事件方法 | On + 事件名 | `OnSlotChanged`, `OnDragBegin` |

### 变量名与需求文档术语对照（新增UI相关）

| 需求文档术语 | 代码变量名 | 说明 |
|-------------|-----------|------|
| 格子UI | `InventorySlotUI` | 单个格子UI组件 |
| 拖拽幽灵 | `_dragGhost` | 拖拽时跟随鼠标的半透明图标 |
| 丢弃区 | `DiscardZoneUI` | 拖拽丢弃的目标区域 |
| 数量选择面板 | `AmountSelectPanelUI` | 堆叠丢弃时的数量输入面板 |
| 满容提示 | `_fullBagHint` | 背包已满提示文本 |
| 失效状态 | `IsExpired` | 快捷栏绑定物品数量为0 |
| 溢出格 | `isOverflow` | 溢出暂存区格子的UI标识 |
| 道具读条 | `ItemUseProgressBar` | 道具使用进度条组件 |
| 世界物品 | `WorldItem` | 关卡内丢弃生成的可拾取实体 |

---

## 三、UI架构总览

### 3.1 Canvas 组织结构

```
场景中存在两个常驻 Canvas：

HUDCanvas (Screen Space - Overlay, Sorting Order: 0)
├── HealthBar              — 血条（现有Health组件事件驱动）
├── QuickBarPanel          — 快捷栏（4格）
├── FullBagHint            — 满容提示（默认隐藏）
└── ItemUseProgressBar     — 道具读条（默认隐藏）

BackpackCanvas (Screen Space - Overlay, Sorting Order: 100)
├── BackgroundDim          — 全屏半透明遮罩 (Image, alpha=0.6)
├── BackpackPanel          — 背包面板
│   ├── EquipmentSection   — 装备栏区域
│   │   └── EquipmentSlots — 2个 InventorySlotUI
│   ├── NormalStorageSection — 常规储存箱区域
│   │   ├── ScrollRect     — 可滚动容器
│   │   └── Content        — GridLayoutGroup 排列格子
│   └── SafeBoxSection     — 安全箱区域
│       └── SafeBoxSlots   — 4个 InventorySlotUI
├── WarehousePanel         — 仓库面板（藏身处时显示）
│   └── ScrollRect + Content — 100格可滚动
├── DiscardZone            — 丢弃区（拖拽目标）
├── AmountSelectPanel      — 数量选择面板（默认隐藏）
├── TooltipPanel           — 物品详情悬浮提示（默认隐藏）
└── ContextMenuPanel       — 右键菜单（默认隐藏）
```

### 3.2 UI管理器层级

```
BackpackUIManager (MonoBehaviour, 挂在 BackpackCanvas 上)
├── 管理 BackpackPanel / WarehousePanel 的显示/隐藏
├── 管理 Tab 键暂停逻辑
├── 管理 DragGhost 的创建/销毁
├── 转发 InventoryManager 事件到各子面板
└── 管理丢弃/数量选择/右键菜单等交互

QuickBarUIManager (MonoBehaviour, 挂在 HUDCanvas 的 QuickBarPanel 上)
├── 管理4个 QuickBarSlotUI 的刷新
├── 处理快捷栏按键输入（3/4/5/6）
└── 触发道具使用逻辑
```

### 3.3 事件驱动架构

```
InventoryManager.SlotChanged ──→ BackpackUIManager.OnSlotChanged
                                → BackpackPanelUI.RefreshSlot
                                → QuickBarUIManager.CheckExpireState

InventoryManager.GridResized ──→ BackpackUIManager.OnGridResized
                                → BackpackPanelUI.RebuildGrid

InventoryManager.QuickBarChanged ──→ QuickBarUIManager.OnQuickBarChanged
                                    → QuickBarSlotUI.Refresh

Health.Damaged ──→ HUDHealthBar.OnDamaged
Health.Died   ──→ HUDHealthBar.OnDied
```

**核心原则：UI层只订阅事件+转发用户输入，不包含业务逻辑。**

---

## 四、格子UI组件

### 4.1 文件: `InventorySlotUI.cs`

单个格子UI组件，支持拖拽、右键菜单、悬浮提示。

```csharp
[RequireComponent(typeof(Image))]
public class InventorySlotUI : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler,
    IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TMPro.TextMeshProUGUI countText;
    [SerializeField] private Image borderImage;
    [SerializeField] private Color overflowBorderColor = new Color(1f, 0.3f, 0.3f);
    [SerializeField] private Color normalBorderColor = new Color(0.5f, 0.5f, 0.5f);

    private InventoryGridType _gridType;
    private int _slotIndex;
    private bool _isOverflow;

    public InventoryGridType GridType => _gridType;
    public int SlotIndex => _slotIndex;
    public bool IsEmpty => iconImage.sprite == null || !iconImage.enabled;
```

#### 4.1.1 初始化与刷新

**Initialize(InventoryGridType gridType, int slotIndex)**

```
1. _gridType = gridType
2. _slotIndex = slotIndex
3. 缓存组件引用（iconImage, countText, borderImage）
4. 初始状态：iconImage.enabled = false, countText.text = ""
```

**Refresh(InventorySlotData data)**

```
1. 若 data 为 null 或 itemID 为空：
   a. iconImage.enabled = false
   b. iconImage.sprite = null
   c. countText.text = ""
   d. 恢复 normalBorderColor
   e. return

2. 从 InventoryManager 获取 ItemDefinition
3. iconImage.sprite = def.icon
4. iconImage.enabled = true
5. countText.text = data.count > 1 ? data.count.ToString() : ""
6. 若 data.isOverflow → borderImage.color = overflowBorderColor
7. 否则 → borderImage.color = normalBorderColor
8. _isOverflow = data.isOverflow
```

#### 4.1.2 拖拽逻辑

**静态共享状态（所有 InventorySlotUI 共享）**

```csharp
private static InventorySlotUI _dragSource;
private static GameObject _dragGhost;
```

**OnBeginDrag(PointerEventData eventData)**

```
1. 获取当前格子数据 = InventoryManager.GetSlotData(_gridType, _slotIndex)
2. 若格子为空 → return（不允许拖空格）
3. 若 _isOverflow 且 _gridType != 目标格子 → 允许拖出（溢出格只能拿出）
4. 设置 _dragSource = this
5. 创建/复用 _dragGhost：
   a. 若 _dragGhost 为 null → 创建新 GameObject("DragGhost")
   b. 添加 CanvasGroup，设置 blocksRaycasts = false
   c. 添加 Image 组件
   d. 设为 BackpackCanvas 的子物体
6. 设置 _dragGhost 的 Image.sprite = iconImage.sprite
7. _dragGhost.SetActive(true)
8. 原位 iconImage.color = 半透明(0.5f alpha)
```

**OnDrag(PointerEventData eventData)**

```
1. 若 _dragGhost 不活跃 → return
2. 将 _dragGhost 位置设为鼠标位置：
   RectTransformUtility.ScreenPointToLocalPointInRectangle(
       _dragGhost.parent as RectTransform,
       eventData.position,
       eventData.pressEventCamera,
       out Vector2 localPos)
   _dragGhost.localPosition = localPos
```

**OnEndDrag(PointerEventData eventData)**

```
1. 若 _dragGhost 活跃 → _dragGhost.SetActive(false)
2. 若 _dragSource 不为 null → 恢复 _dragSource.iconImage.color = Color.white
3. _dragSource = null

注意：OnEndDrag 在拖拽源上触发，实际移动/交换逻辑在目标格子的 OnDrop 中执行。
若拖拽结束但未落在有效目标上（如拖到空白区域），物品不会移动，原位恢复。
```

**OnDrop(PointerEventData eventData)**

```
1. 若 _dragSource 为 null 或 _dragSource == this → return
2. 溢出格限制：当前格子若为溢出格，不允许放入（只能拿出）
3. 调用 BackpackUIManager.HandleDrop(_dragSource, this)：
   a. 判断是同容器还是跨容器
   b. 调用 InventoryManager.MoveSlot 或 SwapSlots
   c. 若目标为 DiscardZone → 执行丢弃逻辑
   d. 若目标为 QuickBarSlotUI → 执行快捷栏绑定
```

#### 4.1.3 右键与悬浮

**OnPointerClick(PointerEventData eventData)**

```
若 eventData.button == PointerEventData.InputButton.Right：
1. 获取当前格子数据
2. 若格子为空 → return
3. 显示右键菜单（ContextMenuPanel），选项：
   a. "丢弃" → 若物品为堆叠(count > 1) → 显示 AmountSelectPanel
                → 若物品为单件 → 直接丢弃
   b. "使用" → 仅可使用道具显示此选项（第二期实现道具使用）
   c. "取消" → 关闭菜单
4. 右键菜单位置 = 鼠标位置偏移
```

**OnPointerEnter(PointerEventData eventData)**

```
1. 获取当前格子数据
2. 若格子为空 → return
3. 显示 TooltipPanel：
   a. 物品名称
   b. 物品描述
   c. 物品类型
   d. 堆叠数量/上限
   e. 武器：伤害、射速、剩余射击次数
   f. 可使用道具：效果类型、效果数值、读条时间
4. TooltipPanel 位置 = 鼠标位置右侧偏移
```

**OnPointerExit(PointerEventData eventData)**

```
1. 隐藏 TooltipPanel
```

---

## 五、背包面板UI

### 5.1 文件: `BackpackPanelUI.cs`

管理装备栏、常规储存箱、安全箱三个区域的格子创建与刷新。

```csharp
public class BackpackPanelUI : MonoBehaviour
{
    [SerializeField] private GameObject slotPrefab;
    [SerializeField] private Transform equipmentGridRoot;
    [SerializeField] private Transform normalStorageGridRoot;
    [SerializeField] private Transform safeBoxGridRoot;
    [SerializeField] private ScrollRect normalStorageScrollRect;

    private readonly List<InventorySlotUI> _equipmentSlots = new List<InventorySlotUI>();
    private readonly List<InventorySlotUI> _normalStorageSlots = new List<InventorySlotUI>();
    private readonly List<InventorySlotUI> _safeBoxSlots = new List<InventorySlotUI>();

    public IReadOnlyList<InventorySlotUI> EquipmentSlots => _equipmentSlots;
    public IReadOnlyList<InventorySlotUI> NormalStorageSlots => _normalStorageSlots;
    public IReadOnlyList<InventorySlotUI> SafeBoxSlots => _safeBoxSlots;
```

#### 5.1.1 初始化

**InitializeSlots()**

```
1. 清空所有现有格子
2. 创建装备栏格子：2个，挂载到 equipmentGridRoot
3. 创建常规储存箱格子：NormalStorageGrid.Capacity 个，挂载到 normalStorageGridRoot
4. 创建安全箱格子：4个，挂载到 safeBoxGridRoot
5. 对每个格子调用 slotUI.Initialize(gridType, index)
6. RefreshAll()
```

**CreateSlots(List<InventorySlotUI> slotList, Transform parent, InventoryGridType gridType, int count)**

```
for (int i = 0; i < count; i++)
{
    GameObject slotObj = Instantiate(slotPrefab, parent);
    InventorySlotUI slotUI = slotObj.GetComponent<InventorySlotUI>();
    slotUI.Initialize(gridType, i);
    slotList.Add(slotUI);
}
```

#### 5.1.2 事件驱动刷新

**RefreshSlot(InventoryGridType gridType, int slotIndex)**

```
1. 根据 gridType 获取对应的 slotList
2. 若 slotIndex < 0 或 >= slotList.Count → return
3. 获取 InventorySlotData data = InventoryManager.GetSlotData(gridType, slotIndex)
4. slotList[slotIndex].Refresh(data)
```

**RefreshAll()**

```
1. RefreshGrid(_equipmentSlots, InventoryGridType.Equipment)
2. RefreshGrid(_normalStorageSlots, InventoryGridType.NormalStorage)
3. RefreshGrid(_safeBoxSlots, InventoryGridType.SafeBox)
```

**RefreshGrid(List<InventorySlotUI> slots, InventoryGridType gridType)**

```
for (int i = 0; i < slots.Count; i++)
{
    InventorySlotData data = InventoryManager.Instance.GetSlotData(gridType, i);
    slots[i].Refresh(data);
}
```

#### 5.1.3 容量变化处理

**RebuildGrid(InventoryGridType gridType)**

```
1. 获取 InventoryManager 中对应 Grid 的新 Capacity
2. 获取对应的 slotList
3. 若新容量 > 当前格子数：
   a. 创建新格子并添加到 slotList 和 parent
4. 若新容量 < 当前格子数：
   a. 不销毁多余格子，而是 SetActive(false)
   b. 保留引用以备后续扩容复用
5. 刷新所有格子
```

---

## 六、仓库面板UI

### 6.1 文件: `WarehousePanelUI.cs`

仓库面板结构与 BackpackPanelUI 类似，但格数更多（100-120格），需要 ScrollRect 滚动。

```csharp
public class WarehousePanelUI : MonoBehaviour
{
    [SerializeField] private GameObject slotPrefab;
    [SerializeField] private Transform gridRoot;
    [SerializeField] private ScrollRect scrollRect;

    private readonly List<InventorySlotUI> _warehouseSlots = new List<InventorySlotUI>();

    public IReadOnlyList<InventorySlotUI> WarehouseSlots => _warehouseSlots;
```

**初始化与刷新逻辑与 BackpackPanelUI 完全一致**，只是 GridType 为 Warehouse。

### 6.2 ScrollRect 配置

Content 物体上的组件：

| 组件 | 配置 |
|------|------|
| GridLayoutGroup | cellSize=(64,64), spacing=(4,4), constraint=FixedColumnCount, constraintCount=5 |
| ContentSizeFitter | horizontalFit=Unconstrained, verticalFit=PreferredSize |

ScrollRect 组件配置：

| 属性 | 值 |
|------|-----|
| Horizontal | false |
| Vertical | true |
| Movement Type | Elastic |
| Elasticity | 0.1 |
| Inertia | true |
| Deceleration Rate | 0.135 |

### 6.3 预分配优化

仓库最大120格，一次性预分配120个格子UI对象。超出当前容量的格子 `SetActive(false)`，扩容时直接激活。避免运行时频繁 Instantiate/Destroy。

---

## 七、快捷栏UI

### 7.1 文件: `QuickBarSlotUI.cs`

快捷栏单个槽位UI，支持拖入绑定、拖出解绑、显示绑定道具信息。

```csharp
public class QuickBarSlotUI : MonoBehaviour,
    IDropHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TMPro.TextMeshProUGUI countText;
    [SerializeField] private Image borderImage;
    [SerializeField] private GameObject expiredOverlay;

    private int _slotIndex;
    private string _boundItemID;
    private bool _isExpired;
```

#### 7.1.1 初始化与刷新

**Initialize(int slotIndex)**

```
_slotIndex = slotIndex
Refresh()
```

**Refresh()**

```
1. _boundItemID = InventoryManager.GetQuickBarBoundItemID(_slotIndex)
2. 若 _boundItemID 为空：
   a. iconImage.enabled = false
   b. countText.text = ""
   c. expiredOverlay.SetActive(false)
   d. return

3. 从 ItemDatabaseSO 获取 ItemDefinition
4. iconImage.sprite = def.icon
5. iconImage.enabled = true

6. 计算可用数量 = InventoryManager.GetQuickBarAvailableCount(_slotIndex)
7. _isExpired = (可用数量 <= 0)
8. countText.text = 可用数量 > 0 ? 可用数量.ToString() : "0"

9. 若 _isExpired：
   a. iconImage.color = 灰色半透明 (0.5f, 0.5f, 0.5f, 0.5f)
   b. expiredOverlay.SetActive(true)
10. 否则：
   a. iconImage.color = Color.white
   b. expiredOverlay.SetActive(false)
```

#### 7.1.2 拖入绑定

**OnDrop(PointerEventData eventData)**

```
1. 获取拖拽源 InventorySlotUI dragSource = BackpackUIManager.CurrentDragSource
2. 若 dragSource 为 null → return
3. 获取源格子数据
4. 若源格子为空 → return
5. 从 ItemDatabaseSO 获取 ItemDefinition
6. 若 def.itemType != UsableItem → return（快捷栏只绑可使用道具）
7. 调用 InventoryManager.BindQuickBarSlot(_slotIndex, def.itemID)
8. 恢复 dragSource 的 iconImage 颜色
9. 隐藏 DragGhost
10. 刷新此快捷栏格子
```

#### 7.1.3 解绑

**右键点击解绑**

```
OnPointerClick:
若 eventData.button == Right && _boundItemID 不为空：
   调用 InventoryManager.UnbindQuickBarSlot(_slotIndex)
   Refresh()
```

**拖出解绑**

快捷栏格子也可以作为拖拽源。实现 IBeginDragHandler/IDragHandler/IEndDragHandler：
- 拖拽开始时创建 DragGhost，显示绑定道具图标
- 拖拽结束若未落在有效目标上 → 解绑：InventoryManager.UnbindQuickBarSlot(_slotIndex)

---

## 八、快捷栏使用逻辑

### 8.1 文件: `QuickBarUIManager.cs`

管理快捷栏输入和道具使用触发。

```csharp
public class QuickBarUIManager : MonoBehaviour
{
    [SerializeField] private QuickBarSlotUI[] quickBarSlots;
    [SerializeField] private ItemUseProgressBar itemUseProgressBar;

    public event Action<string, int> ItemUseStarted;
    public event Action ItemUseCancelled;
```

#### 8.1.1 按键输入

**Update()**

```
1. 检测数字键 3/4/5/6：
   if (Input.GetKeyDown(KeyCode.Alpha3)) → TryUseQuickBarItem(0)
   if (Input.GetKeyDown(KeyCode.Alpha4)) → TryUseQuickBarItem(1)
   if (Input.GetKeyDown(KeyCode.Alpha5)) → TryUseQuickBarItem(2)
   if (Input.GetKeyDown(KeyCode.Alpha6)) → TryUseQuickBarItem(3)

2. 若正在读条中，检测是否按下同快捷栏键（打断）：
   若 _currentUseSlotIndex >= 0 且 Input.GetKeyDown(对应键) → CancelItemUse()
```

#### 8.1.2 道具使用流程

**TryUseQuickBarItem(int slotIndex)**

```
1. 若正在读条中（_isUsingItem）：
   a. 若 slotIndex == _currentUseSlotIndex → 打断当前读条并重新开始
   b. 若 slotIndex != _currentUseSlotIndex → 打断当前读条，开始新的
2. 获取 boundItemID = InventoryManager.GetQuickBarBoundItemID(slotIndex)
3. 若 boundItemID 为空 → return
4. 获取可用数量 = InventoryManager.GetQuickBarAvailableCount(slotIndex)
5. 若可用数量 <= 0 → return（失效状态，按键无反应）
6. 从 ItemDatabaseSO 获取 UsableItemData
7. 开始读条：
   _isUsingItem = true
   _currentUseSlotIndex = slotIndex
   _currentItemID = boundItemID
   _useElapsedTime = 0f
   _useTotalTime = usableItemData.useTime
   _slowDuringUse = usableItemData.slowDuringUse
   itemUseProgressBar.Show(_useTotalTime)
   ItemUseStarted?.Invoke(boundItemID, slotIndex)
```

#### 8.1.3 读条更新

**Update() 中读条逻辑**

```
if (_isUsingItem)
{
    // 使用 Time.deltaTime（游戏时间），背包打开时自动暂停
    _useElapsedTime += Time.deltaTime;
    float progress = _useElapsedTime / _useTotalTime;
    itemUseProgressBar.UpdateProgress(progress);

    if (progress >= 1f)
    {
        CompleteItemUse();
    }
}
```

#### 8.1.4 读条完成

**CompleteItemUse()**

```
1. 从 ItemDatabaseSO 获取 UsableItemData
2. 执行效果（根据 effectType）：
   - Heal → 玩家 Health.TakeDamage(-effectValue) 或 Heal(effectValue)
   - ThrowDamage → 在玩家前方生成投掷物（预留，当前版本打印日志）
   - BuffSpeed → 临时增加移速（预留，当前版本打印日志）
3. 从背包消耗1个该道具：InventoryManager.RemoveItemFromBackpack(_currentItemID, 1)
4. 刷新快捷栏显示
5. 重置读条状态
6. itemUseProgressBar.Hide()
7. Debug.Log($"Used item: {_currentItemID}")
```

#### 8.1.5 读条打断

**CancelItemUse()**

```
1. _isUsingItem = false
2. _currentUseSlotIndex = -1
3. itemUseProgressBar.Hide()
4. ItemUseCancelled?.Invoke()
```

**打断触发条件：**
- 切换武器（按键1/2时，PlayerMovement 通知 QuickBarUIManager）
- 再次按同一快捷栏键（重新开始）
- 按不同快捷栏键（打断旧的，开始新的）
- 玩家死亡

#### 8.1.6 读条期间移动减速

在 PlayerMovement.Update() 中：

```
if (QuickBarUIManager.Instance != null && QuickBarUIManager.Instance.IsUsingItem)
{
    float slowMultiplier = QuickBarUIManager.Instance.CurrentSlowMultiplier;
    rigidbody.linearVelocity = input.normalized * speed * slowMultiplier;
}
else
{
    rigidbody.linearVelocity = input.normalized * speed;
}
```

#### 8.1.7 读条期间禁止攻击

在 Gun.ShouldFire() 中（PlayerMovement 的武器子类）：

```
// PlayerMovement 中添加公共方法
public bool IsUsingItem => QuickBarUIManager.Instance != null 
    && QuickBarUIManager.Instance.IsUsingItem;

// Pistol/Shotgun/Rifle/Lasergun/RocketLauncher 中重写 ShouldFire
protected override bool ShouldFire()
{
    PlayerMovement playerMovement = GetComponentInParent<PlayerMovement>();
    if (playerMovement != null && playerMovement.IsUsingItem)
        return false;
    return Input.GetButton("Fire1");
}
```

---

## 九、道具读条UI

### 9.1 文件: `ItemUseProgressBar.cs`

道具使用进度条，附着在屏幕底部或玩家角色上方。

```csharp
public class ItemUseProgressBar : MonoBehaviour
{
    [SerializeField] private GameObject progressBarRoot;
    [SerializeField] private Image progressFill;
    [SerializeField] private TMPro.TextMeshProUGUI progressText;

    private float _totalTime;

    public void Show(float totalTime)
    {
        _totalTime = totalTime;
        progressBarRoot.SetActive(true);
        progressFill.fillAmount = 0f;
        progressText.text = $"使用中... {totalTime:F1}s";
    }

    public void UpdateProgress(float progress)
    {
        progressFill.fillAmount = progress;
        float remaining = _totalTime * (1f - progress);
        progressText.text = $"使用中... {remaining:F1}s";
    }

    public void Hide()
    {
        progressBarRoot.SetActive(false);
    }
}
```

---

## 十、暂停管理

### 10.1 文件: `BackpackUIManager.cs`

管理背包面板的显示/隐藏、暂停/恢复游戏。

```csharp
public class BackpackUIManager : MonoBehaviour
{
    public static BackpackUIManager Instance { get; private set; }

    [SerializeField] private GameObject backpackCanvas;
    [SerializeField] private BackpackPanelUI backpackPanel;
    [SerializeField] private WarehousePanelUI warehousePanel;
    [SerializeField] private DiscardZoneUI discardZone;
    [SerializeField] private AmountSelectPanelUI amountSelectPanel;
    [SerializeField] private ContextMenuPanelUI contextMenuPanel;
    [SerializeField] private TooltipUI tooltipPanel;
    [SerializeField] private GameObject fullBagHint;

    public static InventorySlotUI CurrentDragSource => InventorySlotUI.DragSource;

    private bool _isBackpackOpen;
    private bool _isInHideout;

    public bool IsBackpackOpen => _isBackpackOpen;
```

#### 10.1.1 打开/关闭背包

**Update()**

```
if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.B))
{
    ToggleBackpack();
}
```

**ToggleBackpack()**

```
if (_isBackpackOpen)
    CloseBackpack();
else
    OpenBackpack();
```

**OpenBackpack()**

```
1. _isBackpackOpen = true
2. backpackCanvas.SetActive(true)
3. backpackPanel.RefreshAll()
4. 若 _isInHideout → warehousePanel.Show()
5. 若在关卡内 → Time.timeScale = 0f
6. 若在藏身处 → 不暂停游戏
```

**CloseBackpack()**

```
1. _isBackpackOpen = false
2. backpackCanvas.SetActive(false)
3. 隐藏所有子面板（contextMenu, amountSelect, tooltip）
4. 若在关卡内 → Time.timeScale = 1f
5. 若在藏身处 → 不恢复（本来就没暂停）
```

#### 10.1.2 场景状态管理

**SetHideoutMode(bool isInHideout)**

```
_isInHideout = isInHideout
若 isInHideout → warehousePanel 显示在背包右侧（左右分栏）
若 !isInHideout → warehousePanel 隐藏
```

#### 10.1.3 满容提示

**ShowFullBagHint()**

```
1. fullBagHint.SetActive(true)
2. 启动协程：等待2秒后 fullBagHint.SetActive(false)
3. 或使用 Time.unscaledDeltaTime 计时（确保暂停状态下提示也能消失）
```

此方法在 InventoryManager.PickupItem 返回 false 时调用。

#### 10.1.4 拖拽分发

**HandleDrop(InventorySlotUI source, InventorySlotUI target)**

```
1. 获取 source.GridType, source.SlotIndex, target.GridType, target.SlotIndex
2. 调用 InventoryManager 的移动/交换方法：
   if (source.GridType == target.GridType)
       InventoryManager.MoveOrSwapInGrid(target.GridType, source.SlotIndex, target.SlotIndex)
   else
       InventoryManager.MoveOrSwapCrossGrid(source.GridType, source.SlotIndex, target.GridType, target.SlotIndex)
3. 刷新两个格子
```

---

## 十一、世界物品丢弃

### 11.1 文件: `DiscardZoneUI.cs`

背包面板底部的丢弃区域，拖拽物品到此处触发丢弃。

```csharp
public class DiscardZoneUI : MonoBehaviour, IDropHandler
{
    [SerializeField] private Image zoneImage;
    [SerializeField] private Color normalColor = new Color(0.5f, 0.2f, 0.2f, 0.3f);
    [SerializeField] private Color highlightColor = new Color(1f, 0.3f, 0.3f, 0.5f);

    public void OnDrop(PointerEventData eventData)
    {
        InventorySlotUI dragSource = BackpackUIManager.CurrentDragSource;
        if (dragSource == null) return;

        InventorySlotData slotData = InventoryManager.Instance.GetSlotData(
            dragSource.GridType, dragSource.SlotIndex);
        if (slotData == null || string.IsNullOrEmpty(slotData.itemID)) return;

        if (slotData.count > 1)
        {
            BackpackUIManager.Instance.ShowAmountSelectPanel(
                dragSource.GridType, dragSource.SlotIndex, slotData.count, OnDiscardConfirmed);
        }
        else
        {
            OnDiscardConfirmed(dragSource.GridType, dragSource.SlotIndex, 1);
        }
    }
```

### 11.2 文件: `AmountSelectPanelUI.cs`

堆叠物品丢弃/使用时的数量选择面板。

```csharp
public class AmountSelectPanelUI : MonoBehaviour
{
    [SerializeField] private TMPro.TMP_InputField amountInput;
    [SerializeField] private UnityEngine.UI.Button confirmButton;
    [SerializeField] private UnityEngine.UI.Button cancelButton;
    [SerializeField] private UnityEngine.UI.Button maxButton;
    [SerializeField] private UnityEngine.UI.Slider amountSlider;

    private System.Action<InventoryGridType, int, int> _onConfirm;
    private InventoryGridType _gridType;
    private int _slotIndex;
    private int _maxAmount;
```

**Show(InventoryGridType gridType, int slotIndex, int maxAmount, Action<InventoryGridType, int, int> onConfirm)**

```
1. _gridType = gridType
2. _slotIndex = slotIndex
3. _maxAmount = maxAmount
4. _onConfirm = onConfirm
5. amountInput.text = maxAmount.ToString()
6. amountSlider.minValue = 1
7. amountSlider.maxValue = maxAmount
8. amountSlider.value = maxAmount
9. gameObject.SetActive(true)
10. amountInput.Select()
```

**OnConfirmClicked()**

```
1. int amount = int.Parse(amountInput.text)
2. amount = Mathf.Clamp(amount, 1, _maxAmount)
3. _onConfirm?.Invoke(_gridType, _slotIndex, amount)
4. Hide()
```

**OnCancelClicked()**

```
1. Hide()
```

**Hide()**

```
1. gameObject.SetActive(false)
2. _onConfirm = null
```

### 11.3 文件: `WorldItem.cs`

关卡内丢弃生成的世界物品实体，可被玩家重新拾取。

```csharp
public class WorldItem : MonoBehaviour
{
    public string itemID;
    public int amount;
    public float pickupRadius = 1.5f;
    public SpriteRenderer spriteRenderer;

    public void Initialize(string id, int count, Sprite icon)
    {
        itemID = id;
        amount = count;
        if (spriteRenderer != null && icon != null)
            spriteRenderer.sprite = icon;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        InventoryManager inventoryMgr = InventoryManager.Instance;
        if (inventoryMgr == null) return;

        bool success = inventoryMgr.PickupItem(itemID, amount);
        if (success)
        {
            Destroy(gameObject);
        }
    }
}
```

### 11.4 丢弃执行逻辑

**OnDiscardConfirmed(InventoryGridType gridType, int slotIndex, int amount)**

```
1. 获取格子数据 slotData
2. 从 InventoryManager 获取 ItemDefinition
3. 从格子扣除物品：
   if (amount >= slotData.count)
       InventoryManager 清空该格子
   else
       slotData.count -= amount
       触发 SlotChanged 事件

4. 若当前在关卡内（!_isInHideout）：
   a. 在玩家当前位置生成 WorldItem：
      - 实例化 WorldItem 预制体
      - 设置位置 = Player.transform.position + 小偏移
      - 调用 worldItem.Initialize(itemID, amount, def.icon)
      - 添加 CircleCollider2D(isTrigger=true, radius=1.5f)
      - 添加 Rigidbody2D(gravityScale=0, bodyType=Kinematic)

5. 若当前在藏身处（_isInHideout）：
   a. 物品直接销毁（藏身处不生成世界物品）

6. 刷新对应格子UI
```

---

## 十二、右键菜单与悬浮提示

### 12.1 文件: `ContextMenuPanelUI.cs`

```csharp
public class ContextMenuPanelUI : MonoBehaviour
{
    [SerializeField] private UnityEngine.UI.Button discardButton;
    [SerializeField] private UnityEngine.UI.Button useButton;
    [SerializeField] private UnityEngine.UI.Button cancelButton;

    private InventoryGridType _gridType;
    private int _slotIndex;
```

**Show(InventoryGridType gridType, int slotIndex, Vector2 position)**

```
1. _gridType = gridType
2. _slotIndex = slotIndex
3. 获取格子数据
4. 设置菜单位置 = position + 偏移
5. 仅在关卡内显示"丢弃"按钮
6. 仅可使用道具显示"使用"按钮
7. gameObject.SetActive(true)
```

### 12.2 文件: `TooltipUI.cs`

```csharp
public class TooltipUI : MonoBehaviour
{
    [SerializeField] private TMPro.TextMeshProUGUI nameText;
    [SerializeField] private TMPro.TextMeshProUGUI typeText;
    [SerializeField] private TMPro.TextMeshProUGUI descText;
    [SerializeField] private TMPro.TextMeshProUGUI statsText;
```

**Show(ItemDefinition def, InventorySlotData slotData, Vector2 position)**

```
1. nameText.text = def.itemName
2. typeText.text = def.itemType.ToString()
3. descText.text = def.description
4. 根据 itemType 填充 statsText：
   - Weapon: 伤害={damage} 射速={fireRate}s 剩余={remainingShots}
   - UsableItem: 效果={effectType} 数值={effectValue} 读条={useTime}s
   - Currency: 数量={count}
   - MaterialItem: 数量={count}/{maxStack}
5. 设置位置 = position 右侧偏移，确保不超出屏幕
6. gameObject.SetActive(true)
```

**Hide()**

```
gameObject.SetActive(false)
```

---

## 十三、InventoryManager 补充方法

第二期需要在 InventoryManager 中新增以下方法：

### 13.1 GetSlotData

```csharp
public InventorySlotData GetSlotData(InventoryGridType gridType, int slotIndex)
{
    InventoryGrid grid = GetGrid(gridType);
    if (grid == null || slotIndex < 0 || slotIndex >= grid.SlotCount) return null;
    return grid.GetSlot(slotIndex);
}
```

### 13.2 GetGrid

```csharp
public InventoryGrid GetGrid(InventoryGridType gridType)
{
    return gridType switch
    {
        InventoryGridType.Equipment => EquipmentGrid,
        InventoryGridType.NormalStorage => NormalStorageGrid,
        InventoryGridType.SafeBox => SafeBoxGrid,
        InventoryGridType.Warehouse => WarehouseGrid,
        _ => null
    };
}
```

### 13.3 MoveOrSwapInGrid

```csharp
public void MoveOrSwapInGrid(InventoryGridType gridType, int fromIndex, int toIndex)
{
    InventoryGrid grid = GetGrid(gridType);
    if (grid == null) return;

    InventorySlotData fromSlot = grid.GetSlot(fromIndex);
    InventorySlotData toSlot = grid.GetSlot(toIndex);

    if (string.IsNullOrEmpty(fromSlot.itemID)) return;

    if (string.IsNullOrEmpty(toSlot.itemID))
    {
        grid.MoveSlot(fromIndex, toIndex, grid);
    }
    else if (fromSlot.itemID == toSlot.itemID)
    {
        // 同类物品堆叠
        ItemDefinition def = itemDatabase.GetItem(fromSlot.itemID);
        int canStack = def.maxStack - toSlot.count;
        int transfer = Mathf.Min(fromSlot.count, canStack);
        if (transfer > 0)
        {
            toSlot.count += transfer;
            fromSlot.count -= transfer;
            if (fromSlot.count <= 0)
                grid.SetSlot(fromIndex, new InventorySlotData());
            grid.SetSlot(toIndex, toSlot);
            SlotChanged?.Invoke(gridType, fromIndex);
            SlotChanged?.Invoke(gridType, toIndex);
        }
    }
    else
    {
        // 不同物品交换
        grid.SwapSlots(fromIndex, grid, toIndex);
    }
}
```

### 13.4 MoveOrSwapCrossGrid

```csharp
public void MoveOrSwapCrossGrid(InventoryGridType fromGridType, int fromIndex,
    InventoryGridType toGridType, int toIndex)
{
    InventoryGrid fromGrid = GetGrid(fromGridType);
    InventoryGrid toGrid = GetGrid(toGridType);
    if (fromGrid == null || toGrid == null) return;

    InventorySlotData fromSlot = fromGrid.GetSlot(fromIndex);
    InventorySlotData toSlot = toGrid.GetSlot(toIndex);

    if (string.IsNullOrEmpty(fromSlot.itemID)) return;

    // 检查目标格子是否允许放入
    if (!toGrid.CanPlaceItem(fromSlot.itemID, toIndex))
    {
        // 若目标有物品，检查交换是否合法
        if (!string.IsNullOrEmpty(toSlot.itemID))
        {
            if (!fromGrid.CanPlaceItem(toSlot.itemID, fromIndex))
                return; // 交换不合法
        }
        else
        {
            return; // 目标不允许放入
        }
    }

    // 执行跨容器移动/交换
    fromGrid.MoveSlot(fromIndex, toIndex, toGrid);
}
```

### 13.5 GetItemDefinition

```csharp
public ItemDefinition GetItemDefinition(string itemID)
{
    if (itemDatabase == null) return null;
    return itemDatabase.GetItem(itemID);
}
```

---

## 十四、Health 组件补充

### 14.1 Heal 方法

道具使用效果（Heal）需要回血方法。

```csharp
public void Heal(int healAmount)
{
    if (isDead || healAmount <= 0) return;
    currentHealth = Mathf.Min(maxHealth, currentHealth + healAmount);
    Damaged?.Invoke(currentHealth, maxHealth);
}
```

---

## 十五、新建文件清单

| 文件路径 | 类型 | 说明 |
|---------|------|------|
| `Assets/Scripts/UI/InventorySlotUI.cs` | MonoBehaviour | 格子UI组件（拖拽+右键+悬浮） |
| `Assets/Scripts/UI/BackpackPanelUI.cs` | MonoBehaviour | 背包面板（装备栏+常规箱+安全箱） |
| `Assets/Scripts/UI/WarehousePanelUI.cs` | MonoBehaviour | 仓库面板（100格可滚动） |
| `Assets/Scripts/UI/QuickBarSlotUI.cs` | MonoBehaviour | 快捷栏单个槽位UI |
| `Assets/Scripts/UI/QuickBarUIManager.cs` | MonoBehaviour | 快捷栏管理+道具使用逻辑 |
| `Assets/Scripts/UI/BackpackUIManager.cs` | MonoBehaviour | 背包UI总管理+暂停控制 |
| `Assets/Scripts/UI/ItemUseProgressBar.cs` | MonoBehaviour | 道具读条进度条 |
| `Assets/Scripts/UI/DiscardZoneUI.cs` | MonoBehaviour | 丢弃区UI |
| `Assets/Scripts/UI/AmountSelectPanelUI.cs` | MonoBehaviour | 数量选择面板 |
| `Assets/Scripts/UI/ContextMenuPanelUI.cs` | MonoBehaviour | 右键菜单 |
| `Assets/Scripts/UI/TooltipUI.cs` | MonoBehaviour | 物品悬浮提示 |
| `Assets/Scripts/UI/HUDHealthBar.cs` | MonoBehaviour | HUD血条 |
| `Assets/Scripts/WorldItem.cs` | MonoBehaviour | 关卡内世界物品实体 |

## 十六、修改文件清单

| 文件路径 | 修改内容 |
|---------|---------|
| `Assets/Scripts/InventoryManager.cs` | 新增GetSlotData/GetGrid/MoveOrSwapInGrid/MoveOrSwapCrossGrid/GetItemDefinition方法 |
| `Assets/Scripts/Health.cs` | 新增Heal()方法 |
| `Assets/Scripts/PlayerMovement.cs` | 读条期间减速逻辑；IsUsingItem属性；切换武器时打断读条 |
| `Assets/Scripts/Gun.cs` | 子类ShouldFire中检查IsUsingItem |
| `Assets/Scripts/Pistol.cs` | 重写ShouldFire检查道具使用状态 |
| `Assets/Scripts/Shotgun.cs` | 重写ShouldFire检查道具使用状态 |
| `Assets/Scripts/Rifle.cs` | 重写ShouldFire检查道具使用状态 |
| `Assets/Scripts/Lasergun.cs` | 重写ShouldFire检查道具使用状态 |
| `Assets/Scripts/RocketLauncher.cs` | 重写ShouldFire检查道具使用状态 |

---

## 十七、预制体清单

| 预制体名 | 说明 |
|---------|------|
| `InventorySlotUI.prefab` | 格子UI预制体（Image+Text+Border） |
| `QuickBarSlotUI.prefab` | 快捷栏格子预制体（Image+Text+ExpiredOverlay） |
| `WorldItem.prefab` | 世界物品预制体（SpriteRenderer+CircleCollider2D+Rigidbody2D） |
| `AmountSelectPanelUI.prefab` | 数量选择面板预制体 |
| `ContextMenuPanelUI.prefab` | 右键菜单预制体 |

---

## 十八、实施顺序

### 步骤1：UI基础框架

1. 创建 `Assets/Scripts/UI/` 目录
2. 创建 `InventorySlotUI.cs`（先不实现拖拽，只实现 Refresh）
3. 创建 `BackpackPanelUI.cs`（格子创建+刷新）
4. 创建 `BackpackUIManager.cs`（打开/关闭/暂停）
5. 在 Unity 中搭建 BackpackCanvas 和 HUDCanvas 层级
6. 创建 InventorySlotUI 预制体
7. 运行验证：Tab 键打开背包面板，格子显示正确

### 步骤2：拖拽交互

1. 完善 `InventorySlotUI.cs` 的拖拽接口实现
2. 在 InventoryManager 中实现 MoveOrSwapInGrid/MoveOrSwapCrossGrid
3. 创建 `DiscardZoneUI.cs`
4. 运行验证：格子间拖拽移动/交换，跨容器拖拽

### 步骤3：仓库面板

1. 创建 `WarehousePanelUI.cs`
2. 配置 ScrollRect + GridLayoutGroup
3. 藏身处模式下左右分栏显示
4. 运行验证：背包↔仓库拖拽转移

### 步骤4：快捷栏UI

1. 创建 `QuickBarSlotUI.cs`
2. 创建 `QuickBarUIManager.cs`
3. 拖拽可使用道具到快捷栏完成绑定
4. 失效状态（灰色+半透明）
5. 运行验证：绑定/解绑/失效显示

### 步骤5：道具使用逻辑

1. 在 QuickBarUIManager 中实现按键触发+读条
2. 创建 `ItemUseProgressBar.cs`
3. 在 PlayerMovement 中添加减速和禁止攻击逻辑
4. 在 Health 中添加 Heal() 方法
5. 在各 Gun 子类中重写 ShouldFire
6. 运行验证：按3/4/5/6使用道具，读条进度，效果执行

### 步骤6：丢弃与世界物品

1. 创建 `AmountSelectPanelUI.cs`
2. 创建 `DiscardZoneUI.cs`（完善）
3. 创建 `WorldItem.cs`
4. 创建 `ContextMenuPanelUI.cs`
5. 创建 WorldItem 预制体
6. 运行验证：右键丢弃，数量选择，世界物品生成与重新拾取

### 步骤7：辅助UI

1. 创建 `TooltipUI.cs`
2. 创建 `ContextMenuPanelUI.cs`（完善）
3. 创建 `HUDHealthBar.cs`
4. 满容提示
5. 溢出格UI标识
6. 运行验证：悬浮提示、右键菜单、血条显示

### 步骤8：端到端验证

1. 拾取物品 → 打开背包整理 → 关闭背包 → 快捷栏使用道具
2. 拾取武器 → 拖入装备栏 → 切换武器 → 射击消耗次数
3. 打开背包 → 丢弃物品 → 世界物品生成 → 重新拾取
4. 道具读条中 → 打开背包 → 读条暂停 → 关闭背包 → 读条继续
5. 道具读条中 → 切换武器 → 读条打断

---

## 十九、扩展性约定

1. **快捷栏格数由 QUICK_BAR_SIZE 常量控制**：UI格子数量动态创建
2. **ContextMenuPanel 的选项列表可扩展**：未来添加"拆分""装备"等选项
3. **ItemUseProgressBar 支持环形和线性两种样式**：通过配置切换
4. **WorldItem 支持多种外观**：通过 ItemDefinition.icon 设置
5. **TooltipUI 的信息字段可扩展**：未来添加弹药类型、配件槽等
6. **BackpackUIManager 的面板管理支持独占面板**：第三期交易/升级界面接入时使用
7. **AmountSelectPanelUI 可复用**：交易、条件撤离点提交物品时复用
8. **所有UI颜色/字体通过配置或预制体控制**：不硬编码于逻辑脚本