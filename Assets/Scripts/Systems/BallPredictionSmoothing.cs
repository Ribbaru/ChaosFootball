using Fusion;
using UnityEngine;

public class BallPredictionSmoothing : NetworkBehaviour, IAfterTick
{
    [SerializeField] private Transform visual;
    [SerializeField, Min(0.001f)]
    private float correctionTime = 0.1f;

    private Rigidbody _rb;

    private Vector3 _predictedPosition;
    private Vector3 _visualError;
    private int _predictedTick;
    private bool _hasPrediction;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
    }

    public void AfterTick()
    {
        if (HasStateAuthority)
        {
            return;
        }

        if (!Runner.IsResimulation)
        {
            _predictedTick = Runner.Tick.Raw;
            _predictedPosition = _rb.position;
            _hasPrediction = true;

            return;
        }
        if (!_hasPrediction)
        {
            return;
        }

        if (_predictedTick != Runner.Tick.Raw)
        {
            return;
        }

        Vector3 error = _predictedPosition - _rb.position;
        _visualError += error;

        _predictedPosition = _rb.position;

        if (error.magnitude > 0.01f)
        {
            Debug.Log($"Correction: {error.magnitude:F3} m");
        }
    }

    private void LateUpdate()
    {
        if (!Object || !Object.IsValid)
        {
            return;
        }

        if (HasStateAuthority)
        {
            return;
        }
        
        float correctionSpeed = _visualError.magnitude / correctionTime;
        
        _visualError = Vector3.MoveTowards(_visualError, Vector3.zero, Time.deltaTime * correctionSpeed);
        visual.position = transform.position + _visualError;
    }
}