using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Rocket : MonoBehaviour
{
    public float lerp;
    public float speed = 15;
    public int damage = 40;
    public GameObject owner;
    public GameObject explosionPrefab;
    new private Rigidbody2D rigidbody;
    private Vector3 targetPos;
    private Vector3 direction;
    private bool arrived;

    private void Awake()
    {
        rigidbody = GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        arrived = false;
        owner = null;
        rigidbody.linearVelocity = Vector2.zero;
        gameObject.layer = 0;
    }

    public void SetTarget(Vector2 _target)
    {
        arrived = false;
        targetPos = _target;
    }

    public void SetOwner(GameObject ownerObj)
    {
        owner = ownerObj;
        if (ownerObj == null)
            return;

        if (ownerObj.layer == LayerMask.NameToLayer("Player"))
            gameObject.layer = LayerMask.NameToLayer("PlayerBullet");
        else if (ownerObj.layer == LayerMask.NameToLayer("Enemy"))
            gameObject.layer = LayerMask.NameToLayer("EnemyBullet");
    }

    private void FixedUpdate()
    {
        direction = (targetPos - transform.position).normalized;

        if (!arrived)
        {
            transform.right = Vector3.Slerp(transform.right, direction, lerp / Vector2.Distance(transform.position, targetPos));
            rigidbody.linearVelocity = transform.right * speed;
        }
        if (Vector2.Distance(transform.position, targetPos) < 1f && !arrived)
        {
            arrived = true;
        }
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

        arrived = true;
        rigidbody.linearVelocity = Vector2.zero;
        ObjectPool.Instance.PushObject(gameObject);
    }
}
