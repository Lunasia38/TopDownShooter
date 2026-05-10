using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Health))]
public class PlayerMovement : MonoBehaviour
{
    public float speed;

    private Vector2 input;
    private Vector2 mousePos;
    private Animator animator;
    private Rigidbody2D rigidbody2D;
    private Health health;
    private int activeEquipmentIndex;
    private PlayerDataSO playerData;
    private InventoryManager inventoryManager;
    private Dictionary<WeaponType, Gun> weaponGunMap;
    private Gun[] equipmentGuns;
    private FistGun fistGun;

    public bool IsUsingItem
    {
        get
        {
            return QuickBarUIManager.Instance != null && QuickBarUIManager.Instance.IsUsingItem;
        }
    }

    private void OnEnable()
    {
        SubscribeInventoryEvents();
        SubscribeSaveEvents();
    }

    private void Start()
    {
        animator = GetComponent<Animator>();
        rigidbody2D = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
        if (health == null)
            health = gameObject.AddComponent<Health>();

        health.Damaged += OnPlayerDamaged;
        health.Died += OnPlayerDie;

        inventoryManager = InventoryManager.Instance;
        playerData = inventoryManager != null ? inventoryManager.playerData : null;
        SubscribeInventoryEvents();
        SubscribeSaveEvents();

        BuildWeaponMap();

        equipmentGuns = new Gun[InventoryManager.EQUIPMENT_CAPACITY];
        activeEquipmentIndex = playerData != null
            ? Mathf.Clamp(playerData.activeEquipmentIndex, 0, InventoryManager.EQUIPMENT_CAPACITY - 1)
            : 0;

        ApplyPlayerData();
        SyncEquipment();
    }

    private void Update()
    {
        if (health.isDead)
        {
            rigidbody2D.linearVelocity = Vector2.zero;
            animator.SetBool("isMoving", false);
            return;
        }

        if (Input.GetKeyDown(KeyCode.Alpha1))
            SwitchEquipment(0);

        if (Input.GetKeyDown(KeyCode.Alpha2))
            SwitchEquipment(1);

        input.x = Input.GetAxisRaw("Horizontal");
        input.y = Input.GetAxisRaw("Vertical");

        float moveSpeed = speed;
        if (IsUsingItem && QuickBarUIManager.Instance != null)
            moveSpeed *= QuickBarUIManager.Instance.CurrentSlowMultiplier;

        rigidbody2D.linearVelocity = input.normalized * moveSpeed;
        mousePos = Camera.main != null
            ? Camera.main.ScreenToWorldPoint(Input.mousePosition)
            : transform.position + Vector3.right;

        if (mousePos.x > transform.position.x)
            transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        else
            transform.rotation = Quaternion.Euler(0f, 180f, 0f);

        animator.SetBool("isMoving", input != Vector2.zero);
    }

    private void OnDisable()
    {
        UnsubscribeInventoryEvents();
        UnsubscribeSaveEvents();
    }

    private void OnDestroy()
    {
        UnsubscribeInventoryEvents();
        UnsubscribeSaveEvents();

        if (health == null)
            return;

        health.Damaged -= OnPlayerDamaged;
        health.Died -= OnPlayerDie;
    }

    private void BuildWeaponMap()
    {
        weaponGunMap = new Dictionary<WeaponType, Gun>();
        Gun[] guns = GetComponentsInChildren<Gun>(true);

        for (int i = 0; i < guns.Length; i++)
        {
            Gun gun = guns[i];
            if (gun == null)
                continue;

            gun.gameObject.SetActive(false);

            if (gun is FistGun fist)
            {
                fistGun = fist;
                continue;
            }

            WeaponType? weaponType = GetWeaponType(gun);
            if (weaponType.HasValue)
                weaponGunMap[weaponType.Value] = gun;
        }
    }

    private void SyncEquipment()
    {
        if (equipmentGuns == null || inventoryManager == null || inventoryManager.EquipmentGrid == null)
        {
            ActivateCurrentWeapon();
            return;
        }

        for (int i = 0; i < equipmentGuns.Length; i++)
        {
            equipmentGuns[i] = null;

            InventorySlotData slot = inventoryManager.EquipmentGrid.GetSlot(i);
            if (slot == null || slot.IsEmpty())
                continue;

            ItemDefinition definition = inventoryManager.itemDatabase != null
                ? inventoryManager.itemDatabase.GetItem(slot.itemID)
                : null;
            if (definition == null || definition.itemType != ItemType.Weapon || definition.weaponData == null)
                continue;

            if (!weaponGunMap.TryGetValue(definition.weaponData.weaponType, out Gun gun))
                continue;

            gun.damage = definition.weaponData.damage;
            gun.interval = definition.weaponData.fireRate;
            equipmentGuns[i] = gun;
        }

        ActivateCurrentWeapon();
    }

