using Unity.Netcode;
using UnityEngine;

public class MouseLook : NetworkBehaviour
{
    [SerializeField] private Transform cam;
    [SerializeField] private float sensitivity = 2f;
    [SerializeField] private int rotationAngle = 80;
    
        
    private float _rotationX;
    private float _rotationY;

    public override void OnNetworkSpawn()
    {
        _rotationY = transform.localEulerAngles.y;
        cam.gameObject.SetActive(IsOwner);
        if(!IsOwner) return;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
    

    void Update()
    {
        if(!IsSpawned || !IsOwner) return;
        if (Input.GetKey(KeyCode.LeftAlt))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        _rotationX -= Input.GetAxis("Mouse Y") * sensitivity;
        _rotationY += Input.GetAxis("Mouse X") * sensitivity;
        _rotationX = Mathf.Clamp(_rotationX,-rotationAngle,rotationAngle);        
        
        transform.localEulerAngles = new Vector3(0,_rotationY,0);
        cam.localEulerAngles = new Vector3(_rotationX, 0, 0);
    }
}
