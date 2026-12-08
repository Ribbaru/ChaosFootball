using Unity.Netcode;
using UnityEngine;

public class PlayerMovement : NetworkBehaviour
{
    [Header("Настройки скорости передвижения")]
    [SerializeField] private float normalSpeed = 5f;
    [SerializeField] private float sprintSpeed = 7f;
    [SerializeField] private float acceleration = 28f;
    [SerializeField] private float deceleration = 36f;
    
    [Header("Настройки Прыжка")]
    [SerializeField] private Transform touchPoint;
    [SerializeField] private float groundCheckDistance = 0.2f;
    [SerializeField] private float jumpForce = 5f;
    [SerializeField] private LayerMask groundMask;
    
    private bool _isGrounded;
    private bool _jumpRequested;

    private readonly NetworkVariable<Vector3> _moveSpeed = new(
        Vector3.zero,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Owner
        );

    public Vector3 MoveVelocity => _moveSpeed.Value;
    
    private float _horizontalInput, _verticalInput;
    private Rigidbody _rb;
    private float _movementSpeed;

    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
    }
    
    void Update()
    {
        if (!IsOwner || !IsSpawned)
        {
            return;
        }
        
        _horizontalInput = Input.GetAxisRaw("Horizontal");
        _verticalInput = Input.GetAxisRaw("Vertical");

        _isGrounded = Physics.Raycast(touchPoint.position, Vector3.down, groundCheckDistance, groundMask);

        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (_isGrounded && !_jumpRequested)
            {
                _jumpRequested = true;
            }
        }

        if (Input.GetKey(KeyCode.LeftShift))
        {
            _movementSpeed = sprintSpeed;
        }
        else
        {
            _movementSpeed = normalSpeed;
        }
        
    }

    void FixedUpdate()
    {
        if (!IsOwner || !IsSpawned)
        {
            return;
        }
        
        if (_jumpRequested)
        {
            _isGrounded = false;
            _jumpRequested = false;
            _rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }
        Vector3 localRight = new Vector3(transform.right.x, 0, transform.right.z);
        Vector3 localForward = new Vector3(transform.forward.x, 0, transform.forward.z);
        
        Vector3 direction = (_horizontalInput*localRight+_verticalInput*localForward).normalized;
        Vector3 horizontalVelocity = new  Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
        
        Vector3 targetVelocity = direction * _movementSpeed;
        float speedChange;
        if (direction.sqrMagnitude > 0f)
        {
            speedChange = acceleration;
        }
        else
        {
            speedChange = deceleration;
        }
        Vector3 newVelocity = Vector3.MoveTowards(horizontalVelocity,targetVelocity,speedChange * Time.fixedDeltaTime);
        _rb.linearVelocity = new Vector3(newVelocity.x, _rb.linearVelocity.y, newVelocity.z);
        _moveSpeed.Value = newVelocity;
    }
}
