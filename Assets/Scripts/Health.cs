using System;
using System.Collections;
using UnityEngine;

public class Health : MonoBehaviour
{
    public int maxHealth = 100;// 最大生命值（可在Inspector调整）
    public float invincibleDuration = 0.4f;// 受伤后的无敌时间（秒）

    public int currentHealth { get; private set; }// 当前血量：外部能读，不能改
    public bool isInvincible { get; private set; }// 是否无敌：外部能读，不能改  
    public bool isDead { get; private set; }// 是否死亡：外部能读，不能改

    public event Action<int, int> Damaged;
    public event Action Died;

    private Coroutine invincibleCoroutine;

    private void Awake()
    {
        ResetHealth(); // 游戏开始时满血复活
    }

    public void TakeDamage(int damageAmount)
    {
        // 1. 防御性检查：已死亡 / 无敌中 / 无效伤害 → 直接无视
        if (isDead || isInvincible || damageAmount <= 0)
            return;
        // 2. 扣血（Mathf.Max防止扣成负数）
        currentHealth = Mathf.Max(0, currentHealth - damageAmount);
        // 3. 广播：我受伤了！（UI血条更新、播放受伤音效、角色闪白等）
        Damaged?.Invoke(currentHealth, maxHealth);
        // 4. 检查死亡
        if (currentHealth <= 0)
        {
            Die();
            return;
        }
        // 5. 启动无敌帧（如果之前有无敌协程在跑，先停掉，重新计时）
        if (invincibleCoroutine != null)
            StopCoroutine(invincibleCoroutine);

        invincibleCoroutine = StartCoroutine(InvincibleCoroutine());
    }

    protected virtual void Die()
    {
        if (isDead)
            return;

        isDead = true;
        Died?.Invoke();
    }

    public void ResetHealth()
    {
        // 如果有正在运行的无敌协程，先停掉，防止计时混乱
        if (invincibleCoroutine != null)
        {
            StopCoroutine(invincibleCoroutine);
            invincibleCoroutine = null;
        }

        currentHealth = maxHealth;
        isInvincible = false;
        isDead = false;
    }

    public void SetMaxHealth(int newMaxHealth)
    {
        maxHealth = Mathf.Max(1, newMaxHealth);
        if (currentHealth > maxHealth)
            currentHealth = maxHealth;
    }

    public void SetCurrentHealth(int newCurrentHealth)
    {
        currentHealth = Mathf.Clamp(newCurrentHealth, 0, maxHealth);
        isDead = currentHealth <= 0;
    }

    public void Heal(int healAmount)
    {
        if (isDead || healAmount <= 0)
            return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + healAmount);
        Damaged?.Invoke(currentHealth, maxHealth);
    }

    private IEnumerator InvincibleCoroutine()
    {
        isInvincible = true;
        yield return new WaitForSeconds(invincibleDuration);
        isInvincible = false;
        invincibleCoroutine = null;
    }
}
