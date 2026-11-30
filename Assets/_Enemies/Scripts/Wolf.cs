using System;
using UnityEngine;

public sealed class Wolf : Enemy
{
    [Header("Projectile Prefab")]
    [SerializeField] private GameObject projectilePrefab;

    protected override bool InitiateAttack()
    {
        throw new NotImplementedException();
    }
}
