using System.Collections.Generic;
using Fusion;
using Fusion.Addons.Physics;
using Fusion.Addons.SimpleKCC;
using UnityEngine;

// Unity 6, Fusion 2.1 Physics Addon, Host Mode.
// На корне BallPrefab вместе с NetworkRigidbody.
// Отключи Player x Ball в Physics Layer Collision Matrix.
// У SimpleKCC выставь Collider Layer = Player. Пол и стены оставь включёнными.
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody), typeof(SphereCollider), typeof(NetworkRigidbody))]
public sealed class PredictedBallContact : NetworkBehaviour
{
    [Header("Размеры SimpleKCC в метрах при масштабе 1")]
    [SerializeField, Min(0.01f)] private float playerRadius = 0.35f;
    [SerializeField, Min(0.01f)] private float playerHeight = 1.8f;

    [Header("Касание")]
    [Tooltip("Дополнительная дистанция касания в метрах")]
    [SerializeField, Range(0f, 0.15f)] private float skin = 0.035f;
    [Tooltip("Насколько мяч обгоняет бегущего игрока при прямом контакте")]
    [SerializeField, Range(0f, 0.5f)] private float pushAhead = 0.12f;
    [Tooltip("Доля скорости отскока от неподвижного игрока")]
    [SerializeField, Range(0f, 1f)] private float rebound = 0.22f;
    [Tooltip("Скорость выхода из пересечения в м/с")]
    [SerializeField, Min(0f)] private float maxSeparationSpeed = 2f;
    [Tooltip("Выключи на обоих экземплярах для сравнения с чисто серверным контактом")]
    [SerializeField] private bool predictLocalTouch = true;

    private readonly List<SimpleKCC> players = new List<SimpleKCC>(6);
    private RunnerSimulatePhysics simulator;
    private Rigidbody body;
    private SphereCollider sphere;

    public override void Spawned()
    {
        body = GetComponent<Rigidbody>();
        sphere = GetComponent<SphereCollider>();
        Subscribe();
    }

    // Если NetworkRigidbody создал симулятор позже нашего Spawned.
    public override void FixedUpdateNetwork()
    {
        if (simulator == null) Subscribe();
    }

    private void Subscribe()
    {
        if (simulator != null) return;
        simulator = Runner.GetComponent<RunnerSimulatePhysics>();
        if (simulator != null) simulator.OnBeforeSimulate += BeforePhysics;
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        Unsubscribe();
    }

    private void OnDestroy() => Unsubscribe();

    private void Unsubscribe()
    {
        if (simulator != null) simulator.OnBeforeSimulate -= BeforePhysics;
        simulator = null;
        players.Clear();
    }

    private void BeforePhysics(NetworkRunner runner)
    {
        if (Object == null || !Object.IsValid || body.isKinematic) return;
        bool authority = HasStateAuthority;
        if (!authority && !predictLocalTouch) return;

        float dt = runner.DeltaTime;
        if (dt <= 0f) return;

        Vector3 scale = sphere.transform.lossyScale;
        float radius = sphere.radius * Mathf.Max(Mathf.Abs(scale.x),
            Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
        Vector3 center = body.position + body.rotation * Vector3.Scale(sphere.center, scale);
        Vector3 velocity = body.linearVelocity;

        players.Clear();
        runner.GetAllBehaviours<SimpleKCC>(players);
        if (TryProcessKicks(center, out Vector3 kickDelta))
        {
            body.linearVelocity = velocity + kickDelta;
            return;
        }
        Vector3 total = Vector3.zero;
        int contacts = 0;

        foreach (SimpleKCC player in players)
        {
            if (player == null || !player.isActiveAndEnabled ||
                player.Object == null || !player.Object.IsValid) continue;

            // Удалённая модель на клиенте может находиться в прошлом.
            // Не используем её отображаемую позицию для второго толчка.
            if (!authority && !player.HasInputAuthority) continue;

            Vector3 delta;

            if (!player.TryGetComponent(out PlayerDribble dribble) || !dribble.TryGetDribbleVelocityChange(center, velocity, body.mass, out delta))
            {
                delta = GetVelocityChange(center, radius, velocity, player.Position, player.RealVelocity, dt);
            }

            if (delta.sqrMagnitude < 0.000001f) continue;

            total += delta;
            contacts++;
        }
        
        // Все игроки видят одну исходную скорость. Встречные толчки компенсируются.
        if (contacts > 0)
            body.linearVelocity = velocity + total / contacts;
    }

    private Vector3 GetVelocityChange(Vector3 ball, float radius, Vector3 velocity,
        Vector3 feet, Vector3 playerVelocity, float dt)
    {
        // KCC уже прошёл свой шаг. Мяч ещё в начале физического шага.
        Vector3 offset = ball - (feet - playerVelocity * dt);
        Vector3 relative = velocity - playerVelocity;
        float height = offset.y;
        offset.y = 0f;
        relative.y = 0f;

        // Проверяем весь отрезок относительного движения за тик в плоскости XZ.
        float reach = radius + playerRadius + skin;
        float distanceError = offset.sqrMagnitude - reach * reach;
        float time = 0f;
        if (distanceError > 0f)
        {
            float approach = Vector3.Dot(offset, relative);
            float speedSquared = relative.sqrMagnitude;
            if (approach >= 0f || speedSquared < 0.000001f) return Vector3.zero;
            float discriminant = approach * approach - speedSquared * distanceError;
            if (discriminant < 0f) return Vector3.zero;
            time = (-approach - Mathf.Sqrt(discriminant)) / speedSquared;
            if (time > dt) return Vector3.zero;
        }

        // Упрощённая форма игрока — вертикальный цилиндр с плоскими краями.
        height += (velocity.y - playerVelocity.y) * time;
        if (height <= -radius || height >= playerHeight + radius) return Vector3.zero;

        Vector3 separation = offset + relative * time;
        float distance = separation.magnitude;
        Vector3 normal = distance > 0.0001f ? separation / distance : -relative.normalized;
        if (normal.sqrMagnitude < 0.5f) return Vector3.zero;

        float closing = -Vector3.Dot(relative, normal);
        float depth = Mathf.Max(0f, playerRadius + radius - distance);
        float escape = Mathf.Min(maxSeparationSpeed, depth * 0.25f / dt);

        // Меняем только скорость вдоль нормали. Если мяч уже уходит, не тянем его назад.
        float playerIn = Mathf.Max(0f, Vector3.Dot(playerVelocity, normal));
        float incoming = Mathf.Max(0f, -Vector3.Dot(velocity, normal));
        float extra = Mathf.Min(playerIn, Mathf.Max(0f, closing)) * pushAhead
                      + incoming * rebound;
        float change = Mathf.Max(0f, closing + Mathf.Max(escape, extra));
        return normal * change;
    }
    private bool TryProcessKicks(Vector3 center, out Vector3 kickDelta)
    {
        kickDelta = Vector3.zero;
        bool hasKick = false;

        foreach (SimpleKCC player in players)
        {
            if (player == null || !player.isActiveAndEnabled ||
                player.Object == null || !player.Object.IsValid)
            {
                continue;
            }

            if (!HasStateAuthority && !player.HasInputAuthority)
            {
                continue;
            }
            if (!player.TryGetComponent(out PlayerKick kick))
            {
                continue;
            }
            if (!kick.KickRequested)
            {
                continue;
            }

            if (kick.TryGetKickVelocityChange(center, body.mass, out Vector3 delta))
            {
                kickDelta += delta;
                hasKick = true;
            }

            kick.ResetKick();
        }

        return hasKick;
    }
}
