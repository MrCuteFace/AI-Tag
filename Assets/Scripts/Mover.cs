using UnityEngine;

public class Mover : MonoBehaviour
{
    [SerializeField] float movementSpeed = 2f;
    [SerializeField] float rotationSpeed = 10f;
    Rigidbody rb;
    Vector3 movementInput;
    Animator animator;
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponent<Animator>();
    }

    void Update()
    {
        float xMovement = Input.GetAxis("Horizontal");
        float zMovement = Input.GetAxis("Vertical");
        movementInput = new Vector3(xMovement, 0f, zMovement).normalized;
        animator.SetFloat("Speed", movementInput.magnitude);
    }
    void FixedUpdate()
    {
        Vector3 movement = movementInput*movementSpeed*Time.fixedDeltaTime;
        rb.MovePosition(rb.position + movement);
        if (movementInput != Vector3.zero)
        {
            Quaternion toRotation = Quaternion.LookRotation(movementInput, Vector3.up);
            Quaternion smoothRotation = Quaternion.Slerp(rb.rotation,toRotation,rotationSpeed*Time.fixedDeltaTime);
            rb.MoveRotation(smoothRotation);
        }
    }
}