using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Lasergun : Gun
{
    public int dps = 30;
    private GameObject effect;
    private LineRenderer laser;
    private bool isShooting;

    protected override void Start()
    {
        base.Start();
        laser = muzzlePos.GetComponent<LineRenderer>();
        effect = transform.Find("Effect").gameObject;
    }

    protected override void Shoot()
    {
        bool shouldFire = ShouldFire();
        if (shouldFire && !isShooting)
        {
            isShooting = true;
            laser.enabled = true;
            effect.SetActive(true);
            ConsumeWeaponShot();
        }
        else if (!shouldFire && isShooting)
        {
            isShooting = false;
            laser.enabled = false;
            effect.SetActive(false);
        }
        animator.SetBool("Shoot", isShooting);

        if (isShooting)
        {
            Fire();
        }
    }

    protected override void Fire()
    {
        Vector2 endPoint = muzzlePos.position + (Vector3)(direction * 30f);
        if (TryGetRaycastHit(30f, out RaycastHit2D hit2D))
        {
            Health targetHealth = GetTargetHealth(hit2D.collider);
            if (targetHealth != null)
                targetHealth.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(dps * Time.deltaTime)));

            endPoint = hit2D.point;
        }

        laser.SetPosition(0, muzzlePos.position);
        laser.SetPosition(1, endPoint);

        effect.transform.position = endPoint;
        effect.transform.forward = -direction;
    }
}
