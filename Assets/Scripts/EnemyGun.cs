using UnityEngine;

public class EnemyGun : Gun
{
    private Vector2 aimTarget;
    private bool shouldFire;

    protected override void Start()
    {
        base.Start();
        aimTarget = transform.position + transform.right;
    }

    protected override Vector2 GetAimTargetPosition()
    {
        return aimTarget;
    }

    protected override Vector2 GetAimDirection()
    {
        Vector2 aimDirection = aimTarget - new Vector2(transform.position.x, transform.position.y);
        if (aimDirection.sqrMagnitude <= Mathf.Epsilon)
            return transform.right;

        return aimDirection.normalized;
    }

    protected override bool ShouldFire()
    {
        return shouldFire;
    }

    protected override GameObject GetOwner()
    {
        return transform.root.gameObject;
    }

    public void SetAimTarget(Vector2 target)
    {
        aimTarget = target;
    }

    public void TriggerFire(bool fire)
    {
        shouldFire = fire;
    }
}
