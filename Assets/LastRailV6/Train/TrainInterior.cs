using System;
using System.Collections.Generic;
using UnityEngine;

// Stopped-train presentation only. Journey decisions and persistence belong to TrainJourney.
public sealed class TrainInterior : MonoBehaviour
{
    public const string ResourcePath = "LastRailV6/TrainInterior";
    public const float HalfLength = 15f;
    public const float Floor = -1.3f;
    private const float EndClearance = .65f;
    private const float Reach = 1.18f;
    private const float WalkSpeed = 4.65f;
    private const float WalkSize = 3.6f;
    private const float RestSize = 3.15f;

    // The first five values match the service indices in TrainJourney.
    public enum Action { Heal, Eat, Repair, Fuel, Aid, Rest, Depart }

    [Serializable]
    public sealed class Stop
    {
        [SerializeField] private Action kind;
        [SerializeField] private string label;
        [SerializeField] private Transform sign;

        public Action Kind => kind;
        public string Label => label;
        public Transform Sign => sign;
    }

    [SerializeField] private SpriteRenderer actor;
    [SerializeField] private Sprite idle;
    [SerializeField] private Sprite[] steps;
    [SerializeField] private Stop[] stops;
    [SerializeField, HideInInspector] private int layoutVersion;

    private Camera view;
    private Vector3 exteriorPosition;
    private float exteriorSize;
    private float gait;
    private float standX;
    private Stop restingAt;
    private Vector3 actorOrigin;

    public int LayoutVersion => layoutVersion;
    public bool IsShowing => view && gameObject.activeInHierarchy;
    public bool Resting => restingAt != null;
    public IReadOnlyList<Stop> Stops => stops;

    public bool IsConfigured()
    {
        if (!actor || actor.transform.parent != transform || !idle || steps == null || steps.Length != 2 ||
            !steps[0] || !steps[1] || stops == null || stops.Length != (int)Action.Depart + 1)
            return false;

        int seen = 0;
        foreach (var stop in stops)
        {
            if (stop == null || !stop.Sign || stop.Sign.parent != transform || string.IsNullOrWhiteSpace(stop.Label) ||
                Mathf.Abs(stop.Sign.localPosition.x) > HalfLength - EndClearance)
                return false;
            int index = (int)stop.Kind;
            if (index < 0 || index > (int)Action.Depart || (seen & (1 << index)) != 0) return false;
            seen |= 1 << index;
        }

        return Mathf.Abs(actor.transform.localPosition.x) <= HalfLength - EndClearance;
    }

    public void Show(Camera exterior)
    {
        view = exterior;
        exteriorPosition = view.transform.position;
        exteriorSize = view.orthographicSize;
        actorOrigin = actor.transform.localPosition;
        IdlePose();
        gameObject.SetActive(true);
        Follow(0f, true);
    }

    public void Hide()
    {
        if (Resting) Stand();
        if (view)
        {
            view.transform.position = exteriorPosition;
            view.orthographicSize = exteriorSize;
        }
        view = null;
        gameObject.SetActive(false);
    }

    public void Walk(int direction, float dt)
    {
        if (Resting) return;
        var position = actor.transform.localPosition;
        float next = Mathf.Clamp(position.x + direction * WalkSpeed * dt,
            -HalfLength + EndClearance, HalfLength - EndClearance);
        if (next == position.x)
        {
            IdlePose();
            return;
        }

        position.x = next;
        actor.transform.localPosition = position;
        gait = Mathf.Repeat(gait + dt * 8f, steps.Length);
        int frame = (int)gait;
        actor.sprite = steps[frame];
        // The original frames face left and right respectively.
        actor.flipX = frame == 0 ? direction > 0 : direction < 0;
    }

    public Stop Nearby()
    {
        if (Resting) return restingAt;
        Stop nearest = null;
        float best = Reach;
        float x = actor.transform.localPosition.x;
        foreach (var stop in stops)
        {
            float dist = Mathf.Abs(x - stop.Sign.localPosition.x);
            if (dist >= best) continue;
            nearest = stop;
            best = dist;
        }
        return nearest;
    }

    public void ToggleRest(Stop stop)
    {
        if (Resting) { Stand(); return; }
        standX = actor.transform.localPosition.x;
        restingAt = stop;
        IdlePose();
        actor.transform.localPosition = new Vector3(stop.Sign.localPosition.x + .22f, actorOrigin.y + .04f, actorOrigin.z);
        actor.transform.localRotation = Quaternion.Euler(0f, 0f, -9f);
    }

    private void Stand()
    {
        restingAt = null;
        actor.transform.localPosition = new Vector3(standX, actorOrigin.y, actorOrigin.z);
        actor.transform.localRotation = Quaternion.identity;
        IdlePose();
    }

    private void IdlePose()
    {
        actor.sprite = idle;
        actor.flipX = false;
        gait = 0f;
    }

    public Vector3 Project(Stop stop) => view.WorldToScreenPoint(stop.Sign.position);

    public void Follow(float dt, bool snap = false)
    {
        float blend = snap ? 1f : 1f - Mathf.Exp(-9f * dt);
        view.orthographicSize = Mathf.Lerp(view.orthographicSize, Resting ? RestSize : WalkSize, blend);
        float edge = Mathf.Max(0f, HalfLength - view.orthographicSize * view.aspect);
        float targetX = Mathf.Clamp(actor.transform.localPosition.x, -edge, edge);
        Vector3 current = view.transform.position;
        var target = transform.TransformPoint(new Vector3(targetX, Resting ? .16f : .25f, 0f));
        view.transform.position = new Vector3(snap ? target.x :
            Mathf.Clamp(Mathf.Lerp(current.x, target.x, blend), transform.position.x - edge, transform.position.x + edge),
            Mathf.Lerp(current.y, target.y, blend), exteriorPosition.z);
    }
}
