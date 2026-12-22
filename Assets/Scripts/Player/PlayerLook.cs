using Fusion;
using UnityEngine;

public class PlayerLook : NetworkBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private GameObject visual;

    private PlayerInputProvider _inputProvider;

    private void Awake()
    {
        _inputProvider = GetComponent<PlayerInputProvider>();
    }

    public override void Spawned()
    {
        playerCamera.gameObject.SetActive(HasInputAuthority);

        if (!HasInputAuthority)
        {
            return;
        }

        visual.SetActive(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void LateUpdate()
    {
        if (!HasInputAuthority) return;

        Vector2 lookRotation = _inputProvider.LookRotation;

        cameraPivot.rotation = Quaternion.Euler( lookRotation.y, lookRotation.x, 0f);
    }
}