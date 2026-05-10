using UnityEngine;

public class FistGun : Gun
{
    protected override void Start()
    {
        base.Start();
        damage = 10;
        interval = 0.5f;
    }

    protected override void Fire()
    {
        animator.SetTrigger("Shoot");

        GameObject bullet = ObjectPool.Instance.GetObject(bulletPrefab);
        bullet.transform.position = muzzlePos.position;

        float angle = Random.Range(-0.25f, 0.25f);
        Bullet bulletComponent = bullet.GetComponent<Bullet>();
        bulletComponent.SetSpeed(Quaternion.AngleAxis(angle, Vector3.forward) * direction);
        bulletComponent.SetOwner(GetOwner());
        bulletComponent.damage = damage;

        if (shellPrefab != null && shellPos != null)
        {
            GameObject shell = ObjectPool.Instance.GetObject(shellPrefab);
            shell.transform.position = shellPos.position;
            shell.transform.rotation = shellPos.rotation;
        }
    }
}
