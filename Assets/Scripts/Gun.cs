using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Gun : MonoBehaviour
{
    public float interval; // 射击间隔（秒），控制射速
    public int damage = 15; // 子弹伤害值
    public GameObject bulletPrefab; // 子弹预制体
    public GameObject shellPrefab; // 弹壳预制体（可选）
    protected Transform muzzlePos; // 枪口位置（子物体 "Muzzle"）
    protected Transform shellPos; // 弹壳抛出点（子物体 "BulletShell"）
    protected Vector2 mousePos; // 鼠标世界坐标
    protected Vector2 direction; // 当前瞄准方向（归一化）
    protected float timer; // 射击冷却倒计时
    protected float flipY; // 原始Y轴缩放，用于左右翻转武器
    protected Animator animator; // 射击动画

    protected virtual void Start()
    {
        animator = GetComponent<Animator>(); 
        muzzlePos = transform.Find("Muzzle"); // 找枪口
        shellPos = transform.Find("BulletShell");  // 找弹壳点
        flipY = transform.localScale.y; // 记录原始Y缩放
    }

    protected virtual void Update()
    {
        mousePos = GetAimTargetPosition();  // 1. 获取鼠标世界坐标
        direction = GetAimDirection();  // 2. 计算方向

        if (direction == Vector2.zero)  // 保险：防止零向量
            direction = transform.right;

        transform.right = direction;  // 3. 让枪的X轴（右侧）对准目标

        if (direction.x < 0)
            transform.localScale = new Vector3(flipY, -flipY, 1);
        else
            transform.localScale = new Vector3(flipY, flipY, 1);

        Shoot();  // 5. 执行射击逻辑
    }

    protected virtual Vector2 GetAimTargetPosition()
    {
        if (Camera.main == null)
            return transform.position + transform.right;  // 没相机就朝前

        return Camera.main.ScreenToWorldPoint(Input.mousePosition); // 屏幕→世界坐标
    }

    protected virtual Vector2 GetAimDirection()
    {
        Vector2 aimDirection = mousePos - new Vector2(transform.position.x, transform.position.y);
        if (aimDirection.sqrMagnitude <= Mathf.Epsilon)  // 距离几乎为0
            return transform.right;             // 默认朝右

        return aimDirection.normalized;  // 归一化，只保留方向
    }

    protected virtual bool ShouldFire()
    {
        PlayerMovement playerMovement = GetComponentInParent<PlayerMovement>();
        if (playerMovement != null && playerMovement.IsUsingItem)
            return false;

        return Input.GetButton("Fire1");  // 默认鼠标左键按住连发
    }

    protected virtual GameObject GetOwner()
    {
        return transform.root.gameObject;
    }

    protected virtual void Shoot()
    {
        // 1. 倒计时
        if (timer != 0)
        {
            timer -= Time.deltaTime;
            if (timer <= 0)
                timer = 0;
        }
        // 2. 检测输入 + 冷却完毕
        if (ShouldFire())
        {
            if (timer == 0)
            {
                timer = interval;
                Fire();
            }
        }
    }

    protected virtual void Fire()
    {
        // 1. 播放动画
        animator.SetTrigger("Shoot");

        // 2. 从对象池取子弹（非 Instantiate，性能更好）
        GameObject bullet = ObjectPool.Instance.GetObject(bulletPrefab);
        bullet.transform.position = muzzlePos.position;

        // 3. 计算随机散布（±5度）
        float angel = Random.Range(-5f, 5f);
        Bullet bulletComponent = bullet.GetComponent<Bullet>();
        bulletComponent.SetSpeed(Quaternion.AngleAxis(angel, Vector3.forward) * direction);
        
        // 4. 设置子弹归属和伤害
        bulletComponent.SetOwner(GetOwner());
        bulletComponent.damage = damage;

        // 5. 生成弹壳（可选）
        if (shellPrefab != null && shellPos != null)
        {
            GameObject shell = ObjectPool.Instance.GetObject(shellPrefab);
            shell.transform.position = shellPos.position;
            shell.transform.rotation = shellPos.rotation;
        }

        ConsumeWeaponShot();
    }

    protected bool TryGetRaycastHit(float distance, out RaycastHit2D validHit)
    {
        RaycastHit2D[] hits = Physics2D.RaycastAll(muzzlePos.position, direction, distance);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || IsOwnerCollider(hit.collider))
                continue;  // 跳过自己和空碰撞体

            validHit = hit;
            return true;
        }

        validHit = default;
        return false;
    }

    protected Health GetTargetHealth(Collider2D collider)
    {
        if (collider == null || IsOwnerCollider(collider))
            return null;

        return collider.GetComponentInParent<Health>();
    }

    private bool IsOwnerCollider(Collider2D collider)
    {
        return collider.transform.root.gameObject == GetOwner();
    }

    protected void ConsumeWeaponShot()
    {
        if (this is EnemyGun || this is FistGun)
            return;

        InventoryManager.Instance?.DecrementWeaponShots();
    }
}
