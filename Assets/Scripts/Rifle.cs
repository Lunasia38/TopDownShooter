using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Rifle : Gun
{
    protected override void Fire()
    {
        animator.SetTrigger("Shoot");

        Vector2 endPoint = muzzlePos.position + (Vector3)(direction * 30f);
        if (TryGetRaycastHit(30f, out RaycastHit2D hit2D))
        {
            Health targetHealth = GetTargetHealth(hit2D.collider);
            if (targetHealth != null)
                targetHealth.TakeDamage(damage);

            endPoint = hit2D.point;
        }

        GameObject bullet = ObjectPool.Instance.GetObject(bulletPrefab);
        LineRenderer tracer = bullet.GetComponent<LineRenderer>();
        tracer.SetPosition(0, muzzlePos.position);
        tracer.SetPosition(1, endPoint);

        if (shellPrefab != null && shellPos != null)
        {
            GameObject shell = ObjectPool.Instance.GetObject(shellPrefab);
            shell.transform.position = shellPos.position;
            shell.transform.rotation = shellPos.rotation;
        }

        ConsumeWeaponShot();
    }
}
