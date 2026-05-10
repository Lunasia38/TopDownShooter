# 俯视角2D射击游戏

## 项目概述

这是一个基于 Unity 的俯视角2D射击游戏 Demo，玩家控制一个骑士角色，使用鼠标瞄准和射击，键盘移动和切换武器。项目采用2D物理系统，使用 Tilemap 构建地图，实现了5种不同武器系统、对象池优化、通用生命值组件、敌人AI状态机和阵营碰撞过滤。

## 场景结构

```
SampleScene
├── Main Camera          — 正交摄像机 (orthographicSize=5)，挂载 CameraFollow 跟随玩家
├── Directional Light    — 方向光
├── Grid                 — 瓦片地图容器
│   ├── Ground           — 地面瓦片 (19x8, SortingOrder=1)
│   ├── Wall             — 墙壁瓦片 (21x10, SortingOrder=2, 带TilemapCollider2D)
│   └── Tilemap          — 装饰瓦片 (19x6, SortingOrder=0)
├── Player (Layer: Player) — 玩家角色
│   ├── Health           — 生命值组件 (maxHealth=100, invincibleDuration=0.4)
│   ├── Pistol           — 手枪 (默认激活)
│   │   ├── Muzzle       — 枪口位置
│   │   └── BulletShell  — 弹壳弹出位置
│   ├── Shotgun          — 霰弹枪
│   ├── RocketLauncher   — 火箭筒
│   ├── Lasergun         — 激光枪
│   │   ├── Muzzle       — 枪口 (含LineRenderer)
│   │   └── Effect       — 激光击中特效
│   └── Rifle            — 步枪
└── Global Volume        — 后处理

SampleLevel1Scene
├── (同上，额外包含)
└── EnemyType1 (Layer: Enemy) — 第一种敌人
    ├── Health           — 生命值组件 (maxHealth=50, invincibleDuration=0.2)
    └── EnemyGun         — 敌人专用枪 (interval=0.5, damage=15)
        ├── Muzzle       — 枪口位置
        └── BulletShell  — 弹壳弹出位置
```

## Layer 碰撞矩阵

| Layer | Index | 用途 |
|-------|-------|------|
| `Player` | 6 | 玩家角色 |
| `Enemy` | 7 | 敌人角色 |
| `PlayerBullet` | 8 | 玩家发射的子弹/火箭 |
| `EnemyBullet` | 9 | 敌人发射的子弹/火箭 |

```
                    Player  Enemy  PlayerBullet  EnemyBullet  Wall(Default)
Player                -       ×         ×            ✓            ✓
Enemy                 ×       -         ✓            ×            ✓
PlayerBullet          ×       ✓         -            -            ✓ (销毁)
EnemyBullet           ✓       ×         -            -            ✓ (销毁)
```

- 玩家子弹只打敌人，敌人子弹只打玩家，子弹之间互不碰撞
- 子弹的 Layer 在运行时由 `SetOwner()` 动态设置，共用同一预制体

## 项目目录结构

