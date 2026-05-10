# AI 生产用技术文档

本文档面向 AI 编程助手，提供实现"玩家受伤与死亡"和"敌人系统"所需的完整技术规格。所有改造必须基于现有代码结构，保证向后兼容和可扩展性。

---

## 一、现有代码改造清单

### 必须修改的现有文件

| 文件 | 改造原因 | 改造范围 |
|------|----------|----------|
| `Gun.cs` | 硬编码鼠标瞄准+玩家输入，敌人无法复用 | 抽取瞄准目标和开火触发为可重写接口 |
| `Bullet.cs` | 无伤害值、无所属方标识、碰撞无过滤 | 增加 damage 字段和 owner 标识，按 Layer 过滤碰撞 |
| `Rocket.cs` | 无伤害值、无所属方标识 | 同 Bullet，增加 damage 和 owner |
| `Rifle.cs` | Raycast 无伤害判定 | Raycast 命中后对目标造成伤害 |
| `Lasergun.cs` | Raycast 无伤害判定 | 同 Rifle |
| `PlayerMovement.cs` | 无生命值、无受伤逻辑、无死亡状态 | 增加 Health 组件引用，死亡时禁用输入 |

### 必须新建的文件

| 文件 | 职责 |
|------|------|
| `Health.cs` | 通用生命值组件（玩家/敌人共用） |
| `Enemy.cs` | 敌人 AI 状态机主控制器 |
| `EnemyGun.cs` | 敌人专用枪（继承 Gun，AI 控制瞄准和开火） |

---

## 二、Layer 碰撞矩阵设计

### 新增 Layer

| Layer 名称 | Layer Index | 用途 |
|------------|-------------|------|
| `Player` | 6 | 玩家角色 |
| `Enemy` | 7 | 敌人角色 |
| `PlayerBullet` | 8 | 玩家发射的子弹/火箭 |
| `EnemyBullet` | 9 | 敌人发射的子弹/火箭 |

### 碰撞矩阵规则

```
                    Player  Enemy  PlayerBullet  EnemyBullet  Wall(Default)
Player                -       ×         ×            ✓            ✓
Enemy                 ×       -         ✓            ×            ✓
PlayerBullet          ×       ✓         -            -            ✓ (销毁)
EnemyBullet           ✓       ×         -            -            ✓ (销毁)
```

- `×` = 不碰撞（Edit → Project Settings → Physics 2D → Layer Collision Matrix 取消勾选）
- `✓` = 碰撞
- 玩家子弹只打敌人，敌人子弹只打玩家，子弹之间互不碰撞
- **友伤规则**: 玩家子弹不伤害玩家自己，敌人子弹不伤害敌人自己（通过 Layer 碰撞矩阵实现）
- **实施方式**: Edit → Project Settings → Physics 2D → Layer Collision Matrix 中配置

### 对象 Layer 分配

| 对象 | Layer |
|------|-------|
| Player | Player |
| Enemy | Enemy |
| 玩家枪发射的 Bullet | PlayerBullet |
| 敌人枪发射的 Bullet | EnemyBullet |
| 玩家枪发射的 Rocket | PlayerBullet |
| 敌人枪发射的 Rocket | EnemyBullet |
| Wall (Tilemap) | Default |

---

## 三、Health 通用生命值组件

### 文件: `Health.cs`

```
命名空间: 无（与项目现有风格一致）
挂载对象: Player、Enemy
```

### 字段设计

| 字段 | 类型 | 访问级别 | 默认值 | 说明 |
|------|------|----------|--------|------|
| `maxHealth` | int | public | 100 | 最大生命值 |
| `currentHealth` | int | public (读) / private (写) | 100 | 当前生命值 |
| `invincibleDuration` | float | public | 0.4f | 受伤后无敌时间（秒） |
| `isInvincible` | bool | public (读) / private (写) | false | 是否处于无敌状态 |
| `isDead` | bool | public (读) / private (写) | false | 是否已死亡 |

### 方法设计

