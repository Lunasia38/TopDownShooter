using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float speed;
    public int damage = 15;
    public GameObject owner;
    public GameObject explosionPrefab;
    new private Rigidbody2D rigidbody;
    private int ownerLayer;

    void Awake()
    {
        rigidbody = GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        rigidbody.linearVelocity = Vector2.zero;
        gameObject.layer = 0;
        owner = null;
    }

    public void SetSpeed(Vector2 direction)
    {
        rigidbody.linearVelocity = direction * speed;
    }

    public void SetOwner(GameObject ownerObj)
    {
        owner = ownerObj;
        if (ownerObj == null)
            return;

        ownerLayer = ownerObj.layer;
        if (ownerLayer == LayerMask.NameToLayer("Player"))
            gameObject.layer = LayerMask.NameToLayer("PlayerBullet");
        else if (ownerLayer == LayerMask.NameToLayer("Enemy"))
            gameObject.layer = LayerMask.NameToLayer("EnemyBullet");
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (owner != null && other.transform.root.gameObject == owner)
            return;

        Health targetHealth = other.GetComponentInParent<Health>();
        if (targetHealth != null)
            targetHealth.TakeDamage(damage);

        GameObject exp = ObjectPool.Instance.GetObject(explosionPrefab);
        exp.transform.position = transform.position;

        rigidbody.linearVelocity = Vector2.zero;
        ObjectPool.Instance.PushObject(gameObject);
    }
}
