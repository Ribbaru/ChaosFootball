using Unity.Netcode;
using UnityEngine;

public class Ball : NetworkBehaviour
{
    private Rigidbody _rb;

    [SerializeField] private Transform spawnPoint;
    [SerializeField] private float reacquireCooldown = 0.4f;
    private float _lastKickTime;
   

    public Vector3 Position => _rb.position;
    public Vector3 Velocity => _rb.linearVelocity;
    public float Mass => _rb.mass;
    
    private const ulong NoPossessor = ulong.MaxValue;
    private ulong _lastKickerClientId = NoPossessor;
    
    public ulong PossessorClientId => _possessorClientId.Value;
    public bool HasPossessor => _possessorClientId.Value != NoPossessor;
    
    private readonly NetworkVariable<ulong> _possessorClientId = new(
        NoPossessor,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    public override void OnNetworkSpawn()
    {
        _possessorClientId.OnValueChanged += HandlePossessorChanged;
    }
    public override void OnNetworkDespawn()
    {
        _possessorClientId.OnValueChanged -= HandlePossessorChanged;
    }

    private void HandlePossessorChanged(ulong previousValue, ulong newValue)
    {
        
    }

    public bool TryAquirePossession(ulong  clientId)
    {
        if (HasPossessor || !IsServer || !IsSpawned) 
            return false;
        if (_lastKickerClientId == clientId && Time.fixedTime - _lastKickTime < reacquireCooldown)
        {
            return false;
        }
        _possessorClientId.Value = clientId;
        
        return true;
    }

    public bool TryDribbleTouch(ulong clientId,Vector3 impulse)
    {
        if (!HasPossessor || !IsServer || !IsSpawned)
        {
            return false;
        }

        if (!_rb)
        {
            return false;
        }

        if (clientId != PossessorClientId)
        {
            return false;
        }
        
        if (impulse.magnitude <= 0)
        {
            return false;
        }
        
        _rb.AddForce(impulse, ForceMode.Impulse);
        return true;
    }

    public bool ReleasePossession()
    {
        if (!IsServer || !IsSpawned)
            return false;
        _possessorClientId.Value = NoPossessor;
        return true;
    }

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();

        if (_rb == null)
            Debug.LogError("Rigidbody не найден!", this);
    }

    public void Kick(Vector3 direction, float force, float kickLift,ulong clientId)
    {
        if (!IsServer || !IsSpawned || !_rb)
            return;

        if (direction.sqrMagnitude < 0.0001f || force <= 0f)
            return;

        Vector3 kickDirection = (direction.normalized + Vector3.up * kickLift).normalized;

        ReleasePossession();
        _rb.AddForce(kickDirection * force, ForceMode.Impulse);
        _lastKickerClientId = clientId;
        _lastKickTime = Time.fixedTime;
    }

    public void ResetToCenter()
    {
        if (!IsServer || !IsSpawned || _rb == null || spawnPoint == null)
            return;
    
        ReleasePossession();
        
        _lastKickerClientId = NoPossessor;
        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;

        _rb.position = spawnPoint.position;
        _rb.rotation = spawnPoint.rotation;
    }
}