```
Assets/
├── Animation/           — 动画剪辑与控制器
│   ├── Player.controller
│   ├── Idle.anim / Run.anim / Shoot.anim / Normal.anim
│   ├── Pistol.controller / Pistol.anim / PistolNormal.anim
│   ├── Shotgun.controller / Shotgun.anim / ShotNormal.anim
│   ├── Rifle.controller / Rifle.anim / RifleNormal.anim
│   ├── Lasergun.controller / Lasergun.anim / LasergunNormal.anim
│   ├── RocketLauncher.controller / RocketLauncher.anim / RocketNormal.anim
│   └── Explosion.controller / Explosion.anim
│   └── RocketExplosion.controller / RocketExplosion.anim
├── Prefabs/             — 预制体
│   ├── Bullet.prefab        — 子弹 (玩家/敌人共用，Layer运行时设置)
│   ├── BulletShell.prefab   — 弹壳
│   ├── BulletTracer.prefab  — 弹道轨迹线 (LineRenderer)
│   ├── Rocket.prefab        — 火箭弹 (玩家/敌人共用，Layer运行时设置)
│   ├── Explosion.prefab     — 子弹爆炸特效
│   ├── RoctetExplosion.prefab — 火箭爆炸特效
│   ├── Effect.prefab        — 激光击中特效
│   ├── Smoke.prefab         — 烟雾特效
│   └── EnemyType1.prefab    — 第一种敌人
├── Scenes/              — 场景
│   ├── SampleScene.unity     — 原始场景
│   └── SampleLevel1Scene.unity — 含敌人的关卡场景
├── Scripts/             — 脚本 (17个)
│   ├── PlayerMovement.cs     — 玩家移动+武器切换+死亡处理
│   ├── Health.cs             — 通用生命值组件
│   ├── Gun.cs                — 武器基类 (支持玩家/敌人双模式)
│   ├── Pistol.cs / Shotgun.cs / Rifle.cs / Lasergun.cs / RocketLauncher.cs
│   ├── EnemyGun.cs           — 敌人专用枪 (继承Gun)
│   ├── Enemy.cs              — 敌人AI状态机
│   ├── Bullet.cs / Rocket.cs — 弹药 (含伤害值+归属+Layer)
│   ├── BulletShell.cs / BulletTracer.cs
│   ├── Explosion.cs
│   ├── CameraFollow.cs       — 相机跟随
│   └── ObjectPool.cs
├── Shader/              — 着色器与材质
│   ├── ColorGraph.shadergraph  — 自定义颜色着色器图
│   ├── BrightMaterial.mat      — 发光材质
│   └── Square.png               — 白色方块贴图
└── Sprites/             — 精灵图资源
    ├── Explosion/       — 爆炸帧动画
    ├── Gun/             — 武器精灵
    ├── Knight/          — 骑士角色精灵
    ├── Rocket/          — 火箭精灵
    ├── Shell/           — 弹壳精灵
    └── Tiles/           — 瓦片精灵
```

## 操作方式

| 操作 | 按键 |
|------|------|
| 移动 | WASD / 方向键 |
| 瞄准 | 鼠标移动 |
| 射击 | 鼠标左键 (Fire1) |
| 上一切换武器 | E |
| 下一切换武器 | Q |

## 核心脚本详解

### 1. PlayerMovement（玩家移动）

**命名空间**: `BulletHell`

**组件依赖**: Rigidbody2D, Animator, SpriteRenderer, BoxCollider2D, Health (RequireComponent)

**当前参数值**:

| 参数 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `speed` | float | 6 | 移动速度 |
| `guns` | GameObject[] | 5个武器 | 武器数组 (Pistol, Shotgun, RocketLauncher, Lasergun, Rifle) |

**逻辑说明**:
- 使用 `Input.GetAxisRaw` 获取8方向输入，归一化后乘以速度设置 Rigidbody2D 速度
- 根据鼠标位置在角色左侧/右侧翻转角色朝向（Y轴旋转180°）
- 移动时设置 Animator 参数 `isMoving = true`
- Q/E 循环切换武器（同时只激活一把武器）
- 死亡时（`health.isDead`）禁用移动和武器切换，隐藏所有武器，禁用自身

**事件订阅**:
- `health.Damaged` → `OnPlayerDamaged()` 打印血量日志
- `health.Died` → `OnPlayerDie()` 打印 "Game Over"，禁用移动和武器

### 2. Health（通用生命值组件）

**挂载对象**: Player、Enemy（任何需要生命值的对象都可挂载）

**参数**:

| 参数 | 类型 | 访问级别 | 默认值 | 说明 |
|------|------|----------|--------|------|
| `maxHealth` | int | public | 100 | 最大生命值 |
| `currentHealth` | int | public读/private写 | 100 | 当前生命值 |
| `invincibleDuration` | float | public | 0.4f | 受伤后无敌时间（秒） |
| `isInvincible` | bool | public读/private写 | false | 是否处于无敌状态 |
| `isDead` | bool | public读/private写 | false | 是否已死亡 |

**事件**:

| 事件 | 签名 | 说明 |
|------|------|------|
| `Damaged` | `Action<int, int>` | 受伤时触发，参数为 (currentHealth, maxHealth) |
| `Died` | `Action` | 死亡时触发 |

**核心方法**:

| 方法 | 修饰符 | 说明 |
|------|--------|------|
| `TakeDamage(int damageAmount)` | public | 扣血入口。无敌/已死亡/无效伤害则跳过。扣血后启动无敌协程，HP归零时调用Die |
| `Die()` | protected virtual | 死亡处理：isDead=true，触发Died事件。子类可重写 |
| `ResetHealth()` | public | 重置生命值到满血，清除无敌和死亡状态。用于游戏重新开始/对象池回收重置 |