    private void SwitchEquipment(int targetIndex)
    {
        if (targetIndex < 0 || targetIndex >= InventoryManager.EQUIPMENT_CAPACITY)
            return;

        if (activeEquipmentIndex != targetIndex)
            QuickBarUIManager.Instance?.CancelCurrentItemUse();

        activeEquipmentIndex = targetIndex;
        ActivateCurrentWeapon();
    }

    private void ActivateCurrentWeapon()
    {
        HideAllWeapons();

        Gun currentGun = equipmentGuns != null && activeEquipmentIndex >= 0 && activeEquipmentIndex < equipmentGuns.Length
            ? equipmentGuns[activeEquipmentIndex]
            : null;

        if (currentGun != null)
            currentGun.gameObject.SetActive(true);
        else if (fistGun != null)
            fistGun.gameObject.SetActive(true);

        if (playerData != null)
            playerData.activeEquipmentIndex = activeEquipmentIndex;
    }

    private void HideAllWeapons()
    {
        if (weaponGunMap != null)
        {
            foreach (KeyValuePair<WeaponType, Gun> pair in weaponGunMap)
            {
                if (pair.Value != null)
                    pair.Value.gameObject.SetActive(false);
            }
        }

        if (fistGun != null)
            fistGun.gameObject.SetActive(false);
    }

    private void SubscribeInventoryEvents()
    {
        if (InventoryManager.Instance == null)
            return;

        InventoryManager.Instance.SlotChanged -= OnEquipmentChanged;
        InventoryManager.Instance.SlotChanged += OnEquipmentChanged;
    }

    private void UnsubscribeInventoryEvents()
    {
        if (InventoryManager.Instance == null)
            return;

        InventoryManager.Instance.SlotChanged -= OnEquipmentChanged;
    }

    private void SubscribeSaveEvents()
    {
        if (SaveManager.Instance == null)
            return;

        SaveManager.Instance.OnLoad -= OnSaveDataLoaded;
        SaveManager.Instance.OnLoad += OnSaveDataLoaded;
    }

    private void UnsubscribeSaveEvents()
    {
        if (SaveManager.Instance == null)
            return;

        SaveManager.Instance.OnLoad -= OnSaveDataLoaded;
    }

    private void OnSaveDataLoaded()
    {
        inventoryManager = InventoryManager.Instance;
        playerData = inventoryManager != null ? inventoryManager.playerData : null;
        activeEquipmentIndex = playerData != null
            ? Mathf.Clamp(playerData.activeEquipmentIndex, 0, InventoryManager.EQUIPMENT_CAPACITY - 1)
            : activeEquipmentIndex;

        ApplyPlayerData();
        SyncEquipment();
    }

    private void ApplyPlayerData()
    {
        if (playerData == null || health == null)
            return;

        speed = playerData.moveSpeed;
        health.SetMaxHealth(playerData.maxHealth);

        if (playerData.currentHealth <= 0)
        {
            health.ResetHealth();
            playerData.currentHealth = playerData.maxHealth;
        }
        else
        {
            health.SetCurrentHealth(playerData.currentHealth);
        }
    }

    private void OnEquipmentChanged(InventoryGridType gridType, int slotIndex)
    {
        if (gridType == InventoryGridType.Equipment)
            SyncEquipment();
    }

    private WeaponType? GetWeaponType(Gun gun)
    {
        if (gun is Pistol)
            return WeaponType.Pistol;
        if (gun is Shotgun)
            return WeaponType.Shotgun;
        if (gun is Rifle)
            return WeaponType.Rifle;
        if (gun is Lasergun)
            return WeaponType.Laser;
        if (gun is RocketLauncher)
            return WeaponType.RocketLauncher;

        return null;
    }

    private void OnPlayerDamaged(int currentHealth, int maxHealth)
    {
        if (playerData != null)
            playerData.currentHealth = currentHealth;

        Debug.Log($"Player HP: {currentHealth}/{maxHealth}");
    }

    private void OnPlayerDie()
    {
        QuickBarUIManager.Instance?.CancelCurrentItemUse();
        Debug.Log("Game Over");
        rigidbody2D.linearVelocity = Vector2.zero;
        animator.SetBool("isMoving", false);
        HideAllWeapons();
        InventoryManager.Instance?.OnExtractFailed();

        if (playerData != null)
            playerData.currentHealth = playerData.maxHealth;

        enabled = false;
    }
}
