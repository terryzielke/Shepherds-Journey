using UnityEngine;

public sealed class Wolf : Enemy
{
    [Header("Projectile Prefab")]
    [SerializeField, Min(1.0f)] private float projectileVelocity = 5f;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private Projectile projectilePrefab;

    private Timer windUp = new Timer();

    private bool hasAttackBegun = false;

    protected override void Awake()
    {
        if (float.IsNaN(projectileVelocity) || float.IsInfinity(projectileVelocity))
        {
            Debug.LogWarning("projectileVelocity value is invalid! Resetting to default (5f)...");
            projectileVelocity = 5f;
        }

        base.Awake();
    }

    private void Shoot()
    {
        if (spawnPoint == null || projectilePrefab == null)
        {
            Debug.LogError("spawnPoint and/or projectilePrefab haven't been assigned! Make sure both fields are filled in before continuing.");
            return;
        }

        Vector3 forwardVel = (transform.forward * projectileVelocity);

        Projectile curProjectile;

        curProjectile = Instantiate(projectilePrefab, spawnPoint.position, spawnPoint.rotation);
        curProjectile.SetVelocity(forwardVel);
        Debug.Log("projectile shot!");
    }

    protected override bool InitiateAttack()
    {
        if (!hasAttackBegun)
        {
            hasAttackBegun = true;
            windUp.Start(1f);
            Debug.Log("cooldown begun!");
        }
        
        else if (!windUp.IsRunning) {
            Shoot();
            hasAttackBegun = false;
            return true;
        }

        return false;
    }

    protected override void Update()
    {
        windUp.Tick(Time.deltaTime);
        base.Update();
    }
}