**关键逻辑**:
- `TakeDamage` 流程：检查无敌/死亡 → 扣血(Mathf.Max防负数) → 触发Damaged事件 → 检查死亡 → 启动无敌协程
- 无敌协程可中断重启（防止计时混乱）
- `Die` 为 virtual，玩家和敌人通过订阅 `Died` 事件各自处理死亡逻辑

### 3. Gun（武器基类）

**组件依赖**: Animator

**参数**:

| 参数 | 类型 | 访问级别 | 说明 |
|------|------|----------|------|
| `interval` | float | public | 射击间隔（秒） |
| `damage` | int | public | 弹药伤害值（默认15，传递给Bullet/Rocket） |
| `bulletPrefab` | GameObject | public | 子弹预制体 |
| `shellPrefab` | GameObject | public | 弹壳预制体（可选） |
| `muzzlePos` | Transform | protected | 枪口子物体位置 |
| `shellPos` | Transform | protected | 弹壳弹出子物体位置 |

**虚方法**:

| 方法 | 修饰符 | 默认实现 | 说明 |
|------|--------|----------|------|
| `GetAimTargetPosition()` | protected virtual | 鼠标世界坐标 | 获取瞄准目标位置 |
| `GetAimDirection()` | protected virtual | 目标位置到枪的方向 | 获取瞄准方向（归一化） |
| `ShouldFire()` | protected virtual | `Input.GetButton("Fire1")` | 判断是否应该开火 |
| `GetOwner()` | protected virtual | `transform.root.gameObject` | 获取发射者引用 |
| `Shoot()` | protected virtual | 射击计时器 + ShouldFire判断 + Fire | 射击逻辑 |
| `Fire()` | protected virtual | 生成子弹 + SetOwner + 设置damage + 弹壳 | 发射逻辑 |

**工具方法**:

| 方法 | 修饰符 | 说明 |
|------|--------|------|
| `TryGetRaycastHit(float distance, out RaycastHit2D)` | protected | Raycast检测，自动跳过自身碰撞体 |
| `GetTargetHealth(Collider2D)` | protected | 获取碰撞体的Health组件，自动跳过自身 |

**逻辑说明**:
- `Update()` 中通过虚方法获取瞄准方向和开火触发，枪始终朝向瞄准方向
- 瞄准方向为零向量时回退到 `transform.right`
- 鼠标在枪左侧时翻转枪的Y轴缩放
- `Fire()` 中子弹有 ±5° 的随机散布，调用 `SetOwner()` 设置归属和Layer，设置 `damage`
- 所有实例化都通过 `ObjectPool` 对象池
- 子类只需重写虚方法即可适配不同操控模式（玩家鼠标 vs 敌人AI）

### 4. Pistol（手枪）

继承自 `Gun`，无额外参数和逻辑，使用基类的默认射击行为。

**当前参数**: interval=0.5, damage=15, bulletPrefab=Bullet, shellPrefab=BulletShell

### 5. Shotgun（霰弹枪）

继承自 `Gun`，重写 `Fire()` 实现多发子弹扇形散射。

**额外参数**:

| 参数 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `bulletNum` | int | 3 | 每次射击弹丸数量 |
| `bulletAngle` | float | 15 | 相邻弹丸间的夹角（度） |

**当前参数**: interval=1, damage=10, bulletPrefab=Bullet, shellPrefab=BulletShell

**散射算法**:
- 奇数弹丸：以中位数弹丸为中心对称分布
- 偶数弹丸：在奇数基础上偏移半个角度
- 每个Bullet都调用 `SetOwner(GetOwner())` 和设置 `damage`

### 6. Rifle（步枪）

继承自 `Gun`，重写 `Fire()` 实现射线检测 + 弹道轨迹线 + 伤害判定。

**当前参数**: interval=0.2, damage=8, bulletPrefab=BulletTracer, shellPrefab=BulletShell

**逻辑说明**:
- 使用 `TryGetRaycastHit(30f)` 进行射线检测，自动跳过自身碰撞体
- 命中后通过 `GetTargetHealth()` 获取Health组件并调用 `TakeDamage(damage)`
- 使用 `LineRenderer` 绘制从枪口到命中点的弹道轨迹
- 不发射实体子弹，而是即命中

### 7. Lasergun（激光枪）

继承自 `Gun`，重写 `Shoot()` 和 `Fire()`，实现持续激光束 + 持续伤害。