| 方法 | 签名 | 说明 |
|------|------|------|
| `TakeDamage` | `public void TakeDamage(int damageAmount)` | 扣血入口。若无敌或已死亡则跳过。扣血后启动无敌协程，HP 归零时调用 Die |
| `Die` | `protected virtual void Die()` | 死亡处理。isDead=true。子类重写实现具体死亡逻辑 |
| `InvincibleCoroutine` | `private IEnumerator InvincibleCoroutine()` | 受伤无敌协程。设置 isInvincible=true，等待 invincibleDuration 秒后恢复 |
| `ResetHealth` | `public void ResetHealth()` | 重置生命值到满血，清除无敌和死亡状态。用于游戏重新开始 |

### 关键逻辑

- `TakeDamage` 流程: 检查 isInvincible/isDead → 扣血 → 启动无敌协程 → 检查是否归零
- 无敌期间可通过 SpriteRenderer 闪烁（可选，非必需）
- `Die` 设计为 virtual，玩家和敌人可以各自重写

### Player 上的 Health 配置

| 字段 | 值 |
|------|-----|
| `maxHealth` | 100 |
| `invincibleDuration` | 0.4 |

### Enemy 上的 Health 配置

| 字段 | 值 |
|------|-----|
| `maxHealth` | 50 |
| `invincibleDuration` | 0.2 |

---

## 四、Bullet / Rocket 改造

### Bullet.cs 改造

#### 新增字段

| 字段 | 类型 | 访问级别 | 说明 |
|------|------|----------|------|
| `damage` | int | public | 子弹伤害值 |
| `owner` | GameObject | public | 发射该子弹的角色（Player 或 Enemy） |
| `ownerLayer` | int | private | 发射者的 Layer，用于初始化子弹自身 Layer |

#### 新增/修改方法

| 方法 | 签名 | 说明 |
|------|------|------|
| `SetSpeed` | `public void SetSpeed(Vector2 direction)` | 保持不变 |
| `SetOwner` | `public void SetOwner(GameObject ownerObj)` | 新增。记录发射者，并根据发射者 Layer 设置子弹自身 Layer：Player→PlayerBullet, Enemy→EnemyBullet |
| `OnTriggerEnter2D` | `private void OnTriggerEnter2D(Collider2D other)` | 改造。碰撞时先检查目标是否有 Health 组件，有则调用 `TakeDamage(damage)`，然后无论是否有 Health 都播放爆炸特效并回收子弹 |

#### SetOwner 逻辑

```
if (ownerObj.layer == LayerMask.NameToLayer("Player"))
    gameObject.layer = LayerMask.NameToLayer("PlayerBullet");
else if (ownerObj.layer == LayerMask.NameToLayer("Enemy"))
    gameObject.layer = LayerMask.NameToLayer("EnemyBullet");
owner = ownerObj;
```

#### OnTriggerEnter2D 改造逻辑

```
Health targetHealth = other.GetComponent<Health>();
if (targetHealth != null)
    targetHealth.TakeDamage(damage);

// 生成爆炸特效 + 回收子弹（原有逻辑不变）
GameObject exp = ObjectPool.Instance.GetObject(explosionPrefab);
exp.transform.position = transform.position;
ObjectPool.Instance.PushObject(gameObject);
```

#### Bullet 预制体参数（玩家用）

| 字段 | 值 |
|------|-----|
| `damage` | 15 (Pistol 默认，其他武器可不同) |
| `speed` | 15 (保持不变) |
| Layer | 运行时由 SetOwner 动态设置 |

### Rocket.cs 改造

#### 新增字段

| 字段 | 类型 | 访问级别 | 说明 |
|------|------|----------|------|
| `damage` | int | public | 火箭伤害值 |
| `owner` | GameObject | public | 发射者 |

#### 新增方法

| 方法 | 签名 | 说明 |
|------|------|------|
| `SetOwner` | `public void SetOwner(GameObject ownerObj)` | 同 Bullet.SetOwner |

#### OnTriggerEnter2D 改造

同 Bullet：检查 Health → TakeDamage → 爆炸特效 → 回收

### Rifle.cs 改造

#### Fire() 改造逻辑

