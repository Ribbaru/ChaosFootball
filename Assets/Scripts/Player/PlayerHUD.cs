using UnityEngine;
using UnityEngine.UI;

// Вешается на PlayerHUD. Сам находит локального игрока и читает его значения.
public class PlayerHUD : MonoBehaviour
{
    [SerializeField] private MatchManager matchManager;

    [Header("Сила удара")]
    [SerializeField] private GameObject kickForceBar;
    [SerializeField] private Image kickForceFill;
    [SerializeField] private Gradient kickColor;

    [Header("Стамина")]
    [SerializeField] private GameObject staminaRoot;
    [SerializeField] private Image staminaFill;
    [SerializeField] private Gradient staminaColor;

    private Player _player;
    private PlayerKick _kick;

    private void Awake()
    {
        Hide();
    }

    private void Update()
    {
        if (!TryFindPlayer())
        {
            Hide();
            return;
        }

        UpdateKick();
        UpdateStamina();
    }

    // Игрок появляется уже во время игры, поэтому в инспекторе его не назначить
    private bool TryFindPlayer()
    {
        if (_player && _player.Object && _player.Object.IsValid)
        {
            return true;
        }

        if (!matchManager || !matchManager.Object || !matchManager.Object.IsValid)
        {
            return false;
        }

        var runner = matchManager.Runner;

        if (!runner.TryGetPlayerObject(runner.LocalPlayer, out var character))
        {
            return false;
        }

        _player = character.GetComponent<Player>();
        _kick = character.GetComponent<PlayerKick>();

        return _player && _kick;
    }

    private void UpdateKick()
    {
        bool charging = _kick.IsCharging;
        kickForceBar.SetActive(charging);

        if (charging)
        {
            kickForceFill.fillAmount = _kick.KickCharge;
            kickForceFill.color = kickColor.Evaluate(_kick.KickCharge);
        }
    }

    private void UpdateStamina()
    {
        float value = _player.Stamina01;

        // Полная стамина = не тратится и не восстанавливается, значит прячем
        staminaRoot.SetActive(value < 1f);
        staminaFill.fillAmount = value;
        staminaFill.color = staminaColor.Evaluate(value);
    }

    private void Hide()
    {
        kickForceBar.SetActive(false);
        staminaRoot.SetActive(false);
    }
}