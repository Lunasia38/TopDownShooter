using UnityEngine;

public class ItemPickup : MonoBehaviour
{
    public string itemID;
    public int amount = 1;
    public float pickupRadius = 1f;

    private void Reset()
    {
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

    private void OnValidate()
    {
        CircleCollider2D circleCollider = GetComponent<CircleCollider2D>();
        if (circleCollider != null)
            circleCollider.radius = pickupRadius;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        InventoryManager inventoryMgr = InventoryManager.Instance;
        if (inventoryMgr == null)
            return;

        if (inventoryMgr.PickupItem(itemID, amount))
        {
            Destroy(gameObject);
        }
        else
        {
            Debug.Log("[ItemPickup] Backpack full, cannot pick up " + itemID);
        }
    }
}