```
RaycastHit2D hit2D = Physics2D.Raycast(muzzlePos.position, direction, 30);

// 新增：对命中目标造成伤害
Health targetHealth = hit2D.collider?.GetComponent<Health>();
if (targetHealth != null)
    targetHealth.TakeDamage(damage);

// 原有弹道轨迹逻辑不变
GameObject bullet = ObjectPool.Instance.GetObject(bulletPrefab);
LineRenderer tracer = bullet.GetComponent<LineRenderer>();
tracer.SetPosition(0, muzzlePos.position);
tracer.SetPosition(1, hit2D.point);

GameObject shell = ObjectPool.Instance.GetObject(shellPrefab);
shell.transform.position = shellPos.position;
shell.transform.rotation = shellPos.rotation;
```

#### 新增字段

| 字段 | 类型 | 说明 |
|------|------|------|
| `damage` | int | 步枪单发伤害 |

### Lasergun.cs 改造

#### Fire() 改造逻辑

```
RaycastHit2D hit2D = Physics2D.Raycast(muzzlePos.position, direction, 30);

// 新增：对命中目标造成伤害（持续照射需考虑帧率，用 deltaTime 控制 DPS）
Health targetHealth = hit2D.collider?.GetComponent<Health>();
if (targetHealth != null)
    targetHealth.TakeDamage(Mathf.RoundToInt(dps * Time.deltaTime));

// 原有激光渲染逻辑不变
laser.SetPosition(0, muzzlePos.position);
laser.SetPosition(1, hit2D.point);
effect.transform.position = hit2D.point;
effect.transform.forward = -direction;
```

#### 新增字段

| 字段 | 类型 | 说明 |
|------|------|------|
| `dps` | int | 激光每秒伤害 |

---

## 五、Gun 基类改造

### 改造目标

将 `Gun.cs` 从"硬编码鼠标瞄准+玩家输入"改造为"支持玩家和敌人两种操控模式"。

### 核心思路

- 把"获取瞄准目标"和"是否触发开火"从 `Update` 中抽离为虚方法
- 玩家的枪（Pistol/Shotgun/Rifle/Lasergun/RocketLauncher）重写这些虚方法，保持鼠标+键盘行为
- 敌人的枪（EnemyGun）重写这些虚方法，改为 AI 控制行为

### 新增字段

| 字段 | 类型 | 访问级别 | 说明 |
|------|------|----------|------|
| `damage` | int | public | 该枪发射的弹药伤害值（传递给 Bullet/Rocket） |

### 新增虚方法

| 方法 | 签名 | 默认实现 | 说明 |
|------|------|----------|------|
| `GetAimDirection` | `protected virtual Vector2 GetAimDirection()` | 返回 `(mousePos - position).normalized` | 获取瞄准方向 |
| `ShouldFire` | `protected virtual bool ShouldFire()` | 返回 `Input.GetButton("Fire1")` | 判断是否应该开火 |
| `GetOwner` | `protected virtual GameObject GetOwner()` | 返回 `transform.root.gameObject` | 获取发射者引用 |

### Update 方法改造

```
protected virtual void Update()
{
    direction = GetAimDirection();
    transform.right = direction;

    // 翻转逻辑（保持不变）
    if (direction.x < 0)
        transform.localScale = new Vector3(flipY, -flipY, 1);
    else
        transform.localScale = new Vector3(flipY, flipY, 1);

    Shoot();
}
```

### Shoot 方法改造

```
protected virtual void Shoot()
{
    if (timer != 0)
    {
        timer -= Time.deltaTime;
        if (timer <= 0)
            timer = 0;
    }

    if (ShouldFire())
    {
        if (timer == 0)
        {
            timer = interval;
            Fire();
        }
    }
}
```

### Fire 方法改造（基类）

```
protected virtual void Fire()
{
    animator.SetTrigger("Shoot");

    GameObject bullet = ObjectPool.Instance.GetObject(bulletPrefab);
    bullet.transform.position = muzzlePos.position;

    float angel = Random.Range(-5f, 5f);
    Bullet bulletComponent = bullet.GetComponent<Bullet>();
    bulletComponent.SetSpeed(Quaternion.AngleAxis(angel, Vector3.forward) * direction);
    bulletComponent.SetOwner(GetOwner());       // 新增
    bulletComponent.damage = damage;            // 新增

    if (shellPrefab != null)
    {
        GameObject shell = ObjectPool.Instance.GetObject(shellPrefab);
        shell.transform.position = shellPos.position;
        shell.transform.rotation = shellPos.rotation;
    }
}
```

