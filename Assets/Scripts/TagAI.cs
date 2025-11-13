using UnityEngine;

public class TagAI : MonoBehaviour
{
    public float moveSpeed = 3f;
    public float rotationSpeed = 5f;
    public float updateInterval = 2f;

    private Transform playerTransform;
    private Rigidbody rb;
    private Vector3 lastKnownPosition;
    private Animator animator;
    private bool canMove = false; // Flag to control when the AI starts moving

    private void Start()
    {
        gameObject.transform.position = new Vector3(529.93f, 0.36f, 329.27f);
        gameObject.transform.rotation = Quaternion.identity;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            playerTransform = player.transform;
            lastKnownPosition = playerTransform.position;

            // Set initial rotation towards the player
            Vector3 directionToPlayer = (playerTransform.position - transform.position).normalized;
            if (directionToPlayer != Vector3.zero)
            {
                Quaternion initialRotation = Quaternion.LookRotation(directionToPlayer, Vector3.up);
                transform.rotation = initialRotation;
            }

            // Introduce a small delay before allowing movement
            Invoke("EnableMovement", 0.1f);
        }
        else
        {
            Debug.LogError("Player with tag 'Player' not found!");
            enabled = false;
            return;
        }

        rb = GetComponent<Rigidbody>();
        animator = GetComponent<Animator>();
        if (animator == null)
        {
            Debug.LogError("Animator component not found on this GameObject!");
            enabled = false;
            return;
        }

        InvokeRepeating("UpdateTargetPosition", 0f, updateInterval);
    }

    private void EnableMovement()
    {
        canMove = true;
    }

    private void FixedUpdate()
    {
        if (playerTransform != null && canMove)
        {
            MoveTowardsPlayerLastPosition();
        }
        else
        {
            rb.linearVelocity = Vector3.zero; // Ensure no movement if not allowed
        }

        float distanceToTarget = Vector3.Distance(transform.position, lastKnownPosition);

        if (distanceToTarget < 0.5f)
        {
            rb.linearVelocity = Vector3.zero;
        }

        if (animator != null && rb != null)
        {
            if (rb.linearVelocity.magnitude > 0.01f)
            {
                animator.SetFloat("Speed", rb.linearVelocity.magnitude);
            }
            else
            {
                animator.SetFloat("Speed", 0f);
            }
        }
    }

    private void UpdateTargetPosition()
    {
        if (playerTransform != null)
        {
            lastKnownPosition = playerTransform.position;
        }
    }

    private void MoveTowardsPlayerLastPosition()
    {
        Vector3 direction = (lastKnownPosition - transform.position).normalized;
        Vector3 desiredVelocity = direction * moveSpeed;

        rb.linearVelocity = desiredVelocity;

        if (desiredVelocity != Vector3.zero)
        {
            Quaternion toRotation = Quaternion.LookRotation(direction, Vector3.up);
            Quaternion smoothRotation = Quaternion.Slerp(rb.rotation, toRotation, rotationSpeed * Time.fixedDeltaTime);
            rb.MoveRotation(smoothRotation);
        }
    }
}