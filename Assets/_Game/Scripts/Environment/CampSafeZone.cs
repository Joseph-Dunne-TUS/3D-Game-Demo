using UnityEngine;

[DisallowMultipleComponent]
public sealed class CampSafeZone : MonoBehaviour
{
    [SerializeField] private Vector3 size = new Vector3(40f, 6f, 38f);

    public bool Contains(Vector3 worldPosition) =>
        isActiveAndEnabled && new Bounds(Vector3.zero, size).Contains(transform.InverseTransformPoint(worldPosition));

    private void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0.35f, 0.9f, 0.6f);
        Gizmos.DrawWireCube(Vector3.zero, size);
    }
}
