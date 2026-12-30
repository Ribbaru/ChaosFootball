using Fusion;
using UnityEngine;

public class BallPredictionSmoothing : NetworkBehaviour, IAfterTick
{
    [SerializeField] private Transform visual;
    [SerializeField, Min(0.001f)] private float correctionTime = 0.1f;

    [Networked] private int KickoffVersion { get; set; }
    private int _seenVersion;
    private Rigidbody _rb;
    private Vector3 _predictedPosition;
    private Vector3 _visualError;
    private int _predictedTick;
    private bool _hasPrediction;
    private Vector3 _originalLocalPosition;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _originalLocalPosition = visual.localPosition;
    }

    public override void Spawned()
    {
        _seenVersion = KickoffVersion;
        ClearCorrection();
    }

    public void NotifyKickoff()
    {
        if (HasStateAuthority) KickoffVersion++;
    }

    private void ClearCorrection()
    {
        _visualError = Vector3.zero;
        _hasPrediction = false;
        visual.localPosition = _originalLocalPosition;
    }

    public void AfterTick()
    {
        if (HasStateAuthority || _seenVersion != KickoffVersion) return;
        if (!Runner.IsResimulation)
        {
            _predictedTick = Runner.Tick.Raw;
            _predictedPosition = _rb.position;
            _hasPrediction = true;
            return;
        }
        if (!_hasPrediction || _predictedTick != Runner.Tick.Raw) return;
        _visualError += _predictedPosition - _rb.position;
        _predictedPosition = _rb.position;
    }

    private void LateUpdate()
    {
        if (!Object || !Object.IsValid || !Runner || !Runner.IsRunning || HasStateAuthority) return;
        if (_seenVersion != KickoffVersion)
        {
            // Телепорт между розыгрышами не сглаживаем как обычную ошибку прогноза.
            _seenVersion = KickoffVersion;
            ClearCorrection();
            return;
        }
        float step = _visualError.magnitude * Time.deltaTime / Mathf.Max(0.001f, correctionTime);
        _visualError = Vector3.MoveTowards(_visualError, Vector3.zero, step);
        visual.position = transform.TransformPoint(_originalLocalPosition) + _visualError;
    }
}