**额外参数**:

| 参数 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `dps` | int | 30 | 激光每秒伤害 |

**当前参数**: interval=0, bulletPrefab=null, shellPrefab=null

**逻辑说明**:
- 按住鼠标左键持续发射激光，松开停止
- 使用枪口上的 `LineRenderer` 绘制激光线
- 激光终点显示 `Effect` 特效
- 使用 `TryGetRaycastHit(30f)` 检测，命中后按 DPS 计算帧伤害：`Mathf.Max(1, Mathf.RoundToInt(dps * Time.deltaTime))`
- 持续照射时每帧对目标造成伤害

### 8. RocketLauncher（火箭筒）

继承自 `Gun`，重写 `Fire()` 实现多发火箭弹扇形散射 + 延迟发射。

**额外参数**:

| 参数 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `rocketNum` | int | 3 | 每次发射火箭数量 |
| `rocketAngle` | float | 15 | 相邻火箭间夹角（度） |

**当前参数**: interval=1, damage=40, bulletPrefab=Rocket, shellPrefab=null

**逻辑说明**:
- 先播放射击动画，0.2秒后延迟发射
- 火箭弹使用 `Rocket.SetTarget(mousePos)` 追踪目标点
- 每个Rocket都调用 `SetOwner(GetOwner())` 和设置 `damage`
- 散射算法与 Shotgun 相同

### 9. Bullet（子弹）

**组件**: SpriteRenderer, Rigidbody2D, CircleCollider2D(isTrigger), Bullet

**参数**:

| 参数 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `speed` | float | 15 | 子弹飞行速度 |
| `damage` | int | 15 | 子弹伤害值 |
| `owner` | GameObject | null | 发射该子弹的角色 |
| `explosionPrefab` | GameObject | Explosion | 碰撞爆炸特效预制体 |

**核心方法**:

| 方法 | 说明 |
|------|------|
| `SetSpeed(Vector2 direction)` | 设置子弹飞行方向和速度（由Gun.Fire调用） |
| `SetOwner(GameObject ownerObj)` | 记录发射者，根据发射者Layer动态设置子弹Layer：Player→PlayerBullet, Enemy→EnemyBullet |
| `OnTriggerEnter2D` | 碰撞时跳过自身发射者 → 查找Health并TakeDamage → 爆炸特效 → 回收到对象池 |

**碰撞逻辑**:
- 先检查碰撞体是否为发射者自身（`other.transform.root.gameObject == owner`），是则跳过
- 查找碰撞体的 `Health` 组件（向上查找父级），有则调用 `TakeDamage(damage)`
- 无论是否有Health都播放爆炸特效并回收子弹

### 10. Rocket（火箭弹）

**组件**: SpriteRenderer, Rigidbody2D, BoxCollider2D(isTrigger), Rocket

**参数**:

| 参数 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `speed` | float | 15 | 火箭飞行速度 |
| `lerp` | float | 0.5 | 转向插值系数 |
| `damage` | int | 40 | 火箭伤害值 |
| `owner` | GameObject | null | 发射者 |
| `explosionPrefab` | GameObject | RoctetExplosion | 碰撞爆炸特效预制体 |

**核心方法**:

| 方法 | 说明 |
|------|------|
| `SetTarget(Vector2 target)` | 设置追踪目标点（由RocketLauncher调用） |
| `SetOwner(GameObject ownerObj)` | 同Bullet.SetOwner，动态设置Layer |
| `FixedUpdate` | 使用Slerp插值朝目标转向，到达目标1单位距离内停止 |
| `OnTriggerEnter2D` | 碰撞时跳过自身发射者 → 查找Health并TakeDamage → 爆炸特效 → 回收到对象池 |

**OnEnable重置**:
- 重置 `arrived=false`、`owner=null`、速度归零，确保从对象池取出时状态干净

### 11. BulletShell（弹壳）

**组件**: SpriteRenderer, Rigidbody2D, BulletShell

**参数**:

| 参数 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `speed` | float | 5 | 弹壳弹出速度 |
| `stopTime` | float | 0.5 | 弹壳停止前的运动时间 |
| `fadeSpeed` | float | 0.01 | 弹壳淡出速度 |

**逻辑说明**:
- `OnEnable` 时以 ±30° 随机角度向上弹出
- 重力缩放为3，模拟弹壳掉落
- `stopTime` 后停止运动，重力归零，开始淡出
- 淡出完毕后回收到对象池

