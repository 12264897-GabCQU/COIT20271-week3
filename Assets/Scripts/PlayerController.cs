using UnityEngine;

public class PlayerController : MonoBehaviour
{
    // ── Inspector fields — assign in the Inspector panel ───────
    [Header("Movement")]
    public float moveSpeed = 12f;
    // Tip: increase Rigidbody Drag to ~5 to make stopping feel snappy

    [Header("Shooting")]
    public GameObject bulletPrefab;   // Drag the Bullet prefab here
    public Transform  firePoint;      // Drag the FirePoint child here
    public float bulletSpeed = 22f;
    public float fireRate    = 0.25f; // Minimum seconds between shots

    // ── Private state ───────────────────────────────────────────
    private Rigidbody rb;
    private float nextFireTime = 0f;
    private bool setupOk = false;
    private bool hasLoggedShootConfigError = false;

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        if (rb == null)
        {
            Debug.LogError("[PlayerController] Missing Rigidbody on player.");
            return;
        }

        // Validate that all required references have been assigned
        if (bulletPrefab == null)
            Debug.LogError("[PlayerController] bulletPrefab is not assigned!");
        else if (firePoint == null)
            Debug.LogError("[PlayerController] firePoint is not assigned!");
        else
            setupOk = true;

        // Freeze rotations so the sphere doesn't tumble
        rb.constraints = RigidbodyConstraints.FreezeRotation;
    }

    // FixedUpdate → physics forces (runs at fixed time step, not frame rate)
    void FixedUpdate()
    {
        HandleMovement();
    }

    // Update → input polling (runs every rendered frame)
    void Update()
    {
        // GetButtonDown("Fire1") = Left Ctrl / Left Mouse / Gamepad A by default
        // You can also keep KeyCode.Space here if preferred
        if (Input.GetButton("Fire1") || Input.GetKey(KeyCode.Space))
            TryShoot();
    }

    void HandleMovement()
    {
        float h = Input.GetAxisRaw("Horizontal"); // A/D — raw = no smoothing
        float v = Input.GetAxisRaw("Vertical");   // W/S — raw = no smoothing

        Vector3 dir = new Vector3(h, 0f, v).normalized;
        rb.AddForce(dir * moveSpeed, ForceMode.Force);

        // Keep the player from floating — clamp Y to ground level
        Vector3 pos = rb.position;
        if (pos.y != 0.5f)
        {
            pos.y = 0.5f;
            rb.MovePosition(pos);
        }
    }

    void TryShoot()
    {
        // Guard: skip if setup failed or cooldown hasn't expired
        if (!setupOk || Time.time < nextFireTime) return;

        // Re-check each shot to handle references that were destroyed at runtime.
        if (bulletPrefab == null || firePoint == null)
        {
            setupOk = false;
            if (!hasLoggedShootConfigError)
            {
                Debug.LogError("[PlayerController] bulletPrefab or firePoint is missing/destroyed at runtime. Assign a prefab asset from Project and a valid firePoint Transform.");
                hasLoggedShootConfigError = true;
            }
            return;
        }

        nextFireTime = Time.time + fireRate;

        // Spawn the bullet at the firePoint
        GameObject bullet = Instantiate(
            bulletPrefab,
            firePoint.position,
            firePoint.rotation
        );

        // Get Rigidbody and set velocity — guard against missing component
        Rigidbody bRb = bullet.GetComponent<Rigidbody>();
        if (bRb != null)
        {
            bRb.linearVelocity = firePoint.forward * bulletSpeed;
        }
        else
        {
            Debug.LogError("[PlayerController] Bullet prefab is missing a Rigidbody!");
        }

        // Auto-destroy after 4 seconds to prevent memory leaks
        Destroy(bullet, 4f);
    }
}