### 各子类 Fire 改造要点

**Shotgun.Fire()**: 每个 Bullet 都调用 `SetOwner(GetOwner())` 和设置 `damage`

**Rifle.Fire()**: Raycast 命中后调用 `TakeDamage(damage)`，无需 SetOwner

**Lasergun.Fire()**: Raycast 命中后按 DPS 调用 `TakeDamage`

**RocketLauncher.Fire()**: 每个 Rocket 都调用 `SetOwner(GetOwner())` 和设置 `damage`

### 各枪伤害配置

| 武器 | damage 值 | 说明 |
|------|-----------|------|
| Pistol | 15 | 按需求文档 |
| Shotgun | 10 | 单发较低，靠弹丸数补偿 |
| Rifle | 8 | 高射速，单发低 |
| Lasergun | dps=30 | 持续伤害 |
| RocketLauncher | 40 | 单发高伤害 |

---

## 六、PlayerMovement 改造

### 改造要点

- 增加 `Health` 组件引用
- 死亡时禁用移动输入和武器切换
- 玩家 Health 的 Die 重写：打印 "Game Over" 到控制台，禁用 PlayerMovement 和所有武器

### 新增字段

| 字段 | 类型 | 访问级别 | 说明 |
|------|------|----------|------|
| `health` | Health | private | 自身 Health 组件引用 |

### 修改要点

- `Start()`: `health = GetComponent<Health>();`
- `Update()`: 在执行移动和切换武器前检查 `if (health.isDead) return;`
- 新增 `OnPlayerDie()` 方法：当 Health 触发 Die 时调用，Debug.Log("Game Over")，禁用自身 enabled

### 游戏重置

- 调用 `health.ResetHealth()`
- 重新启用 PlayerMovement.enabled = true
- 激活第一把武器，禁用其余武器
- 重置 gunNum = 0

---

## 七、Enemy 敌人系统

### 文件: `Enemy.cs`

### 状态机设计

```
                玩家进入7m范围
  Patrol ─────────────────────→ Attack
    ↑                               │
    │                          玩家离开15m范围(以记录点A为中心)
    │                               ↓
    │                          Normal (向A点行进)
    │                               │
    └──── 到达A点后 ←───────────────┘
```

### 字段设计

| 字段 | 类型 | 访问级别 | 默认值 | 说明 |
|------|------|----------|--------|------|
| `detectRadius` | float | public | 7f | 巡逻状态检测玩家的半径 |
| `loseRadius` | float | public | 15f | 攻击状态失去目标的半径（以记录点A为中心） |
| `minAttackDist` | float | public | 2f | 攻击状态靠近玩家的最小距离 |
| `maxAttackDist` | float | public | 5f | 攻击状态远离玩家的最大距离 |
| `attackDuration` | float | public | 1.2f | 攻击时间（秒） |
| `ceaseDuration` | float | public | 3f | 停火时间（秒） |
| `patrolSpeed` | float | public | 3f | 巡逻移动速度 |
| `chaseSpeed` | float | public | 5f | 追击/靠近移动速度 |
| `retreatSpeed` | float | public | 4f | 远离玩家移动速度 |
| `returnSpeed` | float | public | 4f | 返回记录点的移动速度 |
| `state` | EnemyState | private | Patrol | 当前状态 |
| `anchorPoint` | Vector2? | private | null | 进入攻击状态时记录的位置A |
| `attackTimer` | float | private | 0 | 攻击/停火计时器 |
| `isAttacking` | bool | private | false | 是否处于攻击阶段（true=攻击时间，false=停火时间） |
| `patrolTarget` | Vector2 | private | - | 巡逻目标点 |
| `patrolWaitTimer` | float | private | 0 | 巡逻等待计时器 |
| `health` | Health | private | - | 自身 Health 组件引用 |
| `enemyGun` | EnemyGun | private | - | 敌人枪组件引用 |
| `rigidbody` | Rigidbody2D | private | - | 刚体引用 |
| `animator` | Animator | private | - | 动画器引用 |
| `playerTransform` | Transform | private | - | 玩家 Transform 缓存 |

### 枚举: EnemyState

```
public enum EnemyState
{
    Patrol,
    Attack,
    Normal
}
```