### 12. BulletTracer（弹道轨迹线）

**组件**: LineRenderer, BulletTracer

**参数**:

| 参数 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `fadeSpeed` | float | 0.1 | 轨迹线淡出速度 |

**逻辑说明**:
- `OnEnable` 时开始淡出 LineRenderer 的透明度
- 淡出完毕后回收到对象池

### 13. Explosion（爆炸特效）

**组件**: SpriteRenderer, Animator, Explosion

**逻辑说明**:
- 播放爆炸动画，当动画播放完毕（normalizedTime >= 1）时回收到对象池

### 14. ObjectPool（对象池）

**单例模式**，非 MonoBehaviour

**核心方法**:

| 方法 | 说明 |
|------|------|
| `GetObject(GameObject prefab)` | 从池中取出对象，池空则实例化新对象 |
| `PushObject(GameObject obj)` | 将对象放回池中并隐藏 |

**逻辑说明**:
- 使用 `Dictionary<string, Queue<GameObject>>` 按预制体名管理池
- 自动创建 `ObjectPool` 根物体和按预制体名分类的子容器
- 所有子弹/弹壳/爆炸特效/敌人都通过对象池管理，避免频繁 Instantiate/Destroy
- 玩家和敌人共用同一 Bullet/Rocket 预制体，Layer 在 `GetObject` 后由 `SetOwner` 动态设置

### 15. CameraFollow（相机跟随）

**挂载对象**: Main Camera

**参数**:

| 参数 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `target` | Transform | — | 跟随目标（Player） |
| `smoothSpeed` | float | — | 平滑跟随速度 |
| `offset` | Vector3 | — | 位置偏移 |
| `pixelPerUnit` | float | 16 | 像素对齐单位，防止子像素抖动 |

**逻辑说明**:
- `LateUpdate` 中使用 `Lerp` 平滑插值到目标位置
- 像素对齐：将摄像机位置对齐到 `1/pixelPerUnit` 的整数倍，避免2D像素抖动

### 16. Enemy（敌人AI状态机）

**组件依赖**: Rigidbody2D (RequireComponent), Animator (RequireComponent), Health (RequireComponent)

**枚举**: `EnemyState { Patrol, Attack, Normal }`

**状态机**:

```
                玩家进入detectRadius
  Patrol ─────────────────────→ Attack
    ↑                               │
    │                          玩家离开loseRadius(以anchorPoint为中心)
    │                               ↓
    │                          Normal (向anchorPoint行进)
    │                               │
    └──── 到达anchorPoint后 ←───────┘
```

**参数**:

| 参数 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `detectRadius` | float | 7f | 巡逻状态检测玩家的半径 |
| `loseRadius` | float | 15f | 攻击状态失去目标的半径（以anchorPoint为中心） |
| `minAttackDist` | float | 2f | 攻击状态靠近玩家的最小距离 |
| `maxAttackDist` | float | 5f | 攻击状态远离玩家的最大距离 |
| `attackDuration` | float | 1.2f | 攻击时间（秒） |
| `ceaseDuration` | float | 3f | 停火时间（秒） |
| `patrolSpeed` | float | 3f | 巡逻移动速度 |
| `chaseSpeed` | float | 5f | 追击/靠近移动速度 |
| `retreatSpeed` | float | 4f | 远离玩家移动速度 |
| `returnSpeed` | float | 4f | 返回anchorPoint的移动速度 |
| `patrolRadius` | float | 3f | 巡逻随机目标点半径 |

**核心方法**:

| 方法 | 修饰符 | 说明 |
|------|--------|------|
| `UpdatePatrol()` | private | 巡逻：检测玩家→随机等待1~3s→走向随机目标点 |
| `UpdateAttack()` | private | 攻击：检测脱战→瞄准玩家→攻击/停火循环→根据距离走位 |
| `UpdateNormal()` | private | 归位：向anchorPoint行进，到达后恢复巡逻 |
| `CheckTransitionToAttack()` | private | 玩家进入detectRadius时切换到Attack，记录anchorPoint |
| `CheckTransitionToNormal()` | private | 玩家离开loseRadius时切换到Normal |
| `HandleAttackMovement()` | private | 距离<min→远离，距离>max→追击，否则站定 |
| `MoveToward(Vector2, float)` | private | 向目标移动（设置Rigidbody2D速度+面朝方向+动画） |
| `GetRandomPatrolTarget()` | private | 在patrolCenter附近随机生成巡逻目标 |
| `OnEnemyDie()` | private | 死亡：停火+停步+禁用碰撞体/渲染/武器，0.5s后回收到对象池 |
| `ResetEnemy()` | private | 重置所有状态（从对象池取出时调用） |

