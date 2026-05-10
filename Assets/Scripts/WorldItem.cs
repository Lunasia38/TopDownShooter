using UnityEngine;

public class WorldItem : MonoBehaviour
{
    public string itemID;
    public int amount;
    public float pickupRadius = 1.5f;
    public SpriteRenderer spriteRenderer;

    private void Reset()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        CircleCollider2D circleCollider = GetComponent<CircleCollider2D>();
        if (circleCollider == null)
            circleCollider = gameObject.AddComponent<CircleCollider2D>();
        circleCollider.isTrigger = true;
        circleCollider.radius = pickupRadius;

        Rigidbody2D rigidbody2D = GetComponent<Rigidbody2D>();
        if (rigidbody2D == null)
            rigidbody2D = gameObject.AddComponent<Rigidbody2D>();
        rigidbody2D.gravityScale = 0f;
        rigidbody2D.bodyType = RigidbodyType2D.Kinematic;
    }

    public void Initialize(string id, int count, Sprite icon)
    {
        itemID = id;
        amount = count;
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null && icon != null)
            spriteRenderer.sprite = icon;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        InventoryManager inventoryManager = InventoryManager.Instance;
        if (inventoryManager == null)
            return;

        if (inventoryManager.PickupItem(itemID, amount))
            Destroy(gameObject);
    }
}