### 方法设计

| 方法 | 签名 | 说明 |
|------|------|------|
| `Start` | `void Start()` | 初始化组件引用，缓存玩家 Transform，设置初始巡逻目标 |
| `Update` | `void Update()` | 根据状态分发到对应处理方法 |
| `UpdatePatrol` | `private void UpdatePatrol()` | 巡逻状态逻辑 |
| `UpdateAttack` | `private void UpdateAttack()` | 攻击状态逻辑 |
| `UpdateNormal` | `private void UpdateNormal()` | 正常状态逻辑（向记录点A行进） |
| `CheckTransitionToAttack` | `private void CheckTransitionToAttack()` | 巡逻中检测玩家是否进入 detectRadius |
| `CheckTransitionToNormal` | `private void CheckTransitionToNormal()` | 攻击中检测玩家是否离开 loseRadius |
| `MoveToward` | `private void MoveToward(Vector2 target, float moveSpeed)` | 向目标点移动（设置 Rigidbody2D 速度） |
| `GetRandomPatrolTarget` | `private Vector2 GetRandomPatrolTarget()` | 在当前位置附近随机生成巡逻目标点 |
| `GetDistanceToPlayer` | `private float GetDistanceToPlayer()` | 获取敌人到玩家的距离 |
| `GetDistanceToAnchor` | `private float GetDistanceToAnchor()` | 获取玩家到记录点A的距离 |
| `OnDie` | `protected void OnDie()` | 敌人死亡处理（禁用组件，延迟后通过对象池回收） |

### 敌人预制体与对象池

- 敌人需要制作成预制体（如 `Enemy.prefab`），存放在 `Assets/Prefabs/` 下
- Enemy.cs 新增 `OnEnable` 方法：重置状态（Patrol）、重置 Health、清除 anchorPoint，确保从对象池取出时状态干净
- 敌人死亡流程：`Health.Die()` → `OnDie()` 禁用 Enemy/Collider2D/EnemyGun/SpriteRenderer → 延迟0.5秒 → `ObjectPool.Instance.PushObject(gameObject)`
- 敌人生成时通过 `ObjectPool.Instance.GetObject(enemyPrefab)` 获取

### UpdatePatrol 逻辑

```
1. CheckTransitionToAttack() — 每帧检测玩家是否进入 detectRadius
2. 若当前无巡逻目标或已到达巡逻目标附近：
   a. 随机等待 1~3 秒
   b. 生成新的随机巡逻目标 GetRandomPatrolTarget()
3. 向巡逻目标移动 MoveToward(patrolTarget, patrolSpeed)
4. 设置动画 isMoving
```

### UpdateAttack 逻辑

```
1. CheckTransitionToNormal() — 检测玩家是否离开 loseRadius
2. 攻击/停火计时器循环：
   a. 若 isAttacking=true（攻击时间）：
      - attackTimer += deltaTime
      - 瞄准玩家方向
      - 通知 EnemyGun 开火
      - 根据与玩家距离决定移动：
        * dist < minAttackDist → 远离玩家 MoveToward(远离方向, retreatSpeed)
        * dist > maxAttackDist → 靠近玩家 MoveToward(玩家方向, chaseSpeed)
        * 否则 → 不移动
      - 若 attackTimer >= attackDuration → 切换到停火：isAttacking=false, attackTimer=0
   b. 若 isAttacking=false（停火时间）：
      - attackTimer += deltaTime
      - 根据与玩家距离决定移动（与攻击时间相同，但不开火）
      - 若 attackTimer >= ceaseDuration → 切换到攻击：isAttacking=true, attackTimer=0
3. 设置动画 isMoving / Shoot
```

### UpdateNormal 逻辑

```
1. 向 anchorPoint 行进 MoveToward(anchorPoint, returnSpeed)
2. 若到达 anchorPoint 附近（距离 < 0.5）：
   a. 清除 anchorPoint
   b. 切换到 Patrol 状态
3. 设置动画 isMoving
```

### CheckTransitionToAttack 逻辑

```
float dist = GetDistanceToPlayer();
if (dist <= detectRadius)
{
    state = EnemyState.Attack;
    anchorPoint = transform.position;  // 记录当前位置为A
    isAttacking = true;
    attackTimer = 0;
}
```