**事件订阅**:
- `health.Damaged` → `OnEnemyDamaged()` 打印血量日志
- `health.Died` → `OnEnemyDie()` 死亡处理

**巡逻逻辑**:
- 每帧先检测玩家是否进入 detectRadius
- 到达巡逻目标点附近后随机等待1~3秒，然后生成新随机目标
- 在 patrolCenter（初始位置）周围 patrolRadius 半径内随机巡逻

**攻击逻辑**:
- 每帧先检测玩家是否离开 loseRadius（以anchorPoint为中心）
- 攻击/停火循环：attackDuration秒开火 → ceaseDuration秒停火
- 攻击时通知 EnemyGun 瞄准玩家并开火
- 根据与玩家距离决定走位：太近→远离(retreatSpeed)，太远→追击(chaseSpeed)，适中→站定

**对象池兼容**:
- `OnEnable()` 调用 `ResetEnemy()` 重置状态，确保从对象池取出时干净
- 死亡后0.5秒回收到对象池，回收前重置Health和所有状态

### 17. EnemyGun（敌人专用枪）

**继承**: `Gun`

**设计思路**: 不重写 `Fire()`，只重写瞄准和开火触发虚方法，使用基类Fire的单发子弹逻辑（与Pistol相同）。

**重写方法**:

| 方法 | 实现 |
|------|------|
| `GetAimTargetPosition()` | 返回 `aimTarget`（由AI设置） |
| `GetAimDirection()` | 返回 `(aimTarget - position).normalized` |
| `ShouldFire()` | 返回 `shouldFire`（由AI控制） |
| `GetOwner()` | 返回 `transform.root.gameObject` |

**外部接口（由Enemy.cs调用）**:

| 方法 | 签名 | 说明 |
|------|------|------|
| `SetAimTarget` | `public void SetAimTarget(Vector2 target)` | AI设置瞄准方向 |
| `TriggerFire` | `public void TriggerFire(bool fire)` | AI控制开火/停火 |

## 武器参数汇总

| 武器 | 射击间隔(s) | 伤害 | 弹药类型 | 特殊参数 | 射击方式 |
|------|-------------|------|----------|----------|----------|
| Pistol | 0.5 | 15 | Bullet | — | 单发，±5°散布 |
| Shotgun | 1.0 | 10 | Bullet | bulletNum=3, bulletAngle=15° | 扇形散射 |
| Rifle | 0.2 | 8 | BulletTracer | — | 射线即时命中 |
| Lasergun | 0 | dps=30 | — | — | 持续激光束 |
| RocketLauncher | 1.0 | 40 | Rocket | rocketNum=3, rocketAngle=15° | 延迟0.2s扇形发射 |
| EnemyGun | 0.5 | 15 | Bullet | — | 单发（AI控制） |

## 可修改的参数与接口

### 玩家参数

| 参数 | 位置 | 当前值 | 修改建议 |
|------|------|--------|----------|
| 移动速度 `speed` | PlayerMovement 组件 | 6 | 增大=更快，减小=更慢 |
| 最大生命值 `maxHealth` | Health 组件 | 100 | 增大=更耐打 |
| 无敌时间 `invincibleDuration` | Health 组件 | 0.4s | 增大=受伤后无敌更久 |

### 敌人参数

| 参数 | 位置 | 当前值 | 修改建议 |
|------|------|--------|----------|
| 检测半径 `detectRadius` | Enemy 组件 | 7 | 增大=更远发现玩家 |
| 脱战半径 `loseRadius` | Enemy 组件 | 15 | 增大=更难脱战 |
| 靠近最小距离 `minAttackDist` | Enemy 组件 | 2 | 增大=更远开始后退 |
| 远离最大距离 `maxAttackDist` | Enemy 组件 | 5 | 增大=更远开始追击 |
| 攻击时间 `attackDuration` | Enemy 组件 | 1.2s | 增大=开火更久 |
| 停火时间 `ceaseDuration` | Enemy 组件 | 3s | 减小=开火更频繁 |
| 巡逻速度 `patrolSpeed` | Enemy 组件 | 3 | 增大=巡逻更快 |
| 追击速度 `chaseSpeed` | Enemy 组件 | 5 | 增大=追击更快 |
| 后退速度 `retreatSpeed` | Enemy 组件 | 4 | 增大=后退更快 |
| 返回速度 `returnSpeed` | Enemy 组件 | 4 | 增大=归位更快 |
| 巡逻半径 `patrolRadius` | Enemy 组件 | 3 | 增大=巡逻范围更大 |
| 最大生命值 `maxHealth` | Health 组件 | 50 | 增大=更耐打 |
| 无敌时间 `invincibleDuration` | Health 组件 | 0.2s | 增大=受伤后无敌更久 |

