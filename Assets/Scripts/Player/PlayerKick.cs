using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class PlayerKick : NetworkBehaviour
{
    [SerializeField] Ball _ball;
    [SerializeField] private float kickDistance = 2f;
    [SerializeField] private float startForce = 2f;
    [SerializeField] private float maxForce = 10f; 
    [SerializeField] private float timeToReachMaxValues = 1.5f;
    [SerializeField] private float maxLift = 0.5f;

    [SerializeField] private Image kickForceBar;
    
    private float _kickForce;
    private float _kickLift;
    private float _liftChange;
    private float _forceChange;
    private float _fillPercent;

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;

        GameObject ballObject = GameObject.FindGameObjectWithTag("Ball");

        if (ballObject == null)
        {
            Debug.LogError("Мяч не найден!");
            return;
        }

        _ball = ballObject.GetComponent<Ball>();

        if (_ball == null)
        {
            Debug.LogError("На объекте мяча отсутствует Ball!");
        }
    }

    private void Start()
    {
        if (IsOwner)
        {
            GameObject barObject = GameObject.Find("KickForceBar");

            if (barObject != null)
                kickForceBar = barObject.GetComponent<Image>();
        }
        _kickForce = startForce;
        _forceChange = (maxForce - startForce) / timeToReachMaxValues;
        _liftChange = maxLift / timeToReachMaxValues;
    }

    void Update()
    {
        if(!IsOwner) return;
        
        if (Input.GetMouseButton(0))
        {
            _kickForce = Mathf.Min(maxForce, _kickForce + _forceChange * Time.deltaTime);
            _kickLift = Mathf.Min(maxLift, _kickForce + _forceChange * Time.deltaTime);
            
        }
        if (Input.GetMouseButtonUp(0))
        {
            KickRpc(_kickForce,_kickLift);
            _kickForce = startForce;
            _kickLift = 0;
        }
        
        _fillPercent = (_kickForce - startForce) / (maxForce - startForce);
        if (kickForceBar)
        {
            kickForceBar.fillAmount = _fillPercent;
        }
            
    }

    [Rpc(SendTo.Server)]
    private void KickRpc(float force,float lift)
    {
        if(!_ball || !IsSpawned || !IsServer)
        {
            return;
        }
        if(force > maxForce ||  force < startForce)
        {
            return;
        }
        
        Vector3 toBall = _ball.transform.position - transform.position;
        toBall.y = 0f;
        float dot = Vector3.Dot(transform.forward, toBall.normalized);

        if (toBall.magnitude <= kickDistance && dot > 0.8f)
        {
            _ball.Kick(transform.forward,force,lift,OwnerClientId);
        }
    }
}