### CheckTransitionToNormal 逻辑

```
if (anchorPoint != null)
{
    float distToAnchor = Vector2.Distance(playerTransform.position, anchorPoint.Value);
    if (distToAnchor > loseRadius)
    {
        state = EnemyState.Normal;
    }
}
```

### 敌人死亡

- Enemy 上挂载 Health 组件
- Health 的 Die 触发时：禁用 Enemy 组件、禁用 Collider2D、禁用 EnemyGun，播放死亡动画（如有），延迟后通过 ObjectPool 回收整个敌人对象
- 回收前需将敌人状态重置：ResetHealth、恢复 Patrol 状态、清除 anchorPoint，以便下次从对象池取出时状态干净

---

## 八、EnemyGun 敌人专用枪

### 文件: `EnemyGun.cs`

### 继承关系

```
Gun (基类)
 └── EnemyGun (重写瞄准和开火触发)
```

### 设计思路

EnemyGun 不重写 `Fire()`，只重写"瞄准方向"和"开火触发"，因此可以与 Pistol/Shotgun/Rifle 等弹药逻辑自由组合。

但为了简化第一种敌人的实现，EnemyGun 直接继承 Gun，使用基类 Fire() 的单发子弹逻辑（与 Pistol 相同）。

### 字段设计

| 字段 | 类型 | 访问级别 | 说明 |
|------|------|----------|------|
| `aimTarget` | Vector2 | private | AI 设置的瞄准目标点 |
| `shouldFire` | bool | private | AI 设置的是否应该开火 |

### 重写方法

| 方法 | 实现 |
|------|------|
| `GetAimDirection()` | 返回 `(aimTarget - position).normalized` |
| `ShouldFire()` | 返回 `shouldFire` |
| `GetOwner()` | 返回 `transform.root.gameObject` |
| `Update()` | 不再读取鼠标和输入，只调用 `Shoot()` |

### 外部接口（由 Enemy.cs 调用）

| 方法 | 签名 | 说明 |
|------|------|------|
| `SetAimTarget` | `public void SetAimTarget(Vector2 target)` | AI 设置瞄准方向 |
| `TriggerFire` | `public void TriggerFire(bool fire)` | AI 控制开火/停火 |

---

## 九、敌人场景对象结构

```
Enemy (Layer: Enemy)
├── SpriteRenderer (复用 Knight 精灵)
├── Animator (复用 Player.controller)
├── BoxCollider2D (isTrigger=false)
├── Rigidbody2D (gravityScale=0, bodyType=Dynamic, constraints=FreezeRotation)
├── Health (maxHealth=50, invincibleDuration=0.2)
├── Enemy
│   └── EnemyGun (interval=0.5, damage=15, bulletPrefab=Bullet, shellPrefab=BulletShell)
│       ├── Muzzle (Transform)
│       └── BulletShell (Transform)
```

### 敌人子弹 Layer 处理

- EnemyGun 的 `Fire()` 中调用 `bullet.SetOwner(GetOwner())`
- `SetOwner` 检测到 Enemy Layer 后将子弹设为 EnemyBullet Layer
- 敌人子弹的 Bullet 预制体与玩家共用同一个，Layer 在运行时动态设置

### ObjectPool 兼容性

- 当前 ObjectPool 按 prefab name 分池
- 敌人子弹和玩家子弹使用同一个 Bullet prefab，对象池会正常工作
- 子弹的 Layer 在 `GetObject` 之后由 `SetOwner` 动态设置
- `PushObject` 回收时不需要重置 Layer，因为下次 `GetObject` 后会重新设置

---

## 十、实施顺序

按以下顺序逐步实施，每步完成后可独立测试：

### 步骤 1: Layer 与碰撞矩阵
1. 在 Unity 中添加 Player/Enemy/PlayerBullet/EnemyBullet 四个 Layer
2. 设置 Physics 2D Layer Collision Matrix
3. 将 Player 对象的 Layer 设为 Player

### 步骤 2: Health 组件
1. 创建 `Health.cs`
2. 在 Player 上添加 Health 组件，配置 maxHealth=100, invincibleDuration=0.4
3. 测试：在 Update 中按测试键调用 TakeDamage，验证扣血和无敌

