using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Projectile : MonoBehaviour
{ // imma be so honest i just yoinked this from my cpp game
    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (rb == null)
            Debug.LogError("RigidBody missing on Projectile!");

        // Lifetime is fixed due to the combat "arena" presumbaly being small
        Destroy(gameObject, 10f);
    }

    public void SetVelocity(Vector3 velocity)
    {
        rb.linearVelocity = velocity;
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Placeholder check since I don't think I have access to sheep at the moment
        if (collision.gameObject.CompareTag("SheepTEMP"))
        {
            Debug.Log("hit sheep!");
            Destroy(collision.gameObject);
        }
        Destroy(gameObject);
    }
}
