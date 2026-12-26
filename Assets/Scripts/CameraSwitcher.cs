using UnityEngine;
using UnityEngine.InputSystem;

public sealed class CameraSwitcher : MonoBehaviour
{
    [SerializeField] Renderer body;
    [SerializeField] Vector3 thirdPersonOffset = new Vector3(0.55f, 0.4f, -3.4f);
    [SerializeField] float transitionSpeed = 9f;
    [SerializeField] float castRadius = 0.22f;
    CastleCollapseManager collapseMgr;
    bool thirdPerson;
    float distance;

    void Start()
    {
        collapseMgr = CastleCollapseManager.Instance;
    }

    void LateUpdate()
    {
        if (Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame)
            thirdPerson = !thirdPerson;

        Transform pivot = transform.parent;
        Vector3 safePivot = pivot.position;
        if (Physics.SphereCast(safePivot - Vector3.up * 0.2f, castRadius * 0.8f, Vector3.up,
            out RaycastHit ceilHit, 0.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            safePivot.y = Mathf.Min(safePivot.y, ceilHit.point.y - castRadius * 0.65f);
        }

        Vector3 direction = pivot.TransformDirection(thirdPersonOffset.normalized);
        float target = thirdPerson ? thirdPersonOffset.magnitude : 0f;
        distance = Mathf.Lerp(distance, target, 1f - Mathf.Exp(-transitionSpeed * Time.deltaTime));
        if (distance < 0.001f && !thirdPerson)
            distance = 0f;

        // Clamp after interpolation so a newly encountered wall stops the camera immediately.
        if (distance > 0f && Physics.SphereCast(safePivot, castRadius, direction,
            out RaycastHit hit, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            distance = Mathf.Max(0f, hit.distance - 0.04f);

        Vector3 shakePos = Vector3.zero;
        Vector3 shakeEuler = Vector3.zero;
        if (collapseMgr == null) collapseMgr = CastleCollapseManager.Instance;
        if (collapseMgr != null && collapseMgr.Awakened && !collapseMgr.FinaleActive)
        {
            shakePos = collapseMgr.ShakePos;
            shakeEuler = collapseMgr.ShakeEuler;
        }

        transform.position = safePivot + direction * distance + shakePos;
        transform.localRotation = Quaternion.Euler(shakeEuler);
        // Avoid filling the view with the player's shoulders in narrow passages.
        body.enabled = thirdPerson && distance > 1.45f;
    }
}