### 步骤 3: Bullet 改造
1. 在 Bullet.cs 中添加 damage、owner 字段和 SetOwner 方法
2. 改造 OnTriggerEnter2D：查找 Health 并调用 TakeDamage
3. 测试：玩家射击子弹碰到自身（临时测试），验证伤害生效

### 步骤 4: Gun 基类改造
1. 抽取 GetAimDirection/ShouldFire/GetOwner 虚方法
2. 改造 Update/Shoot/Fire 使用虚方法
3. Fire 中增加 SetOwner 和 damage 传递
4. 改造所有子类（Shotgun/Rifle/Lasergun/RocketLauncher）适配
5. 测试：验证玩家5种武器行为不变

### 步骤 5: PlayerMovement 改造
1. 增加 Health 引用和死亡检测
2. 死亡时打印 "Game Over" 并禁用输入
3. 测试：手动调用 TakeDamage 验证死亡流程

### 步骤 6: Rocket/Rifle/Lasergun 伤害
1. Rocket 添加 damage、owner、SetOwner
2. Rifle 的 Raycast 命中后 TakeDamage
3. Lasergun 的 Raycast 命中后按 DPS TakeDamage
4. 测试：各武器对自身（临时）造成伤害

### 步骤 7: EnemyGun
1. 创建 EnemyGun.cs
2. 重写 GetAimDirection/ShouldFire/GetOwner
3. 提供 SetAimTarget/TriggerFire 公共接口
4. 测试：手动设置瞄准目标和开火，验证子弹发射和 Layer

### 步骤 8: Enemy
1. 创建 Enemy.cs，实现三状态 AI
2. 创建敌人场景对象，配置所有组件
3. 测试：敌人巡逻、检测玩家、攻击、追击、返回

---

## 十一、关键参数速查表

### 玩家参数

| 参数 | 值 | 位置 |
|------|-----|------|
| 玩家最大生命值 | 100 | Health.maxHealth |
| 玩家无敌时间 | 0.4s | Health.invincibleDuration |
| 手枪子弹伤害 | 15 | Gun.damage (Pistol) |

### 敌人参数

| 参数 | 值 | 位置 |
|------|-----|------|
| 检测玩家半径 | 7 | Enemy.detectRadius |
| 失去目标半径 | 15 | Enemy.loseRadius |
| 靠近最小距离 | 2 | Enemy.minAttackDist |
| 远离最大距离 | 5 | Enemy.maxAttackDist |
| 攻击时间 | 1.2s | Enemy.attackDuration |
| 停火时间 | 3s | Enemy.ceaseDuration |
| 巡逻速度 | 3 | Enemy.patrolSpeed |
| 追击速度 | 5 | Enemy.chaseSpeed |
| 远离速度 | 4 | Enemy.retreatSpeed |
| 返回速度 | 4 | Enemy.returnSpeed |
| 敌人最大生命值 | 50 | Health.maxHealth |
| 敌人无敌时间 | 0.2s | Health.invincibleDuration |
| 敌人子弹伤害 | 15 | EnemyGun.damage |

---

## 十二、命名规范

- 所有新增脚本不使用命名空间（与现有 Gun/Bullet/Rocket 等保持一致）
- 字段命名使用 camelCase（与现有 `interval`/`speed`/`flipY` 保持一致）
- 公共方法使用 PascalCase（与现有 `SetSpeed`/`SetTarget` 保持一致）
- 枚举使用 PascalCase（`EnemyState`）
- 变量名与需求文档术语保持一致（detectRadius/loseRadius/anchorPoint）

---

## 十三、扩展性约定

1. Health 是通用组件，未来任何需要生命值的对象（玩家/敌人/Boss/可破坏物）都可挂载
2. EnemyState 枚举预留扩展，未来新增状态（如 Flee/Stun）只需添加枚举值和对应 Update 方法
3. Gun 的虚方法设计允许任意 AI 控制器驱动枪械，未来 Boss 可以有自己的 Gun 子类
4. 子弹的 owner 标识支持任意 Layer，未来新增阵营只需扩展 SetOwner 逻辑
5. 所有数值参数均为 public 字段，可在 Inspector 中调整，不写死在代码中