### 武器参数

| 参数 | 位置 | 当前值 | 修改建议 |
|------|------|--------|----------|
| 射击间隔 `interval` | 各枪 Gun 组件 | 0.2~1.0 | 减小=射速快，增大=射速慢 |
| 伤害值 `damage` | 各枪 Gun 组件 | 8~40 | 增大=单发伤害更高 |
| 子弹散布角度 | Gun.Fire() 代码中 | ±5° | 修改 `Random.Range(-5f, 5f)` |
| 霰弹弹丸数 `bulletNum` | Shotgun 组件 | 3 | 增大=更密集 |
| 霰弹夹角 `bulletAngle` | Shotgun 组件 | 15° | 增大=散射更开 |
| 火箭数量 `rocketNum` | RocketLauncher 组件 | 3 | 增大=更多火箭 |
| 火箭夹角 `rocketAngle` | RocketLauncher 组件 | 15° | 增大=散射更开 |
| 火箭延迟 `DelayFire` | RocketLauncher 代码 | 0.2s | 修改延迟时间 |
| 步枪射程 | Rifle 代码 | 30 | 修改 `Raycast` 距离 |
| 激光射程 | Lasergun 代码 | 30 | 修改 `Raycast` 距离 |
| 激光DPS `dps` | Lasergun 组件 | 30 | 增大=激光伤害更高 |

### 弹药参数

| 参数 | 位置 | 当前值 | 修改建议 |
|------|------|--------|----------|
| 子弹速度 `speed` | Bullet 组件 | 15 | 增大=子弹更快 |
| 火箭速度 `speed` | Rocket 组件 | 15 | 增大=火箭更快 |
| 火箭转向 `lerp` | Rocket 组件 | 0.5 | 增大=追踪更灵敏 |
| 弹壳弹出速度 `speed` | BulletShell 组件 | 5 | 修改弹出力度 |
| 弹壳停止时间 `stopTime` | BulletShell 组件 | 0.5 | 修改运动时长 |
| 弹壳淡出速度 `fadeSpeed` | BulletShell 组件 | 0.01 | 增大=更快消失 |
| 轨迹淡出速度 `fadeSpeed` | BulletTracer 组件 | 0.1 | 增大=轨迹更快消失 |

### 相机参数

| 参数 | 位置 | 当前值 | 修改建议 |
|------|------|--------|----------|
| 平滑速度 `smoothSpeed` | CameraFollow 组件 | — | 增大=跟随更紧，减小=更慵懒 |
| 偏移 `offset` | CameraFollow 组件 | — | 调整相机相对玩家的偏移 |
| 像素对齐 `pixelPerUnit` | CameraFollow 组件 | 16 | 匹配精灵的PPU值，防止抖动 |

### 可扩展接口

