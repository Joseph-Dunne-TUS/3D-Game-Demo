using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class PlayerInteraction : MonoBehaviour
{
    [SerializeField] private Camera viewCamera = null;
    [SerializeField] private InteractionUI interactionUI = null;
    [SerializeField] private InputActionReference interact = null;
    [SerializeField, Min(0f)] private float interactionDistance = 3f;
    [Tooltip("Layers eligible for interaction. Solid colliders on every layer can block the ray.")]
    [SerializeField] private LayerMask interactableLayers = Physics.DefaultRaycastLayers;

    private static readonly Vector3 ViewportCenter = new Vector3(0.5f, 0.5f, 0f);
    private readonly List<MonoBehaviour> hitComponents = new List<MonoBehaviour>(8);
    private RaycastHit[] hitBuffer = new RaycastHit[16];
    private Transform playerRoot;
    private Transform cameraTransform;
    private InputAction interactAction;
    private bool interactionEnabled = true;
    private int restoredInputFrame = -1;

    public bool InteractionEnabled => interactionEnabled;

    public bool GameplayInputEnabled => isActiveAndEnabled && interactionEnabled && restoredInputFrame != Time.frameCount && Application.isFocused &&
        Cursor.lockState == CursorLockMode.Locked;

    public Vector3 ViewOrigin => cameraTransform != null ? cameraTransform.position : transform.position;

    private void Awake()
    {
        playerRoot = transform;
        if (viewCamera != null)
            cameraTransform = viewCamera.transform;
    }

    private void OnEnable()
    {
        if (interact != null && interact.action != null)
        {
            interactAction = interact.action.Clone();
            interactAction.Enable();
        }

        if (viewCamera == null || interactAction == null || interactionUI == null)
            Debug.LogWarning("Player Interaction needs a camera, an Interact action and an Interaction UI.", this);
    }

    private void OnDisable()
    {
        interactAction?.Disable();
        interactAction?.Dispose();
        interactAction = null;
        SetPrompt(null);
    }

    public void SetInteractionEnabled(bool isEnabled)
    {
        if (isEnabled && !interactionEnabled)
            restoredInputFrame = Time.frameCount;
        interactionEnabled = isEnabled;
        if (!isEnabled)
            SetPrompt(null);
    }

    private void LateUpdate()
    {
        // The player controller updates its view and cursor state in Update.
        if (!GameplayInputEnabled || viewCamera == null || !viewCamera.isActiveAndEnabled || interactAction == null ||
            !TryGetTarget(out MonoBehaviour targetComponent, out IInteractable target) ||
            !target.CanInteract(this))
        {
            SetPrompt(null);
            return;
        }

        // The shared action has a Hold interaction. Read the initial press edge.
        if (interactAction.WasPressedThisFrame())
        {
            target.Interact(this);
            if (this == null || !isActiveAndEnabled || !interactionEnabled ||
                Cursor.lockState != CursorLockMode.Locked || targetComponent == null ||
                !targetComponent.isActiveAndEnabled || !target.CanInteract(this))
            {
                SetPrompt(null);
                return;
            }
        }

        SetPrompt(target.InteractionPrompt);
    }

    private bool TryGetTarget(out MonoBehaviour targetComponent, out IInteractable target)
    {
        targetComponent = null;
        target = null;
        Collider hit = RaycastFromView(interactionDistance);
        if (hit == null || (interactableLayers.value & (1 << hit.gameObject.layer)) == 0)
            return false;

        // Resolve the hierarchy again so disabling, adding or destroying a component takes effect.
        hit.GetComponentsInParent(false, hitComponents);
        foreach (MonoBehaviour behaviour in hitComponents)
        {
            if (behaviour != null && behaviour.isActiveAndEnabled && behaviour is IInteractable interactable)
            {
                targetComponent = behaviour;
                target = interactable;
                return true;
            }
        }

        return false;
    }

    public bool HasClearLineOfSight(Vector3 destination, Transform targetRoot)
    {
        if (viewCamera == null || !viewCamera.isActiveAndEnabled || targetRoot == null)
            return false;

        Vector3 offset = destination - ViewOrigin;
        Collider hit = FindFirstExternalCollider(new Ray(ViewOrigin, offset), offset.magnitude);
        return hit == null || hit.transform.IsChildOf(targetRoot);
    }

    public Collider RaycastFromView(float distance)
    {
        if (viewCamera == null || !viewCamera.isActiveAndEnabled || distance <= 0f)
            return null;

        Ray ray = new Ray(ViewOrigin, viewCamera.ViewportPointToRay(ViewportCenter).direction);
        return FindFirstExternalCollider(ray, distance);
    }

    private Collider FindFirstExternalCollider(Ray ray, float distance)
    {
        if (!Physics.Raycast(ray, out RaycastHit first, distance, Physics.AllLayers, QueryTriggerInteraction.Ignore))
            return null;

        if (!first.collider.transform.IsChildOf(playerRoot))
            return first.collider;

        // A self hit requires checking the remaining hits. NonAlloc results are unordered.
        int count;
        while ((count = Physics.RaycastNonAlloc(ray, hitBuffer, distance, Physics.AllLayers,
                   QueryTriggerInteraction.Ignore)) == hitBuffer.Length)
        {
            Array.Resize(ref hitBuffer, hitBuffer.Length * 2);
        }

        Collider closest = null;
        float closestDistance = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hitBuffer[i];
            if (hit.distance < closestDistance && !hit.collider.transform.IsChildOf(playerRoot))
            {
                closest = hit.collider;
                closestDistance = hit.distance;
            }
        }

        return closest;
    }

    private void SetPrompt(string prompt)
    {
        if (interactionUI != null)
            interactionUI.SetPrompt(prompt);
    }
}