| 接口 | 类 | 说明 |
|------|-----|------|
| `Gun.GetAimTargetPosition()` | virtual | 重写自定义瞄准目标位置（敌人AI用） |
| `Gun.GetAimDirection()` | virtual | 重写自定义瞄准方向 |
| `Gun.ShouldFire()` | virtual | 重写自定义开火触发（敌人AI用） |
| `Gun.GetOwner()` | virtual | 重写自定义发射者引用 |
| `Gun.Shoot()` | virtual | 重写自定义射击逻辑（如Lasergun） |
| `Gun.Fire()` | virtual | 重写自定义发射逻辑（如Shotgun/Rifle/RocketLauncher） |
| `Gun.TryGetRaycastHit()` | protected | Raycast检测工具方法，自动跳过自身碰撞体 |
| `Gun.GetTargetHealth()` | protected | 获取碰撞体Health组件，自动跳过自身 |
| `Bullet.SetSpeed(Vector2)` | public | 由Gun调用设置子弹方向 |
| `Bullet.SetOwner(GameObject)` | public | 由Gun调用设置归属和Layer |
| `Rocket.SetTarget(Vector2)` | public | 由RocketLauncher调用设置追踪目标 |
| `Rocket.SetOwner(GameObject)` | public | 由Gun调用设置归属和Layer |
| `Health.TakeDamage(int)` | public | 对目标造成伤害 |
| `Health.Die()` | virtual | 重写自定义死亡逻辑 |
| `Health.Damaged` | event | 订阅受伤事件 |
| `Health.Died` | event | 订阅死亡事件 |
| `Health.ResetHealth()` | public | 重置生命值（游戏重置/对象池回收时调用） |
| `EnemyGun.SetAimTarget(Vector2)` | public | AI设置瞄准方向 |
| `EnemyGun.TriggerFire(bool)` | public | AI控制开火/停火 |
| `ObjectPool.GetObject(GameObject)` | public static | 从对象池取出对象 |
| `ObjectPool.PushObject(GameObject)` | public static | 将对象放回对象池 |

## 当前缺少的功能（改进方向）

1. **没有游戏流程** — 没有开始/结束/重新开始逻辑（玩家死亡仅打印Game Over）
2. **没有UI系统** — 没有血条、弹药数、分数等HUD
3. **没有音效** — 没有任何AudioSource/AudioClip
4. **没有波次/关卡系统** — 没有敌人生成逻辑（当前场景手动放置敌人）
5. **武器没有弹药限制** — 所有武器无限弹药
6. **没有多种敌人类型** — 当前只有一种敌人（EnemyType1），状态机预留了扩展
7. **敌人没有掉落物** — 击杀敌人没有奖励/掉落
8. **没有受伤反馈** — 受伤时没有闪烁/屏幕震动等视觉反馈（Health已支持invincibleDuration）

## 快速修改指南

### 添加新武器

1. 在 `Assets/Scripts/` 创建新类继承 `Gun`
2. 重写 `Fire()` 方法实现自定义射击逻辑
3. 在 Player 下创建武器子物体，添加对应脚本
4. 添加 Muzzle 和 BulletShell 子物体作为生成点
5. 将武器添加到 PlayerMovement 的 `guns` 数组
6. 如需AI控制，继承 `Gun` 重写 `GetAimDirection()`/`ShouldFire()` 即可（参考EnemyGun）

### 添加新敌人类型

1. 在 `Assets/Scripts/` 创建新类继承 `Enemy` 或新建AI控制器
2. 重写状态方法或新增 `EnemyState` 枚举值和对应Update方法
3. 如需不同武器，创建新的 `Gun` 子类（如EnemyShotgun），在敌人上替换EnemyGun
4. 创建敌人预制体，配置所有组件和参数
5. `EnemyState` 枚举预留扩展，新增状态（如Flee/Stun）只需添加枚举值和对应Update方法

### 添加可受伤对象

1. 在对象上添加 `Health` 组件，配置 `maxHealth` 和 `invincibleDuration`
2. 订阅 `health.Damaged` 和 `health.Died` 事件处理逻辑
3. 设置对象 Layer 为 `Player` 或 `Enemy`（确保碰撞矩阵正确）
4. 如需自定义死亡逻辑，继承 `Health` 重写 `Die()`

### 修改地图大小

1. 选中 Grid 下的 Ground/Wall/Tilemap
2. 使用 Tilemap 编辑工具修改瓦片
3. Wall 的 TilemapCollider2D 会自动更新碰撞

### 调整游戏手感

- **角色移速**: Player → PlayerMovement → speed
- **玩家血量**: Player → Health → maxHealth
- **射击频率**: 各武器 → Gun → interval
- **武器伤害**: 各武器 → Gun → damage
- **子弹速度**: Bullet/Rocket 预制体 → speed
- **散射角度**: Shotgun/RocketLauncher → bulletAngle/rocketAngle
- **敌人灵敏度**: Enemy → detectRadius/loseRadius/chaseSpeed
- **相机跟随**: Main Camera → CameraFollow → smoothSpeed

### 修改规则

1. 修改的时候要保证未来能够随时扩展，不能完全写死，这是要严格遵守的规则
2. 修改要保证变量的统一命名规范，避免使用不同的命名规范，同个对象使用一个变量名
